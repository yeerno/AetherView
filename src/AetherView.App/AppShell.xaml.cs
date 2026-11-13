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

namespace AetherView.App;

public partial class AppShell : Shell
{
    public AppShell(
        HomePage homePage,
        ProjectsPage projectsPage,
        PreparationSessionPage preparationSessionPage,
        StatisticsPage statisticsPage,
        SettingsPage settingsPage)
    {
        ArgumentNullException.ThrowIfNull(homePage);
        ArgumentNullException.ThrowIfNull(projectsPage);
        ArgumentNullException.ThrowIfNull(preparationSessionPage);
        ArgumentNullException.ThrowIfNull(statisticsPage);
        ArgumentNullException.ThrowIfNull(settingsPage);

        InitializeComponent();
        RegisterWorkflowRoutes();

        HomeContent.Content = homePage;
        ProjectsContent.Content = projectsPage;
        PreparationContent.Content = preparationSessionPage;
        StatisticsContent.Content = statisticsPage;
        SettingsContent.Content = settingsPage;
    }

    private static void RegisterWorkflowRoutes()
    {
        Routing.RegisterRoute(nameof(StartPage), typeof(StartPage));
        Routing.RegisterRoute(nameof(HistoryPage), typeof(HistoryPage));
        Routing.RegisterRoute(nameof(ProjectEditorPage), typeof(ProjectEditorPage));
        Routing.RegisterRoute(nameof(LockProtocolPage), typeof(LockProtocolPage));
        Routing.RegisterRoute(nameof(SessionPage), typeof(SessionPage));
        Routing.RegisterRoute(nameof(JudgingPage), typeof(JudgingPage));
        Routing.RegisterRoute(nameof(PredictionPage), typeof(PredictionPage));
        Routing.RegisterRoute(nameof(FeedbackPage), typeof(FeedbackPage));
    }
}
