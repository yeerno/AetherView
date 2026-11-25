using AetherView.App.Features.Statistics;
using Microsoft.Maui.Graphics;

namespace AetherView.App.Controls;

public sealed class DonutChartView : GraphicsView
{
    public static readonly BindableProperty SegmentsProperty = BindableProperty.Create(
        nameof(Segments),
        typeof(IReadOnlyList<ChartSegment>),
        typeof(DonutChartView),
        null,
        propertyChanged: (bindable, _, _) => ((DonutChartView)bindable).Invalidate());

    public DonutChartView()
    {
        Drawable = new DonutDrawable(this);
    }

    public IReadOnlyList<ChartSegment>? Segments
    {
        get => (IReadOnlyList<ChartSegment>?)GetValue(SegmentsProperty);
        set => SetValue(SegmentsProperty, value);
    }

    private sealed class DonutDrawable(DonutChartView owner) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            IReadOnlyList<ChartSegment>? segments = owner.Segments;
            double total = segments?.Sum(segment => segment.Value) ?? 0;

            if (segments is null || total <= 0)
            {
                return;
            }

            float thickness = Math.Min(dirtyRect.Width, dirtyRect.Height) * 0.17f;
            float diameter = Math.Min(dirtyRect.Width, dirtyRect.Height) - thickness - 2;
            float left = dirtyRect.Center.X - (diameter / 2);
            float top = dirtyRect.Center.Y - (diameter / 2);

            canvas.StrokeSize = thickness;
            canvas.StrokeLineCap = LineCap.Butt;

            // Angles are counter-clockwise from 3 o'clock, so 90 is the top of the ring.
            double start = 90;

            foreach (ChartSegment segment in segments)
            {
                double sweep = 360 * segment.Value / total;

                if (sweep <= 0)
                {
                    continue;
                }

                canvas.StrokeColor = Color.FromArgb(segment.Color);
                canvas.DrawArc(
                    left,
                    top,
                    diameter,
                    diameter,
                    (float)start,
                    (float)(start - Math.Max(0.5, sweep - 2)),
                    true,
                    false);
                start -= sweep;
            }
        }
    }
}
