using AetherView.App.Domain.Enums;
using AetherView.App.Services.Images;

namespace AetherView.Tests;

internal sealed class InMemoryImageStorage : IImageStorage
{
    public Dictionary<string, byte[]> Files { get; } = [];

    public Task<string> SaveAsync(byte[] data, string extension, CancellationToken cancellationToken)
    {
        string key = $"{Guid.NewGuid():D}{extension}";
        Files[key] = data;

        return Task.FromResult(key);
    }

    public bool Exists(string storageKey) => Files.ContainsKey(storageKey);

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken)
    {
        return Task.FromResult<Stream?>(
            Files.TryGetValue(storageKey, out byte[]? data) ? new MemoryStream(data) : null);
    }
}

internal sealed class FakeBundledSource : IBundledImageSource
{
    public List<(BundledImage Image, byte[] Data)> Items { get; } = [];

    public Task<IReadOnlyList<BundledImage>> ListAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<BundledImage>>([.. Items.Select(item => item.Image)]);
    }

    public Task<byte[]> ReadAsync(string fileName, CancellationToken cancellationToken)
    {
        return Task.FromResult(Items.Single(item => item.Image.FileName == fileName).Data);
    }

    public void Add(string fileName, ImageTemperature temperature, byte[] data)
    {
        Items.Add((new BundledImage(fileName, temperature), data));
    }
}

internal static class TestImages
{
    public static ImageLibrary CreateLibrary(
        TestDatabase database,
        TestClock clock,
        params ImageTemperature[] temperatures)
    {
        FakeBundledSource source = new();

        for (int index = 0; index < temperatures.Length; index++)
        {
            source.Add($"img{index}.jpg", temperatures[index], [(byte)index, 1, 2, 3, (byte)temperatures[index]]);
        }

        return new ImageLibrary(database.Images, new InMemoryImageStorage(), source, clock);
    }
}
