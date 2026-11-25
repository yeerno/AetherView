using AetherView.App.Data.Repositories;
using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Results;
using AetherView.App.Features.Settings;
using AetherView.App.Services.Images;
using AetherView.App.Services.Notifications;
using AetherView.App.Services.Settings;

namespace AetherView.Tests;

public sealed class ReminderTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    private sealed class FakeRepository(params ArvProject[] projects) : IFeedbackRepository
    {
        public Task<ArvProject?> FindPendingAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(projects.FirstOrDefault());

        public Task<ArvProject?> GetAsync(Guid projectId, CancellationToken cancellationToken = default)
            => Task.FromResult(projects.FirstOrDefault(project => project.Id == projectId));

        public Task<IReadOnlyList<ArvProject>> GetAwaitingAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<ArvProject>>(projects);

        public Task<string?> GetImageStorageKeyAsync(Guid imageId, CancellationToken cancellationToken = default)
            => Task.FromResult<string?>(null);

        public Task<DomainResult> UpdateAsync(
            Guid projectId,
            Func<ArvProject, DomainResult> change,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class FakeScheduler : IReminderScheduler
    {
        public ReminderScheduleResult Result { get; set; } = ReminderScheduleResult.Scheduled;

        public List<(Guid ProjectId, string Title, string Body, DateTimeOffset At)> Scheduled { get; } = [];

        public List<Guid> Cancelled { get; } = [];

        public Task<ReminderScheduleResult> ScheduleAsync(
            Guid projectId,
            string title,
            string body,
            DateTimeOffset at,
            CancellationToken cancellationToken)
        {
            Scheduled.Add((projectId, title, body, at));

            return Task.FromResult(Result);
        }

        public Task CancelAsync(Guid projectId, CancellationToken cancellationToken)
        {
            Cancelled.Add(projectId);

            return Task.CompletedTask;
        }
    }

    private sealed class FakeImageLibrary(ImageLibrarySummary summary) : IImageLibrary
    {
        public Task EnsureBundledImagesAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IReadOnlyList<ImageAsset>> GetUsableImagesAsync(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<ImageAsset>>([]);

        public Task<ImageLibrarySummary> GetSummaryAsync(CancellationToken cancellationToken)
            => Task.FromResult(summary);

        public Task<bool> SetEnabledAsync(Guid imageId, bool isEnabled, CancellationToken cancellationToken)
            => Task.FromResult(true);
    }

    private static (ReminderService Service, FakeScheduler Scheduler, InMemoryAppSettings Settings, ArvProject Project)
        Create(TimeSpan feedbackIn)
    {
        TestClock clock = new(Now.Add(feedbackIn));
        ArvProject project = TestProjectFactory.CreateAwaitingFeedback(clock, Now.Add(feedbackIn), out _);
        clock.UtcNow = Now;
        FakeScheduler scheduler = new();
        InMemoryAppSettings settings = new();

        return (new ReminderService(new FakeRepository(project), scheduler, settings, clock), scheduler, settings, project);
    }

    [Fact]
    public async Task Schedule_UsesFeedbackTimeAndRevealsNothingAboutTheAssignment()
    {
        var (service, scheduler, _, project) = Create(TimeSpan.FromHours(3));

        ReminderOutcome outcome = await service.ScheduleForProjectAsync(project.Id, CancellationToken.None);

        Assert.Equal(ReminderOutcome.Scheduled, outcome);
        var scheduled = Assert.Single(scheduler.Scheduled);
        Assert.Equal(project.FeedbackAvailableAt, scheduled.At);
        Assert.Contains(project.Id, scheduler.Cancelled);
        Assert.DoesNotContain("warm", scheduled.Title + scheduled.Body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("cold", scheduled.Title + scheduled.Body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Schedule_IsSkippedWhenDisabledButStaleReminderIsCleared()
    {
        var (service, scheduler, settings, project) = Create(TimeSpan.FromHours(3));
        settings.NotificationsEnabled = false;

        ReminderOutcome outcome = await service.ScheduleForProjectAsync(project.Id, CancellationToken.None);

        Assert.Equal(ReminderOutcome.DisabledInSettings, outcome);
        Assert.Empty(scheduler.Scheduled);
        Assert.Contains(project.Id, scheduler.Cancelled);
    }

    [Fact]
    public async Task Schedule_IsSkippedWhenFeedbackIsAlreadyAvailable()
    {
        var (service, scheduler, _, project) = Create(TimeSpan.FromMinutes(-1));

        ReminderOutcome outcome = await service.ScheduleForProjectAsync(project.Id, CancellationToken.None);

        Assert.Equal(ReminderOutcome.AlreadyAvailable, outcome);
        Assert.Empty(scheduler.Scheduled);
    }

    [Theory]
    [InlineData(ReminderScheduleResult.PermissionDenied, ReminderOutcome.PermissionDenied)]
    [InlineData(ReminderScheduleResult.Unavailable, ReminderOutcome.Unavailable)]
    public async Task Schedule_ReportsSchedulerFailuresWithoutThrowing(
        ReminderScheduleResult result,
        ReminderOutcome expected)
    {
        var (service, scheduler, _, project) = Create(TimeSpan.FromHours(3));
        scheduler.Result = result;

        Assert.Equal(expected, await service.ScheduleForProjectAsync(project.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Schedule_UnknownProjectIsReported()
    {
        var (service, _, _, _) = Create(TimeSpan.FromHours(3));

        Assert.Equal(
            ReminderOutcome.ProjectNotFound,
            await service.ScheduleForProjectAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task Synchronize_SchedulesEveryWaitingProjectAndCancelFindsIt()
    {
        var (service, scheduler, _, project) = Create(TimeSpan.FromHours(3));

        await service.SynchronizeAsync(CancellationToken.None);
        scheduler.Cancelled.Clear();
        await service.CancelForProjectAsync(project.Id, CancellationToken.None);

        Assert.Single(scheduler.Scheduled);
        Assert.Equal([project.Id], scheduler.Cancelled);
    }

    [Fact]
    public async Task Snooze_SchedulesAfterTheDelayEvenWhenFeedbackIsAlreadyAvailable()
    {
        var (service, scheduler, _, project) = Create(TimeSpan.FromMinutes(-5));

        ReminderOutcome outcome = await service.SnoozeAsync(project.Id, TimeSpan.FromHours(1), CancellationToken.None);

        Assert.Equal(ReminderOutcome.Scheduled, outcome);
        Assert.Equal(Now.AddHours(1), Assert.Single(scheduler.Scheduled).At);
    }

    [Fact]
    public async Task Snooze_RespectsTheNotificationsSetting()
    {
        var (service, scheduler, settings, project) = Create(TimeSpan.FromMinutes(-5));
        settings.NotificationsEnabled = false;

        Assert.Equal(
            ReminderOutcome.DisabledInSettings,
            await service.SnoozeAsync(project.Id, TimeSpan.FromHours(1), CancellationToken.None));
        Assert.Empty(scheduler.Scheduled);
    }
    [Fact]
    public void Payload_RoundTripsOnlyTheProjectId()
    {
        Guid id = Guid.NewGuid();

        string payload = ReminderPayload.Create(id);

        Assert.True(ReminderPayload.TryParse(payload, out Guid parsed));
        Assert.Equal(id, parsed);
        Assert.Equal($"feedback:{id:D}", payload);
        Assert.True(ReminderPayload.NotificationId(id) > 0);
        Assert.Equal(ReminderPayload.NotificationId(id), ReminderPayload.NotificationId(id));
    }

    [Theory]
    [InlineData("")]
    [InlineData("feedback:not-a-guid")]
    [InlineData("other:00000000-0000-0000-0000-000000000001")]
    [InlineData("feedback:00000000-0000-0000-0000-000000000000")]
    public void Payload_RejectsInvalidValues(string? payload)
    {
        Assert.False(ReminderPayload.TryParse(payload, out _));
        Assert.False(ReminderPayload.TryParse(null, out _));
    }

    [Fact]
    public async Task SettingsViewModel_PersistsToggleAndResynchronizes()
    {
        var (service, scheduler, settings, _) = Create(TimeSpan.FromHours(3));
        SettingsViewModel viewModel = new(
            settings,
            service,
            new FakeImageLibrary(new ImageLibrarySummary(4, 4, 0, 0)));

        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.True(viewModel.NotificationsEnabled);
        Assert.Empty(scheduler.Scheduled);

        viewModel.NotificationsEnabled = false;
        await Task.Delay(100);

        Assert.False(settings.NotificationsEnabled);
        Assert.NotEmpty(scheduler.Cancelled);
        Assert.Empty(scheduler.Scheduled);
        Assert.Contains("8", viewModel.ImageLibraryStatus);
    }
}
