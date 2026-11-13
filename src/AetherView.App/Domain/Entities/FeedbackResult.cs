using AetherView.App.Domain.Enums;

namespace AetherView.App.Domain.Entities;

public sealed class FeedbackResult
{
    internal FeedbackResult(
        Guid id,
        Guid projectId,
        ActualOutcome actualOutcome,
        Guid revealedImageId,
        DateTimeOffset availableAt,
        DateTimeOffset revealedAt,
        bool? wasPredictionCorrect)
    {
        DomainGuard.AgainstEmpty(id, nameof(id));
        DomainGuard.AgainstEmpty(projectId, nameof(projectId));
        DomainGuard.AgainstEmpty(revealedImageId, nameof(revealedImageId));

        if (actualOutcome is not (ActualOutcome.OutcomeA or ActualOutcome.OutcomeB))
        {
            throw new ArgumentOutOfRangeException(nameof(actualOutcome));
        }

        Id = id;
        ProjectId = projectId;
        ActualOutcome = actualOutcome;
        RevealedImageId = revealedImageId;
        AvailableAt = availableAt;
        RevealedAt = revealedAt;
        WasPredictionCorrect = wasPredictionCorrect;
    }

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public ActualOutcome ActualOutcome { get; private set; }

    public Guid RevealedImageId { get; private set; }

    public DateTimeOffset AvailableAt { get; private set; }

    public DateTimeOffset RevealedAt { get; private set; }

    public bool? WasPredictionCorrect { get; private set; }
}
