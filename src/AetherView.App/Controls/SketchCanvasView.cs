using Microsoft.Maui.Graphics;

namespace AetherView.App.Controls;

public enum SketchTool
{
    Pen,
    Eraser
}

/// <summary>Touch/mouse sketch surface used during a trial. Strokes stay in memory only.</summary>
public sealed class SketchCanvasView : GraphicsView
{
    private const float EraseRadius = 18f;

    private readonly List<List<PointF>> strokes = [];
    private List<PointF>? activeStroke;

    public SketchCanvasView()
    {
        Drawable = new SketchDrawable(this);
        StartInteraction += OnStartInteraction;
        DragInteraction += OnDragInteraction;
        EndInteraction += OnEndInteraction;
    }

    public SketchTool Tool { get; set; } = SketchTool.Pen;

    public bool HasStrokes => strokes.Count > 0;

    public void Undo()
    {
        if (strokes.Count == 0)
        {
            return;
        }

        strokes.RemoveAt(strokes.Count - 1);
        Invalidate();
    }

    public void Clear()
    {
        strokes.Clear();
        Invalidate();
    }

    private void OnStartInteraction(object? sender, TouchEventArgs e)
    {
        PointF point = e.Touches[0];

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
        PointF point = e.Touches[0];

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
        activeStroke = null;
    }

    private void EraseAt(PointF point)
    {
        int removed = strokes.RemoveAll(stroke => stroke.Any(
            p => Math.Abs(p.X - point.X) < EraseRadius && Math.Abs(p.Y - point.Y) < EraseRadius));

        if (removed > 0)
        {
            Invalidate();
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

            foreach (List<PointF> stroke in owner.strokes)
            {
                if (stroke.Count == 1)
                {
                    canvas.FillColor = Color.FromArgb("#6F8BFF");
                    canvas.FillCircle(stroke[0], 1.5f);
                    continue;
                }

                PathF path = new();
                path.MoveTo(stroke[0]);

                for (int index = 1; index < stroke.Count; index++)
                {
                    path.LineTo(stroke[index]);
                }

                canvas.DrawPath(path);
            }
        }
    }
}
