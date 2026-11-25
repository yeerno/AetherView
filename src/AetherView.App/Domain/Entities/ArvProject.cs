using AetherView.App.Domain.Enums;
using AetherView.App.Domain.Results;

namespace AetherView.App.Domain.Entities;

public sealed class ArvProject
{
    private BlindAssignment? blindAssignment;

    private ArvProject()
    {
        Name = string.Empty;
        Question = string.Empty;
        OutcomeAName = string.Empty;
        OutcomeBName = string.Empty;
        ProtocolVersion = string.Empty;
        ScoringAlgorithmVersion = string.Empty;
    }

    public ArvProject(
        Guid id,
        string name,
        string question,
        string outcomeAName,
        string outcomeBName,
        DateTimeOffset eventStartsAt,
        DateTimeOffset feedbackAvailableAt,
        int plannedTrialCount,
        string protocolVersion,
        string scoringAlgorithmVersion,
        DateTimeOffset createdAt,
        string? eventType = null)
    {
        DomainGuard.AgainstEmpty(id, nameof(id));

        string validatedOutcomeAName = DomainGuard.RequiredText(outcomeAName, nameof(outcomeAName));
        string validatedOutcomeBName = DomainGuard.RequiredText(outcomeBName, nameof(outcomeBName));

        if (string.Equals(
            validatedOutcomeAName,
            validatedOutcomeBName,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("The two outcomes must be distinct.", nameof(outcomeBName));
        }

        if (feedbackAvailableAt <= eventStartsAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(feedbackAvailableAt),
                "Feedback must become available after the event starts.");
        }

        if (plannedTrialCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(plannedTrialCount));
        }

        Id = id;
        Name = DomainGuard.RequiredText(name, nameof(name));
        Question = DomainGuard.RequiredText(question, nameof(question));
        OutcomeAName = validatedOutcomeAName;
        OutcomeBName = validatedOutcomeBName;
        EventStartsAt = eventStartsAt;
        FeedbackAvailableAt = feedbackAvailableAt;
        PlannedTrialCount = plannedTrialCount;
        ProtocolVersion = DomainGuard.RequiredText(protocolVersion, nameof(protocolVersion));
        ScoringAlgorithmVersion = DomainGuard.RequiredText(
            scoringAlgorithmVersion,
            nameof(scoringAlgorithmVersion));
        EventType = string.IsNullOrWhiteSpace(eventType) ? null : eventType.Trim();
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
        Status = ArvProjectStatus.Draft;
        auditEvents.Add(new AuditEvent(Guid.NewGuid(), Id, AuditEventType.ProjectCreated, createdAt));
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    public string Question { get; private set; }

    public string OutcomeAName { get; private set; }

    public string OutcomeBName { get; private set; }

    public DateTimeOffset EventStartsAt { get; private set; }

    public DateTimeOffset FeedbackAvailableAt { get; private set; }

    public int PlannedTrialCount { get; private set; }

    public string? EventType { get; private set; }

    public ArvProjectStatus Status { get; private set; }

    public string ProtocolVersion { get; private set; }

    public string ScoringAlgorithmVersion { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public PredictionResult? PredictionResult { get; private set; }

    public FeedbackResult? FeedbackResult { get; private set; }

    public IReadOnlyList<AuditEvent> AuditEvents => auditEvents.AsReadOnly();

    private readonly List<AuditEvent> auditEvents = [];

    public bool HasLockedAssignment => blindAssignment is { IsLocked: true };

    internal BlindAssignment? ProtectedAssignment => blindAssignment;

    public DomainResult LockProtocol(BlindAssignment assignment, DateTimeOffset changedAt)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        if (blindAssignment is not null)
        {
            return DomainResult.Failure(DomainError.AssignmentLocked);
        }

        if (Status is not ArvProjectStatus.Draft)
        {
            return DomainResult.Failure(DomainError.InvalidProjectStatus);
        }

        if (assignment.ProjectId != Id)
        {
            return DomainResult.Failure(DomainError.AssignmentProjectMismatch);
        }

        if (!assignment.IsValidFor(Id))
        {
            return DomainResult.Failure(DomainError.InvalidAssignment);
        }

        DomainResult result = Transition(
            ArvProjectStatus.Draft,
            ArvProjectStatus.ProtocolLocked,
            changedAt,
            AuditEventType.ProtocolLocked);

        if (result.IsSuccess)
        {
            blindAssignment = assignment;
        }

        return result;
    }

    public DomainResult StartTrials(DateTimeOffset changedAt)
    {
        return Transition(
            ArvProjectStatus.ProtocolLocked,
            ArvProjectStatus.TrialsInProgress,
            changedAt,
            AuditEventType.TrialsStarted);
    }

    public DomainResult CompleteTrials(DateTimeOffset changedAt)
    {
        return Transition(
            ArvProjectStatus.TrialsInProgress,
            ArvProjectStatus.TrialsCompleted,
            changedAt,
            AuditEventType.TrialsCompleted);
    }

    public DomainResult StartJudging(DateTimeOffset changedAt)
    {
        return Transition(
            ArvProjectStatus.TrialsCompleted,
            ArvProjectStatus.JudgingInProgress,
            changedAt,
            AuditEventType.JudgingStarted);
    }

