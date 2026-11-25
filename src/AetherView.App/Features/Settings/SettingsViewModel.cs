using AetherView.App.Services.Images;
using AetherView.App.Services.Notifications;
using AetherView.App.Services.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Settings;

public sealed partial class SettingsViewModel(
    IAppSettings settings,
    IReminderService reminders,
    IImageLibrary imageLibrary) : ObservableObject
{
    private bool isLoading;

    [ObservableProperty]
    public partial bool NotificationsEnabled { get; set; } = true;

    [ObservableProperty]
    public partial bool HapticsEnabled { get; set; } = true;

    [ObservableProperty]
    public partial bool ConfirmBeforeReveal { get; set; } = true;

    [ObservableProperty]
    public partial string ImageLibraryStatus { get; set; } = string.Empty;

    public string ThemeName { get; } = "Ciemny";

    public string ProtocolVersion { get; } = "protocol-v1";

    public string ScoringVersion { get; } = "scoring-v1";

    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        isLoading = true;
        try
        {
            NotificationsEnabled = settings.NotificationsEnabled;
        }
        finally
        {
            isLoading = false;
        }

        try
        {
            var summary = await imageLibrary.GetSummaryAsync(cancellationToken);
            ImageLibraryStatus = summary.HasBothTemperatures
                ? $"Dostępne: {summary.EnabledWarmCount + summary.EnabledColdCount} obrazów ({summary.DisabledCount} wyłączonych)"
                : "Biblioteka wymaga co najmniej jednego ciepłego i jednego zimnego obrazu.";
        }
        catch (Exception)
        {
            ImageLibraryStatus = "Nie udało się odczytać biblioteki obrazów.";
        }
    }

    partial void OnNotificationsEnabledChanged(bool value)
    {
        if (isLoading)
        {
            return;
        }

        settings.NotificationsEnabled = value;
        _ = ApplyNotificationSettingAsync();
    }

    private async Task ApplyNotificationSettingAsync()
    {
        try
        {
            await reminders.SynchronizeAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            // Reminders are best-effort; the setting itself is already saved.
        }
    }
}
