using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Features.Projects;
using AetherView.App.Services.Images;
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Projects;
using AetherView.App.Services.Randomization;

namespace AetherView.Tests;

public sealed class ProjectCreationAndLockTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.FromHours(1));

    private static ProjectDraft ValidDraft() => new(
        "Wimbledon final",
        "Who will win?",
        "Player A",
        "Player B",
        Now.AddDays(1),
        Now.AddDays(2),
        12);

    [Theory]
    [InlineData(1, true)]
    [InlineData(15, true)]
    [InlineData(0, false)]
    [InlineData(16, false)]
    public void Validator_AcceptsOneToFifteenTrials(int trials, bool valid)
    {
        ProjectDraft draft = new("Name", "Q?", "A", "B", Now, Now.AddDays(1), trials);

        Assert.Equal(valid, ProjectDraftValidator.Validate(draft).Count == 0);
    }

    [Fact]
    public void Validator_ReportsEveryProblem()
    {
        ProjectDraft draft = new(" ", "", "Same", "same", Now, Now, 0);

        IReadOnlyList<ProjectDraftIssue> issues = ProjectDraftValidator.Validate(draft);

        Assert.Equal(
            [
                ProjectDraftIssue.NameRequired,
                ProjectDraftIssue.QuestionRequired,
                ProjectDraftIssue.OutcomesMustDiffer,
                ProjectDraftIssue.FeedbackMustFollowEvent,
                ProjectDraftIssue.TrialCountOutOfRange
            ],
            issues);
    }

    [Fact]
    public async Task CreateDraft_PersistsDraftAndRejectsInvalidInput()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        ProjectCreationService service = new(database.Projects, new TestClock(Now));

        ProjectCreationResult invalid = await service.CreateDraftAsync(
            ValidDraft() with { OutcomeBName = "player a" },
            CancellationToken.None);
        ProjectCreationResult created = await service.CreateDraftAsync(ValidDraft(), CancellationToken.None);

        Assert.False(invalid.IsSuccess);
        Assert.Contains(ProjectDraftIssue.OutcomesMustDiffer, invalid.Issues);
        Assert.True(created.IsSuccess);

        ArvProject stored = Assert.IsType<ArvProject>(
            await database.Projects.GetByIdAsync(created.ProjectId!.Value));
        Assert.Equal(ArvProjectStatus.Draft, stored.Status);
        Assert.Equal("protocol-v1", stored.ProtocolVersion);
        Assert.Equal("scoring-v1", stored.ScoringAlgorithmVersion);
        Assert.Single(await database.Projects.GetRecentProjectsAsync(10, CancellationToken.None));
    }

    [Fact]
    public async Task Lock_WithoutBothImageTemperatures_KeepsDraft()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        TestClock clock = new(Now);
        ProjectCreationService creation = new(database.Projects, clock);
        ProtocolLockService locking = new(
            database.Projects,
            TestImages.CreateLibrary(database, clock, ImageTemperature.Warm),
            new BlindAssignmentService(clock),
            clock);
        Guid projectId = (await creation.CreateDraftAsync(ValidDraft(), CancellationToken.None)).ProjectId!.Value;

        ProtocolReview review = Assert.IsType<ProtocolReview>(
            await locking.GetReviewAsync(projectId, CancellationToken.None));
        ProtocolLockStatus status = await locking.LockAsync(projectId, CancellationToken.None);

        Assert.False(review.CanLock);
        Assert.False(review.Checks[ProtocolCheck.ImageLibraryAvailable]);
        Assert.Equal(ProtocolLockStatus.ImageLibraryUnavailable, status);
        ArvProject stored = Assert.IsType<ArvProject>(await database.Projects.GetByIdAsync(projectId));
        Assert.Equal(ArvProjectStatus.Draft, stored.Status);
        Assert.False(stored.HasLockedAssignment);
    }

    [Fact]
    public async Task Lock_WithImages_LocksOnceAndStoresAssignment()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        TestClock clock = new(Now);
        ProjectCreationService creation = new(database.Projects, clock);
        ProtocolLockService locking = new(
            database.Projects,
            TestImages.CreateLibrary(database, clock, ImageTemperature.Warm, ImageTemperature.Cold),
            new BlindAssignmentService(clock),
            clock);
        Guid projectId = (await creation.CreateDraftAsync(ValidDraft(), CancellationToken.None)).ProjectId!.Value;
        clock.UtcNow = Now.AddMinutes(5);

        Assert.True((await locking.GetReviewAsync(projectId, CancellationToken.None))!.CanLock);
        ProtocolLockStatus first = await locking.LockAsync(projectId, CancellationToken.None);
        ProtocolLockStatus second = await locking.LockAsync(projectId, CancellationToken.None);

        Assert.Equal(ProtocolLockStatus.Locked, first);
        Assert.Equal(ProtocolLockStatus.NotLockable, second);
        ArvProject stored = Assert.IsType<ArvProject>(await database.Projects.GetByIdAsync(projectId));
        Assert.Equal(ArvProjectStatus.ProtocolLocked, stored.Status);
        Assert.True(stored.HasLockedAssignment);
        Assert.True((await locking.GetReviewAsync(projectId, CancellationToken.None))!.IsLocked);
    }

    [Fact]
    public async Task EditorViewModel_ShowsValidationAndNavigatesWithProjectId()
    {
        FakeCreationService creation = new();
        FakeNavigation navigation = new();
        ProjectEditorViewModel viewModel = new(creation, navigation);

        await viewModel.ContinueCommand.ExecuteAsync(null);

        Assert.Empty(navigation.LockProjectIds);
        Assert.True(viewModel.HasValidationMessages);
        Assert.Contains(viewModel.ValidationMessages, message => message.Contains("project name"));

        creation.NextResult = new ProjectCreationResult(Guid.NewGuid(), []);
        await viewModel.ContinueCommand.ExecuteAsync(null);

        Assert.Equal([creation.NextResult.ProjectId!.Value], navigation.LockProjectIds);
        Assert.False(viewModel.HasValidationMessages);
    }

    [Fact]
    public async Task EditorViewModel_WhenSaveFails_ShowsSafeMessage()
    {
        FakeCreationService creation = new() { Failure = new InvalidOperationException("C:\\secret\\path.db") };
        ProjectEditorViewModel viewModel = new(creation, new FakeNavigation());

        await viewModel.SaveDraftCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasError);
        Assert.DoesNotContain("secret", viewModel.ErrorMessage);
        Assert.False(viewModel.IsSaving);
    }

    [Fact]
    public void EditorViewModel_ConvertsLocalTimeWithZoneOffset()
    {
        TimeZoneInfo zone = TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(2), "test", "test");

        DateTimeOffset result = ProjectEditorViewModel.ToDateTimeOffset(
            new DateTime(2026, 7, 1, 23, 59, 0),
            new TimeSpan(10, 30, 0),
            zone);

        Assert.Equal(new DateTimeOffset(2026, 7, 1, 10, 30, 0, TimeSpan.FromHours(2)), result);
    }

    [Fact]
    public async Task LockViewModel_RequiresConfirmationAndNavigatesAfterLock()
    {
        FakeLockService lockService = new();
        FakeNavigation navigation = new();
        LockProtocolViewModel viewModel = new(lockService, navigation);
        await viewModel.LoadAsync(lockService.Review.ProjectId);

        Assert.True(viewModel.CanLock);
        Assert.False(viewModel.LockProtocolCommand.CanExecute(null));

        viewModel.IsConfirmationAccepted = true;
        await viewModel.LockProtocolCommand.ExecuteAsync(null);

        Assert.Equal(1, lockService.LockCalls);
        Assert.Equal([WorkflowPreviewDestination.Preparation], navigation.Destinations);
    }

    [Fact]
    public async Task LockViewModel_WhenImagesMissing_ExplainsAndStaysPut()
    {
        FakeLockService lockService = new() { LockResult = ProtocolLockStatus.ImageLibraryUnavailable };
        FakeNavigation navigation = new();
        LockProtocolViewModel viewModel = new(lockService, navigation) { IsConfirmationAccepted = true };
        await viewModel.LoadAsync(lockService.Review.ProjectId);

        await viewModel.LockProtocolCommand.ExecuteAsync(null);

        Assert.Empty(navigation.Destinations);
        Assert.True(viewModel.HasMessage);
        Assert.Contains("warm and one cold", viewModel.Message);
    }

    private sealed class FakeCreationService : IProjectCreationService
    {
        public ProjectCreationResult NextResult { get; set; } =
            new(null, [ProjectDraftIssue.NameRequired]);

        public Exception? Failure { get; set; }

        public Task<ProjectCreationResult> CreateDraftAsync(
            ProjectDraft draft,
            CancellationToken cancellationToken)
        {
            return Failure is null ? Task.FromResult(NextResult) : Task.FromException<ProjectCreationResult>(Failure);
        }
    }

    private sealed class FakeLockService : IProtocolLockService
    {
        public ProtocolReview Review { get; } = new(
            Guid.NewGuid(),
            "Project",
            "Question?",
            "A",
            "B",
            Now,
            Now.AddHours(3),
            8,
            false,
            new Dictionary<ProtocolCheck, bool>
            {
                [ProtocolCheck.OutcomesAreDifferent] = true,
                [ProtocolCheck.FeedbackTimeIsValid] = true,
                [ProtocolCheck.ImageLibraryAvailable] = true,
                [ProtocolCheck.ReadyForTrials] = true
            });

        public ProtocolLockStatus LockResult { get; set; } = ProtocolLockStatus.Locked;

        public int LockCalls { get; private set; }

        public Task<ProtocolReview?> GetReviewAsync(Guid projectId, CancellationToken cancellationToken)
        {
            return Task.FromResult<ProtocolReview?>(Review);
        }

        public Task<ProtocolLockStatus> LockAsync(Guid projectId, CancellationToken cancellationToken)
        {
            LockCalls++;
            return Task.FromResult(LockResult);
        }
    }

    private sealed class FakeNavigation : IWorkflowPreviewNavigationService
    {
        public List<WorkflowPreviewDestination> Destinations { get; } = [];

        public List<Guid> LockProjectIds { get; } = [];

        public Task NavigateAsync(WorkflowPreviewDestination destination, CancellationToken cancellationToken)
        {
            Destinations.Add(destination);
            return Task.CompletedTask;
        }

        public Task NavigateToProjectPageAsync(ProjectPage page, Guid projectId, CancellationToken cancellationToken)

            => Task.CompletedTask;


        public Task NavigateToSessionAsync(Guid projectId, int trialSeconds, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task NavigateToLockProtocolAsync(Guid projectId, CancellationToken cancellationToken)
        {
            LockProjectIds.Add(projectId);
            return Task.CompletedTask;
        }
    }
}
