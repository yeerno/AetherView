using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Statistics;

public sealed partial class StatisticsViewModel : ObservableObject
{
    public StatisticsViewModel()
    {
        Filters =
        [
            new StatisticsFilterViewModel("All", string.Empty, true),
            new StatisticsFilterViewModel("Tennis", "◍", false),
            new StatisticsFilterViewModel("Football", "◈", false),
            new StatisticsFilterViewModel("Markets", "▥", false)
        ];
    }

    public IReadOnlyList<StatisticMetricViewModel> Metrics { get; } =
    [
        new(0, "✓", "Total Predictions", "1,248", "Across all trials", "#5AA8FF", "#16497F"),
        new(1, "◎", "Hit Rate", "67%", "+6% vs last 30 days", "#39D8FF", "#176177"),
        new(2, "▭", "No Prediction", "12%", "150 predictions", "#B69BFF", "#4B3C91"),
        new(3, "⌁", "Average Confidence", "68%", "Across hits", "#7EA6FF", "#2A3F7E")
    ];

    public IReadOnlyList<StatisticsFilterViewModel> Filters { get; }

    public IReadOnlyList<double> HitRateTrend { get; } =
    [
        0.25, 0.48, 0.58, 0.52, 0.47, 0.6, 0.55, 0.5, 0.58, 0.68, 0.62, 0.54,
        0.58, 0.72, 0.66, 0.6, 0.65, 0.67, 0.7, 0.62, 0.75, 0.58, 0.65, 0.62, 0.67
    ];

    public IReadOnlyList<BarChartItem> TrialCountBars { get; } =
    [
        new("1-5", 18, "12%"),
        new("6-10", 32, "22%"),
        new("11-15", 28, "19%"),
        new("16-20", 26, "18%"),
        new("20+", 44, "29%")
    ];

    public IReadOnlyList<ChartSegment> BreakdownSegments { get; } =
    [
        new("Hit", 836, "#2FBF8F"),
        new("Miss", 262, "#E0505F"),
        new("No Prediction", 150, "#4F5FE8")
    ];

    public IReadOnlyList<BreakdownLegendViewModel> BreakdownLegend { get; } =
    [
        new("Hit", "67%", "836", "#2FBF8F"),
        new("Miss", "21%", "262", "#E0505F"),
        new("No Prediction", "12%", "150", "#4F5FE8")
    ];

    public IReadOnlyList<RecentPerformanceViewModel> RecentPerformance { get; } =
    [
        new("Global Peace Summit 2025", "Social / Political", "◎", "#4F8CFF", "May 22, 2025", "72%", "18 / 30", "Hit", true),
        new("Quantum Computing Breakthrough", "Technology", "⬡", "#9D6BFF", "May 25, 2025", "58%", "12 / 20", "Miss", false),
        new("Arctic Treaty Decision", "Environment", "△", "#39D8B5", "May 23, 2025", "71%", "7 / 15", "Hit", true),
        new("Mars Mission Launch Window", "Aerospace", "➶", "#9D6BFF", "May 15, 2025", "46%", "9 / 20", "Miss", false)
    ];

    [RelayCommand]
    private void SelectFilter(StatisticsFilterViewModel? filter)
    {
        if (filter is null)
        {
            return;
        }

        foreach (StatisticsFilterViewModel candidate in Filters)
        {
            candidate.IsSelected = ReferenceEquals(candidate, filter);
        }
    }
}

public sealed partial class StatisticsFilterViewModel(
    string title,
    string glyph,
    bool isSelected) : ObservableObject
{
    public string Title { get; } = title;

    public string Glyph { get; } = glyph;

    [ObservableProperty]
    public partial bool IsSelected { get; set; } = isSelected;
}

public sealed record StatisticMetricViewModel(
    int Column,
    string Glyph,
    string Title,
    string Value,
    string Caption,
    string Accent,
    string Stroke);

public sealed record BreakdownLegendViewModel(
    string Label,
    string Percent,
    string Count,
    string Accent);

public sealed record RecentPerformanceViewModel(
    string Name,
    string Category,
    string Glyph,
    string Accent,
    string CompletedOn,
    string HitRate,
    string Trials,
    string Result,
    bool IsHit)
{
    public string ResultAccent => IsHit ? "#52D7A7" : "#FF7084";
}
