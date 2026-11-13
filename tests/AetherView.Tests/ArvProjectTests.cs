using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Domain.Results;
using AetherView.App.Services.Feedback;
using AetherView.App.Services.Randomization;

namespace AetherView.Tests;

public sealed class ArvProjectTests
{
    [Fact]
    public void StartTrials_FromDraft_CannotSkipProtocolLock()
    {
        DateTimeOffset now = new(2026, 7, 26, 12, 0, 0, TimeSpan.Zero);
        ArvProject project = TestProjectFactory.CreateDraft(now.AddHours(2));

        DomainResult result = project.StartTrials(now);

        Assert.False(result.IsSuccess);
        Assert.Equal(DomainError.InvalidProjectStatus, result.Error);
        Assert.Equal(ArvProjectStatus.Draft, project.Status);
    }

    [Fact]
    public void Cancel_FromDraft_IsAllowedAndAudited()
    {
        DateTimeOffset now = new(2026, 7, 26, 12, 0, 0, TimeSpan.Zero);
        ArvProject project = TestProjectFactory.CreateDraft(now.AddHours(2));

        DomainResult result = project.Cancel(now);

        Assert.True(result.IsSuccess);
        Assert.Equal(ArvProjectStatus.Cancelled, project.Status);
        Assert.Equal(AuditEventType.ProjectCreated, project.AuditEvents[0].Type);
        Assert.Equal(AuditEventType.ProjectCancelled, project.AuditEvents[^1].Type);
    }

    [Fact]
    public void Cancel_FromAwaitingFeedback_IsRejected()
    {
        DateTimeOffset now = new(2026, 7, 26, 12, 0, 0, TimeSpan.Zero);
        ArvProject project = TestProjectFactory.CreateAwaitingFeedback(
            new TestClock(now),
            now.AddHours(1),
            out _);

        DomainResult result = project.Cancel(now);

        Assert.False(result.IsSuccess);
        Assert.Equal(DomainError.CancellationNotAllowed, result.Error);
        Assert.Equal(ArvProjectStatus.AwaitingFeedback, project.Status);
    }

    [Fact]
    public void Cancel_FromAwaitingEvent_IsAllowed()
    {
        DateTimeOffset now = new(2026, 7, 26, 12, 0, 0, TimeSpan.Zero);
        ArvProject project = CreateAwaitingEventProject(now);

        DomainResult result = project.Cancel(now);

        Assert.True(result.IsSuccess);
        Assert.Equal(ArvProjectStatus.Cancelled, project.Status);
        Assert.Equal(AuditEventType.ProjectCancelled, project.AuditEvents[^1].Type);
    }

    [Fact]
    public void Invalidate_FromAwaitingEvent_IsAllowed()
    {
        DateTimeOffset now = new(2026, 7, 26, 12, 0, 0, TimeSpan.Zero);
        ArvProject project = CreateAwaitingEventProject(now);

        DomainResult result = project.Invalidate(now);

        Assert.True(result.IsSuccess);
        Assert.Equal(ArvProjectStatus.Invalidated, project.Status);
        Assert.Equal(AuditEventType.ProjectInvalidated, project.AuditEvents[^1].Type);
    }

    [Fact]
    public void Invalidate_DuringTrials_IsAllowed()
    {
        DateTimeOffset now = new(2026, 7, 26, 12, 0, 0, TimeSpan.Zero);
        ArvProject project = TestProjectFactory.CreateDraft(now.AddHours(2));
        LockAndStartTrials(project, now);

        DomainResult result = project.Invalidate(now.AddMinutes(1));

        Assert.True(result.IsSuccess);
        Assert.Equal(ArvProjectStatus.Invalidated, project.Status);
        Assert.Equal(AuditEventType.ProjectInvalidated, project.AuditEvents[^1].Type);
    }

    [Fact]
    public void Invalidate_FromAwaitingFeedback_IsRejected()
    {
        DateTimeOffset now = new(2026, 7, 26, 12, 0, 0, TimeSpan.Zero);
        ArvProject project = TestProjectFactory.CreateAwaitingFeedback(
            new TestClock(now.AddHours(2)),
            now.AddHours(1),
            out _);

        DomainResult result = project.Invalidate(now.AddHours(2));

        Assert.False(result.IsSuccess);
        Assert.Equal(DomainError.InvalidationNotAllowed, result.Error);
        Assert.Equal(ArvProjectStatus.AwaitingFeedback, project.Status);
    }

