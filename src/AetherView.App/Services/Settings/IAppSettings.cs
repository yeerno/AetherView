namespace AetherView.App.Services.Settings;

public interface IAppSettings
{
    bool NotificationsEnabled { get; set; }
}

/// <summary>Non-persistent settings, used by tests and as a safe fallback.</summary>
public sealed class InMemoryAppSettings : IAppSettings
{
    public bool NotificationsEnabled { get; set; } = true;
}
