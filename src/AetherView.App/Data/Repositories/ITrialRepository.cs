using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Results;

namespace AetherView.App.Data.Repositories;

public sealed record TrialWorkspace(ArvProject Project, IReadOnlyList<ArvTrial> Trials);

/// <summary>
/// Trial persistence. It never loads the blind assignment, so trial code cannot leak it.
/// </summary>
public interface ITrialRepository
{
    Task<ArvProject?> FindResumableProjectAsync(CancellationToken cancellationToken = default);

    Task<TrialWorkspace?> GetWorkspaceAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<DomainResult> BeginTrialsAsync(
        Guid projectId,
        DateTimeOffset beganAt,
        CancellationToken cancellationToken = default);

    Task<DomainResult> SaveProgressAsync(
        Guid trialId,
        string? notes,
        int elapsedSeconds,
        string? drawingKey,
        CancellationToken cancellationToken = default);

    Task<DomainResult> CompleteTrialAsync(
        Guid projectId,
        Guid trialId,
        string? notes,
        int elapsedSeconds,
        string? drawingKey,
        DateTimeOffset completedAt,
        CancellationToken cancellationToken = default);
}