    [Fact]
    public void Transition_WithEarlierTimestamp_IsRejectedWithoutChangingStateOrAudit()
    {
        DateTimeOffset createdAt = new(2026, 7, 26, 12, 0, 0, TimeSpan.Zero);
        ArvProject project = TestProjectFactory.CreateDraft(createdAt.AddHours(2));
        LockAndStartTrials(project, createdAt);
        int auditCount = project.AuditEvents.Count;

        DomainResult result = project.CompleteTrials(createdAt.AddTicks(-1));

        Assert.False(result.IsSuccess);
        Assert.Equal(DomainError.NonMonotonicTimestamp, result.Error);
        Assert.Equal(ArvProjectStatus.TrialsInProgress, project.Status);
        Assert.Equal(createdAt, project.UpdatedAt);
        Assert.Equal(auditCount, project.AuditEvents.Count);
    }

    [Fact]
    public void RecordPrediction_WithEarlierTimestamp_DoesNotStorePrediction()
    {
        DateTimeOffset now = new(2026, 7, 26, 12, 0, 0, TimeSpan.Zero);
        ArvProject project = TestProjectFactory.CreateDraft(now.AddHours(2));
        LockAndStartTrials(project, now);
        Assert.True(project.CompleteTrials(now).IsSuccess);
        Assert.True(project.StartJudging(now).IsSuccess);
        PredictionResult prediction = new(
            Guid.NewGuid(),
            project.Id,
            2m,
            1m,
            PredictionDecision.OutcomeA,
            1m,
            project.ScoringAlgorithmVersion,
            now);

        DomainResult result = project.RecordPrediction(prediction, now.AddTicks(-1));

        Assert.False(result.IsSuccess);
        Assert.Equal(DomainError.NonMonotonicTimestamp, result.Error);
        Assert.Null(project.PredictionResult);
        Assert.Equal(ArvProjectStatus.JudgingInProgress, project.Status);
    }

    [Fact]
    public void Lifecycle_HappyPath_RecordsEachTransitionInOrder()
    {
        DateTimeOffset now = new(2026, 7, 26, 12, 0, 0, TimeSpan.Zero);
        ArvProject project = TestProjectFactory.CreateDraft(now.AddHours(2));
        LockAndStartTrials(project, now);
        Assert.True(project.CompleteTrials(now).IsSuccess);
        Assert.True(project.StartJudging(now).IsSuccess);
        PredictionResult prediction = new(
            Guid.NewGuid(),
            project.Id,
            3m,
            1m,
            PredictionDecision.OutcomeA,
            2m,
            project.ScoringAlgorithmVersion,
            now);

        Assert.True(project.RecordPrediction(prediction, now).IsSuccess);
        Assert.True(project.MarkAwaitingEvent(now).IsSuccess);
        Assert.True(project.MarkAwaitingFeedback(now).IsSuccess);

        TestClock clock = new(now.AddHours(4));
        FeedbackRevealService feedbackService = new(clock);
        DomainResult<FeedbackResult> revealResult = feedbackService.Reveal(
            project,
            ActualOutcome.OutcomeA);

        Assert.True(revealResult.IsSuccess);
        Assert.True(project.Complete(now.AddHours(4)).IsSuccess);
        Assert.Equal(ArvProjectStatus.Completed, project.Status);
        Assert.Equal(
            [
                AuditEventType.ProjectCreated,
                AuditEventType.ProtocolLocked,
                AuditEventType.TrialsStarted,
                AuditEventType.TrialsCompleted,
                AuditEventType.JudgingStarted,
                AuditEventType.PredictionCalculated,
                AuditEventType.AwaitingEvent,
                AuditEventType.AwaitingFeedback,
                AuditEventType.FeedbackRevealed,
                AuditEventType.ProjectCompleted
            ],
            project.AuditEvents.Select(auditEvent => auditEvent.Type));
    }

    private static ArvProject CreateAwaitingEventProject(DateTimeOffset now)
    {
        ArvProject project = TestProjectFactory.CreateDraft(now.AddHours(2));
        LockAndStartTrials(project, now);
        Assert.True(project.CompleteTrials(now).IsSuccess);
        Assert.True(project.StartJudging(now).IsSuccess);
        PredictionResult prediction = new(
            Guid.NewGuid(),
            project.Id,
            2m,
            1m,
            PredictionDecision.OutcomeA,
            1m,
            project.ScoringAlgorithmVersion,
            now);
        Assert.True(project.RecordPrediction(prediction, now).IsSuccess);
        Assert.True(project.MarkAwaitingEvent(now).IsSuccess);
        return project;
    }

    private static void LockAndStartTrials(ArvProject project, DateTimeOffset now)
    {
        TestClock clock = new(now);
        BlindAssignmentService assignmentService = new(clock);
        DomainResult<BlindAssignment> assignmentResult = assignmentService.Create(
            project.Id,
            TestProjectFactory.CreateImage(ImageTemperature.Warm, now),
            TestProjectFactory.CreateImage(ImageTemperature.Cold, now));
        BlindAssignment assignment = Assert.IsType<BlindAssignment>(assignmentResult.Value);

        Assert.True(project.LockProtocol(assignment, now).IsSuccess);
        Assert.True(project.StartTrials(now).IsSuccess);
    }
}
