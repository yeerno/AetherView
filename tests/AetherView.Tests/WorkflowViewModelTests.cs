using AetherView.App.Domain.Enums;
using AetherView.App.Features.Projects;
using AetherView.App.Features.Session;
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Projects;

namespace AetherView.Tests;

public sealed class WorkflowViewModelTests
{
    [Fact]
    public void ProjectsFilter_ShowsOnlyMatchingGroup()
    {
        ProjectsViewModel viewModel = new();
        ProjectFilterViewModel completed = viewModel.Filters
            .Single(filter => filter.Group == ProjectFilterGroup.Completed);

        viewModel.SelectFilterCommand.Execute(completed);

        Assert.NotEmpty(viewModel.Projects);
        Assert.All(viewModel.Projects, project => Assert.Equal(ProjectFilterGroup.Completed, project.Group));
        Assert.True(completed.IsSelected);
        Assert.Single(viewModel.Filters, filter => filter.IsSelected);
    }

    [Fact]
    public void ProjectsSearch_NarrowsVisibleProjects()
    {
        ProjectsViewModel viewModel = new();
        int total = viewModel.Projects.Count;

        viewModel.SearchText = "Djokovic";

        Assert.InRange(viewModel.Projects.Count, 1, total - 1);
        Assert.All(viewModel.Projects, project => Assert.Contains("Djokovic", project.Name));
    }

    [Fact]
    public void ProjectItem_ProgressIsClamped()
    {
        ProjectListItemViewModel item = SampleProjects.All[0] with { CompletedTrials = 40, PlannedTrials = 30 };

        Assert.Equal(1.0, item.Progress);
        Assert.Equal("100%", item.ProgressText);
    }

    [Fact]
    public void Session_TickStopsWhenPausedOrExpired()
    {
        SessionViewModel viewModel = new();
        int start = viewModel.RemainingSeconds;

        viewModel.Tick();
        Assert.Equal(start - 1, viewModel.RemainingSeconds);

        viewModel.TogglePauseCommand.Execute(null);
        viewModel.Tick();
        Assert.Equal(start - 1, viewModel.RemainingSeconds);

        viewModel.RemainingSeconds = 0;
        viewModel.TogglePauseCommand.Execute(null);
        viewModel.Tick();
        Assert.Equal(0, viewModel.RemainingSeconds);
    }

    [Fact]
    public async Task Session_NextTrialAdvancesAndMarksProgress()
    {
        SessionViewModel viewModel = new();
        viewModel.NewNote = "cold metallic";
        viewModel.AddNoteCommand.Execute(null);

        await viewModel.NextTrialCommand.ExecuteAsync(null);

        Assert.Equal(2, viewModel.CurrentTrial);
        Assert.Equal(1, viewModel.CompletedTrials);
        Assert.True(viewModel.TrialSegments[0].IsFilled);
        Assert.False(viewModel.TrialSegments[1].IsFilled);
        Assert.Empty(viewModel.Notes);
        Assert.Equal(SessionViewModel.TrialDurationSeconds, viewModel.RemainingSeconds);
    }

    [Fact]
    public void Session_NotesAreCapped()
    {
        SessionViewModel viewModel = new();

        for (int index = 0; index < SessionViewModel.MaximumNotes + 3; index++)
        {
            viewModel.NewNote = $"note {index}";
            viewModel.AddNoteCommand.Execute(null);
        }

        Assert.Equal(SessionViewModel.MaximumNotes, viewModel.Notes.Count);
    }

    [Fact]
    public async Task ProjectsViewModel_LoadsPersistedProjectsAndFilters()
    {
        RecentProjectSummary[] summaries =
        [
            new(Guid.NewGuid(), "Draft one", "Q?", ArvProjectStatus.Draft, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(1), 8),
            new(Guid.NewGuid(), "Done one", "Q?", ArvProjectStatus.Completed, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddDays(1), 8)
        ];
        ProjectsViewModel viewModel = new(new StubProjects(summaries), new NoNavigation());

        Assert.True(viewModel.HasNoProjects);

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(2, viewModel.Projects.Count);
        Assert.False(viewModel.HasNoProjects);
        Assert.Equal("0 / 8", viewModel.Projects[0].TrialsText);

        viewModel.SelectFilterCommand.Execute(
            viewModel.Filters.Single(filter => filter.Group == ProjectFilterGroup.Completed));

        Assert.Equal("Done one", Assert.Single(viewModel.Projects).Name);
    }

    private sealed class StubProjects(IReadOnlyList<RecentProjectSummary> summaries) : IRecentProjectService
    {
        public Task<IReadOnlyList<RecentProjectSummary>> GetRecentAsync(
            int maximumCount,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(summaries);
        }
    }

    private sealed class NoNavigation : IWorkflowPreviewNavigationService
    {
        public Task NavigateAsync(WorkflowPreviewDestination destination, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task NavigateToProjectPageAsync(ProjectPage page, Guid projectId, CancellationToken cancellationToken)

            => Task.CompletedTask;


        public Task NavigateToSessionAsync(Guid projectId, int trialSeconds, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task NavigateToLockProtocolAsync(Guid projectId, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }
}
