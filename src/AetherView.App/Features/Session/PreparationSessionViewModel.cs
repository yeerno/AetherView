using System.Globalization;
using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Session;

public sealed partial class PreparationSessionViewModel : WorkflowViewModelBase
{
    private static readonly (string Name, string Series)[] Tracks =
    [
        ("Focus 12 – 6.5 Hz", "Alpha Focus Series"),
        ("Focus 10 – 4.0 Hz", "Theta Calm Series"),
        ("Silence", "No audio")
    ];

    private int trackIndex;

    public PreparationSessionViewModel()
        : this(null)
    {
    }

    public PreparationSessionViewModel(IWorkflowPreviewNavigationService? navigationService)
        : base(navigationService)
    {
        Checklist =
        [
            new ChecklistItemViewModel("Headphones connected", "Audio output verified", true),
            new ChecklistItemViewModel("Notifications muted", "Do Not Disturb is on", true),
            new ChecklistItemViewModel("Quiet place", "Minimize distractions", true),
            new ChecklistItemViewModel("Drawing canvas ready", "Test your drawing area", true)
        ];
    }

    public string ProjectName { get; } = "Djokovic vs Alcaraz";

    public IReadOnlyList<ChecklistItemViewModel> Checklist { get; }

    [ObservableProperty]
    public partial string AudioTrack { get; set; } = Tracks[0].Name;

    [ObservableProperty]
    public partial string AudioSeries { get; set; } = Tracks[0].Series;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SessionDurationDisplay))]
    public partial double SessionDuration { get; set; } = 10;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstimatedTime))]
    [NotifyCanExecuteChangedFor(nameof(DecreaseTrialsCommand))]
    [NotifyCanExecuteChangedFor(nameof(IncreaseTrialsCommand))]
    public partial int PlannedTrials { get; set; } = 12;

    public string SessionDurationDisplay =>
        $"{(int)Math.Round(SessionDuration):00}:00";

    public string EstimatedTime
    {
        get
        {
            int low = (int)Math.Round(PlannedTrials * 1.25);
            int high = (int)Math.Round(PlannedTrials * 1.7);

            return string.Create(
                CultureInfo.InvariantCulture,
                $"Estimated time: ~{low}–{high} min");
        }
    }

    [RelayCommand]
    private void ChangeTrack()
    {
        trackIndex = (trackIndex + 1) % Tracks.Length;
        AudioTrack = Tracks[trackIndex].Name;
        AudioSeries = Tracks[trackIndex].Series;
    }

    [RelayCommand(CanExecute = nameof(CanDecreaseTrials))]
    private void DecreaseTrials()
    {
        PlannedTrials--;
    }

    [RelayCommand(CanExecute = nameof(CanIncreaseTrials))]
    private void IncreaseTrials()
    {
        PlannedTrials++;
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task StartSessionAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(WorkflowPreviewDestination.Session, cancellationToken);
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task SaveForLaterAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(WorkflowPreviewDestination.Projects, cancellationToken);
    }

    private bool CanDecreaseTrials() => PlannedTrials > 5;

    private bool CanIncreaseTrials() => PlannedTrials < 30;
}

public sealed partial class ChecklistItemViewModel(
    string title,
    string description,
    bool isChecked) : ObservableObject
{
    public string Title { get; } = title;

    public string Description { get; } = description;

    [ObservableProperty]
    public partial bool IsChecked { get; set; } = isChecked;

    [RelayCommand]
    private void Toggle()
    {
        IsChecked = !IsChecked;
    }
}
