namespace AetherView.App.Features.Projects;

public static class SampleProjects
{
    public static IReadOnlyList<ProjectListItemViewModel> All { get; } =
    [
        new("Djokovic vs Alcaraz", "Tennis / Grand Slam", "◐", "#52D7A7", "Trials In Progress", "∿", "#4F9BFF", ProjectFilterGroup.Active, "May 25, 2025", "3:00 PM", "May 25, 2025", "6:45 PM", 18, 30, true),
        new("Sinner vs Medvedev", "Tennis / ATP 1000", "◔", "#39D8FF", "Awaiting Feedback", "▭", "#B69BFF", ProjectFilterGroup.AwaitingFeedback, "May 24, 2025", "8:00 PM", "May 24, 2025", "11:20 PM", 12, 20),
        new("WNBA Finals Game 2", "Basketball / WNBA", "◍", "#FF9A5A", "Trials In Progress", "∿", "#4F9BFF", ProjectFilterGroup.Active, "May 23, 2025", "9:00 PM", "May 24, 2025", "1:15 AM", 20, 25),
        new("BTC Weekend Direction", "Crypto / Market", "₿", "#FFB65A", "Awaiting Feedback", "▭", "#B69BFF", ProjectFilterGroup.AwaitingFeedback, "May 23, 2025", "5:00 PM", "May 24, 2025", "9:30 AM", 15, 20),
        new("UEFA Champions League Final", "Soccer / UEFA", "◈", "#B18CFF", "Completed", "✓", "#52D7A7", ProjectFilterGroup.Completed, "May 31, 2025", "3:00 PM", "Jun 1, 2025", "12:40 AM", 25, 25),
        new("Earnings Playbook", "Stocks / Earnings", "↗", "#39D8B5", "Draft", "▤", "#96A3BE", ProjectFilterGroup.Draft, "May 28, 2025", "4:00 PM", "May 29, 2025", "8:10 AM", 10, 15)
    ];
}
