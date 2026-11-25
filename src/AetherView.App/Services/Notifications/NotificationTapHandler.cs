using AetherView.App.Services.Navigation;
using Plugin.LocalNotification;
using Plugin.LocalNotification.EventArgs;

namespace AetherView.App.Services.Notifications;

/// <summary>
/// Opens the feedback screen when a reminder is tapped. The screen re-derives its state from the
/// current time, so a delayed, early, or replayed notification can never reveal anything itself.
/// </summary>
public sealed class NotificationTapHandler(IWorkflowPreviewNavigationService navigation)
{
    private bool started;

    public void Start()
    {
        if (started)
        {
            return;
        }

        started = true;
        LocalNotificationCenter.Current.NotificationActionTapped += OnTapped;
    }

    private void OnTapped(NotificationActionEventArgs e)
    {
        if (e.IsDismissed
            || !ReminderPayload.TryParse(e.Request?.ReturningData, out Guid projectId))
        {
            return;
        }

        _ = MainThread.InvokeOnMainThreadAsync(async () =>
        {
            try
            {
                await navigation.NavigateToProjectPageAsync(
                    ProjectPage.Feedback,
                    projectId,
                    CancellationToken.None);
            }
            catch (Exception exception) when (exception is InvalidOperationException)
            {
                System.Diagnostics.Debug.WriteLine("Notification navigation was not available.");
            }
        });
    }
}
