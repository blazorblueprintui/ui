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
            Animation = EnableAnimations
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

        AdjustLayoutForLegend(option);

        return option;
    }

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
            var margin = int.TryParse(side, NumberStyles.Integer, CultureInfo.InvariantCulture, out var px) ? px : 12;
            var room = (margin + width).ToString(CultureInfo.InvariantCulture);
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

    private string ContainerCssClass => ClassNames.cn("bb:w-full", Class);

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
