using System.Collections.ObjectModel;
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Projects;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Home;

public partial class HomeViewModel : ObservableObject
{
    internal const int RecentSessionLimit = 5;

    private readonly IRecentProjectService recentProjectService;
    private readonly IWorkflowPreviewNavigationService? navigationService;

    public HomeViewModel(IRecentProjectService recentProjectService)
        : this(recentProjectService, null)
    {
    }

    public HomeViewModel(
        IRecentProjectService recentProjectService,
        IWorkflowPreviewNavigationService? navigationService)
    {
        ArgumentNullException.ThrowIfNull(recentProjectService);

        this.recentProjectService = recentProjectService;
        this.navigationService = navigationService;
    }

    public ObservableCollection<RecentSessionItemViewModel> RecentSessions { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEmptyState))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    [NotifyPropertyChangedFor(nameof(HasEmptyState))]
    public partial string? ErrorMessage { get; set; }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasEmptyState => !IsBusy && !HasError && RecentSessions.Count == 0;

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task CreateProjectAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(
            WorkflowPreviewDestination.NewProject,
            cancellationToken);
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task ResumeSessionAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(
            WorkflowPreviewDestination.Preparation,
            cancellationToken);
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task OpenFeedbackAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(
            WorkflowPreviewDestination.Feedback,
            cancellationToken);
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        ErrorMessage = null;

        try
        {
            IReadOnlyList<RecentProjectSummary> projects =
                await recentProjectService.GetRecentAsync(
                    RecentSessionLimit,
                    cancellationToken);

            RecentSessionItemViewModel[] recentSessions = projects
                .OrderByDescending(project => project.UpdatedAt)
                .Take(RecentSessionLimit)
                .Select(project => new RecentSessionItemViewModel(project))
                .ToArray();

            RecentSessions.Clear();

            foreach (RecentSessionItemViewModel session in recentSessions)
            {
                RecentSessions.Add(session);
            }

            OnPropertyChanged(nameof(HasEmptyState));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            ErrorMessage =
                "Nie udało się wczytać ostatnich sesji. Spróbuj odświeżyć ekran.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private Task NavigateAsync(
        WorkflowPreviewDestination destination,
        CancellationToken cancellationToken)
    {
        return navigationService?.NavigateAsync(destination, cancellationToken)
            ?? Task.CompletedTask;
    }
}
