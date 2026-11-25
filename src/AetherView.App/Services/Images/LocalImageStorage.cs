namespace AetherView.App.Services.Images;

public interface IImageStorage
{
    Task<string> SaveAsync(byte[] data, string extension, CancellationToken cancellationToken);

    bool Exists(string storageKey);

    Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken);
}

/// <summary>Stores image bytes under opaque GUID file names inside one private directory.</summary>
public sealed class LocalImageStorage : IImageStorage
{
    private readonly string rootDirectory;

    public LocalImageStorage(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        this.rootDirectory = rootDirectory;
        Directory.CreateDirectory(rootDirectory);
    }

    public async Task<string> SaveAsync(
        byte[] data,
        string extension,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(data);

        string normalizedExtension = extension.TrimStart('.').ToLowerInvariant();

        if (normalizedExtension.Length is 0 or > 5 || !normalizedExtension.All(char.IsAsciiLetterOrDigit))
        {
            throw new ArgumentException("A short alphanumeric extension is required.", nameof(extension));
        }

        string storageKey = $"{Guid.NewGuid():D}.{normalizedExtension}";
        string path = ResolvePath(storageKey);
        string temporaryPath = path + ".tmp";

        await File.WriteAllBytesAsync(temporaryPath, data, cancellationToken).ConfigureAwait(false);
        File.Move(temporaryPath, path);

        return storageKey;
    }

    public bool Exists(string storageKey)
    {
        return IsOpaqueKey(storageKey) && File.Exists(ResolvePath(storageKey));
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!Exists(storageKey))
        {
            return Task.FromResult<Stream?>(null);
        }

        try
        {
            Stream stream = new FileStream(
                ResolvePath(storageKey),
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read);

            return Task.FromResult<Stream?>(stream);
        }
        catch (IOException)
        {
            return Task.FromResult<Stream?>(null);
        }
    }

    private static bool IsOpaqueKey(string storageKey)
    {
        return !string.IsNullOrWhiteSpace(storageKey)
            && string.Equals(storageKey, Path.GetFileName(storageKey), StringComparison.Ordinal)
            && Guid.TryParseExact(Path.GetFileNameWithoutExtension(storageKey), "D", out _);
    }

    private string ResolvePath(string storageKey)
    {
        if (!IsOpaqueKey(storageKey))
        {
            throw new ArgumentException("The storage key is not an opaque identifier.", nameof(storageKey));
        }

        return Path.Combine(rootDirectory, storageKey);
    }
}
