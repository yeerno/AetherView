using Microsoft.Maui.Graphics;

namespace AetherView.App.Controls;

/// <summary>Line chart for values normalised to the 0..1 range.</summary>
public sealed class LineChartView : GraphicsView
{
    public static readonly BindableProperty ValuesProperty = BindableProperty.Create(
        nameof(Values),
        typeof(IReadOnlyList<double>),
        typeof(LineChartView),
        null,
        propertyChanged: (bindable, _, _) => ((LineChartView)bindable).Invalidate());

    public static readonly BindableProperty LineColorProperty = BindableProperty.Create(
        nameof(LineColor),
        typeof(Color),
        typeof(LineChartView),
        Color.FromArgb("#6F8BFF"),
        propertyChanged: (bindable, _, _) => ((LineChartView)bindable).Invalidate());

    public LineChartView()
    {
        Drawable = new LineChartDrawable(this);
    }

    public IReadOnlyList<double>? Values
    {
        get => (IReadOnlyList<double>?)GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    public Color LineColor
    {
        get => (Color)GetValue(LineColorProperty);
        set => SetValue(LineColorProperty, value);
    }

    private sealed class LineChartDrawable(LineChartView owner) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            const float inset = 6f;

            canvas.StrokeColor = Color.FromArgb("#1B2747");
            canvas.StrokeSize = 1;

            for (int index = 0; index <= 4; index++)
            {
                float y = dirtyRect.Top + inset + ((dirtyRect.Height - (inset * 2)) * index / 4f);
                canvas.DrawLine(dirtyRect.Left, y, dirtyRect.Right, y);
            }

            IReadOnlyList<double>? values = owner.Values;

            if (values is null || values.Count < 2)
            {
                return;
            }

            float width = dirtyRect.Width - (inset * 2);
            float height = dirtyRect.Height - (inset * 2);
            PointF[] points = new PointF[values.Count];

            for (int index = 0; index < values.Count; index++)
            {
                float x = dirtyRect.Left + inset + (width * index / (values.Count - 1));
                float y = dirtyRect.Top + inset + (height * (1f - (float)Math.Clamp(values[index], 0, 1)));
                points[index] = new PointF(x, y);
            }

            PathF area = new();
            area.MoveTo(points[0].X, dirtyRect.Bottom - inset);

            foreach (PointF point in points)
            {
                area.LineTo(point);
            }

            area.LineTo(points[^1].X, dirtyRect.Bottom - inset);
            area.Close();

            LinearGradientPaint fill = new()
            {
                StartColor = owner.LineColor.WithAlpha(0.28f),
                EndColor = owner.LineColor.WithAlpha(0f),
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 1)
            };
            canvas.SetFillPaint(fill, dirtyRect);
            canvas.FillPath(area);

            PathF line = new();
            line.MoveTo(points[0]);

            for (int index = 1; index < points.Length; index++)
            {
                line.LineTo(points[index]);
            }

            canvas.StrokeColor = owner.LineColor;
            canvas.StrokeSize = 2.5f;
            canvas.StrokeLineJoin = LineJoin.Round;
            canvas.DrawPath(line);

            canvas.FillColor = owner.LineColor;

            foreach (PointF point in points)
            {
                canvas.FillCircle(point, 3f);
            }
        }
    }
}
