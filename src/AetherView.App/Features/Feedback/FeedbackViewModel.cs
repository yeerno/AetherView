using System.Globalization;
using AetherView.App.Services.Clock;
using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Feedback;

public sealed partial class FeedbackViewModel : WorkflowViewModelBase
{
    private readonly IClock? clock;

    public FeedbackViewModel()
        : this(null, null)
    {
    }

    public FeedbackViewModel(
        IClock? clock,
        IWorkflowPreviewNavigationService? navigationService)
        : base(navigationService)
    {
        this.clock = clock;
    }

    public string ProjectName { get; } = "Djokovic vs Alcaraz";

    public string Category { get; } = "Tennis / Grand Slam";

    public string EndedOn { get; } = "May 25, 2025";

    public string EndedAt { get; } = "at 6:45 PM";

    public string Trials { get; } = "18 / 30";

    public string OutcomeAName { get; } = "Djokovic";

    public string OutcomeBName { get; } = "Alcaraz";

    public string PredictedOutcomeName { get; } = "Djokovic";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRevealed))]
    [NotifyPropertyChangedFor(nameof(IsNotRevealed))]
    [NotifyPropertyChangedFor(nameof(PredictionResultText))]
    [NotifyPropertyChangedFor(nameof(PredictionAccent))]
    [NotifyPropertyChangedFor(nameof(IsPredictionHit))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmOutcomeCommand))]
    [NotifyCanExecuteChangedFor(nameof(CompleteProjectCommand))]
    public partial string? WinnerName { get; set; }

    [ObservableProperty]
    public partial string RevealedAtText { get; set; } = string.Empty;

    public bool IsRevealed => WinnerName is not null;

    public bool IsNotRevealed => WinnerName is null;

    public bool IsPredictionHit => WinnerName == PredictedOutcomeName;

    public string PredictionResultText => IsPredictionHit ? "Prediction Hit" : "Prediction Miss";

    public string PredictionAccent => IsPredictionHit ? "#52D7A7" : "#FF7084";

    [RelayCommand(CanExecute = nameof(IsNotRevealed))]
    private void ConfirmOutcome(string? winner)
    {
        if (winner is null || IsRevealed)
        {
            return;
        }

        DateTimeOffset now = clock?.UtcNow ?? DateTimeOffset.UtcNow;
        RevealedAtText = string.Create(
            CultureInfo.CurrentCulture,
            $"Revealed at {now.ToLocalTime():HH:mm}");
        WinnerName = winner;
    }

    [RelayCommand(CanExecute = nameof(IsRevealed), AllowConcurrentExecutions = false)]
    private Task CompleteProjectAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(WorkflowPreviewDestination.Projects, cancellationToken);
    }
}
