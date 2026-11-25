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
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Projects;
using AetherView.App.Services.Randomization;
using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

namespace AetherView.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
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
        builder.Services.AddSingleton<IBlindAssignmentService, BlindAssignmentService>();
        builder.Services.AddSingleton<IFeedbackRevealService, FeedbackRevealService>();
        builder.Services.AddScoped<IRecentProjectService, RecentProjectService>();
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

        return builder.Build();
    }
}
