using System.Globalization;
using AetherView.App.Domain.Enums;
using AetherView.App.Services.Projects;

namespace AetherView.App.Features.Projects;

public enum ProjectFilterGroup
{
    Draft,
    Active,
    AwaitingFeedback,
    Completed
}

public sealed record ProjectListItemViewModel(
    string Name,
    string Category,
    string Glyph,
    string Accent,
    string Status,
    string StatusGlyph,
    string StatusAccent,
    ProjectFilterGroup Group,
    string EventDate,
    string EventTime,
    string FeedbackDate,
    string FeedbackTime,
    int CompletedTrials,
    int PlannedTrials,
    bool IsFeatured = false,
    string CategoryLabel = "Event Type")
{
    public double Progress => PlannedTrials == 0
        ? 0
        : Math.Clamp((double)CompletedTrials / PlannedTrials, 0, 1);

    public string TrialsText => PlannedTrials == 0
        ? "—"
        : $"{CompletedTrials} / {PlannedTrials}";

    public string ProgressText => $"{Math.Round(Progress * 100):0}%";

    public static ProjectListItemViewModel FromSummary(RecentProjectSummary project)
    {
        ArgumentNullException.ThrowIfNull(project);

        (string status, string glyph, string accent, ProjectFilterGroup group) = project.Status switch
        {
            ArvProjectStatus.Draft => ("Draft", "▤", "#96A3BE", ProjectFilterGroup.Draft),
            ArvProjectStatus.ProtocolLocked => ("Protocol Locked", "🔒", "#7892FF", ProjectFilterGroup.Active),
            ArvProjectStatus.TrialsInProgress or ArvProjectStatus.TrialsCompleted
                => ("Trials In Progress", "∿", "#4F9BFF", ProjectFilterGroup.Active),
            ArvProjectStatus.JudgingInProgress => ("Judging", "⚖", "#39D8FF", ProjectFilterGroup.Active),
            ArvProjectStatus.PredictionCalculated or ArvProjectStatus.AwaitingEvent or ArvProjectStatus.AwaitingFeedback
                => ("Awaiting Feedback", "▭", "#B69BFF", ProjectFilterGroup.AwaitingFeedback),
            ArvProjectStatus.FeedbackRevealed or ArvProjectStatus.Completed
                => ("Completed", "✓", "#52D7A7", ProjectFilterGroup.Completed),
            _ => ("Closed", "✕", "#FF7084", ProjectFilterGroup.Completed)
        };

        return new ProjectListItemViewModel(
            project.Name,
            project.Question,
            "◈",
            accent,
            status,
            glyph,
            accent,
            group,
            project.EventStartsAt.ToLocalTime().ToString("MMM d, yyyy", CultureInfo.CurrentCulture),
            project.EventStartsAt.ToLocalTime().ToString("h:mm tt", CultureInfo.CurrentCulture),
            project.FeedbackAvailableAt?.ToLocalTime().ToString("MMM d, yyyy", CultureInfo.CurrentCulture) ?? "—",
            project.FeedbackAvailableAt?.ToLocalTime().ToString("h:mm tt", CultureInfo.CurrentCulture) ?? string.Empty,
            project.PlannedTrialCount > 0 && project.Status is ArvProjectStatus.TrialsCompleted
                or ArvProjectStatus.JudgingInProgress
                or ArvProjectStatus.PredictionCalculated
                or ArvProjectStatus.AwaitingEvent
                or ArvProjectStatus.AwaitingFeedback
                or ArvProjectStatus.FeedbackRevealed
                or ArvProjectStatus.Completed
                ? project.PlannedTrialCount
                : 0,
            project.PlannedTrialCount,
            false,
            "Question");
    }
}
