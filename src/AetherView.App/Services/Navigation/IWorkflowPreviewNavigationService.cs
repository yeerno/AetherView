namespace AetherView.App.Services.Navigation;

public interface IWorkflowPreviewNavigationService
{
    Task NavigateAsync(
        WorkflowPreviewDestination destination,
        CancellationToken cancellationToken);

    Task NavigateToLockProtocolAsync(
        Guid projectId,
        CancellationToken cancellationToken);

    Task NavigateToSessionAsync(
        Guid projectId,
        int trialSeconds,
        CancellationToken cancellationToken);

    Task NavigateToProjectPageAsync(
        ProjectPage page,
        Guid projectId,
        CancellationToken cancellationToken);
}

public enum ProjectPage
{
    Judging,
    Prediction,
    Feedback
}