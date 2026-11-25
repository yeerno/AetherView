using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Domain.Results;
using Microsoft.EntityFrameworkCore;

namespace AetherView.App.Data.Repositories;

public sealed class TrialRepository(
    IDbContextFactory<AppDbContext> contextFactory,
    IAppDatabaseInitializer databaseInitializer) : ITrialRepository
{
    public async Task<ArvProject?> FindResumableProjectAsync(
        CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);

        // Ticks are stored as integers, so ordering by UpdatedAt is translated by SQLite.
        return await context.Projects
            .AsNoTracking()
            .Where(project => project.Status == ArvProjectStatus.TrialsInProgress
                || project.Status == ArvProjectStatus.ProtocolLocked)
            .OrderByDescending(project => project.UpdatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<TrialWorkspace?> GetWorkspaceAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        ArvProject? project = await context.Projects
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == projectId, cancellationToken)
            .ConfigureAwait(false);

        if (project is null)
        {
            return null;
        }

        ArvTrial[] trials = await context.Trials
            .AsNoTracking()
            .Where(trial => trial.ProjectId == projectId)
            .OrderBy(trial => trial.SequenceNumber)
            .ToArrayAsync(cancellationToken)
            .ConfigureAwait(false);

        return new TrialWorkspace(project, trials);
    }

    public async Task<DomainResult> BeginTrialsAsync(
        Guid projectId,
        DateTimeOffset beganAt,
        CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        ArvProject? project = await context.Projects
            .SingleOrDefaultAsync(candidate => candidate.Id == projectId, cancellationToken)
            .ConfigureAwait(false);

        if (project is null)
        {
            return DomainResult.Failure(DomainError.InvalidProjectIdentifier);
        }

        List<ArvTrial> trials = await context.Trials
            .Where(trial => trial.ProjectId == projectId)
            .OrderBy(trial => trial.SequenceNumber)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (project.Status is ArvProjectStatus.ProtocolLocked)
        {
            DomainResult started = project.StartTrials(beganAt);

            if (!started.IsSuccess)
            {
                return started;
            }

            for (int number = 1; number <= project.PlannedTrialCount; number++)
            {
                ArvTrial trial = new(Guid.NewGuid(), projectId, number);
                trials.Add(trial);
                context.Trials.Add(trial);
            }
        }
        else if (project.Status is not ArvProjectStatus.TrialsInProgress)
        {
            return DomainResult.Failure(DomainError.InvalidProjectStatus);
        }

        ArvTrial? current = trials.FirstOrDefault(trial => trial.Status is not TrialStatus.Completed);

        if (current is { Status: TrialStatus.NotStarted })
        {
            DomainResult trialStarted = current.Start(beganAt);

            if (!trialStarted.IsSuccess)
            {
                return trialStarted;
            }
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return DomainResult.Success();
    }

    public async Task<DomainResult> SaveProgressAsync(
        Guid trialId,
        string? notes,
        int elapsedSeconds,
        string? drawingKey,
        CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        ArvTrial? trial = await context.Trials
            .SingleOrDefaultAsync(candidate => candidate.Id == trialId, cancellationToken)
            .ConfigureAwait(false);

        if (trial is null)
        {
            return DomainResult.Failure(DomainError.InvalidTrialStatus);
        }

        DomainResult result = trial.SaveProgress(notes, elapsedSeconds, drawingKey);

        if (result.IsSuccess)
        {
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return result;
    }

    public async Task<DomainResult> CompleteTrialAsync(
        Guid projectId,
        Guid trialId,
        string? notes,
        int elapsedSeconds,
        string? drawingKey,
        DateTimeOffset completedAt,
        CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        ArvProject? project = await context.Projects
            .SingleOrDefaultAsync(candidate => candidate.Id == projectId, cancellationToken)
            .ConfigureAwait(false);

        if (project is null)
        {
            return DomainResult.Failure(DomainError.InvalidProjectIdentifier);
        }

        if (project.Status is not ArvProjectStatus.TrialsInProgress)
        {
            return DomainResult.Failure(DomainError.InvalidProjectStatus);
        }

        List<ArvTrial> trials = await context.Trials
            .Where(trial => trial.ProjectId == projectId)
            .OrderBy(trial => trial.SequenceNumber)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        ArvTrial? target = trials.SingleOrDefault(trial => trial.Id == trialId);

        if (target is null)
        {
            return DomainResult.Failure(DomainError.InvalidTrialStatus);
        }

        DomainResult progress = target.SaveProgress(notes, elapsedSeconds, drawingKey);

        if (!progress.IsSuccess)
        {
            return progress;
        }

        DomainResult completed = target.Complete(notes, completedAt);

        if (!completed.IsSuccess)
        {
            return completed;
        }

        ArvTrial? next = trials.FirstOrDefault(trial => trial.Status is TrialStatus.NotStarted);

        if (next is not null)
        {
            DomainResult nextStarted = next.Start(completedAt);

            if (!nextStarted.IsSuccess)
            {
                return nextStarted;
            }
        }
        else
        {
            DomainResult finished = project.CompleteTrials(completedAt);

            if (!finished.IsSuccess)
            {
                return finished;
            }
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return DomainResult.Success();
    }
}
