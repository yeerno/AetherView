using System.Security.Cryptography;
using AetherView.App.Data.Repositories;
using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Services.Clock;

namespace AetherView.App.Services.Images;

public sealed record ImageLibrarySummary(
    int EnabledWarmCount,
    int EnabledColdCount,
    int DisabledCount,
    int UnreadableCount)
{
    public bool HasBothTemperatures => EnabledWarmCount > 0 && EnabledColdCount > 0;
}

public interface IImageLibrary
{
    /// <summary>Imports bundled images once; already imported content is skipped by hash.</summary>
    Task EnsureBundledImagesAsync(CancellationToken cancellationToken);

    /// <summary>Enabled images whose stored file is present.</summary>
    Task<IReadOnlyList<ImageAsset>> GetUsableImagesAsync(CancellationToken cancellationToken);

    Task<ImageLibrarySummary> GetSummaryAsync(CancellationToken cancellationToken);

    Task<bool> SetEnabledAsync(Guid imageId, bool isEnabled, CancellationToken cancellationToken);
}

public sealed class ImageLibrary(
    IImageRepository imageRepository,
    IImageStorage storage,
    IBundledImageSource bundledSource,
    IClock clock) : IImageLibrary
{
    private readonly SemaphoreSlim importLock = new(1, 1);
    private volatile bool bundledImported;

    public async Task EnsureBundledImagesAsync(CancellationToken cancellationToken)
    {
        if (bundledImported)
        {
            return;
        }

        await importLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (bundledImported)
            {
                return;
            }

            IReadOnlyList<BundledImage> bundled = await bundledSource
                .ListAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (BundledImage image in bundled)
            {
                await ImportAsync(image, cancellationToken).ConfigureAwait(false);
            }

            bundledImported = true;
        }
        finally
        {
            importLock.Release();
        }
    }

    public async Task<IReadOnlyList<ImageAsset>> GetUsableImagesAsync(
        CancellationToken cancellationToken)
    {
        await EnsureBundledImagesAsync(cancellationToken).ConfigureAwait(false);

        IReadOnlyList<ImageAsset> images = await imageRepository
            .GetAllAsync(cancellationToken)
            .ConfigureAwait(false);

        return [.. images.Where(image => image.IsEnabled && storage.Exists(image.StorageKey))];
    }

    public async Task<ImageLibrarySummary> GetSummaryAsync(CancellationToken cancellationToken)
    {
        await EnsureBundledImagesAsync(cancellationToken).ConfigureAwait(false);

        IReadOnlyList<ImageAsset> images = await imageRepository
            .GetAllAsync(cancellationToken)
            .ConfigureAwait(false);
        ImageAsset[] readable = [.. images.Where(image => storage.Exists(image.StorageKey))];

        return new ImageLibrarySummary(
            readable.Count(image => image.IsEnabled && image.Temperature is ImageTemperature.Warm),
            readable.Count(image => image.IsEnabled && image.Temperature is ImageTemperature.Cold),
            readable.Count(image => !image.IsEnabled),
            images.Count - readable.Length);
    }

    public Task<bool> SetEnabledAsync(
        Guid imageId,
        bool isEnabled,
        CancellationToken cancellationToken)
    {
        return imageRepository.SetEnabledAsync(imageId, isEnabled, cancellationToken);
    }

    private async Task ImportAsync(BundledImage image, CancellationToken cancellationToken)
    {
        byte[] data;

        try
        {
            data = await bundledSource.ReadAsync(image.FileName, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or FileNotFoundException)
        {
            return;
        }

        if (data.Length == 0)
        {
            return;
        }

        string hash = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        ImageAsset? existing = await imageRepository
            .FindByContentHashAsync(hash, cancellationToken)
            .ConfigureAwait(false);

        if (existing is not null)
        {
            return;
        }

        string storageKey = await storage
            .SaveAsync(data, Path.GetExtension(image.FileName), cancellationToken)
            .ConfigureAwait(false);

        await imageRepository.AddAsync(
            new ImageAsset(Guid.NewGuid(), storageKey, image.Temperature, clock.UtcNow, hash),
            cancellationToken).ConfigureAwait(false);
    }
}
