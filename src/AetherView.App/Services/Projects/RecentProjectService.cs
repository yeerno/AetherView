using AetherView.App.Data.Repositories;
using AetherView.App.Domain.Entities;

namespace AetherView.App.Services.Projects;

public sealed class RecentProjectService(IProjectRepository projectRepository) : IRecentProjectService
{
    private readonly IProjectRepository projectRepository = projectRepository
        ?? throw new ArgumentNullException(nameof(projectRepository));

    public async Task<IReadOnlyList<RecentProjectSummary>> GetRecentAsync(
        int maximumCount,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<ArvProject> projects = await projectRepository
            .GetRecentProjectsAsync(maximumCount, cancellationToken)
            .ConfigureAwait(false);

        return projects.Select(project => new RecentProjectSummary(
                project.Id,
                project.Name,
                project.Question,
                project.Status,
                project.EventStartsAt,
                project.UpdatedAt,
                project.FeedbackAvailableAt,
                project.PlannedTrialCount))
            .ToArray();
    }
}
