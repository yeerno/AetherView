namespace AetherView.App.Services.Images;

/// <summary>Reads the images bundled with the app package (Resources/Raw/ImageLibrary).</summary>
public sealed class PackagedImageSource : IBundledImageSource
{
    private const string Folder = "ImageLibrary/";

    public async Task<IReadOnlyList<BundledImage>> ListAsync(CancellationToken cancellationToken)
    {
        await using Stream stream = await FileSystem
            .OpenAppPackageFileAsync(Folder + "manifest.json")
            .ConfigureAwait(false);

        return BundledImageManifest.Parse(stream);
    }

    public async Task<byte[]> ReadAsync(string fileName, CancellationToken cancellationToken)
    {
        await using Stream stream = await FileSystem
            .OpenAppPackageFileAsync(Folder + Path.GetFileName(fileName))
            .ConfigureAwait(false);
        using MemoryStream buffer = new();
        await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);

        return buffer.ToArray();
    }
}
