using System.Globalization;
using AetherView.App.Services.Statistics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Statistics;

public sealed partial class StatisticsViewModel(IStatisticsService statisticsService) : ObservableObject
{
    private const string HitColor = "#2FBF8F";
    private const string MissColor = "#E0505F";
    private const string NeutralColor = "#4F5FE8";
    private const string AllFilter = "All";

    private string? activeFilter;

    [ObservableProperty]
    public partial IReadOnlyList<StatisticMetricViewModel> Metrics { get; set; } = BuildMetrics(StatisticsSnapshot.Empty);

    [ObservableProperty]
    public partial IReadOnlyList<StatisticsFilterViewModel> Filters { get; set; } = [new(AllFilter, "◇", true)];

    [ObservableProperty]
    public partial IReadOnlyList<double> HitRateTrend { get; set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<BarChartItem> TrialCountBars { get; set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<ChartSegment> BreakdownSegments { get; set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<BreakdownLegendViewModel> BreakdownLegend { get; set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<RecentPerformanceViewModel> RecentPerformance { get; set; } = [];

    [ObservableProperty]
    public partial string CompletedTotal { get; set; } = "0";

    [ObservableProperty]
    public partial string TotalTrials { get; set; } = "0";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoData))]
    public partial bool HasData { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoTrend))]
    public partial bool HasTrend { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; set; }

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    public bool HasNoData => !HasData;

    public bool HasNoTrend => !HasTrend;

    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            StatisticsSnapshot snapshot = await statisticsService.GetAsync(activeFilter, cancellationToken);
            Apply(snapshot);
            ErrorMessage = null;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception)
        {
            ErrorMessage = "Nie udało się wczytać statystyk. Dane nie zostały zmienione.";
        }
    }

    [RelayCommand]
    private async Task SelectFilterAsync(StatisticsFilterViewModel? filter, CancellationToken cancellationToken)
    {
        if (filter is null)
        {
            return;
        }

        activeFilter = filter.Title == AllFilter ? null : filter.Title;
        await LoadAsync(cancellationToken);
    }

    private void Apply(StatisticsSnapshot snapshot)
    {
        Metrics = BuildMetrics(snapshot);
        HasData = snapshot.CompletedProjects > 0;
        HasTrend = snapshot.HitRateTrend.Count >= 2;
        HitRateTrend = snapshot.HitRateTrend;
        CompletedTotal = snapshot.CompletedProjects.ToString(CultureInfo.CurrentCulture);
        TotalTrials = snapshot.TotalPlannedTrials.ToString(CultureInfo.CurrentCulture);

        Filters =
        [
            new StatisticsFilterViewModel(AllFilter, "◇", activeFilter is null),
            .. snapshot.EventTypes.Select(type => new StatisticsFilterViewModel(
                type,
                "◈",
                string.Equals(type, activeFilter, StringComparison.OrdinalIgnoreCase)))
        ];

        TrialCountBars = snapshot.TrialBuckets
            .Select(bucket => new BarChartItem(
                bucket.Label,
                bucket.Projects,
                FormatPercent(Share(bucket.Projects, snapshot.CompletedProjects))))
            .ToArray();

        BreakdownSegments =
        [
            new("Hit", snapshot.Hits, HitColor),
            new("Miss", snapshot.Misses, MissColor),
            new("No Prediction", snapshot.NoPredictions, NeutralColor)
        ];

        BreakdownLegend =
        [
            new("Hit", FormatPercent(Share(snapshot.Hits, snapshot.CompletedProjects)), snapshot.Hits.ToString(CultureInfo.CurrentCulture), HitColor),
            new("Miss", FormatPercent(Share(snapshot.Misses, snapshot.CompletedProjects)), snapshot.Misses.ToString(CultureInfo.CurrentCulture), MissColor),
            new("No Prediction", FormatPercent(Share(snapshot.NoPredictions, snapshot.CompletedProjects)), snapshot.NoPredictions.ToString(CultureInfo.CurrentCulture), NeutralColor)
        ];

        RecentPerformance = snapshot.Recent.Select(ToRecentItem).ToArray();
    }

    private static RecentPerformanceViewModel ToRecentItem(ProjectOutcomeRecord record)
    {
        (string result, string accent) = record.Kind switch
        {
            ProjectOutcomeKind.Hit => ("Hit", "#52D7A7"),
            ProjectOutcomeKind.Miss => ("Miss", "#FF7084"),
            _ => ("No Prediction", "#8F9BB8")
        };

        return new RecentPerformanceViewModel(
            record.Name,
            record.EventTypeLabel,
            "◎",
            accent,
            record.RevealedAt.ToLocalTime().ToString("MMM d, yyyy", CultureInfo.CurrentCulture),
            record.Kind == ProjectOutcomeKind.NoPrediction ? "—" : FormatPercent((double)record.SignalDifference),
            record.PlannedTrialCount.ToString(CultureInfo.CurrentCulture),
            result,
            record.Kind == ProjectOutcomeKind.Hit,
            accent);
    }

    private static IReadOnlyList<StatisticMetricViewModel> BuildMetrics(StatisticsSnapshot snapshot) =>
    [
        new(0, "✓", "Completed Projects", snapshot.CompletedProjects.ToString(CultureInfo.CurrentCulture), $"{snapshot.PendingFeedback} awaiting feedback", "#5AA8FF", "#16497F"),
        new(1, "◎", "Hit Rate", FormatPercent(snapshot.HitRate), snapshot.PredictedProjects == 0 ? "No predictions yet" : $"{snapshot.Hits} of {snapshot.PredictedProjects} predictions", "#39D8FF", "#176177"),
        new(2, "▭", "No Prediction", FormatPercent(snapshot.NoPredictionRate), snapshot.NoPredictions == 1 ? "1 project" : $"{snapshot.NoPredictions} projects", "#B69BFF", "#4B3C91"),
        new(3, "⌁", "Avg. Signal", FormatPercent(snapshot.AverageSignal), "Across predictions", "#7EA6FF", "#2A3F7E")
    ];

    private static double? Share(int count, int total) => total == 0 ? null : (double)count / total;

    internal static string FormatPercent(double? value)
        => value is null ? "—" : value.Value.ToString("P0", CultureInfo.CurrentCulture);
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
    bool IsHit,
    string ResultAccent);
