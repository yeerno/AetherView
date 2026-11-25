namespace AetherView.App.Features.Session;

public partial class PreparationSessionPage : ContentPage
{
    private readonly PreparationSessionViewModel viewModel;

    public PreparationSessionPage(PreparationSessionViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();

        this.viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await viewModel.LoadAsync();
    }
}
