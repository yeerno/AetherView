using AetherView.App.Domain.Entities;

namespace AetherView.App.Data.Repositories;

public interface IImageRepository
{
    Task AddAsync(ImageAsset image, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ImageAsset>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<ImageAsset?> FindByContentHashAsync(
        string contentHash,
        CancellationToken cancellationToken = default);

    Task<bool> SetEnabledAsync(
        Guid imageId,
        bool isEnabled,
        CancellationToken cancellationToken = default);
}
