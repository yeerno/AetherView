using System.Collections.ObjectModel;
using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Projects;

public sealed partial class ProjectsViewModel : ObservableObject
{
    private readonly IWorkflowPreviewNavigationService? navigationService;
    private readonly IReadOnlyList<ProjectListItemViewModel> allProjects = SampleProjects.All;

    public ProjectsViewModel()
    {
        Filters =
        [
            new ProjectFilterViewModel("All", null, true),
            new ProjectFilterViewModel("Active", ProjectFilterGroup.Active, false),
            new ProjectFilterViewModel("Awaiting Feedback", ProjectFilterGroup.AwaitingFeedback, false),
            new ProjectFilterViewModel("Completed", ProjectFilterGroup.Completed, false)
        ];
        ApplyFilter();
    }

    public ProjectsViewModel(IWorkflowPreviewNavigationService navigationService)
        : this()
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        this.navigationService = navigationService;
    }

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    public IReadOnlyList<ProjectFilterViewModel> Filters { get; }

    public ObservableCollection<ProjectListItemViewModel> Projects { get; } = [];

    partial void OnSearchTextChanged(string value)
    {
        ApplyFilter();
    }

    [RelayCommand]
    private void SelectFilter(ProjectFilterViewModel? filter)
    {
        if (filter is null)
        {
            return;
        }

        foreach (ProjectFilterViewModel candidate in Filters)
        {
            candidate.IsSelected = ReferenceEquals(candidate, filter);
        }

        ApplyFilter();
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task CreateProjectAsync(CancellationToken cancellationToken)
    {
        return navigationService?.NavigateAsync(
            WorkflowPreviewDestination.NewProject,
            cancellationToken) ?? Task.CompletedTask;
    }

    private void ApplyFilter()
    {
        ProjectFilterGroup? group = Filters.FirstOrDefault(filter => filter.IsSelected)?.Group;
        string query = SearchText.Trim();

        IEnumerable<ProjectListItemViewModel> matches = allProjects
            .Where(project => group is null || project.Group == group)
            .Where(project => query.Length == 0
                || project.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                || project.Category.Contains(query, StringComparison.CurrentCultureIgnoreCase));

        Projects.Clear();

        foreach (ProjectListItemViewModel project in matches)
        {
            Projects.Add(project);
        }
    }
}

public sealed partial class ProjectFilterViewModel(
    string title,
    ProjectFilterGroup? group,
    bool isSelected) : ObservableObject
{
    public string Title { get; } = title;

    public ProjectFilterGroup? Group { get; } = group;

    [ObservableProperty]
    public partial bool IsSelected { get; set; } = isSelected;
}
