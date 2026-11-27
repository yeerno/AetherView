using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;
using Plugin.LocalNotification.Core.Models.AndroidOption;

namespace AetherView.App.Services.Notifications;

/// <summary>Schedules feedback reminders with Plugin.LocalNotification. Delivery time is best effort.</summary>
public sealed class LocalNotificationScheduler : IReminderScheduler
{
    /// <summary>Android channel created at startup in MauiProgram; reminders must target it.</summary>
    public const string ChannelId = "feedback-reminders";

    public async Task<ReminderScheduleResult> ScheduleAsync(
        Guid projectId,
        string title,
        string body,
        DateTimeOffset at,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!await LocalNotificationCenter.Current.AreNotificationsEnabled().ConfigureAwait(false)
                && !await LocalNotificationCenter.Current.RequestNotificationPermission().ConfigureAwait(false))
            {
                return ReminderScheduleResult.PermissionDenied;
            }

            NotificationRequest request = new()
            {
                NotificationId = ReminderPayload.NotificationId(projectId),
                Title = title,
                Description = body,
                ReturningData = ReminderPayload.Create(projectId),
                Android = new AndroidOptions { ChannelId = ChannelId },
                Schedule = new NotificationRequestSchedule
                {
                    NotifyTime = at.LocalDateTime
                }
            };

            return await LocalNotificationCenter.Current.Show(request).ConfigureAwait(false)
                ? ReminderScheduleResult.Scheduled
                : ReminderScheduleResult.Unavailable;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            System.Diagnostics.Debug.WriteLine($"Reminder scheduling failed: {exception.GetType().Name}");

            return ReminderScheduleResult.Unavailable;
        }
    }

    public Task CancelAsync(Guid projectId, CancellationToken cancellationToken)
    {
        try
        {
            LocalNotificationCenter.Current.Cancel(ReminderPayload.NotificationId(projectId));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            System.Diagnostics.Debug.WriteLine($"Reminder cancel failed: {exception.GetType().Name}");
        }

        return Task.CompletedTask;
    }
}
