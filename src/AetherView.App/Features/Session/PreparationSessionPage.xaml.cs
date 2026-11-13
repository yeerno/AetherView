namespace AetherView.App.Features.Session;

public partial class PreparationSessionPage : ContentPage
{
    public PreparationSessionPage(PreparationSessionViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();
        BindingContext = viewModel;
    }
}
