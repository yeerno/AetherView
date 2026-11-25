using AetherView.App.Data.Repositories;
using AetherView.App.Domain.Enums;

namespace AetherView.App.Services.Judging;

public sealed record PredictionView(
    Guid ProjectId,
    string ProjectName,
    string Question,
    string OutcomeAName,
    string OutcomeBName,
    PredictionDecision Decision,
    decimal OutcomeAPoints,
    decimal OutcomeBPoints,
    decimal SignalDifference,
    string AlgorithmVersion,
    DateTimeOffset FeedbackAvailableAt)
{
    /// <summary>Signal strength 0..1: a 50 % point difference is treated as full strength.</summary>
    public double SignalStrength => (double)Math.Min(1m, SignalDifference / 0.5m);

    public string SignalLabel => SignalStrength switch
    {
        < 0.25 => "Weak",
        < 0.5 => "Moderate",
        < 0.75 => "Medium-Strong",
        _ => "Strong"
    };

    public string? PredictedOutcomeName => Decision switch
    {
        PredictionDecision.OutcomeA => OutcomeAName,
        PredictionDecision.OutcomeB => OutcomeBName,
        _ => null
    };
}

public interface IPredictionQueryService
{
    Task<PredictionView?> GetAsync(Guid projectId, CancellationToken cancellationToken);
}

public sealed class PredictionQueryService(IJudgingRepository judgingRepository) : IPredictionQueryService
{
    public async Task<PredictionView?> GetAsync(Guid projectId, CancellationToken cancellationToken)
    {
        PredictionSummary? summary = await judgingRepository
            .GetPredictionAsync(projectId, cancellationToken)
            .ConfigureAwait(false);

        return summary is null
            ? null
            : new PredictionView(
                summary.Project.Id,
                summary.Project.Name,
                summary.Project.Question,
                summary.Project.OutcomeAName,
                summary.Project.OutcomeBName,
                summary.Prediction.Decision,
                summary.Prediction.OutcomeAPoints,
                summary.Prediction.OutcomeBPoints,
                summary.Prediction.SignalDifference,
                summary.Prediction.AlgorithmVersion,
                summary.Project.FeedbackAvailableAt);
    }
}
