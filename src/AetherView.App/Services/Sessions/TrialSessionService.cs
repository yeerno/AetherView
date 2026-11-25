using AetherView.App.Data.Repositories;
using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Domain.Results;
using AetherView.App.Services.Clock;

namespace AetherView.App.Services.Sessions;

public sealed record SessionCandidate(
    Guid ProjectId,
    string Name,
    int PlannedTrials,
    int CompletedTrials,
    bool IsInProgress);

public sealed record TrialSessionSnapshot(
    Guid ProjectId,
    string ProjectName,
    int TotalTrials,
    int CompletedTrials,
    Guid? TrialId,
    int CurrentTrialNumber,
    IReadOnlyList<string> Notes,
    int ElapsedSeconds,
    string? DrawingJson,
    bool IsFinished);

public interface ITrialSessionService
{
    Task<SessionCandidate?> FindCandidateAsync(CancellationToken cancellationToken);

    /// <summary>Starts the trials (once) and returns the current trial.</summary>
    Task<TrialSessionSnapshot?> BeginAsync(Guid projectId, CancellationToken cancellationToken);

    Task<TrialSessionSnapshot?> LoadAsync(Guid projectId, CancellationToken cancellationToken);

    Task<bool> SaveProgressAsync(
        Guid projectId,
        IReadOnlyList<string> notes,
        int elapsedSeconds,
        string? drawingJson,
        CancellationToken cancellationToken);

    Task<TrialSessionSnapshot?> CompleteTrialAsync(
        Guid projectId,
        IReadOnlyList<string> notes,
        int elapsedSeconds,
        string? drawingJson,
        CancellationToken cancellationToken);
}

public sealed class TrialSessionService(
    ITrialRepository trialRepository,
    IDrawingStorage drawingStorage,
    IClock clock) : ITrialSessionService
{
    public async Task<SessionCandidate?> FindCandidateAsync(CancellationToken cancellationToken)
    {
        ArvProject? project = await trialRepository
            .FindResumableProjectAsync(cancellationToken)
            .ConfigureAwait(false);

        if (project is null)
        {
            return null;
        }

        TrialWorkspace? workspace = await trialRepository
            .GetWorkspaceAsync(project.Id, cancellationToken)
            .ConfigureAwait(false);
        int completed = workspace?.Trials.Count(trial => trial.Status is TrialStatus.Completed) ?? 0;

        return new SessionCandidate(
            project.Id,
            project.Name,
            project.PlannedTrialCount,
            completed,
            project.Status is ArvProjectStatus.TrialsInProgress);
    }

    public async Task<TrialSessionSnapshot?> BeginAsync(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        DomainResult result = await trialRepository
            .BeginTrialsAsync(projectId, clock.UtcNow, cancellationToken)
            .ConfigureAwait(false);

        return result.IsSuccess
            ? await LoadAsync(projectId, cancellationToken).ConfigureAwait(false)
            : null;
    }

    public async Task<TrialSessionSnapshot?> LoadAsync(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        TrialWorkspace? workspace = await trialRepository
            .GetWorkspaceAsync(projectId, cancellationToken)
            .ConfigureAwait(false);

        return workspace is null
            ? null
            : await BuildSnapshotAsync(workspace, cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> SaveProgressAsync(
        Guid projectId,
        IReadOnlyList<string> notes,
        int elapsedSeconds,
        string? drawingJson,
        CancellationToken cancellationToken)
    {
        ArvTrial? current = await FindCurrentTrialAsync(projectId, cancellationToken).ConfigureAwait(false);

        if (current is null)
        {
            return false;
        }

        string? drawingKey = await SaveDrawingAsync(current, drawingJson, cancellationToken)
            .ConfigureAwait(false);
        DomainResult result = await trialRepository
            .SaveProgressAsync(current.Id, JoinNotes(notes), elapsedSeconds, drawingKey, cancellationToken)
            .ConfigureAwait(false);

        return result.IsSuccess;
    }

    public async Task<TrialSessionSnapshot?> CompleteTrialAsync(
        Guid projectId,
        IReadOnlyList<string> notes,
        int elapsedSeconds,
        string? drawingJson,
        CancellationToken cancellationToken)
    {
        ArvTrial? current = await FindCurrentTrialAsync(projectId, cancellationToken).ConfigureAwait(false);

        if (current is null)
        {
            return null;
        }

        string? drawingKey = await SaveDrawingAsync(current, drawingJson, cancellationToken)
            .ConfigureAwait(false);
        DomainResult result = await trialRepository
            .CompleteTrialAsync(
                projectId,
                current.Id,
                JoinNotes(notes),
                elapsedSeconds,
                drawingKey,
                clock.UtcNow,
                cancellationToken)
            .ConfigureAwait(false);

        return result.IsSuccess
            ? await LoadAsync(projectId, cancellationToken).ConfigureAwait(false)
            : null;
    }

    private async Task<ArvTrial?> FindCurrentTrialAsync(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        TrialWorkspace? workspace = await trialRepository
            .GetWorkspaceAsync(projectId, cancellationToken)
            .ConfigureAwait(false);

        return workspace?.Trials.FirstOrDefault(trial => trial.Status is TrialStatus.InProgress);
    }

    private async Task<string?> SaveDrawingAsync(
        ArvTrial trial,
        string? drawingJson,
        CancellationToken cancellationToken)
    {
        if (drawingJson is null)
        {
            return null;
        }

        return await drawingStorage
            .SaveAsync(trial.DrawingKey, drawingJson, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<TrialSessionSnapshot> BuildSnapshotAsync(
        TrialWorkspace workspace,
        CancellationToken cancellationToken)
    {
        ArvTrial? current = workspace.Trials.FirstOrDefault(trial => trial.Status is TrialStatus.InProgress);
        int completed = workspace.Trials.Count(trial => trial.Status is TrialStatus.Completed);
        string? drawing = current?.DrawingKey is { } key
            ? await drawingStorage.ReadAsync(key, cancellationToken).ConfigureAwait(false)
            : null;

        return new TrialSessionSnapshot(
            workspace.Project.Id,
            workspace.Project.Name,
            workspace.Project.PlannedTrialCount,
            completed,
            current?.Id,
            current?.SequenceNumber ?? completed,
            SplitNotes(current?.Notes),
            current?.ElapsedSeconds ?? 0,
            drawing,
            current is null && workspace.Project.Status is not (ArvProjectStatus.ProtocolLocked or ArvProjectStatus.TrialsInProgress));
    }

    private static string JoinNotes(IReadOnlyList<string> notes)
    {
        return string.Join('\n', notes
            .Select(note => note.Replace('\n', ' ').Replace('\r', ' ').Trim())
            .Where(note => note.Length > 0));
    }

    private static IReadOnlyList<string> SplitNotes(string? notes)
    {
        return string.IsNullOrWhiteSpace(notes)
            ? []
            : notes.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
