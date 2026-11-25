using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features;

public abstract partial class WorkflowViewModelBase(
    IWorkflowPreviewNavigationService? navigationService) : ObservableObject
{
    protected Task NavigateAsync(
        WorkflowPreviewDestination destination,
        CancellationToken cancellationToken)
    {
        return navigationService?.NavigateAsync(destination, cancellationToken)
            ?? Task.CompletedTask;
    }

    protected Task NavigateToLockProtocolAsync(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        return navigationService?.NavigateToLockProtocolAsync(projectId, cancellationToken)
            ?? Task.CompletedTask;
    }

    protected Task NavigateToSessionAsync(
        Guid projectId,
        int trialSeconds,
        CancellationToken cancellationToken)
    {
        return navigationService?.NavigateToSessionAsync(projectId, trialSeconds, cancellationToken)
            ?? Task.CompletedTask;
    }

    protected Task NavigateToProjectPageAsync(
        ProjectPage page,
        Guid projectId,
        CancellationToken cancellationToken)
    {
        return navigationService?.NavigateToProjectPageAsync(page, projectId, cancellationToken)
            ?? Task.CompletedTask;
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task GoBackAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(WorkflowPreviewDestination.Back, cancellationToken);
    }
}
