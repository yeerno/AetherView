namespace AetherView.App.Features.Prediction;

public partial class PredictionPage : ContentPage
{
    public PredictionPage(PredictionViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();
        BindingContext = viewModel;
    }
}
