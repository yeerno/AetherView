using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Judging;

public sealed partial class JudgingViewModel : WorkflowViewModelBase
{
    private readonly (int Image, double Confidence)[] judgements;

    public JudgingViewModel()
        : this(null)
    {
    }

    public JudgingViewModel(IWorkflowPreviewNavigationService? navigationService)
        : base(navigationService)
    {
        judgements = new (int, double)[TotalTrials];
        Array.Fill(judgements, (1, 2.7));
        LoadTrial();
    }

    public int TotalTrials { get; } = 12;

    public string TrialNotes { get; } =
        "Majestic landscape with dramatic lighting, strong depth, and a sense of scale.";

    public string TrialTimestamp { get; } = "May 29, 2025  ·  10:02 AM";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TrialCounter))]
    [NotifyPropertyChangedFor(nameof(NextText))]
    [NotifyCanExecuteChangedFor(nameof(PreviousTrialCommand))]
    public partial int CurrentTrial { get; set; } = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FirstImageSelected))]
    [NotifyPropertyChangedFor(nameof(SecondImageSelected))]
    public partial int SelectedImage { get; set; } = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConfidenceDisplay))]
    public partial double Confidence { get; set; } = 2.7;

    public bool FirstImageSelected => SelectedImage == 1;

    public bool SecondImageSelected => SelectedImage == 2;

    public string TrialCounter => $"Trial {CurrentTrial} of {TotalTrials}";

    public string ConfidenceDisplay => Confidence.ToString("0.0");

    public string NextText => CurrentTrial >= TotalTrials ? "Finish" : "Next Trial";

    [RelayCommand]
    private void SelectImage(string? image)
    {
        SelectedImage = image == "2" ? 2 : 1;
    }

    [RelayCommand]
    private void Save()
    {
        judgements[CurrentTrial - 1] = (SelectedImage, Math.Round(Confidence, 1));
    }

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void PreviousTrial()
    {
        Save();
        CurrentTrial--;
        LoadTrial();
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task NextTrialAsync(CancellationToken cancellationToken)
    {
        Save();

        if (CurrentTrial >= TotalTrials)
        {
            await NavigateAsync(WorkflowPreviewDestination.Prediction, cancellationToken);
            return;
        }

        CurrentTrial++;
        LoadTrial();
    }

    private bool CanGoPrevious() => CurrentTrial > 1;

    private void LoadTrial()
    {
        (int image, double confidence) = judgements[CurrentTrial - 1];
        SelectedImage = image;
        Confidence = confidence;
    }
}
