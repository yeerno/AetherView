using AetherView.App.Data.Repositories;
using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Domain.Results;
using AetherView.App.Features.Judging;
using AetherView.App.Features.Prediction;
using AetherView.App.Features.Session;
using AetherView.App.Services.Judging;
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Projects;
using AetherView.App.Services.Randomization;
using AetherView.App.Services.Scoring;
using AetherView.App.Services.Sessions;

namespace AetherView.Tests;

public sealed class JudgingAndPredictionTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    private static (ArvProject Project, BlindAssignment Assignment) CreateLockedProject()
    {
        ArvProject project = TestProjectFactory.CreateDraft(Now.AddDays(2));
        BlindAssignment assignment = new BlindAssignmentService(new TestClock(Now))
            .Create(
                project.Id,
                TestProjectFactory.CreateImage(ImageTemperature.Warm, Now),
                TestProjectFactory.CreateImage(ImageTemperature.Cold, Now))
            .Value!;
        Assert.True(project.LockProtocol(assignment, project.FeedbackAvailableAt).IsSuccess);

        return (project, assignment);
    }

    private static TrialJudgement Judge(Guid imageId, decimal confidence)
    {
        return new TrialJudgement(Guid.NewGuid(), Guid.NewGuid(), imageId, confidence, Now);
    }

    [Fact]
    public void Scoring_CreditsConfidenceToTheOutcomeOfTheSelectedImage()
    {
        (ArvProject project, BlindAssignment assignment) = CreateLockedProject();
        Guid imageA = assignment.ResolveImageId(ActualOutcome.OutcomeA);
        Guid imageB = assignment.ResolveImageId(ActualOutcome.OutcomeB);
        PredictionScoringV1 scoring = new();

        PredictionResult result = scoring.Calculate(
            project,
            [Judge(imageA, 3.0m), Judge(imageA, 1.5m), Judge(imageB, 1.0m)],
            Now).Value!;

        Assert.Equal(4.5m, result.OutcomeAPoints);
        Assert.Equal(1.0m, result.OutcomeBPoints);
        Assert.Equal(PredictionDecision.OutcomeA, result.Decision);
        Assert.Equal(Math.Round(3.5m / 5.5m, 4), result.SignalDifference);
        Assert.Equal("scoring-v1", result.AlgorithmVersion);

        PredictionResult flipped = scoring.Calculate(
            project,
            [Judge(imageB, 2.0m), Judge(imageB, 2.0m), Judge(imageA, 0.5m)],
            Now).Value!;

        Assert.Equal(PredictionDecision.OutcomeB, flipped.Decision);
    }

    [Fact]
    public void Scoring_TiesAndNarrowMarginsGiveNoPrediction()
    {
        (ArvProject project, BlindAssignment assignment) = CreateLockedProject();
        Guid imageA = assignment.ResolveImageId(ActualOutcome.OutcomeA);
        Guid imageB = assignment.ResolveImageId(ActualOutcome.OutcomeB);
        PredictionScoringV1 scoring = new();

        PredictionResult tie = scoring.Calculate(
            project,
            [Judge(imageA, 2.0m), Judge(imageB, 2.0m), Judge(imageA, 1.0m), Judge(imageB, 1.0m)],
            Now).Value!;
        PredictionResult narrow = scoring.Calculate(
            project,
            [Judge(imageA, 2.1m), Judge(imageB, 2.0m), Judge(imageA, 2.0m), Judge(imageB, 2.1m), Judge(imageA, 2.0m), Judge(imageB, 2.0m)],
            Now).Value!;

        Assert.Equal(PredictionDecision.NoPrediction, tie.Decision);
        Assert.Equal(0m, tie.SignalDifference);
        Assert.Equal(PredictionDecision.NoPrediction, narrow.Decision);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(15, 3)]
    public void RequiredJudgedTrials_NeverExceedsThePlannedTrials(int planned, int required)
    {
        Assert.Equal(required, PredictionScoringV1.RequiredJudgedTrials(planned));
    }

    [Fact]
    public void Scoring_RejectsTooFewForeignImagesAndOtherVersions()
    {
        (ArvProject project, BlindAssignment assignment) = CreateLockedProject();
        Guid imageA = assignment.ResolveImageId(ActualOutcome.OutcomeA);
        PredictionScoringV1 scoring = new();

        Assert.False(scoring.Calculate(project, [Judge(imageA, 2m), Judge(imageA, 2m)], Now).IsSuccess);
        Assert.False(scoring.Calculate(
            project,
            [Judge(imageA, 2m), Judge(imageA, 2m), Judge(Guid.NewGuid(), 2m)],
            Now).IsSuccess);

        ArvProject otherVersion = new(
            Guid.NewGuid(), "P", "Q?", "A", "B", Now.AddDays(1), Now.AddDays(2), 5, "protocol-v1", "scoring-v2", Now);
        Assert.False(scoring.Calculate(otherVersion, [Judge(imageA, 2m), Judge(imageA, 2m), Judge(imageA, 2m)], Now).IsSuccess);
    }

    private sealed class Flow
    {
        public required TestDatabase Database { get; init; }

        public required TestClock Clock { get; init; }

        public required JudgingService Judging { get; init; }

        public required JudgingRepository Repository { get; init; }

        public required Guid ProjectId { get; init; }
    }

    private static async Task<Flow> CreateFlowAsync(TestDatabase database, int trials)
    {
        TestClock clock = new(Now);
        ProjectCreationService creation = new(database.Projects, clock);
        ImageTestSupportLibrary library = new(database, clock);
        ProtocolLockService locking = new(database.Projects, library.Library, new BlindAssignmentService(clock), clock);
        Guid projectId = (await creation.CreateDraftAsync(
            new ProjectDraft("Judge me", "Q?", "A", "B", Now.AddDays(1), Now.AddDays(2), trials),
            CancellationToken.None)).ProjectId!.Value;
        clock.UtcNow = Now.AddMinutes(1);
        Assert.Equal(ProtocolLockStatus.Locked, await locking.LockAsync(projectId, CancellationToken.None));

        TrialRepository trialRepository = new(database.ContextFactory, database.Initializer);
        TrialSessionService sessions = new(trialRepository, new MemoryDrawings(), clock);
        await sessions.BeginAsync(projectId, CancellationToken.None);

        for (int number = 1; number <= trials; number++)
        {
            clock.UtcNow = Now.AddMinutes(10 + number);
            await sessions.CompleteTrialAsync(projectId, [$"note {number}"], 30, number == 1 ? "{\"Strokes\":[]}" : null, CancellationToken.None);
        }

        JudgingRepository repository = new(database.ContextFactory, database.Initializer);

        return new Flow
        {
            Database = database,
            Clock = clock,
            Repository = repository,
            ProjectId = projectId,
            Judging = new JudgingService(repository, library.Storage, new MemoryDrawings(), new PredictionScoringV1(), clock)
        };
    }

    private sealed class ImageTestSupportLibrary
    {
        public ImageTestSupportLibrary(TestDatabase database, TestClock clock)
        {
            FakeBundledSource source = new();
            source.Add("a.jpg", ImageTemperature.Warm, [1, 1, 1]);
            source.Add("b.jpg", ImageTemperature.Cold, [2, 2, 2]);
            Storage = new InMemoryImageStorage();
            Library = new App.Services.Images.ImageLibrary(database.Images, Storage, source, clock);
        }

        public InMemoryImageStorage Storage { get; }

        public App.Services.Images.ImageLibrary Library { get; }
    }

    private sealed class MemoryDrawings : IDrawingStorage
    {
        public Task<string> SaveAsync(string? existingKey, string json, CancellationToken cancellationToken)
            => Task.FromResult(existingKey ?? $"{Guid.NewGuid():D}.json");

        public Task<string?> ReadAsync(string key, CancellationToken cancellationToken)
            => Task.FromResult<string?>("{\"Strokes\":[]}");
    }

    [Fact]
    public async Task Judging_FullFlowRecordsPredictionOnceAndAdvancesTheProject()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        Flow flow = await CreateFlowAsync(database, 5);
        Assert.Equal(flow.ProjectId, (await flow.Judging.FindJudgeableProjectAsync(CancellationToken.None))!.ProjectId);

        JudgingSnapshot snapshot = (await flow.Judging.BeginAsync(flow.ProjectId, CancellationToken.None))!;

        Assert.Equal(5, snapshot.Trials.Count);
        Assert.Equal([1, 2], snapshot.Images.Select(image => image.Position));
        Assert.All(snapshot.Images, image => Assert.NotEmpty(image.Content));
        Assert.All(snapshot.Trials, trial => Assert.Null(trial.SelectedPosition));
        Assert.Equal(["note 1"], snapshot.Trials[0].Notes);
        Assert.NotNull(snapshot.Trials[0].DrawingJson);
        Assert.Equal(ArvProjectStatus.JudgingInProgress, (await database.Projects.GetByIdAsync(flow.ProjectId))!.Status);

        Assert.True(await flow.Judging.SaveJudgementAsync(flow.ProjectId, snapshot.Trials[0].TrialId, 1, 3.0m, CancellationToken.None));
        Assert.True(await flow.Judging.SaveJudgementAsync(flow.ProjectId, snapshot.Trials[0].TrialId, 2, 1.5m, CancellationToken.None));
        Assert.False(await flow.Judging.SaveJudgementAsync(flow.ProjectId, snapshot.Trials[0].TrialId, 3, 1.5m, CancellationToken.None));
        Assert.False(await flow.Judging.SaveJudgementAsync(flow.ProjectId, snapshot.Trials[0].TrialId, 1, 9m, CancellationToken.None));

        FinishJudgingResult tooFew = await flow.Judging.FinishAsync(flow.ProjectId, true, CancellationToken.None);
        Assert.Equal(FinishJudgingStatus.TooFewJudgements, tooFew.Status);

        await flow.Judging.SaveJudgementAsync(flow.ProjectId, snapshot.Trials[1].TrialId, 2, 2.0m, CancellationToken.None);
        await flow.Judging.SaveJudgementAsync(flow.ProjectId, snapshot.Trials[2].TrialId, 2, 3.5m, CancellationToken.None);

        FinishJudgingResult needsConfirmation = await flow.Judging.FinishAsync(flow.ProjectId, false, CancellationToken.None);
        Assert.Equal(FinishJudgingStatus.UnjudgedTrialsNeedConfirmation, needsConfirmation.Status);
        Assert.Equal(2, needsConfirmation.UnjudgedCount);
        Assert.Equal(ArvProjectStatus.JudgingInProgress, (await database.Projects.GetByIdAsync(flow.ProjectId))!.Status);

        flow.Clock.UtcNow = Now.AddHours(1);
        FinishJudgingResult done = await flow.Judging.FinishAsync(flow.ProjectId, true, CancellationToken.None);

        Assert.Equal(FinishJudgingStatus.Predicted, done.Status);
        ArvProject stored = (await database.Projects.GetByIdAsync(flow.ProjectId))!;
        Assert.Equal(ArvProjectStatus.AwaitingEvent, stored.Status);
        Assert.Equal("scoring-v1", stored.PredictionResult!.AlgorithmVersion);
        Assert.Equal(7.0m, stored.PredictionResult.OutcomeAPoints + stored.PredictionResult.OutcomeBPoints);
        Assert.Equal(flow.Clock.UtcNow, stored.PredictionResult.CalculatedAt);

        PredictionView view = (await new PredictionQueryService(flow.Repository).GetAsync(flow.ProjectId, CancellationToken.None))!;
        Assert.Equal(stored.PredictionResult.Decision, view.Decision);
        Assert.NotNull(view.SignalLabel);

        Assert.Equal(FinishJudgingStatus.Failed, (await flow.Judging.FinishAsync(flow.ProjectId, true, CancellationToken.None)).Status);
        Assert.False(await flow.Judging.SaveJudgementAsync(flow.ProjectId, snapshot.Trials[3].TrialId, 1, 2m, CancellationToken.None));
        Assert.Null(await flow.Judging.BeginAsync(flow.ProjectId, CancellationToken.None));
        Assert.Null(await flow.Judging.FindJudgeableProjectAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Judging_ResumesAtTheFirstUnjudgedTrialWithSavedValues()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        Flow flow = await CreateFlowAsync(database, 5);
        JudgingSnapshot first = (await flow.Judging.BeginAsync(flow.ProjectId, CancellationToken.None))!;
        await flow.Judging.SaveJudgementAsync(flow.ProjectId, first.Trials[0].TrialId, 2, 3.2m, CancellationToken.None);

        JudgingSnapshot resumed = (await flow.Judging.BeginAsync(flow.ProjectId, CancellationToken.None))!;

        Assert.Equal(2, resumed.Trials[0].SelectedPosition);
        Assert.Equal(3.2m, resumed.Trials[0].Confidence);
        Assert.Null(resumed.Trials[1].SelectedPosition);
        Assert.Equal(first.Images.Select(image => image.Content), resumed.Images.Select(image => image.Content));
    }

    [Fact]
    public async Task JudgingViewModel_DoesNotCountUntouchedTrialsAndAsksBeforeSkipping()
    {
        FakeJudgingService service = new();
        FakeNav navigation = new();
        JudgingViewModel viewModel = new(service, navigation);
        string? drawing = "unset";
        viewModel.DrawingChanged += (_, json) => drawing = json;

        await viewModel.LoadAsync(service.ProjectId);

        Assert.True(viewModel.IsLoaded);
        Assert.Equal("Trial 1 of 3", viewModel.TrialCounter);
        Assert.Equal(0, viewModel.SelectedImage);
        Assert.False(viewModel.IsJudged);
        Assert.Equal("{\"d\":1}", drawing);

        await viewModel.NextTrialCommand.ExecuteAsync(null);
        Assert.Empty(service.Saved);
        Assert.Equal("Trial 2 of 3", viewModel.TrialCounter);

        viewModel.SelectImageCommand.Execute("2");
        viewModel.Confidence = 3.4;
        await viewModel.NextTrialCommand.ExecuteAsync(null);
        (Guid savedTrial, int savedPosition, decimal savedConfidence) = Assert.Single(service.Saved);
        Assert.Equal(service.TrialIds[1], savedTrial);
        Assert.Equal(2, savedPosition);
        Assert.Equal(3.4m, savedConfidence);

        service.FinishResult = new FinishJudgingResult(FinishJudgingStatus.UnjudgedTrialsNeedConfirmation, 2);
        await viewModel.NextTrialCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasMessage);
        Assert.Equal("Finish anyway", viewModel.NextText);
        Assert.Empty(navigation.Pages);
        Assert.False(service.LastAllowUnjudged);

        service.FinishResult = new FinishJudgingResult(FinishJudgingStatus.Predicted, 2);
        await viewModel.NextTrialCommand.ExecuteAsync(null);

        Assert.True(service.LastAllowUnjudged);
        Assert.Equal([(ProjectPage.Prediction, service.ProjectId)], navigation.Pages);
    }

    [Fact]
    public async Task PredictionViewModel_ShowsOutcomeTotalsWithoutImageLabels()
    {
        FakePredictions predictions = new();
        PredictionViewModel viewModel = new(predictions, new FakeNav());

        await viewModel.LoadAsync(predictions.View.ProjectId);

        Assert.Equal("Djokovic", viewModel.PredictedWinner);
        Assert.Equal(["OUTCOME A TOTAL", "OUTCOME B TOTAL", "SIGNAL DIFFERENCE", "DECISION RULE"], viewModel.Scores.Select(score => score.Title));
        Assert.DoesNotContain(viewModel.Scores, score => score.Title.Contains("IMAGE", StringComparison.OrdinalIgnoreCase));
        Assert.True(viewModel.SignalStrength is > 0 and <= 1);

        predictions.View = predictions.View with { Decision = PredictionDecision.NoPrediction, SignalDifference = 0.02m };
        await viewModel.LoadAsync(predictions.View.ProjectId);

        Assert.Equal("No prediction", viewModel.PredictedWinner);
        Assert.Equal("Weak", viewModel.SignalLabel);
    }

    [Fact]
    public async Task PreparationViewModel_WhenOnlyJudgingRemains_ContinuesToJudging()
    {
        FakeJudgingService judging = new();
        FakeNav navigation = new();
        PreparationSessionViewModel viewModel = new(new NoSessions(), navigation, judging);

        await viewModel.LoadAsync();

        Assert.True(viewModel.HasProject);
        Assert.Contains("Judging", viewModel.StartText);

        await viewModel.StartSessionCommand.ExecuteAsync(null);

        Assert.Equal([(ProjectPage.Judging, judging.ProjectId)], navigation.Pages);
    }

    private sealed class NoSessions : ITrialSessionService
    {
        public Task<SessionCandidate?> FindCandidateAsync(CancellationToken cancellationToken)
            => Task.FromResult<SessionCandidate?>(null);

        public Task<TrialSessionSnapshot?> BeginAsync(Guid projectId, CancellationToken cancellationToken)
            => Task.FromResult<TrialSessionSnapshot?>(null);

        public Task<TrialSessionSnapshot?> LoadAsync(Guid projectId, CancellationToken cancellationToken)
            => Task.FromResult<TrialSessionSnapshot?>(null);

        public Task<bool> SaveProgressAsync(Guid projectId, IReadOnlyList<string> notes, int elapsedSeconds, string? drawingJson, CancellationToken cancellationToken)
            => Task.FromResult(false);

        public Task<TrialSessionSnapshot?> CompleteTrialAsync(Guid projectId, IReadOnlyList<string> notes, int elapsedSeconds, string? drawingJson, CancellationToken cancellationToken)
            => Task.FromResult<TrialSessionSnapshot?>(null);
    }

    private sealed class FakePredictions : IPredictionQueryService
    {
        public PredictionView View { get; set; } = new(
            Guid.NewGuid(), "Project", "Who wins?", "Djokovic", "Alcaraz",
            PredictionDecision.OutcomeA, 6m, 2m, 0.5m, "scoring-v1", Now.AddDays(1));

        public Task<PredictionView?> GetAsync(Guid projectId, CancellationToken cancellationToken)
            => Task.FromResult<PredictionView?>(View);
    }

    private sealed class FakeNav : IWorkflowPreviewNavigationService
    {
        public List<(ProjectPage, Guid)> Pages { get; } = [];

        public Task NavigateAsync(WorkflowPreviewDestination destination, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task NavigateToLockProtocolAsync(Guid projectId, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task NavigateToSessionAsync(Guid projectId, int trialSeconds, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task NavigateToProjectPageAsync(ProjectPage page, Guid projectId, CancellationToken cancellationToken)
        {
            Pages.Add((page, projectId));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeJudgingService : IJudgingService
    {
        public Guid ProjectId { get; } = Guid.NewGuid();

        public Guid[] TrialIds { get; } = [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()];

        public List<(Guid, int, decimal)> Saved { get; } = [];

        public FinishJudgingResult FinishResult { get; set; } = new(FinishJudgingStatus.Predicted, 0);

        public bool LastAllowUnjudged { get; private set; }

        public Task<JudgeableProject?> FindJudgeableProjectAsync(CancellationToken cancellationToken)
            => Task.FromResult<JudgeableProject?>(new JudgeableProject(ProjectId, "Fake project"));

        public Task<JudgingSnapshot?> BeginAsync(Guid projectId, CancellationToken cancellationToken)
        {
            return Task.FromResult<JudgingSnapshot?>(new JudgingSnapshot(
                ProjectId,
                "Fake project",
                [.. TrialIds.Select((id, index) => new JudgingTrialView(id, index + 1, [$"n{index}"], index == 0 ? "{\"d\":1}" : null, null, null))],
                [new JudgingImageView(1, [1]), new JudgingImageView(2, [2])]));
        }

        public Task<bool> SaveJudgementAsync(Guid projectId, Guid trialId, int position, decimal confidence, CancellationToken cancellationToken)
        {
            Saved.Add((trialId, position, confidence));
            return Task.FromResult(true);
        }

        public Task<FinishJudgingResult> FinishAsync(Guid projectId, bool allowUnjudged, CancellationToken cancellationToken)
        {
            LastAllowUnjudged = allowUnjudged;
            return Task.FromResult(FinishResult);
        }
    }
}
