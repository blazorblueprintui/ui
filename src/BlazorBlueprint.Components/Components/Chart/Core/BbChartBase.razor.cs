using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using BlazorBlueprint.Primitives.Services;

namespace BlazorBlueprint.Components;

public abstract partial class BbChartBase : ComponentBase, IAsyncDisposable
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private IJSObjectReference? jsModule;
    private DotNetObjectReference<BbChartBase>? dotNetRef;
    private bool clickHandlersEnabled;
    private bool jsInitialized;
    private bool disposed;
    private readonly string chartId = Guid.NewGuid().ToString("N");
    private readonly List<IChartComponent> registeredComponents = [];
    private bool hasRenderedOnce;
    private string? lastSerializedJson;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public object? Data { get; set; }

    [Parameter]
    public ChartConfig? Config { get; set; }

    /// <summary>
    /// Invoked when a data point is clicked, with the series, index and value of the point.
    /// </summary>
    /// <remarks>
    /// <see cref="ChartClickEventArgs.DataIndex"/> maps straight back to the position in the
    /// collection you bound, which is what makes a drill-down straightforward.
    /// No interop is set up at all unless this or <see cref="OnChartClick"/> has a handler.
    /// </remarks>
    [Parameter]
    public EventCallback<ChartClickEventArgs> OnDataPointClick { get; set; }

    /// <summary>
    /// Invoked when the chart is clicked away from any data point — useful for clearing a
    /// selection made through <see cref="OnDataPointClick"/>.
    /// </summary>
    /// <remarks>
    /// A click on a data point raises <see cref="OnDataPointClick"/> only; the two never both fire
    /// for one click.
    /// </remarks>
    [Parameter]
    public EventCallback OnChartClick { get; set; }

    [Parameter]
    public string Height { get; set; } = "350px";

    [Parameter]
    public string Width { get; set; } = "100%";

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? Title { get; set; }

    [Parameter]
    public bool EnableAnimations { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the chart's data is still loading.
    /// </summary>
    /// <remarks>
    /// While true, a skeleton covers the chart at its own size, the container carries
    /// <c>aria-busy="true"</c> and <c>data-state="loading"</c>, and screen readers hear
    /// "Loading chart" (the <c>Chart.Loading</c> localization key). The chart draws as soon as
    /// it turns false.
    /// </remarks>
    [Parameter]
    public bool IsLoading { get; set; }

    /// <summary>
    /// Gets or sets what the skeleton draws while <see cref="IsLoading"/> is true.
    /// </summary>
    /// <remarks>
    /// <see cref="ChartLoadingVariant.Shape"/> (the default) draws a muted outline of the chart's
    /// type: columns or bars for a bar chart, a line, an area, or a ring for a pie, radial, gauge,
    /// rose or radar chart. Chart types with no outline of their own draw a block.
    /// </remarks>
    [Parameter]
    public ChartLoadingVariant LoadingVariant { get; set; } = ChartLoadingVariant.Shape;

    /// <summary>
    /// Gets or sets content shown in place of the skeleton while <see cref="IsLoading"/> is true.
    /// </summary>
    /// <remarks>
    /// It fills the chart's area. When set, <see cref="LoadingVariant"/> is ignored.
    /// </remarks>
    [Parameter]
    public RenderFragment? LoadingTemplate { get; set; }

    /// <summary>
    /// Gets or sets the culture the chart formats its numbers in.
    /// </summary>
    /// <remarks>
    /// Axis labels, tooltip values and bar labels use its digit grouping and decimal separator,
    /// and its currency for <c>C</c> formats. When null, the current culture.
    /// </remarks>
    [Parameter]
    public CultureInfo? Culture { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    internal abstract string DataSlot { get; }

    internal abstract string SeriesType { get; }

    /// <summary>
    /// When true, XAxis composable writes to option.YAxis and YAxis composable writes to option.XAxis.
    /// Used by BarChart when Horizontal is true to swap category/value axes.
    /// </summary>
    internal virtual bool SwapAxes => false;

    internal abstract void ApplyChartDefaults(EChartsOption option);

    internal void RegisterComponent(IChartComponent component)
    {
        registeredComponents.Add(component);
        if (hasRenderedOnce)
        {
            StateHasChanged();
        }
    }

    internal void UnregisterComponent(IChartComponent component) =>
        registeredComponents.Remove(component);

    private EChartsOption BuildOption()
    {
        var option = new EChartsOption
        {
            Animation = EnableAnimations,
            NumberFormat = ChartValueFormat.For(Culture ?? CultureInfo.CurrentCulture)
        };

        if (!string.IsNullOrEmpty(Title))
        {
            option.AddTitle(new EChartsTitleOption
            {
                Text = Title
            });
        }

        ApplyChartDefaults(option);

        foreach (var component in registeredComponents)
        {
            component.ApplyTo(option);
        }

        if (option.Color == null || option.Color.Count == 0)
        {
            option.Color = new List<object>(ChartColor.DefaultColors);
        }

        ApplyBarStyles(option);
        ApplyHiddenSeries(option);
        ApplyReferenceLines(option);
        AdjustLayoutForLegend(option);
        KeepEndLabelsInside(option);

        return option;
    }

    /// <summary>The outline the loading skeleton draws for this chart type.</summary>
    internal virtual ChartSkeletonShape SkeletonShape => ChartSkeletonShape.Block;

    private string SkeletonVariantName => LoadingVariant == ChartLoadingVariant.Block ? "block" : "shape";

    private static readonly int[] ColumnHeights = [55, 80, 45, 70, 90, 60];

    private static readonly int[] BarLengths = [90, 75, 60, 45, 30];

    private const string LinePath = "M 0 70 C 15 55, 25 40, 38 48 S 60 75, 72 50 S 90 25, 100 30";

    /// <summary>
    /// Value of the container's <c>data-orientation</c>, for charts that have one.
    /// </summary>
    internal virtual string? DataOrientation => null;

    /// <summary>
    /// Hides the series and pie slices marked hidden (#670) through the legend's selection, as a
    /// click on the legend would, so the others keep their colours. A chart with no
    /// <see cref="BbChartLegend"/> gets a legend that isn't shown, just to carry the selection.
    /// </summary>
    private static void ApplyHiddenSeries(EChartsOption option)
    {
        var hidden = new List<string>();
        foreach (var series in option.Series)
        {
            if (series.Hidden && series.Name is { } name)
            {
                hidden.Add(name);
            }

            if (series.HiddenNames is { } names)
            {
                hidden.AddRange(names);
            }
        }

        if (hidden.Count == 0)
        {
            return;
        }

        option.Legend ??= new EChartsLegendOption { Show = false };
        option.Legend.Selected ??= [];
        foreach (var name in hidden)
        {
            option.Legend.Selected[name] = false;
        }
    }

    /// <summary>
    /// Draws the <see cref="BbReferenceLine"/>s (#667) as a mark line on a series of their own,
    /// so hiding a data series doesn't hide them. That series has no name, no tooltip and nothing
    /// to draw, apart from one invisible point at each value line's value, which makes the value
    /// axis grow to show a line that lies beyond the data.
    /// </summary>
    private static void ApplyReferenceLines(EChartsOption option)
    {
        if (option.ReferenceLines.Count == 0 || option.XAxis is null || option.YAxis is null)
        {
            return;
        }

        // The value axis is the y axis, unless a horizontal bar chart swapped them.
        var valueOnX = option.YAxis.Type != "value" && option.XAxis.Type == "value";
        var categoryAxis = valueOnX ? option.YAxis : option.XAxis;
        var categoryKey = valueOnX ? "yAxis" : "xAxis";
        var valueKey = valueOnX ? "xAxis" : "yAxis";
        var categoryIsCategory = categoryAxis.Type is null or "category";

        var marks = new List<Dictionary<string, object?>>();
        var points = new List<object?>();
        foreach (var line in option.ReferenceLines)
        {
            var mark = new Dictionary<string, object?>
            {
                [line.Axis == ReferenceLineAxis.Value ? valueKey : categoryKey] =
                    line.Axis == ReferenceLineAxis.Value ? line.Value : line.Category,
                ["lineStyle"] = new EChartsLineStyleOption
                {
                    Color = line.Color,
                    Width = line.Width,
                    Type = line.Dashed ? "dashed" : "solid"
                },
                ["label"] = line.Label is null
                    ? new EChartsLabelOption { Show = false }
                    : new EChartsLabelOption
                    {
                        Show = true,
                        Formatter = line.Label,
                        Position = line.LabelPosition switch
                        {
                            ReferenceLineLabelPosition.Start => "insideStartTop",
                            ReferenceLineLabelPosition.Middle => "insideMiddleTop",
                            _ => "insideEndTop"
                        },
                        Color = line.Color,
                        FontSize = 11
                    }
            };
            marks.Add(mark);

            if (line.Axis == ReferenceLineAxis.Value && categoryIsCategory)
            {
                points.Add(valueOnX ? new object[] { line.Value, 0 } : new object[] { 0, line.Value });
            }
        }

        // With no list of names of its own, a legend lists every series, this one included.
        if (option.Legend is { Show: true, Data: null } legend)
        {
            legend.Data = option.Series.Select(s => s.Name).OfType<string>().Distinct().ToList();
        }

        option.Series.Add(new EChartsSeriesOption
        {
            Type = "line",
            Data = points,
            Symbol = "none",
            ShowSymbol = false,
            Silent = true,
            Tooltip = new Dictionary<string, object> { ["show"] = false },
            LineStyle = new EChartsLineStyleOption { Width = 0 },
            MarkLine = new EChartsMarkLineOption { Data = marks }
        });
    }

    /// <summary>
    /// Applies a bar's <see cref="BbBar.FillOpacity"/>, outline and hover fill (#670). Done here
    /// rather than in the bar, because a bar with no colour of its own takes one from the palette,
    /// and only the chart knows which.
    /// </summary>
    private static void ApplyBarStyles(EChartsOption option)
    {
        for (var i = 0; i < option.Series.Count; i++)
        {
            var series = option.Series[i];
            if (series.BarStyle is not { } style)
            {
                continue;
            }

            var itemStyle = series.ItemStyle ??= new EChartsItemStyleOption();
            var color = itemStyle.Color as string ?? PaletteColor(option, i);
            StyleBar(itemStyle, color, style);

            if (style.HoverFillOpacity is { } hover && color is not null)
            {
                series.Emphasis = new EChartsEmphasisOption
                {
                    Focus = "none",
                    ItemStyle = new EChartsItemStyleOption { Color = HoverFill(color, hover, style) }
                };
            }

            // Bars with per-item colours (FillKey) or negative values carry their own item style.
            foreach (var item in series.Data ?? [])
            {
                if (item is not Dictionary<string, object?> point
                    || point.GetValueOrDefault("itemStyle") is not Dictionary<string, object?> pointStyle)
                {
                    continue;
                }

                var pointColor = pointStyle.GetValueOrDefault("color") as string ?? color;
                if (style.FillOpacity is { } fill && pointColor is not null)
                {
                    pointStyle["color"] = FadedFill(pointColor, fill);
                }

                if (style.BorderWidth is { } width)
                {
                    pointStyle["borderWidth"] = width;
                    pointStyle["borderColor"] = style.BorderColor ?? pointColor;
                }

                if (style.HoverFillOpacity is { } pointHover && pointColor is not null)
                {
                    point["emphasis"] = new Dictionary<string, object?>
                    {
                        ["itemStyle"] = new Dictionary<string, object?> { ["color"] = HoverFill(pointColor, pointHover, style) }
                    };
                }
            }
        }
    }

    private static void StyleBar(EChartsItemStyleOption itemStyle, string? color, BarStyle style)
    {
        if (style.FillOpacity is { } fill && color is not null)
        {
            itemStyle.Color = FadedFill(color, fill);
        }

        if (style.BorderWidth is { } width)
        {
            itemStyle.BorderWidth = width;
            itemStyle.BorderColor = style.BorderColor ?? color;
        }
    }

    /// <summary>
    /// A bar's fill at the given opacity, with the tooltip's dot left in the full colour (#689).
    /// ECharts gives the dot the bar's fill, or a gradient's first stop. So this is a gradient of
    /// one flat colour, whose first stop is the full colour and has no width. It starts a bar's
    /// height above the bar, since at the bar's edge antialiasing could show that stop as a line.
    /// </summary>
    private static EChartsLinearGradient FadedFill(string color, double opacity)
    {
        var faded = WithOpacity(color, opacity);
        return new EChartsLinearGradient
        {
            Y = -1,
            Y2 = 1,
            ColorStops =
            [
                new EChartsColorStop { Offset = 0, Color = color },
                new EChartsColorStop { Offset = 0, Color = faded },
                new EChartsColorStop { Offset = 1, Color = faded }
            ]
        };
    }

    /// <summary>
    /// The fill under the pointer: the same kind as the bar's own fill, because ECharts doesn't
    /// animate between a gradient and a plain colour.
    /// </summary>
    private static object HoverFill(string color, double opacity, BarStyle style) =>
        style.FillOpacity is null ? WithOpacity(color, opacity) : FadedFill(color, opacity);

    /// <summary>
    /// The palette colour ECharts gives the series at <paramref name="index"/>. ECharts hands out
    /// palette colours by series name, in the order the names first appear.
    /// </summary>
    private static string? PaletteColor(EChartsOption option, int index)
    {
        if (option.Color is not { Count: > 0 } palette)
        {
            return null;
        }

        var names = new List<string>();
        for (var i = 0; i <= index; i++)
        {
            var key = option.Series[i].Name ?? $"\0{i}";
            if (!names.Contains(key))
            {
                names.Add(key);
            }
        }

        var target = option.Series[index].Name ?? $"\0{index}";
        return palette[names.IndexOf(target) % palette.Count] as string;
    }

    /// <summary>
    /// A colour at the given opacity. The chart resolves CSS variables in the browser, so this
    /// mixes with transparent in CSS rather than working out the colour here.
    /// </summary>
    internal static string WithOpacity(string color, double opacity) =>
        string.Create(CultureInfo.InvariantCulture, $"color-mix(in srgb, {color} {Math.Round(opacity * 100, 1)}%, transparent)");

    /// <summary>
    /// Adjusts chart layout when a visible legend is present.
    /// The legend uses <c>type: "scroll"</c> so its height is bounded regardless of item count.
    /// We apply a uniform offset to push chart content away from the legend edge.
    /// </summary>
    private static void AdjustLayoutForLegend(EChartsOption option)
    {
        if (option.Legend?.Show != true)
        {
            return;
        }

        if (option.Legend.Orient == "vertical")
        {
            ReserveRoomForSideLegend(option);
            return;
        }

        var legendAtBottom = option.Legend.Bottom != null;
        var legendAtTop = option.Legend.Top != null;

        if (!legendAtBottom && !legendAtTop)
        {
            return;
        }

        // The scroll legend has a fixed single-row height (~30px).
        // Shift chart content away from that edge by a consistent amount.
        const string gridPadding = "30";
        var centerY = legendAtBottom ? "45%" : "55%";

        // Grid-based charts (Line, Bar, Area): add margin to the grid
        if (option.Grid != null)
        {
            if (legendAtBottom)
            {
                option.Grid.Bottom = gridPadding;
            }
            else
            {
                option.Grid.Top = gridPadding;
            }
        }

        // Center-based charts (Pie): shift center and shrink radius
        foreach (var series in option.Series)
        {
            if (series.Type is "pie" or "funnel" && series.Center == null)
            {
                series.Center = ["50%", centerY];
                ShrinkPieRadius(series, 0.85);
            }
            // A sankey places itself rather than sitting in the grid, so it has to be told to
            // leave the legend's edge alone or the two draw over each other.
            else if (series.Type is "sankey")
            {
                if (legendAtBottom)
                {
                    series.Bottom = gridPadding;
                }
                else
                {
                    series.Top = gridPadding;
                }
            }
        }

        // Radar: shift center and shrink radius
        if (option.Radar != null && option.Radar.Center == null)
        {
            option.Radar.Center = ["50%", centerY];
            option.Radar.Radius = "65%";
        }
    }

    /// <summary>
    /// Keeps a legend on the left or right off the plot (#669). The grid's side grows by the
    /// legend's width, unless a <see cref="BbGrid"/> set the grid, in which case the app has
    /// already chosen its margins. A pie or funnel moves its centre away from the legend instead.
    /// </summary>
    private static void ReserveRoomForSideLegend(EChartsOption option)
    {
        var legend = option.Legend!;
        var onLeft = legend.Left != null;
        var width = legend.ReservedWidth ?? EstimateLegendWidth(option);

        if (option.Grid is { SetByComponent: false } grid)
        {
            var side = onLeft ? grid.Left : grid.Right;
            var room = (MarginInPixels(side) + width).ToString(CultureInfo.InvariantCulture);
            if (onLeft)
            {
                grid.Left = room;
            }
            else
            {
                grid.Right = room;
            }
        }

        foreach (var series in option.Series)
        {
            if (series.Type is "pie" or "funnel" && series.Center == null)
            {
                series.Center = [onLeft ? "60%" : "40%", "50%"];
                ShrinkPieRadius(series, 0.85);
            }
        }
    }

    /// <summary>
    /// A legend's width from its longest entry: about 7px a character at the legend's 12px font,
    /// plus the 25px mark, its 5px gap and the legend's padding. Bounded so a long name can't take
    /// the plot.
    /// </summary>
    private static int EstimateLegendWidth(EChartsOption option)
    {
        var names = option.Legend?.Data
            ?? option.Series.Select(s => s.Name).OfType<string>().ToList();
        var longest = names.Count == 0 ? 0 : names.Max(n => n.Length);
        return Math.Clamp((longest * 7) + 40, 48, 240);
    }

    /// <summary>
    /// Keeps the first and last labels of the horizontal axis inside the chart (#680). ECharts
    /// centres each label on its tick, so where the axis runs to the edge of the plot, half of an
    /// end label has to fit in the grid's margin. One that may not fit starts or ends at the edge
    /// of the plot instead. Runs after <see cref="AdjustLayoutForLegend"/>, which can widen a margin.
    /// </summary>
    private static void KeepEndLabelsInside(EChartsOption option)
    {
        // Rotated labels already hang from one end, so aligning them would push them into the plot.
        if (option.Grid is not { } grid
            || option.XAxis is not { Show: not false, AxisLabel: { Show: not false, Rotate: null or 0 } label } axis)
        {
            return;
        }

        // With a boundary gap, a category's label sits in the middle of its band, not at the edge.
        var isCategory = axis.Type is null or "category";
        if (isCategory && axis.BoundaryGap is not false)
        {
            return;
        }

        var categories = isCategory ? axis.Data : null;
        var fontSize = label.FontSize ?? 12;

        if (HalfLabelWidth(categories?.FirstOrDefault(), fontSize) > MarginInPixels(grid.Left))
        {
            label.AlignMinLabel = "left";

            // When only two labels fit and they overlap, ECharts drops both unless one is preferred.
            // A time axis hides its first label by default, because it can fall between two ticks.
            label.ShowMinLabel = axis.Type == "time" ? null : true;
        }

        if (HalfLabelWidth(categories?.LastOrDefault(), fontSize) > MarginInPixels(grid.Right))
        {
            label.AlignMaxLabel = "right";
        }
    }

    /// <summary>
    /// Half a label's width, at about 7px a character for a 12px font and a full em for East Asian
    /// characters. The browser writes the labels of a value or time axis, so for those
    /// (<paramref name="text"/> is null) it assumes a long number.
    /// </summary>
    private static double HalfLabelWidth(string? text, int fontSize)
    {
        const int longNumber = 12;
        var ems = text is null
            ? longNumber * 7 / 12.0
            : text.Sum(c => c >= '\u1100' ? 1 : 7 / 12.0);
        return ems * fontSize / 2;
    }

    /// <summary>A grid margin in pixels. A percentage isn't known here, so it counts as the default 12.</summary>
    private static int MarginInPixels(string? margin) =>
        int.TryParse(margin, NumberStyles.Integer, CultureInfo.InvariantCulture, out var px) ? px : 12;

    private static void ShrinkPieRadius(EChartsSeriesOption series, double scale)
    {
        if (series.Radius is object[] arr)
        {
            if (arr.Length == 2 && arr[1] is string outer && outer.EndsWith('%'))
            {
                var val = int.Parse(outer.TrimEnd('%'), System.Globalization.CultureInfo.InvariantCulture);
                arr[1] = $"{(int)(val * scale)}%";
            }
        }
        else if (series.Radius is string single && single.EndsWith('%'))
        {
            var val = int.Parse(single.TrimEnd('%'), System.Globalization.CultureInfo.InvariantCulture);
            series.Radius = $"{(int)(val * scale)}%";
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            hasRenderedOnce = true;
            await InitializeChartAsync();
        }
        else
        {
            await UpdateChartAsync();
        }
    }

    private async Task InitializeChartAsync()
    {
        try
        {
            jsModule = await JsModules.GetAsync(JS, "./_content/BlazorBlueprint.Components/js/echarts-renderer.js");

            var option = BuildOption();
            var json = JsonSerializer.Serialize(option, SerializerOptions);
            lastSerializedJson = json;

            using var document = JsonDocument.Parse(json);
            var serialized = document.RootElement.Clone();

            // Only hand JS a reference when something is listening, so a chart with no handlers
            // costs nothing extra and needs no disposal.
            if (OnDataPointClick.HasDelegate || OnChartClick.HasDelegate)
            {
                dotNetRef ??= DotNetObjectReference.Create(this);
            }

            await jsModule.InvokeVoidAsync("initialize", chartId, serialized, dotNetRef);
            jsInitialized = true;
            clickHandlersEnabled = dotNetRef is not null;
        }
        catch (Exception ex) when (ex is JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
        {
            // Expected during circuit disconnect in Blazor Server
        }
        catch (InvalidOperationException)
        {
            // JS interop not available during prerendering
        }
    }

    private async Task UpdateChartAsync()
    {
        if (disposed || !jsInitialized || jsModule == null)
        {
            return;
        }

        try
        {
            var enableClicks = OnDataPointClick.HasDelegate || OnChartClick.HasDelegate;
            if (enableClicks != clickHandlersEnabled)
            {
                if (enableClicks)
                {
                    dotNetRef ??= DotNetObjectReference.Create(this);
                }
                await jsModule.InvokeVoidAsync("setClickHandler", chartId, enableClicks ? dotNetRef : null);
                clickHandlersEnabled = enableClicks;
            }

            var option = BuildOption();
            var json = JsonSerializer.Serialize(option, SerializerOptions);

            if (json == lastSerializedJson)
            {
                return;
            }

            lastSerializedJson = json;

            using var document = JsonDocument.Parse(json);
            var serialized = document.RootElement.Clone();

            await jsModule.InvokeVoidAsync("update", chartId, serialized);
        }
        catch (Exception ex) when (ex is JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
        {
            // Expected during circuit disconnect in Blazor Server
        }
        catch (InvalidOperationException)
        {
            // JS interop not available during prerendering
        }
    }

    private string ContainerCssClass => ClassNames.cn("bb:relative bb:w-full", Class);

    private string ContainerStyle => $"height: {Height}; width: {Width};";

    /// <summary>
    /// The chart's own size followed by the consumer's style, so a supplied <c>style</c> adds to it
    /// rather than replacing it.
    /// </summary>
    /// <remarks>
    /// The splat used to overwrite the height and width the chart needs to size its canvas, leaving
    /// it with no measurable box.
    /// </remarks>
    private string? MergedContainerStyle => InlineStyleMerge.Merge(ContainerStyle, AdditionalAttributes);

    /// <summary>Called from JS when a data point is clicked. Not part of the public API.</summary>
    [JSInvokable]
    public async Task HandleDataPointClick(ChartClickEventArgs args)
    {
        if (disposed || !OnDataPointClick.HasDelegate)
        {
            return;
        }

        await OnDataPointClick.InvokeAsync(args);
    }

    /// <summary>Called from JS when the chart is clicked away from a data point. Not part of the public API.</summary>
    [JSInvokable]
    public async Task HandleChartClick()
    {
        if (disposed || !OnChartClick.HasDelegate)
        {
            return;
        }

        await OnChartClick.InvokeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        disposed = true;

        if (jsModule != null)
        {
            try
            {
                await jsModule.InvokeVoidAsync("dispose", chartId);
            }
            catch (Exception ex) when (ex is JSDisconnectedException or JSException or TaskCanceledException or ObjectDisposedException)
            {
                // Circuit disconnected, ignore
            }
            catch (InvalidOperationException)
            {
                // JS interop not available
            }
        }

        dotNetRef?.Dispose();
        dotNetRef = null;

        GC.SuppressFinalize(this);
    }
}
