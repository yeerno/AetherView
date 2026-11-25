using System.Security.Cryptography;
using System.Text;
using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Services.Images;
using AetherView.App.Services.Projects;
using AetherView.App.Services.Randomization;

namespace AetherView.Tests;

public sealed class ImageLibraryTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Import_StoresOpaqueFilesOnceAndKeepsOriginalBytes()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        FakeBundledSource source = new();
        byte[] warmBytes = [1, 2, 3, 4];
        source.Add("warm-sunset.jpg", ImageTemperature.Warm, warmBytes);
        source.Add("duplicate.jpg", ImageTemperature.Warm, [1, 2, 3, 4]);
        source.Add("cold.jpg", ImageTemperature.Cold, [9, 8, 7]);
        InMemoryImageStorage storage = new();
        ImageLibrary library = new(database.Images, storage, source, new TestClock(Now));

        await library.EnsureBundledImagesAsync(CancellationToken.None);
        await library.EnsureBundledImagesAsync(CancellationToken.None);

        IReadOnlyList<ImageAsset> images = await database.Images.GetAllAsync();
        Assert.Equal(2, images.Count);
        Assert.Equal(2, storage.Files.Count);
        Assert.All(images, image =>
        {
            Assert.DoesNotContain("warm", image.StorageKey, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("cold", image.StorageKey, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(64, image.ContentHash!.Length);
        });
        ImageAsset warm = images.Single(image => image.Temperature is ImageTemperature.Warm);
        Assert.Equal(warmBytes, storage.Files[warm.StorageKey]);
        Assert.Equal(
            Convert.ToHexString(SHA256.HashData(warmBytes)).ToLowerInvariant(),
            warm.ContentHash);
    }

    [Fact]
    public async Task UsableImages_ExcludeDisabledAndMissingFiles()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        FakeBundledSource source = new();
        source.Add("a.jpg", ImageTemperature.Warm, [1]);
        source.Add("b.jpg", ImageTemperature.Warm, [2]);
        source.Add("c.jpg", ImageTemperature.Cold, [3]);
        InMemoryImageStorage storage = new();
        ImageLibrary library = new(database.Images, storage, source, new TestClock(Now));
        IReadOnlyList<ImageAsset> usable = await library.GetUsableImagesAsync(CancellationToken.None);
        ImageAsset[] warm = [.. usable.Where(image => image.Temperature is ImageTemperature.Warm)];

        Assert.True(await library.SetEnabledAsync(warm[0].Id, false, CancellationToken.None));
        storage.Files.Remove(warm[1].StorageKey);

        usable = await library.GetUsableImagesAsync(CancellationToken.None);
        ImageLibrarySummary summary = await library.GetSummaryAsync(CancellationToken.None);

        Assert.Equal(ImageTemperature.Cold, Assert.Single(usable).Temperature);
        Assert.False(summary.HasBothTemperatures);
        Assert.Equal(1, summary.DisabledCount);
        Assert.Equal(1, summary.UnreadableCount);
    }

    [Fact]
    public void Selector_AvoidsMostRecentlyUsedWhenPossible()
    {
        ImageAsset recent = TestProjectFactory.CreateImage(ImageTemperature.Warm, Now);
        ImageAsset other = TestProjectFactory.CreateImage(ImageTemperature.Warm, Now);
        recent.RecordUse(Now);

        for (int attempt = 0; attempt < 20; attempt++)
        {
            Assert.Equal(other.Id, ImageSelector.Pick([recent, other], _ => 0).Id);
        }

        Assert.Equal(recent.Id, ImageSelector.Pick([recent], _ => 0).Id);
    }

    [Fact]
    public async Task ProtocolLock_IncrementsUsageForTheTwoAssignedImages()
    {
        await using TestDatabase database = await TestDatabase.CreateAsync();
        TestClock clock = new(Now);
        ImageLibrary library = TestImages.CreateLibrary(
            database,
            clock,
            ImageTemperature.Warm,
            ImageTemperature.Warm,
            ImageTemperature.Cold,
            ImageTemperature.Cold);
        ProjectCreationService creation = new(database.Projects, clock);
        ProtocolLockService locking = new(database.Projects, library, new BlindAssignmentService(clock), clock);
        Guid projectId = (await creation.CreateDraftAsync(
            new ProjectDraft("P", "Q?", "A", "B", Now.AddDays(1), Now.AddDays(2), 8),
            CancellationToken.None)).ProjectId!.Value;
        clock.UtcNow = Now.AddMinutes(1);

        Assert.Equal(ProtocolLockStatus.Locked, await locking.LockAsync(projectId, CancellationToken.None));

        IReadOnlyList<ImageAsset> images = await database.Images.GetAllAsync();
        Assert.Equal(2, images.Count(image => image.UsageCount == 1));
        Assert.Single(images, image => image.UsageCount == 1 && image.Temperature is ImageTemperature.Warm);
        Assert.Single(images, image => image.UsageCount == 1 && image.Temperature is ImageTemperature.Cold);
        Assert.All(images.Where(image => image.UsageCount == 1), image => Assert.Equal(clock.UtcNow, image.LastUsedAt));
    }

    [Fact]
    public void Manifest_SkipsInvalidEntries()
    {
        string json = """
            {"images":[
              {"file":"a.jpg","temperature":"Warm"},
              {"file":"../evil.jpg","temperature":"cold"},
              {"file":"b.jpg","temperature":"purple"},
              {"file":"c.jpg","temperature":"cold"}
            ]}
            """;

        IReadOnlyList<BundledImage> images = BundledImageManifest.Parse(
            new MemoryStream(Encoding.UTF8.GetBytes(json)));

        Assert.Equal(
            [new BundledImage("a.jpg", ImageTemperature.Warm), new BundledImage("c.jpg", ImageTemperature.Cold)],
            images);
    }

    [Fact]
    public async Task LocalStorage_UsesOpaqueNamesAndRejectsTraversal()
    {
        string root = Path.Combine(Path.GetTempPath(), $"av-images-{Guid.NewGuid():N}");

        try
        {
            LocalImageStorage storage = new(root);
            string key = await storage.SaveAsync([1, 2, 3], ".JPG", CancellationToken.None);

            Assert.True(Guid.TryParseExact(Path.GetFileNameWithoutExtension(key), "D", out _));
            Assert.EndsWith(".jpg", key);
            Assert.True(storage.Exists(key));
            await using (Stream stream = (await storage.OpenReadAsync(key, CancellationToken.None))!)
            {
                Assert.Equal(3, stream.Length);
            }

            Assert.False(storage.Exists(@"..\secret.jpg"));
            Assert.Null(await storage.OpenReadAsync("not-a-guid.jpg", CancellationToken.None));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
