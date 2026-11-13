using AetherView.App.Domain.Enums;

namespace AetherView.App.Domain.Entities;

public sealed class BlindAssignment
{
    internal BlindAssignment(
        Guid id,
        Guid projectId,
        Guid warmImageId,
        Guid coldImageId,
        Guid outcomeAImageId,
        Guid outcomeBImageId,
        DateTimeOffset createdAt)
    {
        DomainGuard.AgainstEmpty(id, nameof(id));
        DomainGuard.AgainstEmpty(projectId, nameof(projectId));
        DomainGuard.AgainstEmpty(warmImageId, nameof(warmImageId));
        DomainGuard.AgainstEmpty(coldImageId, nameof(coldImageId));
        DomainGuard.AgainstEmpty(outcomeAImageId, nameof(outcomeAImageId));
        DomainGuard.AgainstEmpty(outcomeBImageId, nameof(outcomeBImageId));

        Id = id;
        ProjectId = projectId;
        WarmImageId = warmImageId;
        ColdImageId = coldImageId;
        OutcomeAImageId = outcomeAImageId;
        OutcomeBImageId = outcomeBImageId;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public bool IsLocked => true;

    internal Guid WarmImageId { get; private set; }

    internal Guid ColdImageId { get; private set; }

    internal Guid OutcomeAImageId { get; private set; }

    internal Guid OutcomeBImageId { get; private set; }

    internal bool IsValidFor(Guid projectId)
    {
        if (!IsLocked
            || ProjectId != projectId
            || WarmImageId == ColdImageId
            || OutcomeAImageId == OutcomeBImageId)
        {
            return false;
        }

        return (OutcomeAImageId == WarmImageId && OutcomeBImageId == ColdImageId)
            || (OutcomeAImageId == ColdImageId && OutcomeBImageId == WarmImageId);
    }

    internal Guid ResolveImageId(ActualOutcome actualOutcome)
    {
        return actualOutcome switch
        {
            ActualOutcome.OutcomeA => OutcomeAImageId,
            ActualOutcome.OutcomeB => OutcomeBImageId,
            _ => Guid.Empty
        };
    }
}
