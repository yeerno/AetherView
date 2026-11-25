using Microsoft.Maui.Graphics;

namespace AetherView.App.Controls;

/// <summary>
/// Progress arc used for the session timer (continuous) and the signal gauge (segmented).
/// </summary>
public sealed class RingView : GraphicsView
{
    public static readonly BindableProperty ProgressProperty = BindableProperty.Create(
        nameof(Progress),
        typeof(double),
        typeof(RingView),
        0d,
        propertyChanged: OnChanged);

    public static readonly BindableProperty StartAngleProperty = BindableProperty.Create(
        nameof(StartAngle),
        typeof(double),
        typeof(RingView),
        -90d,
        propertyChanged: OnChanged);

    public static readonly BindableProperty SweepAngleProperty = BindableProperty.Create(
        nameof(SweepAngle),
        typeof(double),
        typeof(RingView),
        360d,
        propertyChanged: OnChanged);

    public static readonly BindableProperty SegmentCountProperty = BindableProperty.Create(
        nameof(SegmentCount),
        typeof(int),
        typeof(RingView),
        0,
        propertyChanged: OnChanged);

    public static readonly BindableProperty RingThicknessProperty = BindableProperty.Create(
        nameof(RingThickness),
        typeof(double),
        typeof(RingView),
        10d,
        propertyChanged: OnChanged);

    public static readonly BindableProperty ProgressColorProperty = BindableProperty.Create(
        nameof(ProgressColor),
        typeof(Color),
        typeof(RingView),
        Color.FromArgb("#7C6CFF"),
        propertyChanged: OnChanged);

    public static readonly BindableProperty TrackColorProperty = BindableProperty.Create(
        nameof(TrackColor),
        typeof(Color),
        typeof(RingView),
        Color.FromArgb("#1D2A4B"),
        propertyChanged: OnChanged);

    public RingView()
    {
        Drawable = new RingDrawable(this);
    }

    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    /// <summary>Start angle in degrees, clockwise from 3 o'clock (-90 is the top).</summary>
    public double StartAngle
    {
        get => (double)GetValue(StartAngleProperty);
        set => SetValue(StartAngleProperty, value);
    }

    public double SweepAngle
    {
        get => (double)GetValue(SweepAngleProperty);
        set => SetValue(SweepAngleProperty, value);
    }

    public int SegmentCount
    {
        get => (int)GetValue(SegmentCountProperty);
        set => SetValue(SegmentCountProperty, value);
    }

    public double RingThickness
    {
        get => (double)GetValue(RingThicknessProperty);
        set => SetValue(RingThicknessProperty, value);
    }

    public Color ProgressColor
    {
        get => (Color)GetValue(ProgressColorProperty);
        set => SetValue(ProgressColorProperty, value);
    }

    public Color TrackColor
    {
        get => (Color)GetValue(TrackColorProperty);
        set => SetValue(TrackColorProperty, value);
    }

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ((RingView)bindable).Invalidate();
    }

    private sealed class RingDrawable(RingView owner) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            float thickness = (float)owner.RingThickness;
            float diameter = Math.Min(dirtyRect.Width, dirtyRect.Height) - thickness - 2;
            float left = dirtyRect.Center.X - (diameter / 2);
            float top = dirtyRect.Center.Y - (diameter / 2);
            double progress = Math.Clamp(owner.Progress, 0, 1);

            canvas.StrokeSize = thickness;
            canvas.StrokeLineCap = owner.SegmentCount > 0 ? LineCap.Butt : LineCap.Round;

            if (owner.SegmentCount <= 0)
            {
                DrawArc(canvas, left, top, diameter, owner.StartAngle, owner.SweepAngle, owner.TrackColor);

                if (progress > 0)
                {
                    DrawArc(
                        canvas,
                        left,
                        top,
                        diameter,
                        owner.StartAngle,
                        owner.SweepAngle * progress,
                        owner.ProgressColor);
                }

                return;
            }

            const double gap = 3;
            double segmentSweep = (owner.SweepAngle - (gap * (owner.SegmentCount - 1))) / owner.SegmentCount;

            for (int index = 0; index < owner.SegmentCount; index++)
            {
                double start = owner.StartAngle + (index * (segmentSweep + gap));
                bool active = (index + 1d) / owner.SegmentCount <= progress + 0.0001;
                float mix = (float)index / Math.Max(1, owner.SegmentCount - 1);
                Color color = active
                    ? Color.FromRgb(0.2f + (0.4f * mix), 0.45f + (0.05f * mix), 1f)
                    : owner.TrackColor;

                DrawArc(canvas, left, top, diameter, start, segmentSweep, color);
            }
        }

        private static void DrawArc(
            ICanvas canvas,
            float left,
            float top,
            float diameter,
            double startAngle,
            double sweep,
            Color color)
        {
            // Maui.Graphics angles run counter-clockwise; this control exposes clockwise degrees.
            canvas.StrokeColor = color;
            canvas.DrawArc(
                left,
                top,
                diameter,
                diameter,
                (float)-startAngle,
                (float)(-startAngle - sweep),
                true,
                false);
        }
    }
}
