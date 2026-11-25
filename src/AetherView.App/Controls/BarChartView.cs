using AetherView.App.Features.Statistics;
using Microsoft.Maui.Graphics;

namespace AetherView.App.Controls;

public sealed class BarChartView : GraphicsView
{
    public static readonly BindableProperty ItemsProperty = BindableProperty.Create(
        nameof(Items),
        typeof(IReadOnlyList<BarChartItem>),
        typeof(BarChartView),
        null,
        propertyChanged: (bindable, _, _) => ((BarChartView)bindable).Invalidate());

    public BarChartView()
    {
        Drawable = new BarDrawable(this);
    }

    public IReadOnlyList<BarChartItem>? Items
    {
        get => (IReadOnlyList<BarChartItem>?)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    private sealed class BarDrawable(BarChartView owner) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            IReadOnlyList<BarChartItem>? items = owner.Items;

            if (items is null || items.Count == 0)
            {
                return;
            }

            const float labelHeight = 18f;
            const float captionHeight = 34f;
            double maximum = Math.Max(1, items.Max(item => item.Value));
            float slot = dirtyRect.Width / items.Count;
            float barWidth = slot * 0.5f;
            float chartHeight = dirtyRect.Height - labelHeight - captionHeight;
            float baseline = dirtyRect.Top + captionHeight + chartHeight;

            canvas.FontSize = 11;

            LinearGradientPaint fill = new()
            {
                StartColor = Color.FromArgb("#7C4DE8"),
                EndColor = Color.FromArgb("#3E63F5"),
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 1)
            };

            for (int index = 0; index < items.Count; index++)
            {
                BarChartItem item = items[index];
                float height = chartHeight * (float)(item.Value / maximum);
                float x = dirtyRect.Left + (slot * index) + ((slot - barWidth) / 2);
                RectF bar = new(x, baseline - height, barWidth, height);

                canvas.SetFillPaint(fill, bar);
                canvas.FillRoundedRectangle(bar, 4);

                canvas.FontColor = Color.FromArgb("#F4F6FF");
                canvas.DrawString(
                    item.Value.ToString("0"),
                    x - 8,
                    bar.Top - captionHeight,
                    barWidth + 16,
                    captionHeight / 2,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Bottom);

                canvas.FontColor = Color.FromArgb("#8F9BB8");
                canvas.DrawString(
                    item.Caption,
                    x - 8,
                    bar.Top - (captionHeight / 2),
                    barWidth + 16,
                    captionHeight / 2,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Bottom);

                canvas.DrawString(
                    item.Label,
                    dirtyRect.Left + (slot * index),
                    baseline + 2,
                    slot,
                    labelHeight,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Top);
            }

            canvas.StrokeColor = Color.FromArgb("#1B2747");
            canvas.StrokeSize = 1;
            canvas.DrawLine(dirtyRect.Left, baseline, dirtyRect.Right, baseline);
        }
    }
}
