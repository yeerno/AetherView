namespace AetherView.App.Features.Statistics;

public sealed class StatisticsViewModel
{
    public IReadOnlyList<StatisticMetricViewModel> Metrics { get; } =
    [
        new("24", "Completed", "#8EA6FF"),
        new("16", "Hits", "#52D7A7"),
        new("6", "Misses", "#FF7084"),
        new("2", "No Prediction", "#B69BFF")
    ];

    public IReadOnlyList<string> Filters { get; } =
        ["All", "Sports", "Finance", "Training"];

    public IReadOnlyList<RecentResultViewModel> RecentResults { get; } =
    [
        new("Wimbledon Semi-final", "HIT", "11 Jul · 8 trials", true),
        new("Market Close Direction", "MISS", "08 Jul · 6 trials", false),
        new("Training Session 11", "HIT", "04 Jul · 10 trials", true)
    ];

    public string HitRate { get; } = "67%";
}

public sealed record StatisticMetricViewModel(
    string Value,
    string Label,
    string Accent);

public sealed record RecentResultViewModel(
    string Name,
    string Result,
    string Date,
    bool IsHit);
