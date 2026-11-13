namespace AetherView.App.Services.Navigation;

public interface IWorkflowPreviewNavigationService
{
    Task NavigateAsync(
        WorkflowPreviewDestination destination,
        CancellationToken cancellationToken);
}
