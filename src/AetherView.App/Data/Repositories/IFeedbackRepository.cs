using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Results;

namespace AetherView.App.Data.Repositories;

public interface IFeedbackRepository
{
    /// <summary>Newest project that is waiting for, or showing, feedback.</summary>
    Task<ArvProject?> FindPendingAsync(CancellationToken cancellationToken = default);

    Task<ArvProject?> GetAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>Projects whose feedback has not been revealed yet.</summary>
    Task<IReadOnlyList<ArvProject>> GetAwaitingAsync(CancellationToken cancellationToken = default);

    Task<string?> GetImageStorageKeyAsync(Guid imageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads the project with its protected data inside a transaction, applies the change and
    /// saves only when it succeeds.
    /// </summary>
    Task<DomainResult> UpdateAsync(
        Guid projectId,
        Func<ArvProject, DomainResult> change,
        CancellationToken cancellationToken = default);
}
