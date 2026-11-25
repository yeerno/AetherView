namespace AetherView.App.Services.Settings;

/// <summary>Stores user settings with MAUI Preferences.</summary>
public sealed class PreferencesAppSettings : IAppSettings
{
    private const string NotificationsKey = "notifications-enabled";

    public bool NotificationsEnabled
    {
        get => Preferences.Default.Get(NotificationsKey, true);
        set => Preferences.Default.Set(NotificationsKey, value);
    }
}