    public DomainResult RecordPrediction(
        PredictionResult predictionResult,
        DateTimeOffset changedAt)
    {
        ArgumentNullException.ThrowIfNull(predictionResult);

        if (Status is not ArvProjectStatus.JudgingInProgress)
        {
            return DomainResult.Failure(DomainError.InvalidProjectStatus);
        }

        if (predictionResult.ProjectId != Id
            || !string.Equals(
                predictionResult.AlgorithmVersion,
                ScoringAlgorithmVersion,
                StringComparison.Ordinal))
        {
            return DomainResult.Failure(DomainError.InvalidPrediction);
        }

        DomainResult transitionResult = Transition(
            ArvProjectStatus.JudgingInProgress,
            ArvProjectStatus.PredictionCalculated,
            changedAt,
            AuditEventType.PredictionCalculated);

        if (transitionResult.IsSuccess)
        {
            PredictionResult = predictionResult;
        }

        return transitionResult;
    }

    public DomainResult MarkAwaitingEvent(DateTimeOffset changedAt)
    {
        return Transition(
            ArvProjectStatus.PredictionCalculated,
            ArvProjectStatus.AwaitingEvent,
            changedAt,
            AuditEventType.AwaitingEvent);
    }

    public DomainResult MarkAwaitingFeedback(DateTimeOffset changedAt)
    {
        return Transition(
            ArvProjectStatus.AwaitingEvent,
            ArvProjectStatus.AwaitingFeedback,
            changedAt,
            AuditEventType.AwaitingFeedback);
    }

    public DomainResult Complete(DateTimeOffset changedAt)
    {
        return Transition(
            ArvProjectStatus.FeedbackRevealed,
            ArvProjectStatus.Completed,
            changedAt,
            AuditEventType.ProjectCompleted);
    }

/// <summary>
    /// Moves the feedback time later (for example when the event runs long). Moving it earlier is
    /// rejected because that would weaken the feedback timing rule.
    /// </summary>
    public DomainResult PostponeFeedback(DateTimeOffset newAvailableAt, DateTimeOffset changedAt)
    {
        if (Status is not ArvProjectStatus.AwaitingEvent)
        {
            return DomainResult.Failure(DomainError.InvalidProjectStatus);
        }

        if (newAvailableAt <= FeedbackAvailableAt || newAvailableAt <= changedAt)
        {
            return DomainResult.Failure(DomainError.FeedbackCanOnlyBePostponed);
        }

        if (changedAt < UpdatedAt)
        {
            return DomainResult.Failure(DomainError.NonMonotonicTimestamp);
        }

        FeedbackAvailableAt = newAvailableAt;
        UpdatedAt = changedAt;
        auditEvents.Add(new AuditEvent(Guid.NewGuid(), Id, AuditEventType.FeedbackPostponed, changedAt));

        return DomainResult.Success();
    }

    public DomainResult Cancel(DateTimeOffset changedAt)
    {
        if (Status is not (ArvProjectStatus.Draft or ArvProjectStatus.AwaitingEvent))
        {
            return DomainResult.Failure(DomainError.CancellationNotAllowed);
        }

        return Transition(Status, ArvProjectStatus.Cancelled, changedAt, AuditEventType.ProjectCancelled);
    }

    public DomainResult Invalidate(DateTimeOffset changedAt)
    {
        if (Status is not (ArvProjectStatus.ProtocolLocked
            or ArvProjectStatus.TrialsInProgress
            or ArvProjectStatus.TrialsCompleted
            or ArvProjectStatus.JudgingInProgress
            or ArvProjectStatus.AwaitingEvent))
        {
            return DomainResult.Failure(DomainError.InvalidationNotAllowed);
        }

        return Transition(Status, ArvProjectStatus.Invalidated, changedAt, AuditEventType.ProjectInvalidated);
    }

    internal DomainResult RecordFeedback(
        FeedbackResult feedbackResult,
        DateTimeOffset changedAt)
    {
        ArgumentNullException.ThrowIfNull(feedbackResult);

        if (FeedbackResult is not null)
        {
            return DomainResult.Failure(DomainError.FeedbackAlreadyRevealed);
        }

        if (feedbackResult.ProjectId != Id)
        {
            return DomainResult.Failure(DomainError.InvalidProjectStatus);
        }

        DomainResult transitionResult = Transition(
            ArvProjectStatus.AwaitingFeedback,
            ArvProjectStatus.FeedbackRevealed,
            changedAt,
            AuditEventType.FeedbackRevealed);

        if (!transitionResult.IsSuccess)
        {
            return transitionResult;
        }

        FeedbackResult = feedbackResult;

        return DomainResult.Success();
    }

    private DomainResult Transition(
        ArvProjectStatus expectedStatus,
        ArvProjectStatus newStatus,
        DateTimeOffset changedAt,
        AuditEventType auditEventType)
    {
        if (Status != expectedStatus)
        {
            return DomainResult.Failure(DomainError.InvalidProjectStatus);
        }

        if (changedAt < UpdatedAt)
        {
            return DomainResult.Failure(DomainError.NonMonotonicTimestamp);
        }

        Status = newStatus;
        UpdatedAt = changedAt;
        auditEvents.Add(new AuditEvent(Guid.NewGuid(), Id, auditEventType, changedAt));

        return DomainResult.Success();
    }
}
