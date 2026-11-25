using System.Text.Json;
using AetherView.App.Domain.Enums;

namespace AetherView.App.Services.Images;

public sealed record BundledImage(string FileName, ImageTemperature Temperature);

public interface IBundledImageSource
{
    Task<IReadOnlyList<BundledImage>> ListAsync(CancellationToken cancellationToken);

    Task<byte[]> ReadAsync(string fileName, CancellationToken cancellationToken);
}

public static class BundledImageManifest
{
    public static IReadOnlyList<BundledImage> Parse(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        using JsonDocument document = JsonDocument.Parse(stream);
        List<BundledImage> images = [];

        foreach (JsonElement item in document.RootElement.GetProperty("images").EnumerateArray())
        {
            string? file = item.GetProperty("file").GetString();
            string? temperature = item.GetProperty("temperature").GetString();

            if (string.IsNullOrWhiteSpace(file)
                || file != Path.GetFileName(file)
                || !Enum.TryParse(temperature, ignoreCase: true, out ImageTemperature parsed)
                || !Enum.IsDefined(parsed))
            {
                continue;
            }

            images.Add(new BundledImage(file, parsed));
        }

        return images;
    }
}
