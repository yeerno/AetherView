using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Projects;

public sealed partial class ProjectEditorViewModel : WorkflowViewModelBase
{
    public ProjectEditorViewModel()
        : this(null)
    {
    }

    public ProjectEditorViewModel(IWorkflowPreviewNavigationService? navigationService)
        : base(navigationService)
    {
        DateTime start = DateTime.Today.AddDays(1);

        EventStartDate = start;
        EventStartTime = new TimeSpan(10, 0, 0);
        FeedbackDate = start.AddDays(1);
        FeedbackTime = new TimeSpan(10, 0, 0);
    }

    public IReadOnlyList<string> EventTypes { get; } =
        ["Sports", "Finance / Markets", "Politics", "Technology", "Environment", "Other"];

    public IReadOnlyList<string> ProtocolSummary { get; } =
        ["Offline", "Blind Assignment", "Manual Feedback"];

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEventTypeMissing))]
    public partial string? EventType { get; set; }

    public bool IsEventTypeMissing => EventType is null;

    [ObservableProperty]
    public partial string Question { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string OutcomeAName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string OutcomeBName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTime EventStartDate { get; set; }

    [ObservableProperty]
    public partial TimeSpan EventStartTime { get; set; }

    [ObservableProperty]
    public partial DateTime FeedbackDate { get; set; }

    [ObservableProperty]
    public partial TimeSpan FeedbackTime { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlannedTrialCount))]
    public partial double PlannedTrialsValue { get; set; } = 12;

    public int PlannedTrialCount => (int)Math.Round(PlannedTrialsValue);

    public bool CanSaveDraft => false;

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task ContinueAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(WorkflowPreviewDestination.LockProtocol, cancellationToken);
    }
}
