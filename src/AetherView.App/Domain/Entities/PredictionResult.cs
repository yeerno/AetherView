using AetherView.App.Domain.Enums;

namespace AetherView.App.Domain.Entities;

public sealed class PredictionResult
{
    public PredictionResult(
        Guid id,
        Guid projectId,
        decimal outcomeAPoints,
        decimal outcomeBPoints,
        PredictionDecision decision,
        decimal signalDifference,
        string algorithmVersion,
        DateTimeOffset calculatedAt)
    {
        DomainGuard.AgainstEmpty(id, nameof(id));
        DomainGuard.AgainstEmpty(projectId, nameof(projectId));

        if (!Enum.IsDefined(decision))
        {
            throw new ArgumentOutOfRangeException(nameof(decision));
        }

        Id = id;
        ProjectId = projectId;
        OutcomeAPoints = outcomeAPoints;
        OutcomeBPoints = outcomeBPoints;
        Decision = decision;
        SignalDifference = signalDifference;
        AlgorithmVersion = DomainGuard.RequiredText(algorithmVersion, nameof(algorithmVersion));
        CalculatedAt = calculatedAt;
    }

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public decimal OutcomeAPoints { get; private set; }

    public decimal OutcomeBPoints { get; private set; }

    public PredictionDecision Decision { get; private set; }

    public decimal SignalDifference { get; private set; }

    public string AlgorithmVersion { get; private set; }

    public DateTimeOffset CalculatedAt { get; private set; }
}
