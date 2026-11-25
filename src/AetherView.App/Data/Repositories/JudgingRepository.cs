using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Domain.Results;
using Microsoft.EntityFrameworkCore;

namespace AetherView.App.Data.Repositories;

public sealed class JudgingRepository(
    IDbContextFactory<AppDbContext> contextFactory,
    IAppDatabaseInitializer databaseInitializer) : IJudgingRepository
{
    public async Task<ArvProject?> FindJudgeableProjectAsync(
        CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);

        return await context.Projects
            .AsNoTracking()
            .Where(project => project.Status == ArvProjectStatus.TrialsCompleted
                || project.Status == ArvProjectStatus.JudgingInProgress)
            .OrderByDescending(project => project.UpdatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<JudgingWorkspace?> BeginJudgingAsync(
        Guid projectId,
        DateTimeOffset at,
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
            return null;
        }

        if (project.Status is ArvProjectStatus.TrialsCompleted)
        {
            if (!project.StartJudging(at).IsSuccess)
            {
                return null;
            }

            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        else if (project.Status is not ArvProjectStatus.JudgingInProgress)
        {
            return null;
        }

        return await GetWorkspaceAsync(projectId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<JudgingWorkspace?> GetWorkspaceAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        ArvProject? project = await context.Projects
            .AsNoTracking()
            .Include(candidate => candidate.ProtectedAssignment)
            .SingleOrDefaultAsync(candidate => candidate.Id == projectId, cancellationToken)
            .ConfigureAwait(false);
        BlindAssignment? assignment = project?.ProtectedAssignment;

        if (project is null || assignment is null)
        {
            return null;
        }

        // Image order follows the opaque identifiers, never the outcome mapping.
        Guid[] imageIds = [.. new[] { assignment.WarmImageId, assignment.ColdImageId }.Order()];
        Dictionary<Guid, string> storageKeys = await context.Images
            .AsNoTracking()
            .Where(image => imageIds.Contains(image.Id))
            .ToDictionaryAsync(image => image.Id, image => image.StorageKey, cancellationToken)
            .ConfigureAwait(false);

        if (storageKeys.Count != 2)
        {
            return null;
        }

        var trials = await context.Trials
            .AsNoTracking()
            .Where(trial => trial.ProjectId == projectId && trial.Status == TrialStatus.Completed)
            .OrderBy(trial => trial.SequenceNumber)
            .ToArrayAsync(cancellationToken)
            .ConfigureAwait(false);
        Guid[] trialIds = [.. trials.Select(trial => trial.Id)];
        Dictionary<Guid, TrialJudgement> judgements = await context.TrialJudgements
            .AsNoTracking()
            .Where(judgement => trialIds.Contains(judgement.TrialId))
            .ToDictionaryAsync(judgement => judgement.TrialId, cancellationToken)
            .ConfigureAwait(false);

        return new JudgingWorkspace(
            project,
            [.. trials.Select(trial =>
            {
                judgements.TryGetValue(trial.Id, out TrialJudgement? judgement);

                return new JudgingTrial(
                    trial.Id,
                    trial.SequenceNumber,
                    trial.Notes,
                    trial.DrawingKey,
                    judgement?.SelectedImageId,
                    judgement?.Confidence);
            })],
            [.. imageIds.Select(id => new JudgingImage(id, storageKeys[id]))]);
    }

    public async Task<DomainResult> SaveJudgementAsync(
        Guid projectId,
        Guid trialId,
        Guid selectedImageId,
        decimal confidence,
        DateTimeOffset at,
        CancellationToken cancellationToken = default)
    {
        if (confidence is < 0.1m or > 4.0m)
        {
            return DomainResult.Failure(DomainError.InvalidPrediction);
        }

        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        ArvProject? project = await context.Projects
            .Include(candidate => candidate.ProtectedAssignment)
            .SingleOrDefaultAsync(candidate => candidate.Id == projectId, cancellationToken)
            .ConfigureAwait(false);

        if (project is null || project.ProtectedAssignment is not { } assignment)
        {
            return DomainResult.Failure(DomainError.InvalidProjectIdentifier);
        }

        if (project.Status is not ArvProjectStatus.JudgingInProgress)
        {
            return DomainResult.Failure(DomainError.InvalidProjectStatus);
        }

        if (selectedImageId != assignment.WarmImageId
            && selectedImageId != assignment.ColdImageId)
        {
            return DomainResult.Failure(DomainError.InvalidImageSelection);
        }

        bool trialBelongs = await context.Trials
            .AnyAsync(
                trial => trial.Id == trialId
                    && trial.ProjectId == projectId
                    && trial.Status == TrialStatus.Completed,
                cancellationToken)
            .ConfigureAwait(false);

        if (!trialBelongs)
        {
            return DomainResult.Failure(DomainError.InvalidTrialStatus);
        }

        TrialJudgement? existing = await context.TrialJudgements
            .SingleOrDefaultAsync(judgement => judgement.TrialId == trialId, cancellationToken)
            .ConfigureAwait(false);

        if (existing is null)
        {
            context.TrialJudgements.Add(new TrialJudgement(
                Guid.NewGuid(),
                trialId,
                selectedImageId,
                confidence,
                at));
        }
        else
        {
            existing.Revise(selectedImageId, confidence, at);
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return DomainResult.Success();
    }

    public async Task<IReadOnlyList<TrialJudgement>> GetJudgementsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);

        return await (
            from judgement in context.TrialJudgements.AsNoTracking()
            join trial in context.Trials.AsNoTracking() on judgement.TrialId equals trial.Id
            where trial.ProjectId == projectId
            select judgement)
            .ToArrayAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<DomainResult> RecordPredictionAsync(
        Guid projectId,
        PredictionResult prediction,
        DateTimeOffset at,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(prediction);
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction =
            await context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        ArvProject? project = await context.Projects
            .SingleOrDefaultAsync(candidate => candidate.Id == projectId, cancellationToken)
            .ConfigureAwait(false);

        if (project is null)
        {
            return DomainResult.Failure(DomainError.InvalidProjectIdentifier);
        }

        DomainResult recorded = project.RecordPrediction(prediction, at);

        if (!recorded.IsSuccess)
        {
            return recorded;
        }

        DomainResult waiting = project.MarkAwaitingEvent(at);

        if (!waiting.IsSuccess)
        {
            return waiting;
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        return DomainResult.Success();
    }

    public async Task<PredictionSummary?> GetPredictionAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        ArvProject? project = await context.Projects
            .AsNoTracking()
            .Include(candidate => candidate.PredictionResult)
            .SingleOrDefaultAsync(candidate => candidate.Id == projectId, cancellationToken)
            .ConfigureAwait(false);

        return project?.PredictionResult is { } prediction
            ? new PredictionSummary(project, prediction)
            : null;
    }
}
