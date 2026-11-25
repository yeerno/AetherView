using AetherView.App.Domain;
using AetherView.App.Services.Projects;

namespace AetherView.App.Features.Projects;

public static class ProjectDraftIssueMessages
{
    public static string Describe(ProjectDraftIssue issue)
    {
        return issue switch
        {
            ProjectDraftIssue.NameRequired => "Enter a project name.",
            ProjectDraftIssue.QuestionRequired => "Enter the binary question.",
            ProjectDraftIssue.OutcomeARequired => "Enter a name for Outcome A.",
            ProjectDraftIssue.OutcomeBRequired => "Enter a name for Outcome B.",
            ProjectDraftIssue.OutcomesMustDiffer => "Outcome A and Outcome B must be different.",
            ProjectDraftIssue.FeedbackMustFollowEvent => "Feedback time must be later than the event start.",
            ProjectDraftIssue.TrialCountOutOfRange =>
                $"Planned trials must be between {ProtocolDefaults.MinimumTrialCount} and {ProtocolDefaults.MaximumTrialCount}.",
            _ => "Check the project details."
        };
    }
}
