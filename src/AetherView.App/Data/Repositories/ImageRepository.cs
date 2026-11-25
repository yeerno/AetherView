using AetherView.App.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AetherView.App.Data.Repositories;

public sealed class ImageRepository(
    IDbContextFactory<AppDbContext> contextFactory,
    IAppDatabaseInitializer databaseInitializer) : IImageRepository
{
    public async Task AddAsync(ImageAsset image, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(image);
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        context.Images.Add(image);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ImageAsset>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        return await context.Images
            .AsNoTracking()
            .OrderBy(image => image.CreatedAt)
            .ToArrayAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<ImageAsset?> FindByContentHashAsync(
        string contentHash,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contentHash);
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        return await context.Images
            .AsNoTracking()
            .SingleOrDefaultAsync(image => image.ContentHash == contentHash, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<bool> SetEnabledAsync(
        Guid imageId,
        bool isEnabled,
        CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);
        ImageAsset? image = await context.Images
            .SingleOrDefaultAsync(candidate => candidate.Id == imageId, cancellationToken)
            .ConfigureAwait(false);

        if (image is null)
        {
            return false;
        }

        image.SetEnabled(isEnabled);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return true;
    }
}
