using AetherView.App.Data.Repositories;
using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Features.Session;
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Projects;
using AetherView.App.Services.Randomization;
using AetherView.App.Services.Sessions;

namespace AetherView.Tests;

public sealed class TrialSessionTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    private sealed class MemoryDrawingStorage : IDrawingStorage
    {
        public Dictionary<string, string> Files { get; } = [];

        public Task<string> SaveAsync(string? existingKey, string json, CancellationToken cancellationToken)
        {
            string key = existingKey ?? $"{Guid.NewGuid():D}.json";
            Files[key] = json;

            return Task.FromResult(key);
        }

        public Task<string?> ReadAsync(string key, CancellationToken cancellationToken)
        {
            return Task.FromResult(Files.TryGetValue(key, out string? json) ? json : null);
        }
    }

    private static async Task<Guid> CreateLockedProjectAsync(TestDatabase database, TestClock clock, int trials)
    {
        ProjectCreationService creation = new(database.Projects, clock);
        ProtocolLockService locking = new(
            database.Projects,
            TestImages.CreateLibrary(database, clock, ImageTemperature.Warm, ImageTemperature.Cold),
            new BlindAssignmentService(clock),
            clock);
        Guid projectId = (await creation.CreateDraftAsync(
            new ProjectDraft("Trial project", "Q?", "A", "B", Now.AddDays(1), Now.AddDays(2), trials),
            CancellationToken.None)).ProjectId!.Value;
        clock.UtcNow = Now.AddMinutes(1);
        Assert.Equal(ProtocolLockStatus.Locked, await locking.LockAsync(projectId, CancellationToken.None));

        return projectId;
    }

    [Fact]
    public async Task Begin_CreatesTrialsOnceAndStartsTheFirst()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        TestClock clock = new(Now);
        Guid projectId = await CreateLockedProjectAsync(database, clock, 5);
        TrialRepository repository = new(database.ContextFactory, database.Initializer);
        TrialSessionService service = new(repository, new MemoryDrawingStorage(), clock);
        clock.UtcNow = Now.AddMinutes(10);

        TrialSessionSnapshot first = Assert.IsType<TrialSessionSnapshot>(
            await service.BeginAsync(projectId, CancellationToken.None));
        TrialSessionSnapshot again = Assert.IsType<TrialSessionSnapshot>(
            await service.BeginAsync(projectId, CancellationToken.None));

        Assert.Equal(5, first.TotalTrials);
        Assert.Equal(1, first.CurrentTrialNumber);
        Assert.Equal(0, first.CompletedTrials);
        Assert.Equal(first.TrialId, again.TrialId);

        TrialWorkspace workspace = Assert.IsType<TrialWorkspace>(
            await repository.GetWorkspaceAsync(projectId));
        Assert.Equal(ArvProjectStatus.TrialsInProgress, workspace.Project.Status);
        Assert.Equal(5, workspace.Trials.Count);
        Assert.Equal(clock.UtcNow, workspace.Trials[0].StartedAt);
        Assert.All(workspace.Trials.Skip(1), trial => Assert.Equal(TrialStatus.NotStarted, trial.Status));
        Assert.False(workspace.Project.HasLockedAssignment);
    }

    [Fact]
    public async Task Begin_OnDraftProject_IsRejected()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        TestClock clock = new(Now);
        Guid projectId = (await new ProjectCreationService(database.Projects, clock).CreateDraftAsync(
            new ProjectDraft("Draft", "Q?", "A", "B", Now.AddDays(1), Now.AddDays(2), 5),
            CancellationToken.None)).ProjectId!.Value;
        TrialSessionService service = new(
            new TrialRepository(database.ContextFactory, database.Initializer),
            new MemoryDrawingStorage(),
            clock);

        Assert.Null(await service.BeginAsync(projectId, CancellationToken.None));
        Assert.Null(await service.FindCandidateAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Progress_SurvivesRestartAndNeverMovesBackwards()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        TestClock clock = new(Now);
        Guid projectId = await CreateLockedProjectAsync(database, clock, 5);
        MemoryDrawingStorage drawings = new();
        TrialRepository repository = new(database.ContextFactory, database.Initializer);
        TrialSessionService service = new(repository, drawings, clock);
        await service.BeginAsync(projectId, CancellationToken.None);

        Assert.True(await service.SaveProgressAsync(projectId, ["cold metallic", "fast\nmovement"], 42, "{\"s\":1}", CancellationToken.None));
        Assert.True(await service.SaveProgressAsync(projectId, ["cold metallic", "fast movement"], 30, null, CancellationToken.None));

        TrialSessionService restarted = new(
            new TrialRepository(database.ContextFactory, database.Initializer),
            drawings,
            clock);
        TrialSessionSnapshot snapshot = Assert.IsType<TrialSessionSnapshot>(
            await restarted.LoadAsync(projectId, CancellationToken.None));

        Assert.Equal(["cold metallic", "fast movement"], snapshot.Notes);
        Assert.Equal(42, snapshot.ElapsedSeconds);
        Assert.Equal("{\"s\":1}", snapshot.DrawingJson);
        SessionCandidate candidate = Assert.IsType<SessionCandidate>(
            await restarted.FindCandidateAsync(CancellationToken.None));
        Assert.True(candidate.IsInProgress);
        Assert.Equal(projectId, candidate.ProjectId);
    }

    [Fact]
    public async Task CompletingEveryTrial_FinishesTheTrialPhaseWithTimestamps()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        TestClock clock = new(Now);
        Guid projectId = await CreateLockedProjectAsync(database, clock, 5);
        TrialRepository repository = new(database.ContextFactory, database.Initializer);
        TrialSessionService service = new(repository, new MemoryDrawingStorage(), clock);
        await service.BeginAsync(projectId, CancellationToken.None);

        TrialSessionSnapshot? snapshot = null;

        for (int number = 1; number <= 5; number++)
        {
            clock.UtcNow = Now.AddMinutes(10 + number);
            snapshot = await service.CompleteTrialAsync(projectId, [$"note {number}"], 60, null, CancellationToken.None);

            Assert.NotNull(snapshot);
            Assert.Equal(number, snapshot.CompletedTrials);
        }

        Assert.True(snapshot!.IsFinished);
        Assert.Null(snapshot.TrialId);
        TrialWorkspace workspace = Assert.IsType<TrialWorkspace>(await repository.GetWorkspaceAsync(projectId));
        Assert.Equal(ArvProjectStatus.TrialsCompleted, workspace.Project.Status);
        Assert.All(workspace.Trials, trial =>
        {
            Assert.Equal(TrialStatus.Completed, trial.Status);
            Assert.NotNull(trial.StartedAt);
            Assert.True(trial.CompletedAt >= trial.StartedAt);
        });
        Assert.Equal("note 3", workspace.Trials[2].Notes);
        Assert.Null(await service.CompleteTrialAsync(projectId, [], 0, null, CancellationToken.None));
    }

    [Fact]
    public void SketchDocument_RoundTripsAndToleratesBadInput()
    {
        SketchDocument document = new([new double[][] { [0.1, 0.2], [0.3, 0.4] }]);

        SketchDocument restored = SketchDocument.FromJson(document.ToJson());

        Assert.Equal(2, restored.Strokes[0].Count);
        Assert.Equal(0.3, restored.Strokes[0][1][0]);
        Assert.Empty(SketchDocument.FromJson("not json").Strokes);
        Assert.Empty(SketchDocument.FromJson(null).Strokes);
        Assert.Empty(SketchDocument.FromJson("{\"Strokes\":[[[1]]]}").Strokes);
    }

    [Fact]
    public async Task SessionViewModel_LoadsSnapshotAutosavesAndFinishesToJudging()
    {
        FakeSessionService service = new();
        FakeSessionNavigation navigation = new();
        SessionViewModel viewModel = new(service, navigation);
        string? loadedDrawing = "unset";
        viewModel.DrawingLoaded += (_, json) => loadedDrawing = json;

        await viewModel.LoadAsync(service.ProjectId, 120);

        Assert.Equal(2, viewModel.CurrentTrial);
        Assert.Equal(120 - 30, viewModel.RemainingSeconds);
        Assert.Equal(["restored"], viewModel.Notes);
        Assert.Equal("{\"d\":1}", loadedDrawing);
        Assert.True(viewModel.TrialSegments[0].IsFilled);

        viewModel.NewNote = "bright arc";
        viewModel.AddNoteCommand.Execute(null);
        await viewModel.SaveNowAsync();

        Assert.Contains(service.Saved, saved => saved.Notes.Contains("bright arc"));

        service.NextIsFinished = true;
        await viewModel.NextTrialCommand.ExecuteAsync(null);

        Assert.Equal([(ProjectPage.Judging, service.ProjectId)], navigation.Pages);
    }

    [Fact]
    public async Task PreparationViewModel_StartsSessionWithDerivedTrialLength()
    {
        FakeSessionService service = new();
        FakeSessionNavigation navigation = new();
        PreparationSessionViewModel viewModel = new(service, navigation);

        Assert.False(viewModel.StartSessionCommand.CanExecute(null));

        await viewModel.LoadAsync();
        viewModel.SessionDuration = 10;

        Assert.True(viewModel.HasProject);
        Assert.Equal(PreparationSessionViewModel.CalculateTrialSeconds(10, service.Snapshot.TotalTrials), viewModel.TrialSeconds);

        await viewModel.StartSessionCommand.ExecuteAsync(null);

        Assert.Equal((service.ProjectId, viewModel.TrialSeconds), Assert.Single(navigation.Sessions));
        Assert.Equal(30, PreparationSessionViewModel.CalculateTrialSeconds(5, 30));
        Assert.Equal(600, PreparationSessionViewModel.CalculateTrialSeconds(20, 1));
    }

    [Fact]
    public async Task PreparationViewModel_WithoutCandidate_ExplainsAndBlocksStart()
    {
        FakeSessionService service = new() { Candidate = null };
        PreparationSessionViewModel viewModel = new(service, new FakeSessionNavigation());

        await viewModel.LoadAsync();

        Assert.False(viewModel.HasProject);
        Assert.False(viewModel.StartSessionCommand.CanExecute(null));
        Assert.True(viewModel.HasMessage);
    }

    private sealed class FakeSessionNavigation : IWorkflowPreviewNavigationService
    {
        public List<WorkflowPreviewDestination> Destinations { get; } = [];

        public List<(Guid, int)> Sessions { get; } = [];

        public Task NavigateAsync(WorkflowPreviewDestination destination, CancellationToken cancellationToken)
        {
            Destinations.Add(destination);
            return Task.CompletedTask;
        }

        public Task NavigateToLockProtocolAsync(Guid projectId, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public List<(ProjectPage, Guid)> Pages { get; } = [];

        public Task NavigateToProjectPageAsync(ProjectPage page, Guid projectId, CancellationToken cancellationToken)
        {
            Pages.Add((page, projectId));
            return Task.CompletedTask;
        }


        public Task NavigateToSessionAsync(Guid projectId, int trialSeconds, CancellationToken cancellationToken)
        {
            Sessions.Add((projectId, trialSeconds));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSessionService : ITrialSessionService
    {
        public Guid ProjectId { get; } = Guid.NewGuid();

        public bool NextIsFinished { get; set; }

        public List<(IReadOnlyList<string> Notes, int Elapsed)> Saved { get; } = [];

        public SessionCandidate? Candidate { get; set; }

        public TrialSessionSnapshot Snapshot { get; }

        public FakeSessionService()
        {
            Candidate = new SessionCandidate(ProjectId, "Fake", 12, 1, false);
            Snapshot = new TrialSessionSnapshot(
                ProjectId, "Fake", 12, 1, Guid.NewGuid(), 2, ["restored"], 30, "{\"d\":1}", false);
        }

        public Task<SessionCandidate?> FindCandidateAsync(CancellationToken cancellationToken)
            => Task.FromResult(Candidate);

        public Task<TrialSessionSnapshot?> BeginAsync(Guid projectId, CancellationToken cancellationToken)
            => Task.FromResult<TrialSessionSnapshot?>(Snapshot);

        public Task<TrialSessionSnapshot?> LoadAsync(Guid projectId, CancellationToken cancellationToken)
            => Task.FromResult<TrialSessionSnapshot?>(Snapshot);

        public Task<bool> SaveProgressAsync(
            Guid projectId,
            IReadOnlyList<string> notes,
            int elapsedSeconds,
            string? drawingJson,
            CancellationToken cancellationToken)
        {
            Saved.Add((notes, elapsedSeconds));
            return Task.FromResult(true);
        }

        public Task<TrialSessionSnapshot?> CompleteTrialAsync(
            Guid projectId,
            IReadOnlyList<string> notes,
            int elapsedSeconds,
            string? drawingJson,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<TrialSessionSnapshot?>(NextIsFinished
                ? Snapshot with { TrialId = null, IsFinished = true, CompletedTrials = 12 }
                : Snapshot with { CurrentTrialNumber = 3, CompletedTrials = 2, Notes = [] });
        }
    }
}
