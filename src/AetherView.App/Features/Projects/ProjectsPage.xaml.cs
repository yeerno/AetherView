namespace AetherView.App.Features.Projects;

public partial class ProjectsPage : ContentPage
{
    private readonly ProjectsViewModel viewModel;

    public ProjectsPage(ProjectsViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();

        this.viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await viewModel.LoadCommand.ExecuteAsync(null);
    }
}
