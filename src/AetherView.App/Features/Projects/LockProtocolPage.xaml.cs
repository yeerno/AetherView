namespace AetherView.App.Features.Projects;

[QueryProperty(nameof(ProjectId), "projectId")]
public partial class LockProtocolPage : ContentPage
{
    private readonly LockProtocolViewModel viewModel;

    public LockProtocolPage(LockProtocolViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();

        this.viewModel = viewModel;
        BindingContext = viewModel;
    }

    public string? ProjectId
    {
        set
        {
            if (Guid.TryParse(value, out Guid projectId))
            {
                _ = viewModel.LoadAsync(projectId);
            }
        }
    }
}
