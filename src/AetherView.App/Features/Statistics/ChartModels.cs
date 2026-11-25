namespace AetherView.App.Features.Statistics;

public sealed record ChartSegment(string Label, double Value, string Color);

public sealed record BarChartItem(string Label, double Value, string Caption);
