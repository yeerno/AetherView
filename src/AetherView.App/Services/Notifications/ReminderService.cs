using AetherView.App.Data.Repositories;
using AetherView.App.Domain.Entities;
using AetherView.App.Services.Clock;
using AetherView.App.Services.Settings;

namespace AetherView.App.Services.Notifications;

public enum ReminderOutcome
{
    Scheduled,
    DisabledInSettings,
    AlreadyAvailable,
    PermissionDenied,
    Unavailable,
    ProjectNotFound
}

public interface IReminderService
{
    /// <summary>Schedules (or reschedules) the feedback reminder for one project.</summary>
    Task<ReminderOutcome> ScheduleForProjectAsync(Guid projectId, CancellationToken cancellationToken);

    Task CancelForProjectAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>
    /// Rebuilds reminders for every project that still waits for feedback. Run at startup so
    /// reminders survive reinstall, reboot, or a toggled setting.
    /// </summary>
    Task SynchronizeAsync(CancellationToken cancellationToken);
}

public sealed class ReminderService(
    IFeedbackRepository repository,
    IReminderScheduler scheduler,
    IAppSettings settings,
    IClock clock) : IReminderService
{
    public async Task<ReminderOutcome> ScheduleForProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        ArvProject? project = await repository.GetAsync(projectId, cancellationToken).ConfigureAwait(false);

        return project is null
            ? ReminderOutcome.ProjectNotFound
            : await ScheduleAsync(project, cancellationToken).ConfigureAwait(false);
    }

    public Task CancelForProjectAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return scheduler.CancelAsync(projectId, cancellationToken);
    }

    public async Task SynchronizeAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<ArvProject> waiting = await repository
            .GetAwaitingAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (ArvProject project in waiting)
        {
            await ScheduleAsync(project, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<ReminderOutcome> ScheduleAsync(ArvProject project, CancellationToken cancellationToken)
    {
        // Always clear first so a changed time or a disabled setting never leaves a stale reminder.
        await scheduler.CancelAsync(project.Id, cancellationToken).ConfigureAwait(false);

        if (!settings.NotificationsEnabled)
        {
            return ReminderOutcome.DisabledInSettings;
        }

        if (project.FeedbackAvailableAt <= clock.UtcNow)
        {
            return ReminderOutcome.AlreadyAvailable;
        }

        ReminderScheduleResult result = await scheduler
            .ScheduleAsync(
                project.Id,
                "Feedback is available",
                $"You can now reveal the result for “{project.Name}”.",
                project.FeedbackAvailableAt,
                cancellationToken)
            .ConfigureAwait(false);

        return result switch
        {
            ReminderScheduleResult.Scheduled => ReminderOutcome.Scheduled,
            ReminderScheduleResult.PermissionDenied => ReminderOutcome.PermissionDenied,
            _ => ReminderOutcome.Unavailable
        };
    }
}
