namespace AetherView.App.Services.Navigation;

public sealed class ShellWorkflowPreviewNavigationService
    : IWorkflowPreviewNavigationService
{
    public Task NavigateAsync(
        WorkflowPreviewDestination destination,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Shell shell = Shell.Current
            ?? throw new InvalidOperationException("Navigation is not available.");

        string route = destination switch
        {
            WorkflowPreviewDestination.NewProject => "ProjectEditorPage",
            WorkflowPreviewDestination.LockProtocol => "LockProtocolPage",
            WorkflowPreviewDestination.Preparation => "//Main/PreparationSessionPage",
            WorkflowPreviewDestination.Session => "SessionPage",
            WorkflowPreviewDestination.Judging => "JudgingPage",
            WorkflowPreviewDestination.Prediction => "PredictionPage",
            WorkflowPreviewDestination.Feedback => "FeedbackPage",
            WorkflowPreviewDestination.Projects => "//Main/ProjectsPage",
            WorkflowPreviewDestination.Back => "..",
            _ => throw new ArgumentOutOfRangeException(nameof(destination))
        };

        return shell.GoToAsync(route);
    }
}
