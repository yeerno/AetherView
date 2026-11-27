using AetherView.App.Features.Feedback;
using AetherView.App.Features.History;
using AetherView.App.Features.Home;
using AetherView.App.Features.Judging;
using AetherView.App.Features.Prediction;
using AetherView.App.Features.Projects;
using AetherView.App.Features.Session;
using AetherView.App.Features.Settings;
using AetherView.App.Features.Start;
using AetherView.App.Features.Statistics;
using AetherView.App.Data;
using AetherView.App.Data.Repositories;
using AetherView.App.Services.Clock;
using AetherView.App.Services.Feedback;
using AetherView.App.Services.Images;
using AetherView.App.Services.Judging;
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Notifications;
using AetherView.App.Services.Settings;
using AetherView.App.Services.Statistics;
using AetherView.App.Services.Projects;
using AetherView.App.Services.Randomization;
using AetherView.App.Services.Scoring;
using AetherView.App.Services.Sessions;
using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models.AndroidOption;

namespace AetherView.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseLocalNotification(notifications => notifications.AddAndroid(android => android.AddChannel(
                new AndroidNotificationChannelRequest
                {
                    Id = LocalNotificationScheduler.ChannelId,
                    Name = "Feedback reminders",
                    Description = "Tells you when feedback for a project becomes available.",
                    Importance = AndroidImportance.High
                })))
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                fonts.AddFont("CrimsonText-Regular.ttf", "SerifRegular");
                fonts.AddFont("CrimsonText-SemiBold.ttf", "SerifSemibold");
            });

        builder.Services.AddSingleton<IClock, SystemClock>();
        string databasePath = Path.Combine(FileSystem.AppDataDirectory, "aetherview.db");
        builder.Services.AddDbContextFactory<AppDbContext>(options =>
            options.UseSqlite($"Data Source={databasePath}"));
        builder.Services.AddSingleton<IAppDatabaseInitializer, AppDatabaseInitializer>();
        builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
        builder.Services.AddScoped<IImageRepository, ImageRepository>();
        builder.Services.AddSingleton<IImageStorage>(_ =>
            new LocalImageStorage(Path.Combine(FileSystem.AppDataDirectory, "images")));
        builder.Services.AddSingleton<IBundledImageSource, PackagedImageSource>();
        builder.Services.AddSingleton<IImageLibrary, ImageLibrary>();
        builder.Services.AddSingleton<IBlindAssignmentService, BlindAssignmentService>();
        builder.Services.AddSingleton<IFeedbackRevealService, FeedbackRevealService>();
        builder.Services.AddScoped<IFeedbackRepository, FeedbackRepository>();
        builder.Services.AddScoped<IFeedbackService, FeedbackService>();
        builder.Services.AddScoped<IRecentProjectService, RecentProjectService>();
        builder.Services.AddScoped<IStatisticsRepository, StatisticsRepository>();
        builder.Services.AddScoped<IStatisticsService, StatisticsService>();
        builder.Services.AddScoped<IProjectCreationService, ProjectCreationService>();
        builder.Services.AddScoped<IProtocolLockService, ProtocolLockService>();
        builder.Services.AddScoped<ITrialRepository, TrialRepository>();
        builder.Services.AddSingleton<IDrawingStorage>(_ =>
            new LocalDrawingStorage(Path.Combine(FileSystem.AppDataDirectory, "drawings")));
        builder.Services.AddSingleton<IAppSettings, PreferencesAppSettings>();
        builder.Services.AddSingleton<IReminderScheduler, LocalNotificationScheduler>();
        builder.Services.AddScoped<IReminderService, ReminderService>();
        builder.Services.AddSingleton<NotificationTapHandler>();
        builder.Services.AddScoped<ITrialSessionService, TrialSessionService>();
        builder.Services.AddSingleton<IPredictionScoringService, PredictionScoringV1>();
        builder.Services.AddScoped<IJudgingRepository, JudgingRepository>();
        builder.Services.AddScoped<IJudgingService, JudgingService>();
        builder.Services.AddScoped<IPredictionQueryService, PredictionQueryService>();
        builder.Services.AddSingleton<IStartNavigationService, ShellStartNavigationService>();
        builder.Services.AddSingleton<
            IWorkflowPreviewNavigationService,
            ShellWorkflowPreviewNavigationService>();
        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddTransient<StartViewModel>();
        builder.Services.AddTransient<StartPage>();
        builder.Services.AddTransient<HomeViewModel>();
        builder.Services.AddTransient<HomePage>();
        builder.Services.AddTransient<HistoryViewModel>();
        builder.Services.AddTransient<HistoryPage>();
        builder.Services.AddTransient<ProjectsViewModel>();
        builder.Services.AddTransient<ProjectsPage>();
        builder.Services.AddTransient<ProjectEditorViewModel>();
        builder.Services.AddTransient<ProjectEditorPage>();
        builder.Services.AddTransient<LockProtocolViewModel>();
        builder.Services.AddTransient<LockProtocolPage>();
        builder.Services.AddTransient<PreparationSessionViewModel>();
        builder.Services.AddTransient<PreparationSessionPage>();
        builder.Services.AddTransient<SessionViewModel>();
        builder.Services.AddTransient<SessionPage>();
        builder.Services.AddTransient<JudgingViewModel>();
        builder.Services.AddTransient<JudgingPage>();
        builder.Services.AddTransient<PredictionViewModel>();
        builder.Services.AddTransient<PredictionPage>();
        builder.Services.AddTransient<FeedbackViewModel>();
        builder.Services.AddTransient<FeedbackPage>();
        builder.Services.AddTransient<StatisticsViewModel>();
        builder.Services.AddTransient<StatisticsPage>();
        builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<SettingsPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        MauiApp app = builder.Build();
        app.Services.GetRequiredService<NotificationTapHandler>().Start();

        _ = Task.Run(async () =>
        {
            try
            {
                await app.Services.GetRequiredService<IImageLibrary>()
                    .EnsureBundledImagesAsync(CancellationToken.None);
                await app.Services.GetRequiredService<IReminderService>()
                    .SynchronizeAsync(CancellationToken.None);
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine($"Image library import failed: {exception.GetType().Name}");
            }
        });

        return app;
    }
}
