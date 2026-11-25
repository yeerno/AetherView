namespace AetherView.App.Domain.Enums;

public enum AuditEventType
{
    ProjectCreated,
    ProtocolLocked,
    TrialsStarted,
    TrialsCompleted,
    JudgingStarted,
    PredictionCalculated,
    AwaitingEvent,
    AwaitingFeedback,
    FeedbackRevealed,
    ProjectCompleted,
    ProjectCancelled,
    ProjectInvalidated,
    FeedbackPostponed
}
