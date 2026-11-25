using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Results;
using Microsoft.EntityFrameworkCore;

namespace AetherView.App.Data.Repositories;

public sealed class ProjectRepository(
    IDbContextFactory<AppDbContext> contextFactory,
    IAppDatabaseInitializer databaseInitializer) : IProjectRepository
{
    public async Task AddAsync(ArvProject project, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        context.Projects.Add(project);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<ArvProject?> GetByIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        return await context.Projects
            .Include(project => project.ProtectedAssignment)
            .Include(project => project.PredictionResult)
            .Include(project => project.FeedbackResult)
            .Include(project => project.AuditEvents)
            .SingleOrDefaultAsync(project => project.Id == projectId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ArvProject>> GetRecentProjectsAsync(
        int maximumCount,
        CancellationToken cancellationToken)
    {
        if (maximumCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumCount));
        }

        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        return await context.Projects
            .AsNoTracking()
            .OrderByDescending(project => project.UpdatedAt)
            .Take(maximumCount)
            .ToArrayAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<DomainResult> LockProtocolAsync(
        Guid projectId,
        BlindAssignment assignment,
        DateTimeOffset lockedAt,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction =
            await context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        ArvProject? project = await context.Projects
            .Include(candidate => candidate.ProtectedAssignment)
            .SingleOrDefaultAsync(candidate => candidate.Id == projectId, cancellationToken)
            .ConfigureAwait(false);

        if (project is null)
        {
            return DomainResult.Failure(DomainError.InvalidProjectIdentifier);
        }

        DomainResult lockResult = project.LockProtocol(assignment, lockedAt);
        if (!lockResult.IsSuccess)
        {
            return lockResult;
        }

        context.BlindAssignments.Add(assignment);

        ImageAsset[] usedImages = await context.Images
            .Where(image => image.Id == assignment.WarmImageId || image.Id == assignment.ColdImageId)
            .ToArrayAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (ImageAsset image in usedImages)
        {
            image.RecordUse(lockedAt);
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        return DomainResult.Success();
    }
}
