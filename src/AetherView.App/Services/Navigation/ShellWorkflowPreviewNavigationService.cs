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

    public Task NavigateToLockProtocolAsync(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Shell shell = Shell.Current
            ?? throw new InvalidOperationException("Navigation is not available.");

        return shell.GoToAsync($"LockProtocolPage?projectId={projectId:D}");
    }

    public Task NavigateToSessionAsync(
        Guid projectId,
        int trialSeconds,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Shell shell = Shell.Current
            ?? throw new InvalidOperationException("Navigation is not available.");

        return shell.GoToAsync($"SessionPage?projectId={projectId:D}&trialSeconds={trialSeconds}");
    }

    public Task NavigateToProjectPageAsync(
        ProjectPage page,
        Guid projectId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Shell shell = Shell.Current
            ?? throw new InvalidOperationException("Navigation is not available.");
        string route = page switch
        {
            ProjectPage.Judging => "JudgingPage",
            ProjectPage.Prediction => "PredictionPage",
            ProjectPage.Feedback => "FeedbackPage",
            _ => throw new ArgumentOutOfRangeException(nameof(page))
        };

        return shell.GoToAsync($"{route}?projectId={projectId:D}");
    }
}