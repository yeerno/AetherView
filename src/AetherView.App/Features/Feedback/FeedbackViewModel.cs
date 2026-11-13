namespace AetherView.App.Features.Feedback;

public sealed class FeedbackViewModel
{
    public string ProjectName { get; } = "Wimbledon Final";

    public string Question { get; } = "Who will win the Wimbledon men's final?";

    public string OutcomeAName { get; } = "Carlos Alcaraz";

    public string OutcomeBName { get; } = "Novak Djokovic";

    public string FeedbackAvailableAt { get; } = "Available now · 14 Jul 2026, 18:30";

    public string Prediction { get; } = "Outcome A";

    public bool IsFeedbackRevealed { get; } = false;
}
