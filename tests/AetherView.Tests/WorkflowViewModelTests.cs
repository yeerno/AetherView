using AetherView.App.Features.Feedback;
using AetherView.App.Features.Projects;
using AetherView.App.Features.Session;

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
    public void LockProtocol_RequiresConfirmation()
    {
        LockProtocolViewModel viewModel = new();

        Assert.False(viewModel.LockProtocolCommand.CanExecute(null));

        viewModel.IsConfirmationAccepted = true;

        Assert.True(viewModel.LockProtocolCommand.CanExecute(null));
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
    public void Feedback_HidesResultUntilOutcomeIsConfirmedOnce()
    {
        FeedbackViewModel viewModel = new();

        Assert.False(viewModel.IsRevealed);
        Assert.Null(viewModel.WinnerName);

        viewModel.ConfirmOutcomeCommand.Execute(viewModel.OutcomeBName);

        Assert.True(viewModel.IsRevealed);
        Assert.Equal(viewModel.OutcomeBName, viewModel.WinnerName);
        Assert.False(viewModel.IsPredictionHit);

        Assert.False(viewModel.ConfirmOutcomeCommand.CanExecute(viewModel.OutcomeAName));
        viewModel.ConfirmOutcomeCommand.Execute(viewModel.OutcomeAName);
        Assert.Equal(viewModel.OutcomeBName, viewModel.WinnerName);
    }

    [Fact]
    public void Feedback_PredictionHitWhenWinnerMatchesPrediction()
    {
        FeedbackViewModel viewModel = new();

        viewModel.ConfirmOutcomeCommand.Execute(viewModel.PredictedOutcomeName);

        Assert.True(viewModel.IsPredictionHit);
        Assert.Equal("Prediction Hit", viewModel.PredictionResultText);
    }
}
