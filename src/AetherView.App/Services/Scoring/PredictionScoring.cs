using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Domain.Results;

namespace AetherView.App.Services.Scoring;

public interface IPredictionScoringService
{
    /// <summary>The scoring algorithm version this service implements.</summary>
    string AlgorithmVersion { get; }

    DomainResult<PredictionResult> Calculate(
        ArvProject project,
        IReadOnlyCollection<TrialJudgement> judgements,
        DateTimeOffset calculatedAt);
}

/// <summary>
/// scoring-v1: each judged trial credits its confidence (0.1–4.0) to the outcome whose assigned
/// image was selected. Skipped trials score nothing. The signal difference is |A − B| / (A + B);
/// a difference below <see cref="MinimumSignalDifference"/> (or no points) yields NoPrediction.
/// </summary>
public sealed class PredictionScoringV1 : IPredictionScoringService
{
    public const decimal MinimumSignalDifference = 0.10m;

    public const int MinimumJudgedTrials = 3;

    /// <summary>At least <see cref="MinimumJudgedTrials"/> judged trials, or all of them for shorter sessions.</summary>
    public static int RequiredJudgedTrials(int plannedTrials) => Math.Clamp(plannedTrials, 1, MinimumJudgedTrials);

    public string AlgorithmVersion => "scoring-v1";

    public DomainResult<PredictionResult> Calculate(
        ArvProject project,
        IReadOnlyCollection<TrialJudgement> judgements,
        DateTimeOffset calculatedAt)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(judgements);

        if (!string.Equals(project.ScoringAlgorithmVersion, AlgorithmVersion, StringComparison.Ordinal))
        {
            return DomainResult<PredictionResult>.Failure(DomainError.InvalidPrediction);
        }

        BlindAssignment? assignment = project.ProtectedAssignment;

        if (assignment is null || !assignment.IsValidFor(project.Id))
        {
            return DomainResult<PredictionResult>.Failure(DomainError.InvalidAssignment);
        }

        if (judgements.Count < RequiredJudgedTrials(project.PlannedTrialCount))
        {
            return DomainResult<PredictionResult>.Failure(DomainError.InvalidPrediction);
        }

        Guid outcomeAImage = assignment.ResolveImageId(ActualOutcome.OutcomeA);
        Guid outcomeBImage = assignment.ResolveImageId(ActualOutcome.OutcomeB);
        decimal outcomeAPoints = 0;
        decimal outcomeBPoints = 0;

        foreach (TrialJudgement judgement in judgements)
        {
            if (judgement.SelectedImageId == outcomeAImage)
            {
                outcomeAPoints += judgement.Confidence;
            }
            else if (judgement.SelectedImageId == outcomeBImage)
            {
                outcomeBPoints += judgement.Confidence;
            }
            else
            {
                return DomainResult<PredictionResult>.Failure(DomainError.InvalidPrediction);
            }
        }

        decimal total = outcomeAPoints + outcomeBPoints;
        decimal difference = total == 0 ? 0 : Math.Abs(outcomeAPoints - outcomeBPoints) / total;
        PredictionDecision decision = difference < MinimumSignalDifference
            ? PredictionDecision.NoPrediction
            : outcomeAPoints > outcomeBPoints
                ? PredictionDecision.OutcomeA
                : PredictionDecision.OutcomeB;

        return DomainResult<PredictionResult>.Success(new PredictionResult(
            Guid.NewGuid(),
            project.Id,
            outcomeAPoints,
            outcomeBPoints,
            decision,
            Math.Round(difference, 4),
            AlgorithmVersion,
            calculatedAt));
    }
}
