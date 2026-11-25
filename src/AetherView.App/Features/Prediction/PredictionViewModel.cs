using System.Globalization;
using AetherView.App.Domain.Enums;
using AetherView.App.Services.Judging;
using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Prediction;

public sealed record PredictionScoreViewModel(
    int Column,
    string Glyph,
    string Title,
    string Value,
    string Caption,
    string Accent,
    double ValueSize = 22);

public sealed partial class PredictionViewModel : WorkflowViewModelBase
{
    private readonly IPredictionQueryService? predictionService;

    public PredictionViewModel()
        : this(null, null)
    {
    }

    public PredictionViewModel(
        IPredictionQueryService? predictionService,
        IWorkflowPreviewNavigationService? navigationService)
        : base(navigationService)
    {
        this.predictionService = predictionService;
    }

    [ObservableProperty]
    public partial string ProjectName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Question { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PredictedWinner { get; set; } = "—";

    [ObservableProperty]
    public partial string PredictedCaption { get; set; } = "Predicted Winner:";

    [ObservableProperty]
    public partial IReadOnlyList<PredictionScoreViewModel> Scores { get; set; } = [];

    [ObservableProperty]
    public partial double SignalStrength { get; set; }

    [ObservableProperty]
    public partial string SignalStrengthText { get; set; } = "0%";

    [ObservableProperty]
    public partial string SignalLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SignalDescription { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FeedbackNotice { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    public partial string? Message { get; set; }

    public bool HasMessage => !string.IsNullOrWhiteSpace(Message);

    public async Task LoadAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        if (predictionService is null)
        {
            return;
        }

        try
        {
            PredictionView? view = await predictionService.GetAsync(projectId, cancellationToken);

            if (view is null)
            {
                Message = "No prediction has been calculated for this project yet.";

                return;
            }

            Apply(view);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            Message = "The prediction could not be loaded. Nothing was changed.";
        }
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task OpenProjectsAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(WorkflowPreviewDestination.Projects, cancellationToken);
    }

    private void Apply(PredictionView view)
    {
        string a = view.OutcomeAName;
        string b = view.OutcomeBName;
        decimal total = view.OutcomeAPoints + view.OutcomeBPoints;

        ProjectName = view.ProjectName;
        Question = view.Question;
        PredictedWinner = view.PredictedOutcomeName ?? "No prediction";
        PredictedCaption = view.PredictedOutcomeName is null ? "Result:" : "Predicted Winner:";
        Scores =
        [
            new(0, "▣", "OUTCOME A TOTAL", Points(view.OutcomeAPoints, total), a, "#4F8CFF"),
            new(1, "▣", "OUTCOME B TOTAL", Points(view.OutcomeBPoints, total), b, "#4F8CFF"),
            new(2, "∿", "SIGNAL DIFFERENCE", view.SignalDifference.ToString("P1", CultureInfo.CurrentCulture), "of all points", "#8A7BFF"),
            new(3, "⚖", "DECISION RULE", "Majority Margin", "(>10%)", "#8A7BFF", 15)
        ];
        SignalStrength = view.SignalStrength;
        SignalStrengthText = view.SignalStrength.ToString("P0", CultureInfo.CurrentCulture);
        SignalLabel = view.SignalLabel;
        SignalDescription = view.Decision is PredictionDecision.NoPrediction
            ? "The two outcomes scored too close together to make a prediction."
            : "How clearly your judgements leaned toward the predicted outcome. A descriptive measure, not a validated one.";
        FeedbackNotice = string.Create(
            CultureInfo.CurrentCulture,
            $"Feedback will be available at {view.FeedbackAvailableAt.ToLocalTime():MMM d, HH:mm}");
        Message = null;
    }

    private static string Points(decimal points, decimal total)
    {
        return total == 0
            ? "0%"
            : (points / total).ToString("P1", CultureInfo.CurrentCulture);
    }
}
