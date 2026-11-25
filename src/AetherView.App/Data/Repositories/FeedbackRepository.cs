using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Domain.Results;
using Microsoft.EntityFrameworkCore;

namespace AetherView.App.Data.Repositories;

public sealed class FeedbackRepository(
    IDbContextFactory<AppDbContext> contextFactory,
    IAppDatabaseInitializer databaseInitializer) : IFeedbackRepository
{
    public async Task<ArvProject?> FindPendingAsync(CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);

        return await context.Projects
            .AsNoTracking()
            .Where(project => project.Status == ArvProjectStatus.AwaitingEvent
                || project.Status == ArvProjectStatus.AwaitingFeedback
                || project.Status == ArvProjectStatus.FeedbackRevealed)
            .OrderByDescending(project => project.UpdatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<ArvProject?> GetAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);

        return await context.Projects
            .AsNoTracking()
            .Include(project => project.PredictionResult)
            .Include(project => project.FeedbackResult)
            .SingleOrDefaultAsync(project => project.Id == projectId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ArvProject>> GetAwaitingAsync(
        CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);

        return await context.Projects
            .AsNoTracking()
            .Where(project => project.Status == ArvProjectStatus.AwaitingEvent
                || project.Status == ArvProjectStatus.AwaitingFeedback)
            .ToArrayAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<string?> GetImageStorageKeyAsync(
        Guid imageId,
        CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);

        return await context.Images
            .AsNoTracking()
            .Where(image => image.Id == imageId)
            .Select(image => image.StorageKey)
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<DomainResult> UpdateAsync(
        Guid projectId,
        Func<ArvProject, DomainResult> change,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(change);
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction =
            await context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        ArvProject? project = await context.Projects
            .Include(candidate => candidate.ProtectedAssignment)
            .Include(candidate => candidate.PredictionResult)
            .Include(candidate => candidate.FeedbackResult)
            .SingleOrDefaultAsync(candidate => candidate.Id == projectId, cancellationToken)
            .ConfigureAwait(false);

        if (project is null)
        {
            return DomainResult.Failure(DomainError.InvalidProjectIdentifier);
        }

        DomainResult result = change(project);

        if (!result.IsSuccess)
        {
            return result;
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        return DomainResult.Success();
    }
}
