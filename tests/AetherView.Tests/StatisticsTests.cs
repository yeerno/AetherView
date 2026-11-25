using AetherView.App.Domain.Enums;
using AetherView.App.Features.Statistics;
using AetherView.App.Services.Projects;
using AetherView.App.Services.Statistics;

namespace AetherView.Tests;

public sealed class StatisticsTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    private static ProjectOutcomeRecord Record(
        PredictionDecision decision,
        bool? correct,
        int day,
        string? eventType = null,
        int trials = 10,
        decimal signal = 0.4m)
        => new(Guid.NewGuid(), $"Project {day}", eventType, trials, Now.AddDays(day), decision, correct, signal);

    private static ProjectOutcomeRecord Hit(int day, string? type = null, int trials = 10)
        => Record(PredictionDecision.OutcomeA, true, day, type, trials);

    private static ProjectOutcomeRecord Miss(int day, string? type = null, int trials = 10)
        => Record(PredictionDecision.OutcomeB, false, day, type, trials);

    private static ProjectOutcomeRecord NoPrediction(int day, string? type = null)
        => Record(PredictionDecision.NoPrediction, null, day, type, 10, 0m);

    private sealed class FakeStatisticsService(StatisticsSnapshot snapshot) : IStatisticsService
    {
        public List<string?> Filters { get; } = [];

        public Task<StatisticsSnapshot> GetAsync(string? eventTypeFilter, CancellationToken cancellationToken)
        {
            Filters.Add(eventTypeFilter);

            return Task.FromResult(snapshot);
        }
    }

    [Fact]
    public void Calculate_WithoutData_ReturnsNullRatesInsteadOfDividingByZero()
    {
        StatisticsSnapshot snapshot = StatisticsCalculator.Calculate([], 3);

        Assert.Equal(0, snapshot.CompletedProjects);
        Assert.Equal(3, snapshot.PendingFeedback);
        Assert.Null(snapshot.HitRate);
        Assert.Null(snapshot.NoPredictionRate);
        Assert.Null(snapshot.AverageSignal);
        Assert.Empty(snapshot.HitRateTrend);
        Assert.All(snapshot.TrialBuckets, bucket => Assert.Equal(0, bucket.Projects));
    }

    [Fact]
    public void Calculate_HitRateIgnoresNoPredictionAndInvalidSessions()
    {
        ProjectOutcomeRecord[] records =
        [
            Hit(1), Hit(2), Miss(3), NoPrediction(4), NoPrediction(5),
            Record(PredictionDecision.InvalidSession, null, 6)
        ];

        StatisticsSnapshot snapshot = StatisticsCalculator.Calculate(records, 0);

        Assert.Equal(5, snapshot.CompletedProjects);
        Assert.Equal(2, snapshot.Hits);
        Assert.Equal(1, snapshot.Misses);
        Assert.Equal(2, snapshot.NoPredictions);
        Assert.Equal(2d / 3d, snapshot.HitRate!.Value, 6);
        Assert.Equal(2d / 5d, snapshot.NoPredictionRate!.Value, 6);
        Assert.Equal(0.4, snapshot.AverageSignal!.Value, 6);
    }

    [Fact]
    public void Calculate_AllNoPrediction_HasNoHitRate()
    {
        StatisticsSnapshot snapshot = StatisticsCalculator.Calculate([NoPrediction(1), NoPrediction(2)], 0);

        Assert.Null(snapshot.HitRate);
        Assert.Equal(1d, snapshot.NoPredictionRate);
        Assert.Empty(snapshot.HitRateTrend);
    }

    [Fact]
    public void Calculate_FiltersByEventTypeAndKeepsAllTypesAvailable()
    {
        ProjectOutcomeRecord[] records =
        [
            Hit(1, "Sports"), Miss(2, "Sports"), Hit(3, "Finance / Markets"), Hit(4, null), Hit(5, " ")
        ];

        StatisticsSnapshot sports = StatisticsCalculator.Calculate(records, 0, "sports");
        StatisticsSnapshot other = StatisticsCalculator.Calculate(records, 0, "Other");

        Assert.Equal(2, sports.CompletedProjects);
        Assert.Equal(0.5, sports.HitRate);
        Assert.Equal(2, other.CompletedProjects);
        Assert.Equal(["Finance / Markets", "Other", "Sports"], sports.EventTypes);
    }

    [Fact]
    public void Calculate_TrendIsCumulativeInChronologicalOrder()
    {
        StatisticsSnapshot snapshot = StatisticsCalculator.Calculate(
            [Miss(3), Hit(1), NoPrediction(2), Hit(4)],
            0);

        Assert.Equal([1d, 0.5, 2d / 3d], snapshot.HitRateTrend);
    }

    [Fact]
    public void Calculate_GroupsByTrialCountAndReturnsNewestRecentFirst()
    {
        ProjectOutcomeRecord[] records =
        [
            Hit(1, trials: 5), Hit(2, trials: 10), Miss(3, trials: 11), Hit(4, trials: 20),
            Hit(5, trials: 30), Hit(6, trials: 30), Hit(7, trials: 25)
        ];

        StatisticsSnapshot snapshot = StatisticsCalculator.Calculate(records, 0, recentCount: 3);

        Assert.Equal([2, 1, 1, 1, 2], snapshot.TrialBuckets.Select(bucket => bucket.Projects));
        Assert.Equal(["Project 7", "Project 6", "Project 5"], snapshot.Recent.Select(record => record.Name));
        Assert.Equal(5 + 10 + 11 + 20 + 30 + 30 + 25, snapshot.TotalPlannedTrials);
    }

    [Fact]
    public async Task ViewModel_ShowsRealValuesAndReloadsForSelectedFilter()
    {
        StatisticsSnapshot snapshot = StatisticsCalculator.Calculate(
            [Hit(1, "Sports"), Miss(2, "Sports"), NoPrediction(3, "Other")],
            2);
        FakeStatisticsService service = new(snapshot);
        StatisticsViewModel viewModel = new(service);

        Assert.True(viewModel.HasNoData);
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasData);
        Assert.True(viewModel.HasTrend);
        Assert.Equal("3", viewModel.CompletedTotal);
        Assert.Equal("2 awaiting feedback", viewModel.Metrics[0].Caption);
        Assert.Equal(["All", "Other", "Sports"], viewModel.Filters.Select(filter => filter.Title));
        Assert.Equal([1d, 1d, 1d], viewModel.BreakdownSegments.Select(segment => segment.Value));
        Assert.Equal(3, viewModel.RecentPerformance.Count);

        await viewModel.SelectFilterCommand.ExecuteAsync(viewModel.Filters[2]);

        Assert.Equal([null, "Sports"], service.Filters);
        Assert.True(viewModel.Filters[2].IsSelected);
        Assert.False(viewModel.Filters[0].IsSelected);
    }

    [Fact]
    public async Task ProjectCreation_PersistsEventType()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        ProjectCreationService service = new(database.Projects, new TestClock(Now));

        ProjectCreationResult result = await service.CreateDraftAsync(
            new ProjectDraft("Event", "Who wins?", "Alpha", "Beta", Now.AddDays(1), Now.AddDays(2), 5, "  Sports "),
            CancellationToken.None);

        Assert.Equal("Sports", (await database.Projects.GetByIdAsync(result.ProjectId!.Value))!.EventType);
    }
}
