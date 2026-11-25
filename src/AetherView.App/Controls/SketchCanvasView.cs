using AetherView.App.Services.Sessions;
using Microsoft.Maui.Graphics;

namespace AetherView.App.Controls;

public enum SketchTool
{
    Pen,
    Eraser
}

/// <summary>
/// Touch/mouse sketch surface used during a trial. Strokes are held in a normalized 0..1 space so a
/// saved sketch reloads correctly at any size.
/// </summary>
public sealed class SketchCanvasView : GraphicsView
{
    private const double EraseRadius = 0.04;

    private readonly List<List<(double X, double Y)>> strokes = [];
    private List<(double X, double Y)>? activeStroke;

    public SketchCanvasView()
    {
        Drawable = new SketchDrawable(this);
        StartInteraction += OnStartInteraction;
        DragInteraction += OnDragInteraction;
        EndInteraction += OnEndInteraction;
    }

    /// <summary>Raised after a stroke is finished, erased, undone, or the canvas is cleared.</summary>
    public event EventHandler? Changed;

    public SketchTool Tool { get; set; } = SketchTool.Pen;

    /// <summary>Read-only canvases ignore input and only display a loaded sketch.</summary>
    public bool IsReadOnly { get; set; }

    public bool HasStrokes => strokes.Count > 0;

    public SketchDocument Export()
    {
        return new SketchDocument([.. strokes.Select(stroke =>
            (IReadOnlyList<double[]>)[.. stroke.Select(point => new[] { point.X, point.Y })])]);
    }

    public void Load(SketchDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        strokes.Clear();

        foreach (IReadOnlyList<double[]> stroke in document.Strokes)
        {
            strokes.Add([.. stroke.Select(point => (point[0], point[1]))]);
        }

        Invalidate();
    }

    public void Undo()
    {
        if (strokes.Count == 0)
        {
            return;
        }

        strokes.RemoveAt(strokes.Count - 1);
        Invalidate();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        if (strokes.Count == 0)
        {
            return;
        }

        strokes.Clear();
        Invalidate();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private (double X, double Y) Normalize(PointF point)
    {
        double width = Math.Max(1, Width);
        double height = Math.Max(1, Height);

        return (Math.Clamp(point.X / width, 0, 1), Math.Clamp(point.Y / height, 0, 1));
    }

    private void OnStartInteraction(object? sender, TouchEventArgs e)
    {
        if (IsReadOnly)
        {
            return;
        }

        (double X, double Y) point = Normalize(e.Touches[0]);

        if (Tool == SketchTool.Eraser)
        {
            EraseAt(point);
            return;
        }

        activeStroke = [point];
        strokes.Add(activeStroke);
        Invalidate();
    }

    private void OnDragInteraction(object? sender, TouchEventArgs e)
    {
        if (IsReadOnly)
        {
            return;
        }

        (double X, double Y) point = Normalize(e.Touches[0]);

        if (Tool == SketchTool.Eraser)
        {
            EraseAt(point);
            return;
        }

        activeStroke?.Add(point);
        Invalidate();
    }

    private void OnEndInteraction(object? sender, TouchEventArgs e)
    {
        if (activeStroke is not null)
        {
            activeStroke = null;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void EraseAt((double X, double Y) point)
    {
        int removed = strokes.RemoveAll(stroke => stroke.Any(
            p => Math.Abs(p.X - point.X) < EraseRadius && Math.Abs(p.Y - point.Y) < EraseRadius));

        if (removed > 0)
        {
            Invalidate();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class SketchDrawable(SketchCanvasView owner) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            canvas.FillColor = Color.FromArgb("#0F1A35").WithAlpha(0.4f);
            canvas.FillRectangle(dirtyRect);

            canvas.FillColor = Color.FromArgb("#24335C");

            for (float x = 16; x < dirtyRect.Width; x += 24)
            {
                for (float y = 16; y < dirtyRect.Height; y += 24)
                {
                    canvas.FillCircle(x, y, 0.8f);
                }
            }

            canvas.StrokeColor = Color.FromArgb("#6F8BFF");
            canvas.StrokeSize = 2.5f;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeLineJoin = LineJoin.Round;

            foreach (List<(double X, double Y)> stroke in owner.strokes)
            {
                if (stroke.Count == 0)
                {
                    continue;
                }

                PointF First() => new((float)(stroke[0].X * dirtyRect.Width), (float)(stroke[0].Y * dirtyRect.Height));

                if (stroke.Count == 1)
                {
                    canvas.FillColor = Color.FromArgb("#6F8BFF");
                    canvas.FillCircle(First(), 1.5f);
                    continue;
                }

                PathF path = new();
                path.MoveTo(First());

                for (int index = 1; index < stroke.Count; index++)
                {
                    path.LineTo(
                        (float)(stroke[index].X * dirtyRect.Width),
                        (float)(stroke[index].Y * dirtyRect.Height));
                }

                canvas.DrawPath(path);
            }
        }
    }
}
