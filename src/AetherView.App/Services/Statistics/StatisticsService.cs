using AetherView.App.Data.Repositories;
using AetherView.App.Domain;
using AetherView.App.Domain.Enums;

namespace AetherView.App.Services.Statistics;

public enum ProjectOutcomeKind
{
    Hit,
    Miss,
    NoPrediction
}

/// <summary>One finished project with its revealed feedback; carries no image assignment data.</summary>
public sealed record ProjectOutcomeRecord(
    Guid ProjectId,
    string Name,
    string? EventType,
    int PlannedTrialCount,
    DateTimeOffset RevealedAt,
    PredictionDecision Decision,
    bool? WasPredictionCorrect,
    decimal SignalDifference)
{
    public string EventTypeLabel => StatisticsCalculator.LabelFor(EventType);

    /// <summary>Null for invalid sessions, which are excluded from every statistic.</summary>
    public ProjectOutcomeKind? Kind => Decision switch
    {
        PredictionDecision.NoPrediction => ProjectOutcomeKind.NoPrediction,
        PredictionDecision.OutcomeA or PredictionDecision.OutcomeB when WasPredictionCorrect == true
            => ProjectOutcomeKind.Hit,
        PredictionDecision.OutcomeA or PredictionDecision.OutcomeB when WasPredictionCorrect == false
            => ProjectOutcomeKind.Miss,
        _ => null
    };
}

public sealed record TrialCountBucket(string Label, int Projects);

public sealed record StatisticsSnapshot(
    int CompletedProjects,
    int Hits,
    int Misses,
    int NoPredictions,
    int PendingFeedback,
    double? HitRate,
    double? NoPredictionRate,
    double? AverageSignal,
    IReadOnlyList<string> EventTypes,
    IReadOnlyList<double> HitRateTrend,
    IReadOnlyList<TrialCountBucket> TrialBuckets,
    IReadOnlyList<ProjectOutcomeRecord> Recent,
    int TotalPlannedTrials)
{
    public int PredictedProjects => Hits + Misses;

    public static StatisticsSnapshot Empty { get; } = new(
        0, 0, 0, 0, 0, null, null, null, [], [], StatisticsCalculator.EmptyBuckets(), [], 0);
}

public static class StatisticsCalculator
{
    public const string OtherLabel = "Other";

    private static readonly (string Label, int Min, int Max)[] Buckets =
    [
        ("1–5", ProtocolDefaults.MinimumTrialCount, 5),
        ("6–10", 6, 10),
        ("11–15", 11, ProtocolDefaults.MaximumTrialCount),
        // Projects created before the 1–15 limit may have up to 30 planned trials.
        ("16+", ProtocolDefaults.MaximumTrialCount + 1, int.MaxValue)
    ];

    public static string LabelFor(string? eventType)
        => string.IsNullOrWhiteSpace(eventType) ? OtherLabel : eventType.Trim();

    public static IReadOnlyList<TrialCountBucket> EmptyBuckets()
        => Buckets.Select(bucket => new TrialCountBucket(bucket.Label, 0)).ToArray();

    /// <summary>
    /// Hit rate counts only projects that made a prediction; "no prediction" is reported separately
    /// and never counts as a miss. Invalid sessions are excluded; the repository skips cancelled projects.
    /// </summary>
    public static StatisticsSnapshot Calculate(
        IEnumerable<ProjectOutcomeRecord> allRecords,
        int pendingFeedback,
        string? eventTypeFilter = null,
        int trendPoints = 25,
        int recentCount = 5)
    {
        ArgumentNullException.ThrowIfNull(allRecords);

        List<ProjectOutcomeRecord> counted = allRecords.Where(record => record.Kind is not null).ToList();
        string[] eventTypes = counted
            .Select(record => record.EventTypeLabel)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        List<ProjectOutcomeRecord> scoped = string.IsNullOrWhiteSpace(eventTypeFilter)
            ? counted
            : counted.Where(record => string.Equals(
                record.EventTypeLabel,
                eventTypeFilter,
                StringComparison.OrdinalIgnoreCase)).ToList();

        int hits = scoped.Count(record => record.Kind == ProjectOutcomeKind.Hit);
        int misses = scoped.Count(record => record.Kind == ProjectOutcomeKind.Miss);
        int noPredictions = scoped.Count(record => record.Kind == ProjectOutcomeKind.NoPrediction);
        int predicted = hits + misses;

        double[] signals = scoped
            .Where(record => record.Kind is ProjectOutcomeKind.Hit or ProjectOutcomeKind.Miss)
            .Select(record => (double)record.SignalDifference)
            .ToArray();

        return new StatisticsSnapshot(
            scoped.Count,
            hits,
            misses,
            noPredictions,
            pendingFeedback,
            predicted == 0 ? null : (double)hits / predicted,
            scoped.Count == 0 ? null : (double)noPredictions / scoped.Count,
            signals.Length == 0 ? null : signals.Average(),
            eventTypes,
            BuildTrend(scoped, trendPoints),
            BuildBuckets(scoped),
            scoped.OrderByDescending(record => record.RevealedAt).Take(recentCount).ToArray(),
            scoped.Sum(record => record.PlannedTrialCount));
    }

    private static double[] BuildTrend(List<ProjectOutcomeRecord> scoped, int points)
    {
        int predicted = 0;
        int hits = 0;
        List<double> trend = [];

        foreach (ProjectOutcomeRecord record in scoped.OrderBy(record => record.RevealedAt))
        {
            if (record.Kind is not (ProjectOutcomeKind.Hit or ProjectOutcomeKind.Miss))
            {
                continue;
            }

            predicted++;
            hits += record.Kind == ProjectOutcomeKind.Hit ? 1 : 0;
            trend.Add((double)hits / predicted);
        }

        return trend.TakeLast(points).ToArray();
    }

    private static TrialCountBucket[] BuildBuckets(List<ProjectOutcomeRecord> scoped)
    {
        return Buckets
            .Select(bucket => new TrialCountBucket(
                bucket.Label,
                scoped.Count(record => record.PlannedTrialCount >= bucket.Min
                    && record.PlannedTrialCount <= bucket.Max)))
            .ToArray();
    }
}

public interface IStatisticsService
{
    /// <param name="eventTypeFilter">Null or empty for all event types.</param>
    Task<StatisticsSnapshot> GetAsync(string? eventTypeFilter, CancellationToken cancellationToken);
}

public sealed class StatisticsService(IStatisticsRepository repository) : IStatisticsService
{
    public async Task<StatisticsSnapshot> GetAsync(string? eventTypeFilter, CancellationToken cancellationToken)
    {
        IReadOnlyList<ProjectOutcomeRecord> records = await repository
            .GetFinishedAsync(cancellationToken)
            .ConfigureAwait(false);
        int pending = await repository.CountAwaitingFeedbackAsync(cancellationToken).ConfigureAwait(false);

        return StatisticsCalculator.Calculate(records, pending, eventTypeFilter);
    }
}
