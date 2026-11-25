using AetherView.App.Data.Repositories;
using AetherView.App.Domain;
using AetherView.App.Domain.Entities;
using AetherView.App.Services.Clock;

namespace AetherView.App.Services.Projects;

public sealed class ProjectCreationService(
    IProjectRepository projectRepository,
    IClock clock) : IProjectCreationService
{
    private readonly IProjectRepository projectRepository = projectRepository
        ?? throw new ArgumentNullException(nameof(projectRepository));

    private readonly IClock clock = clock ?? throw new ArgumentNullException(nameof(clock));

    public async Task<ProjectCreationResult> CreateDraftAsync(
        ProjectDraft draft,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(draft);

        IReadOnlyList<ProjectDraftIssue> issues = ProjectDraftValidator.Validate(draft);

        if (issues.Count > 0)
        {
            return new ProjectCreationResult(null, issues);
        }

        ArvProject project = new(
            Guid.NewGuid(),
            draft.Name,
            draft.Question,
            draft.OutcomeAName,
            draft.OutcomeBName,
            draft.EventStartsAt,
            draft.FeedbackAvailableAt,
            draft.PlannedTrialCount,
            ProtocolDefaults.ProtocolVersion,
            ProtocolDefaults.ScoringAlgorithmVersion,
            clock.UtcNow,
            draft.EventType);

        await projectRepository.AddAsync(project, cancellationToken).ConfigureAwait(false);

        return new ProjectCreationResult(project.Id, []);
    }
}
