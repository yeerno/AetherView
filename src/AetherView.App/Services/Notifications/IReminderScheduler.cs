namespace AetherView.App.Services.Notifications;

public enum ReminderScheduleResult
{
    Scheduled,
    PermissionDenied,
    Unavailable
}

/// <summary>Platform boundary for local reminders. Payloads must never contain assignment data.</summary>
public interface IReminderScheduler
{
    Task<ReminderScheduleResult> ScheduleAsync(
        Guid projectId,
        string title,
        string body,
        DateTimeOffset at,
        CancellationToken cancellationToken);

    Task CancelAsync(Guid projectId, CancellationToken cancellationToken);
}

/// <summary>The only data carried by a reminder: which project to open.</summary>
public static class ReminderPayload
{
    private const string Prefix = "feedback:";

    public static string Create(Guid projectId) => Prefix + projectId.ToString("D");

    public static bool TryParse(string? payload, out Guid projectId)
    {
        projectId = Guid.Empty;

        return payload is not null
            && payload.StartsWith(Prefix, StringComparison.Ordinal)
            && Guid.TryParseExact(payload[Prefix.Length..], "D", out projectId)
            && projectId != Guid.Empty;
    }

    /// <summary>Stable positive notification id for a project.</summary>
    public static int NotificationId(Guid projectId)
    {
        byte[] bytes = projectId.ToByteArray();

        return (BitConverter.ToInt32(bytes, 0) & 0x7FFFFFFF) | 1;
    }
}
