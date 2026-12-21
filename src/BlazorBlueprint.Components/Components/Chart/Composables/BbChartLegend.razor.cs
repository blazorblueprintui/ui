using BlazorBlueprint.Primitives;
using Microsoft.AspNetCore.Components;

namespace BlazorBlueprint.Components;

/// <summary>
/// Configures the legend for a chart. Must be placed inside a chart component.
/// </summary>
/// <remarks>
/// <para>
/// ChartLegend is named for consistency with other chart composable components.
/// It maps the <see cref="LegendPosition"/> enum to ECharts orient/positioning properties.
/// </para>
/// <para>
/// The <see cref="LegendPosition.Hidden"/> position hides the legend entirely.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// &lt;LineChart Data="@data"&gt;
///     &lt;ChartLegend Position="LegendPosition.Top" /&gt;
///     &lt;XAxis DataKey="month" /&gt;
///     &lt;YAxis /&gt;
/// &lt;/LineChart&gt;
/// </code>
/// </example>
public partial class BbChartLegend : ComponentBase, IChartComponent, IDisposable
{
    [CascadingParameter]
    private BbChartBase? ParentChart { get; set; }

    [CascadingParameter]
    private DirectionContext? Direction { get; set; }

    /// <summary>
    /// Gets or sets where a legend at the top or bottom sits along that edge.
    /// </summary>
    /// <remarks>
    /// Start and End follow the text direction. Ignored for a legend on the left or right.
    /// </remarks>
    [Parameter]
    public LegendAlign Align { get; set; } = LegendAlign.Center;

    /// <summary>
    /// Gets or sets the room, in pixels, kept free beside the plot for a legend on the left or
    /// right.
    /// </summary>
    /// <remarks>
    /// When null, the chart estimates it from the longest series name. The room is only kept when
    /// no <see cref="BbGrid"/> sets that side of the plot.
    /// </remarks>
    [Parameter]
    public int? Width { get; set; }

    /// <summary>
    /// Gets or sets the legend position relative to the chart.
    /// </summary>
    /// <remarks>
    /// <see cref="LegendPosition.Hidden"/> hides the legend entirely.
    /// Horizontal positions (Top, Bottom) use horizontal orientation.
    /// Vertical positions (Left, Right) use vertical orientation.
    /// </remarks>
    [Parameter]
    public LegendPosition Position { get; set; } = LegendPosition.Bottom;

    /// <summary>
    /// Gets or sets the legend text color.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>var(--foreground)</c> when not specified, matching the design system foreground color.
    /// </remarks>
    [Parameter]
    public string? TextColor { get; set; }

    /// <summary>
    /// Gets or sets the gap between legend items in pixels.
    /// </summary>
    [Parameter]
    public int ItemGap { get; set; } = 16;

    protected override void OnInitialized() =>
        ParentChart?.RegisterComponent(this);

    void IChartComponent.ApplyTo(EChartsOption option)
    {
        if (Position == LegendPosition.Hidden)
        {
            option.Legend = new EChartsLegendOption
            {
                Show = false
            };
            return;
        }

        var legend = new EChartsLegendOption
        {
            Show = true,
            Type = "scroll",
            ItemGap = ItemGap,
            TextStyle = new EChartsTextStyleOption
            {
                Color = TextColor ?? "var(--foreground)"
            }
        };

        switch (Position)
        {
            case LegendPosition.Top:
                legend.Orient = "horizontal";
                PlaceAlongEdge(legend);
                legend.Top = "0";
                break;

            case LegendPosition.Bottom:
                legend.Orient = "horizontal";
                PlaceAlongEdge(legend);
                legend.Bottom = "0";
                break;

            case LegendPosition.Left:
                legend.Orient = "vertical";
                legend.Left = "0";
                legend.Top = "center";
                legend.ReservedWidth = Width;
                break;

            case LegendPosition.Right:
                legend.Orient = "vertical";
                legend.Right = "0";
                legend.Top = "center";
                legend.ReservedWidth = Width;
                break;
        }

        option.Legend = legend;
    }

    private void PlaceAlongEdge(EChartsLegendOption legend)
    {
        // Start is the left edge, unless the text runs right to left.
        var rtl = DirectionContext.Resolve(Direction);
        switch (Align)
        {
            case LegendAlign.Start when rtl:
            case LegendAlign.End when !rtl:
                legend.Right = "0";
                break;
            case LegendAlign.Start:
            case LegendAlign.End:
                legend.Left = "0";
                break;
            default:
                legend.Left = "center";
                break;
        }
    }

    public void Dispose()
    {
        ParentChart?.UnregisterComponent(this);
        GC.SuppressFinalize(this);
    }
}
