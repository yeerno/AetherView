using AetherView.App.Domain.Enums;

namespace AetherView.App.Domain.Entities;

public sealed class ImageAsset
{
    private ImageAsset()
    {
        StorageKey = string.Empty;
    }

    public ImageAsset(
        Guid id,
        string storageKey,
        ImageTemperature temperature,
        DateTimeOffset createdAt,
        string? contentHash = null)
    {
        DomainGuard.AgainstEmpty(id, nameof(id));

        if (!Enum.IsDefined(temperature))
        {
            throw new ArgumentOutOfRangeException(nameof(temperature));
        }

        Id = id;
        StorageKey = ValidateStorageKey(storageKey);
        Temperature = temperature;
        CreatedAt = createdAt;
        ContentHash = contentHash is null ? null : ValidateContentHash(contentHash);
        IsEnabled = true;
    }

    public Guid Id { get; private set; }

    public string StorageKey { get; private set; }

    public ImageTemperature Temperature { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public string? ContentHash { get; private set; }

    public bool IsEnabled { get; private set; }

    public int UsageCount { get; private set; }

    public DateTimeOffset? LastUsedAt { get; private set; }

    public void SetEnabled(bool isEnabled)
    {
        IsEnabled = isEnabled;
    }

    public void RecordUse(DateTimeOffset usedAt)
    {
        UsageCount++;
        LastUsedAt = LastUsedAt is { } previous && previous > usedAt ? previous : usedAt;
    }

    private static string ValidateContentHash(string contentHash)
    {
        string value = DomainGuard.RequiredText(contentHash, nameof(contentHash)).ToLowerInvariant();

        if (value.Length != 64 || !value.All(Uri.IsHexDigit))
        {
            throw new ArgumentException("The content hash must be a SHA-256 hex digest.", nameof(contentHash));
        }

        return value;
    }

    private static string ValidateStorageKey(string storageKey)
    {
        string value = DomainGuard.RequiredText(storageKey, nameof(storageKey));
        string fileName = Path.GetFileName(value);
        string opaquePart = Path.GetFileNameWithoutExtension(fileName);

        if (!string.Equals(value, fileName, StringComparison.Ordinal)
            || !Guid.TryParseExact(opaquePart, "D", out _))
        {
            throw new ArgumentException(
                "The storage key must be an opaque identifier with an optional extension.",
                nameof(storageKey));
        }

        return value;
    }
}
