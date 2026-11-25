using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Prediction;

public sealed partial class PredictionViewModel : WorkflowViewModelBase
{
    public PredictionViewModel()
        : this(null)
    {
    }

    public PredictionViewModel(IWorkflowPreviewNavigationService? navigationService)
        : base(navigationService)
    {
    }

    public string QuestionTitle { get; } = "Who will win?";

    public string ProjectName { get; } = "Djokovic vs Alcaraz";

    public string PredictedWinner { get; } = "Djokovic";

    public IReadOnlyList<PredictionScoreViewModel> Scores { get; } =
    [
        new(0, "▣", "IMAGE 1 TOTAL", "78.2%", "Djokovic", "#4F8CFF"),
        new(1, "▣", "IMAGE 2 TOTAL", "64.7%", "Alcaraz", "#4F8CFF"),
        new(2, "∿", "SIGNAL DIFFERENCE", "+13.5%", "Djokovic", "#8A7BFF"),
        new(3, "⚖", "DECISION RULE", "Majority Margin", "(>10%)", "#8A7BFF", 15)
    ];

    public double SignalStrength { get; } = 0.68;

    public string SignalStrengthText { get; } = "68%";

    public string SignalLabel { get; } = "Medium-Strong";

    public string SignalDescription { get; } =
        "The judges show a clear leaning toward the predicted outcome with good consistency.";

    public string FeedbackNotice { get; } = "Feedback will be available at 21:30";

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task ViewJudgementsAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(WorkflowPreviewDestination.Judging, cancellationToken);
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task OpenFeedbackAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(WorkflowPreviewDestination.Feedback, cancellationToken);
    }
}

public sealed record PredictionScoreViewModel(
    int Column,
    string Glyph,
    string Title,
    string Value,
    string Caption,
    string Accent,
    double ValueSize = 22);
