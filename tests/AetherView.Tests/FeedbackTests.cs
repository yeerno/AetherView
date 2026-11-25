using AetherView.App.Data.Repositories;
using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Domain.Results;
using AetherView.App.Features.Feedback;
using AetherView.App.Services.Feedback;
using AetherView.App.Services.Images;
using AetherView.App.Services.Judging;
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Notifications;
using AetherView.App.Services.Projects;
using AetherView.App.Services.Randomization;
using AetherView.App.Services.Scoring;
using AetherView.App.Services.Sessions;
using AetherView.App.Services.Statistics;

namespace AetherView.Tests;

public sealed class FeedbackTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    private sealed class MemoryDrawings : IDrawingStorage
    {
        public Task<string> SaveAsync(string? existingKey, string json, CancellationToken cancellationToken)
            => Task.FromResult(existingKey ?? $"{Guid.NewGuid():D}.json");

        public Task<string?> ReadAsync(string key, CancellationToken cancellationToken)
            => Task.FromResult<string?>(null);
    }

    private sealed class Setup
    {
        public required TestDatabase Database { get; init; }

        public required TestClock Clock { get; init; }

        public required InMemoryImageStorage Storage { get; init; }

        public required FeedbackService Feedback { get; init; }

        public required Guid ProjectId { get; init; }

        public required ArvProject Project { get; init; }
    }

    /// <summary>Creates a project that finished judging and waits for the event (AwaitingEvent).</summary>
    private static async Task<Setup> CreatePredictedProjectAsync(TestDatabase database)
    {
        TestClock clock = new(Now);
        FakeBundledSource source = new();
        source.Add("w.jpg", ImageTemperature.Warm, [1, 1, 1]);
        source.Add("c.jpg", ImageTemperature.Cold, [2, 2, 2]);
        InMemoryImageStorage storage = new();
        ImageLibrary library = new(database.Images, storage, source, clock);
        Guid projectId = (await new ProjectCreationService(database.Projects, clock).CreateDraftAsync(
            new ProjectDraft("Event", "Who wins?", "Alpha", "Beta", Now.AddDays(1), Now.AddDays(2), 5),
            CancellationToken.None)).ProjectId!.Value;
        clock.UtcNow = Now.AddMinutes(1);
        await new ProtocolLockService(database.Projects, library, new BlindAssignmentService(clock), clock)
            .LockAsync(projectId, CancellationToken.None);

        TrialRepository trials = new(database.ContextFactory, database.Initializer);
        TrialSessionService sessions = new(trials, new MemoryDrawings(), clock);
        await sessions.BeginAsync(projectId, CancellationToken.None);

        for (int number = 1; number <= 5; number++)
        {
            clock.UtcNow = Now.AddMinutes(10 + number);
            await sessions.CompleteTrialAsync(projectId, [], 10, null, CancellationToken.None);
        }

        JudgingRepository judgingRepository = new(database.ContextFactory, database.Initializer);
        JudgingService judging = new(judgingRepository, storage, new MemoryDrawings(), new PredictionScoringV1(), clock);
        JudgingSnapshot snapshot = (await judging.BeginAsync(projectId, CancellationToken.None))!;

        foreach (JudgingTrialView trial in snapshot.Trials)
        {
            await judging.SaveJudgementAsync(projectId, trial.TrialId, 1, 3.0m, CancellationToken.None);
        }

        clock.UtcNow = Now.AddHours(1);
        Assert.Equal(FinishJudgingStatus.Predicted, (await judging.FinishAsync(projectId, false, CancellationToken.None)).Status);

        ArvProject project = (await database.Projects.GetByIdAsync(projectId))!;
        Assert.Equal(ArvProjectStatus.AwaitingEvent, project.Status);

        return new Setup
        {
            Database = database,
            Clock = clock,
            Storage = storage,
            ProjectId = projectId,
            Project = project,
            Feedback = new FeedbackService(
                new FeedbackRepository(database.ContextFactory, database.Initializer),
                new FeedbackRevealService(clock),
                storage,
                clock)
        };
    }

    [Fact]
    public async Task Reveal_IsBlockedUntilFeedbackTimeAndLeavesNoTrace()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        Setup setup = await CreatePredictedProjectAsync(database);
        setup.Clock.UtcNow = setup.Project.FeedbackAvailableAt.AddMinutes(-1);

        FeedbackView waiting = (await setup.Feedback.GetAsync(setup.ProjectId, CancellationToken.None))!;
        RevealStatus early = await setup.Feedback.RevealAsync(setup.ProjectId, ActualOutcome.OutcomeA, CancellationToken.None);

        Assert.Equal(FeedbackPhase.WaitingForFeedbackTime, waiting.Phase);
        Assert.Equal(RevealStatus.NotYetAvailable, early);
        ArvProject stored = (await database.Projects.GetByIdAsync(setup.ProjectId))!;
        Assert.Equal(ArvProjectStatus.AwaitingEvent, stored.Status);
        Assert.Null(stored.FeedbackResult);
        Assert.False(await setup.Feedback.CompleteAsync(setup.ProjectId, CancellationToken.None));
        Assert.Equal(setup.ProjectId, await setup.Feedback.FindPendingProjectAsync(CancellationToken.None));
    }

    [Theory]
    [InlineData(ActualOutcome.OutcomeA)]
    [InlineData(ActualOutcome.OutcomeB)]
    public async Task Reveal_ShowsTheImageAssignedToTheActualWinnerExactlyOnce(ActualOutcome actual)
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        Setup setup = await CreatePredictedProjectAsync(database);
        setup.Clock.UtcNow = setup.Project.FeedbackAvailableAt;

        Assert.Equal(
            FeedbackPhase.ReadyToReveal,
            (await setup.Feedback.GetAsync(setup.ProjectId, CancellationToken.None))!.Phase);

        setup.Clock.UtcNow = setup.Project.FeedbackAvailableAt.AddMinutes(5);
        RevealStatus first = await setup.Feedback.RevealAsync(setup.ProjectId, actual, CancellationToken.None);
        RevealStatus second = await setup.Feedback.RevealAsync(
            setup.ProjectId,
            actual is ActualOutcome.OutcomeA ? ActualOutcome.OutcomeB : ActualOutcome.OutcomeA,
            CancellationToken.None);

        Assert.Equal(RevealStatus.Revealed, first);
        Assert.Equal(RevealStatus.AlreadyRevealed, second);

        FeedbackView view = (await setup.Feedback.GetAsync(setup.ProjectId, CancellationToken.None))!;
        ArvProject stored = (await database.Projects.GetByIdAsync(setup.ProjectId))!;
        Guid expectedImage = stored.ProtectedAssignment!.ResolveImageId(actual);
        string expectedKey = (await database.Images.GetAllAsync()).Single(image => image.Id == expectedImage).StorageKey;

        Assert.Equal(FeedbackPhase.Revealed, view.Phase);
        Assert.Equal(actual, view.ActualOutcome);
        Assert.Equal(actual is ActualOutcome.OutcomeA ? "Alpha" : "Beta", view.WinnerName);
        Assert.Equal(setup.Storage.Files[expectedKey], view.RevealedImage);
        Assert.Equal(setup.Clock.UtcNow - TimeSpan.FromMinutes(0), view.RevealedAt);
        Assert.Equal(ArvProjectStatus.FeedbackRevealed, stored.Status);
        Assert.Equal(stored.PredictionResult!.Decision is PredictionDecision.OutcomeA, view.Prediction is PredictionDecision.OutcomeA);
        Assert.Equal(
            stored.PredictionResult.Decision == (actual is ActualOutcome.OutcomeA ? PredictionDecision.OutcomeA : PredictionDecision.OutcomeB),
            view.WasPredictionCorrect);
    }

    [Fact]
    public async Task Statistics_CountPendingBeforeRevealAndFinishedAfterwards()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        Setup setup = await CreatePredictedProjectAsync(database);
        StatisticsRepository statistics = new(database.ContextFactory, database.Initializer);

        Assert.Equal(1, await statistics.CountAwaitingFeedbackAsync());
        Assert.Empty(await statistics.GetFinishedAsync());

        setup.Clock.UtcNow = setup.Project.FeedbackAvailableAt.AddMinutes(1);
        await setup.Feedback.RevealAsync(setup.ProjectId, ActualOutcome.OutcomeA, CancellationToken.None);

        ProjectOutcomeRecord record = Assert.Single(await statistics.GetFinishedAsync());
        Assert.Equal(0, await statistics.CountAwaitingFeedbackAsync());
        Assert.Equal(setup.ProjectId, record.ProjectId);
        Assert.Equal(setup.Clock.UtcNow, record.RevealedAt);
        Assert.NotNull(record.Kind);
        Assert.Equal("Other", record.EventTypeLabel);
    }
    [Fact]
    public async Task Postpone_MovesFeedbackTimeLaterPersistsItAndKeepsRevealBlocked()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        Setup setup = await CreatePredictedProjectAsync(database);
        DateTimeOffset original = setup.Project.FeedbackAvailableAt;
        setup.Clock.UtcNow = original.AddMinutes(10);

        PostponeStatus status = await setup.Feedback.PostponeAsync(setup.ProjectId, TimeSpan.FromHours(2), CancellationToken.None);

        ArvProject stored = (await database.Projects.GetByIdAsync(setup.ProjectId))!;
        Assert.Equal(PostponeStatus.Postponed, status);
        Assert.Equal(setup.Clock.UtcNow.AddHours(2), stored.FeedbackAvailableAt);
        Assert.Contains(stored.AuditEvents, auditEvent => auditEvent.Type == AuditEventType.FeedbackPostponed);
        Assert.Equal(
            FeedbackPhase.WaitingForFeedbackTime,
            (await setup.Feedback.GetAsync(setup.ProjectId, CancellationToken.None))!.Phase);
        Assert.Equal(
            RevealStatus.NotYetAvailable,
            await setup.Feedback.RevealAsync(setup.ProjectId, ActualOutcome.OutcomeA, CancellationToken.None));
    }

    [Fact]
    public async Task Postpone_IsRejectedAfterTheRevealAndOnTheDomainItCannotMoveEarlier()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        Setup setup = await CreatePredictedProjectAsync(database);
        setup.Clock.UtcNow = setup.Project.FeedbackAvailableAt.AddMinutes(1);

        ArvProject project = (await database.Projects.GetByIdAsync(setup.ProjectId))!;
        Assert.Equal(
            DomainError.FeedbackCanOnlyBePostponed,
            project.PostponeFeedback(project.FeedbackAvailableAt.AddMinutes(-5), setup.Clock.UtcNow).Error);

        await setup.Feedback.RevealAsync(setup.ProjectId, ActualOutcome.OutcomeA, CancellationToken.None);

        Assert.Equal(
            PostponeStatus.NotAllowed,
            await setup.Feedback.PostponeAsync(setup.ProjectId, TimeSpan.FromHours(1), CancellationToken.None));
    }
    [Fact]
    public async Task ViewModel_OffersPostponeAndSnoozeOnlyBeforeTheReveal()
    {
        FakeFeedbackService service = new() { Phase = FeedbackPhase.ReadyToReveal };
        FeedbackViewModel viewModel = new(service, new NoNavigation());
        await viewModel.LoadAsync(service.ProjectId);

        Assert.True(viewModel.CanPostpone);
        Assert.True(viewModel.CanSnooze);

        await viewModel.PostponeCommand.ExecuteAsync("24");
        await viewModel.SnoozeCommand.ExecuteAsync("1");

        Assert.Equal([TimeSpan.FromHours(24)], service.Postponed);
        Assert.Equal([TimeSpan.FromHours(1)], service.Snoozed);

        service.Phase = FeedbackPhase.WaitingForFeedbackTime;
        await viewModel.LoadAsync(service.ProjectId);
        Assert.True(viewModel.CanPostpone);
        Assert.False(viewModel.CanSnooze);

        await viewModel.PostponeCommand.ExecuteAsync("oops");
        Assert.Single(service.Postponed);

        service.Phase = FeedbackPhase.Revealed;
        await viewModel.LoadAsync(service.ProjectId);
        Assert.False(viewModel.CanPostpone);
    }
    [Fact]
    public async Task Complete_AfterRevealFinishesTheProjectOnce()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        Setup setup = await CreatePredictedProjectAsync(database);
        setup.Clock.UtcNow = setup.Project.FeedbackAvailableAt.AddMinutes(1);
        await setup.Feedback.RevealAsync(setup.ProjectId, ActualOutcome.OutcomeA, CancellationToken.None);
        setup.Clock.UtcNow = setup.Clock.UtcNow.AddMinutes(1);

        Assert.True(await setup.Feedback.CompleteAsync(setup.ProjectId, CancellationToken.None));
        Assert.False(await setup.Feedback.CompleteAsync(setup.ProjectId, CancellationToken.None));

        FeedbackView view = (await setup.Feedback.GetAsync(setup.ProjectId, CancellationToken.None))!;
        Assert.Equal(FeedbackPhase.Completed, view.Phase);
        Assert.NotEmpty(view.RevealedImage);
        Assert.Null(await setup.Feedback.FindPendingProjectAsync(CancellationToken.None));
    }

    [Fact]
    public async Task ViewModel_RequiresConfirmationAndRevealsOnce()
    {
        FakeFeedbackService service = new();
        FeedbackViewModel viewModel = new(service, new NoNavigation());
        await viewModel.LoadAsync(service.ProjectId);

        Assert.False(viewModel.IsRevealed);
        Assert.True(viewModel.CanChoose);
        Assert.Empty(viewModel.RevealedImage);

        viewModel.SelectOutcomeCommand.Execute("B");

        Assert.True(viewModel.HasPendingSelection);
        Assert.True(viewModel.ConfirmRevealCommand.CanExecute(null));
        Assert.Equal("Beta", viewModel.PendingWinnerName);
        Assert.Empty(service.Reveals);

        viewModel.CancelSelectionCommand.Execute(null);
        Assert.False(viewModel.HasPendingSelection);
        Assert.False(viewModel.ConfirmRevealCommand.CanExecute(null));

        viewModel.SelectOutcomeCommand.Execute("B");
        await viewModel.ConfirmRevealCommand.ExecuteAsync(null);

        Assert.Equal([ActualOutcome.OutcomeB], service.Reveals);
        Assert.True(viewModel.IsRevealed);
        Assert.Equal("Beta", viewModel.WinnerName);
        Assert.Equal("Prediction Miss", viewModel.PredictionResultText);
        Assert.NotEmpty(viewModel.RevealedImage);
        Assert.False(viewModel.CanChoose);
    }

    [Fact]
    public async Task ViewModel_WhenFeedbackIsNotAvailable_KeepsEverythingHidden()
    {
        FakeFeedbackService service = new() { Phase = FeedbackPhase.WaitingForFeedbackTime };
        FeedbackViewModel viewModel = new(service, new NoNavigation());

        await viewModel.LoadAsync(service.ProjectId);

        Assert.False(viewModel.CanChoose);
        Assert.False(viewModel.SelectOutcomeCommand.CanExecute("A"));
        Assert.False(viewModel.IsRevealed);
        Assert.Equal("Feedback is not ready", viewModel.StatusTitle);

        service.Phase = FeedbackPhase.ReadyToReveal;
        service.RevealResult = RevealStatus.NotYetAvailable;
        await viewModel.LoadAsync(service.ProjectId);
        viewModel.SelectOutcomeCommand.Execute("A");
        await viewModel.ConfirmRevealCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsRevealed);
        Assert.True(viewModel.HasMessage);
    }

    private sealed class NoNavigation : IWorkflowPreviewNavigationService
    {
        public Task NavigateAsync(WorkflowPreviewDestination destination, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task NavigateToLockProtocolAsync(Guid projectId, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task NavigateToSessionAsync(Guid projectId, int trialSeconds, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task NavigateToProjectPageAsync(ProjectPage page, Guid projectId, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

    private sealed class FakeFeedbackService : IFeedbackService
    {
        public Guid ProjectId { get; } = Guid.NewGuid();

        public FeedbackPhase Phase { get; set; } = FeedbackPhase.ReadyToReveal;

        public RevealStatus RevealResult { get; set; } = RevealStatus.Revealed;

        public List<ActualOutcome> Reveals { get; } = [];

        private ActualOutcome? revealed;

        public Task<Guid?> FindPendingProjectAsync(CancellationToken cancellationToken)
            => Task.FromResult<Guid?>(ProjectId);

        public Task<FeedbackView?> GetAsync(Guid projectId, CancellationToken cancellationToken)
        {
            FeedbackPhase phase = revealed is null ? Phase : FeedbackPhase.Revealed;

            return Task.FromResult<FeedbackView?>(new FeedbackView(
                ProjectId, "Event", "Who wins?", "Alpha", "Beta", PredictionDecision.OutcomeA,
                Now, phase, revealed, revealed is null ? [] : [9], revealed is null ? null : revealed == ActualOutcome.OutcomeA, revealed is null ? null : Now));
        }

        public Task<RevealStatus> RevealAsync(Guid projectId, ActualOutcome actualOutcome, CancellationToken cancellationToken)
        {
            if (RevealResult is RevealStatus.Revealed)
            {
                Reveals.Add(actualOutcome);
                revealed = actualOutcome;
            }

            return Task.FromResult(RevealResult);
        }

        public List<TimeSpan> Postponed { get; } = [];

        public List<TimeSpan> Snoozed { get; } = [];

        public Task<PostponeStatus> PostponeAsync(Guid projectId, TimeSpan delay, CancellationToken cancellationToken)
        {
            Postponed.Add(delay);

            return Task.FromResult(PostponeStatus.Postponed);
        }

        public Task<ReminderOutcome> SnoozeReminderAsync(Guid projectId, TimeSpan delay, CancellationToken cancellationToken)
        {
            Snoozed.Add(delay);

            return Task.FromResult(ReminderOutcome.Scheduled);
        }
        public Task<bool> CompleteAsync(Guid projectId, CancellationToken cancellationToken)
            => Task.FromResult(true);
    }
}
