namespace BlazorBlueprint.Components;

/// <summary>
/// What a chart draws in its place while <see cref="BbChartBase.IsLoading"/> is true.
/// </summary>
public enum ChartLoadingVariant
{
    /// <summary>
    /// A muted outline of the chart's type: columns, bars, a line, an area or a ring. The default.
    /// </summary>
    Shape,

    /// <summary>
    /// One plain block the size of the chart, as <see cref="BbSkeleton"/> draws.
    /// </summary>
    Block
}
