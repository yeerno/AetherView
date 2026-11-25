using AetherView.App.Domain.Entities;

namespace AetherView.App.Services.Images;

public static class ImageSelector
{
    /// <summary>
    /// Picks a random image, avoiding the most recently used one when an alternative exists.
    /// </summary>
    public static ImageAsset Pick(IReadOnlyList<ImageAsset> candidates, Func<int, int> nextIndex)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(nextIndex);

        if (candidates.Count == 0)
        {
            throw new ArgumentException("At least one image is required.", nameof(candidates));
        }

        IReadOnlyList<ImageAsset> pool = candidates;

        if (candidates.Count > 1)
        {
            ImageAsset? mostRecent = candidates
                .Where(image => image.LastUsedAt is not null)
                .MaxBy(image => image.LastUsedAt);

            if (mostRecent is not null)
            {
                pool = [.. candidates.Where(image => image.Id != mostRecent.Id)];
            }
        }

        return pool[nextIndex(pool.Count)];
    }
}
