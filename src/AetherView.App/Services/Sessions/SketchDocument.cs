using System.Text.Json;

namespace AetherView.App.Services.Sessions;

/// <summary>Resolution-independent sketch: each point is stored as x,y in the 0..1 range.</summary>
public sealed record SketchDocument(IReadOnlyList<IReadOnlyList<double[]>> Strokes)
{
    public string ToJson() => JsonSerializer.Serialize(this);

    public static SketchDocument Empty { get; } = new([]);

    public static SketchDocument FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Empty;
        }

        try
        {
            SketchDocument? document = JsonSerializer.Deserialize<SketchDocument>(json);

            return document is null
                ? Empty
                : new SketchDocument([.. document.Strokes
                    .Select(stroke => (IReadOnlyList<double[]>)[.. stroke.Where(IsValidPoint)])
                    .Where(stroke => stroke.Count > 0)]);
        }
        catch (JsonException)
        {
            return Empty;
        }
    }

    private static bool IsValidPoint(double[] point)
    {
        return point is { Length: 2 }
            && double.IsFinite(point[0])
            && double.IsFinite(point[1]);
    }
}
