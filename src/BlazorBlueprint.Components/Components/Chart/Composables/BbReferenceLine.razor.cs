using Microsoft.AspNetCore.Components;

namespace BlazorBlueprint.Components;

/// <summary>
/// Draws a reference line, such as a target or a "today" marker, across the plot of a line, bar,
/// area or composite chart.
/// </summary>
/// <remarks>
/// <para>
/// The line runs across the whole plot, from axis to axis. It isn't a series: it stays out of the
/// tooltip and the legend, the value axis grows to show it, and only its label is read out.
/// </para>
/// <para>
/// Place it inside the chart, next to the series. A chart can have several.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// &lt;BbBarChart Data="@weeks"&gt;
///     &lt;BbXAxis DataKey="Week" /&gt;
///     &lt;BbYAxis /&gt;
///     &lt;BbBar DataKey="Hours" Name="Hours" /&gt;
///     &lt;BbReferenceLine Value="32" Label="Planned per week" /&gt;
/// &lt;/BbBarChart&gt;
/// </code>
/// </example>
public partial class BbReferenceLine : ComponentBase, IChartComponent, IDisposable
{
    [CascadingParameter]
    private BbChartBase? ParentChart { get; set; }

    /// <summary>
    /// Gets or sets where the line sits on the value axis.
    /// </summary>
    /// <remarks>
    /// Used when <see cref="Axis"/> is <see cref="ReferenceLineAxis.Value"/>. If it lies beyond the
    /// data, the value axis grows to include it.
    /// </remarks>
    [Parameter]
    public double Value { get; set; }

    /// <summary>
    /// Gets or sets which axis the line marks a position on.
    /// </summary>
    /// <remarks>
    /// <see cref="ReferenceLineAxis.Value"/> (the default) marks <see cref="Value"/>;
    /// <see cref="ReferenceLineAxis.Category"/> marks <see cref="Category"/>.
    /// </remarks>
    [Parameter]
    public ReferenceLineAxis Axis { get; set; } = ReferenceLineAxis.Value;

    /// <summary>
    /// Gets or sets the category the line marks, as it appears on the category axis.
    /// </summary>
    /// <remarks>
    /// Used when <see cref="Axis"/> is <see cref="ReferenceLineAxis.Category"/>.
    /// </remarks>
    [Parameter]
    public string? Category { get; set; }

    /// <summary>
    /// Gets or sets the text drawn at the line.
    /// </summary>
    /// <remarks>
    /// When null or empty, the line has no label. <c>{c}</c> in the text is replaced by the
    /// line's value.
    /// </remarks>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>
    /// Gets or sets where the label sits along the line.
    /// </summary>
    [Parameter]
    public ReferenceLineLabelPosition LabelPosition { get; set; } = ReferenceLineLabelPosition.End;

    /// <summary>
    /// Gets or sets the colour of the line and its label.
    /// </summary>
    /// <remarks>
    /// Any CSS colour or variable. When null, the theme's muted text colour.
    /// </remarks>
    [Parameter]
    public string? Color { get; set; }

    /// <summary>
    /// Gets or sets whether the line is dashed.
    /// </summary>
    [Parameter]
    public bool Dashed { get; set; } = true;

    /// <summary>
    /// Gets or sets the width of the line in pixels.
    /// </summary>
    [Parameter]
    public int Width { get; set; } = 1;

    protected override void OnInitialized() =>
        ParentChart?.RegisterComponent(this);

    void IChartComponent.ApplyTo(EChartsOption option)
    {
        if (Axis == ReferenceLineAxis.Category && string.IsNullOrEmpty(Category))
        {
            return;
        }

        option.ReferenceLines.Add(new ReferenceLine(
            Axis,
            Value,
            Category,
            string.IsNullOrEmpty(Label) ? null : Label,
            LabelPosition,
            Color ?? "var(--muted-foreground)",
            Dashed,
            Width));
    }

    public void Dispose()
    {
        ParentChart?.UnregisterComponent(this);
        GC.SuppressFinalize(this);
    }
}
