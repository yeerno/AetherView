using AetherView.App.Domain.Enums;

namespace AetherView.App.Domain.Entities;

/// <summary>Records a project lifecycle event without storing hidden assignment details.</summary>
public sealed class AuditEvent
{
    public AuditEvent(Guid id, Guid projectId, AuditEventType type, DateTimeOffset occurredAt)
    {
        DomainGuard.AgainstEmpty(id, nameof(id));
        DomainGuard.AgainstEmpty(projectId, nameof(projectId));

        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }

        Id = id;
        ProjectId = projectId;
        Type = type;
        OccurredAt = occurredAt;
    }

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public AuditEventType Type { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }
}
