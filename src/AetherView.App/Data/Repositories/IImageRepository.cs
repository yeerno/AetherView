using AetherView.App.Domain.Entities;

namespace AetherView.App.Data.Repositories;

public interface IImageRepository
{
    Task AddAsync(ImageAsset image, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ImageAsset>> GetAllAsync(CancellationToken cancellationToken = default);
}
