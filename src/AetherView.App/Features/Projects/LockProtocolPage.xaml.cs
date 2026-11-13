namespace AetherView.App.Features.Projects;

public partial class LockProtocolPage : ContentPage
{
    public LockProtocolPage(LockProtocolViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();
        BindingContext = viewModel;
    }
}
