namespace AetherView.App.Services.Sessions;

public interface IDrawingStorage
{
    /// <summary>Writes the drawing, reusing <paramref name="existingKey"/> when given.</summary>
    Task<string> SaveAsync(string? existingKey, string json, CancellationToken cancellationToken);

    Task<string?> ReadAsync(string key, CancellationToken cancellationToken);
}

/// <summary>Stores sketch documents as JSON files under opaque GUID names.</summary>
public sealed class LocalDrawingStorage : IDrawingStorage
{
    private readonly string rootDirectory;

    public LocalDrawingStorage(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        this.rootDirectory = rootDirectory;
        Directory.CreateDirectory(rootDirectory);
    }

    public async Task<string> SaveAsync(
        string? existingKey,
        string json,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(json);

        string key = existingKey is not null && IsOpaqueKey(existingKey)
            ? existingKey
            : $"{Guid.NewGuid():D}.json";
        string path = Path.Combine(rootDirectory, key);
        string temporaryPath = path + ".tmp";

        await File.WriteAllTextAsync(temporaryPath, json, cancellationToken).ConfigureAwait(false);
        File.Move(temporaryPath, path, overwrite: true);

        return key;
    }

    public async Task<string?> ReadAsync(string key, CancellationToken cancellationToken)
    {
        if (!IsOpaqueKey(key))
        {
            return null;
        }

        string path = Path.Combine(rootDirectory, key);

        return File.Exists(path)
            ? await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false)
            : null;
    }

    private static bool IsOpaqueKey(string key)
    {
        return string.Equals(key, Path.GetFileName(key), StringComparison.Ordinal)
            && Guid.TryParseExact(Path.GetFileNameWithoutExtension(key), "D", out _);
    }
}
