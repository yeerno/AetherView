using AetherView.App.Domain;

namespace AetherView.App.Services.Projects;

public enum ProjectDraftIssue
{
    NameRequired,
    QuestionRequired,
    OutcomeARequired,
    OutcomeBRequired,
    OutcomesMustDiffer,
    FeedbackMustFollowEvent,
    TrialCountOutOfRange
}

public sealed record ProjectDraft(
    string Name,
    string Question,
    string OutcomeAName,
    string OutcomeBName,
    DateTimeOffset EventStartsAt,
    DateTimeOffset FeedbackAvailableAt,
    int PlannedTrialCount,
    string? EventType = null);

public static class ProjectDraftValidator
{
    public static IReadOnlyList<ProjectDraftIssue> Validate(ProjectDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        List<ProjectDraftIssue> issues = [];
        string outcomeA = draft.OutcomeAName?.Trim() ?? string.Empty;
        string outcomeB = draft.OutcomeBName?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(draft.Name))
        {
            issues.Add(ProjectDraftIssue.NameRequired);
        }

        if (string.IsNullOrWhiteSpace(draft.Question))
        {
            issues.Add(ProjectDraftIssue.QuestionRequired);
        }

        if (outcomeA.Length == 0)
        {
            issues.Add(ProjectDraftIssue.OutcomeARequired);
        }

        if (outcomeB.Length == 0)
        {
            issues.Add(ProjectDraftIssue.OutcomeBRequired);
        }

        if (outcomeA.Length > 0
            && string.Equals(outcomeA, outcomeB, StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(ProjectDraftIssue.OutcomesMustDiffer);
        }

        if (draft.FeedbackAvailableAt <= draft.EventStartsAt)
        {
            issues.Add(ProjectDraftIssue.FeedbackMustFollowEvent);
        }

        if (draft.PlannedTrialCount is < ProtocolDefaults.MinimumTrialCount
            or > ProtocolDefaults.MaximumTrialCount)
        {
            issues.Add(ProjectDraftIssue.TrialCountOutOfRange);
        }

        return issues;
    }
}

public sealed record ProjectCreationResult(
    Guid? ProjectId,
    IReadOnlyList<ProjectDraftIssue> Issues)
{
    public bool IsSuccess => ProjectId is not null;
}

public interface IProjectCreationService
{
    Task<ProjectCreationResult> CreateDraftAsync(
        ProjectDraft draft,
        CancellationToken cancellationToken);
}
