using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Results;

namespace AetherView.App.Data.Repositories;

public interface IProjectRepository
{
    Task AddAsync(ArvProject project, CancellationToken cancellationToken = default);

    Task<ArvProject?> GetByIdAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ArvProject>> GetRecentProjectsAsync(
        int maximumCount,
        CancellationToken cancellationToken = default);

    Task<DomainResult> LockProtocolAsync(
        Guid projectId,
        BlindAssignment assignment,
        DateTimeOffset lockedAt,
        CancellationToken cancellationToken = default);
}
