using System.Text.Json;
using BlazorBlueprint.Components;
using Microsoft.AspNetCore.Components;
using static BlazorBlueprint.Tests.Charts.ChartHarness<BlazorBlueprint.Components.BbBarChart>;

namespace BlazorBlueprint.Tests.Charts;

/// <summary>
/// #670: hooks to style a chart from CSS, a bar's fill, outline and hover, and hiding series.
/// </summary>
public sealed class SeriesStyleTests
{
    private static readonly object[] Rows = [new Row("Jan", 10, 4, "green"), new Row("Feb", -2, 6, "blue")];

    [Fact]
    public void TheTooltipHasAFixedClass()
    {
        using var chart = Render(Child<BbChartTooltip>(), Bar("New"));

        Assert.Equal("bb-chart-tooltip", chart.Option.GetProperty("tooltip").GetProperty("className").GetString());
    }

    [Theory]
    [InlineData(false, "vertical")]
    [InlineData(true, "horizontal")]
    public void ABarChartSaysWhichWayItRuns(bool horizontal, string orientation)
    {
        using var chart = new ChartHarness<BbBarChart>(p => p
            .Add(c => c.Data, Rows)
            .Add(c => c.Horizontal, horizontal)
            .Add(c => c.ChildContent, Children(Bar("Returning"))));

        Assert.Equal(orientation, chart.Container.GetAttribute("data-orientation"));
    }

    [Fact]
    public void OtherChartsHaveNoOrientation()
    {
        using var chart = new ChartHarness<BbLineChart>(p => p
            .Add(c => c.Data, Rows)
            .Add(c => c.ChildContent, Children(Child<BbLine>(("DataKey", "Returning")))));

        Assert.False(chart.Container.HasAttribute("data-orientation"));
    }

    [Fact]
    public void FillOpacityFadesTheFillButNotTheOutline()
    {
        using var chart = Render(Bar("Returning", ("Color", "var(--chart-1)"), ("FillOpacity", (double?)0.3), ("BorderWidth", (int?)2)));

        var item = Series(chart, 0).GetProperty("itemStyle");
        Assert.Equal("color-mix(in srgb, var(--chart-1) 30%, transparent)", BarFill(item.GetProperty("color")));
        Assert.Equal("var(--chart-1)", item.GetProperty("borderColor").GetString());
        Assert.Equal(2, item.GetProperty("borderWidth").GetInt32());
        Assert.False(item.TryGetProperty("opacity", out _));
    }

    [Fact]
    public void ABarWithNoColourTakesItsPaletteColour()
    {
        using var chart = Render(Bar("Returning", ("Name", "A")), Bar("Returning", ("Name", "B"), ("BorderWidth", (int?)1)));

        var palette = chart.Option.GetProperty("color");
        Assert.Equal(palette[1].GetString(), Series(chart, 1).GetProperty("itemStyle").GetProperty("borderColor").GetString());
    }

    [Fact]
    public void BorderColorOverridesTheOutline()
    {
        using var chart = Render(Bar("Returning", ("Color", "red"), ("BorderWidth", (int?)1), ("BorderColor", "black")));

        Assert.Equal("black", Series(chart, 0).GetProperty("itemStyle").GetProperty("borderColor").GetString());
    }

    [Fact]
    public void HoverFillOpacityTurnsHoverOnWithoutFadingTheOthers()
    {
        using var chart = Render(Bar("Returning", ("Color", "red"), ("HoverFillOpacity", (double?)0.8)));

        var emphasis = Series(chart, 0).GetProperty("emphasis");
        Assert.False(emphasis.TryGetProperty("disabled", out _));
        Assert.Equal("none", emphasis.GetProperty("focus").GetString());
        Assert.Equal("color-mix(in srgb, red 80%, transparent)", emphasis.GetProperty("itemStyle").GetProperty("color").GetString());
    }

    [Fact]
    public void ABarWithoutStylingKeepsHoverOff()
    {
        using var chart = Render(Bar("Returning"));

        Assert.True(Series(chart, 0).GetProperty("emphasis").GetProperty("disabled").GetBoolean());
    }

    [Fact]
    public void FillOpacityReachesBarsThatCarryTheirOwnStyle()
    {
        // A negative value makes every bar a data item with its own item style.
        using var chart = Render(Bar("New", ("Color", "red"), ("FillOpacity", (double?)0.5), ("BorderWidth", (int?)1)));

        var point = Series(chart, 0).GetProperty("data")[1].GetProperty("itemStyle");
        Assert.Equal("color-mix(in srgb, red 50%, transparent)", BarFill(point.GetProperty("color")));
        Assert.Equal("red", point.GetProperty("borderColor").GetString());
    }

    [Theory]
    [InlineData("Returning", false, false, null, "red")]
    [InlineData("Returning", true, false, null, "red")]
    [InlineData("Returning", false, true, null, "red")]
    [InlineData("New", false, false, null, "red")]
    [InlineData("New", true, true, null, "red")]
    [InlineData("Returning", false, false, "Fill", "green")]
    public void FillOpacityKeepsTheTooltipDotInTheFullColour(
        string dataKey, bool horizontal, bool stacked, string? fillKey, string dot)
    {
        // #689. "New" has a negative value, which like FillKey gives every bar its own item style.
        using var chart = new ChartHarness<BbBarChart>(p => p
            .Add(c => c.Data, Rows)
            .Add(c => c.Horizontal, horizontal)
            .Add(c => c.ChildContent, Children(Bar(dataKey,
                ("Color", "red"), ("Stacked", stacked), ("FillKey", fillKey), ("FillOpacity", (double?)0.35)))));

        var series = Series(chart, 0);
        var point = series.GetProperty("data")[0];
        var style = (point.ValueKind == JsonValueKind.Object ? point : series).GetProperty("itemStyle");

        Assert.Equal(dot, TooltipDot(style.GetProperty("color")));
        Assert.Equal($"color-mix(in srgb, {dot} 35%, transparent)", BarFill(style.GetProperty("color")));
    }

    [Fact]
    public void HoverFadesBetweenFillsOfTheSameKind()
    {
        // ECharts animates between two gradients, but jumps between a gradient and a colour.
        using var chart = Render(Bar("Returning",
            ("Color", "red"), ("FillOpacity", (double?)0.3), ("HoverFillOpacity", (double?)0.8)));

        var hover = Series(chart, 0).GetProperty("emphasis").GetProperty("itemStyle").GetProperty("color");
        Assert.Equal(JsonValueKind.Object, hover.ValueKind);
        Assert.Equal("color-mix(in srgb, red 80%, transparent)", BarFill(hover));
    }

    [Fact]
    public void AHiddenSeriesIsUnselectedInTheLegend()
    {
        using var chart = Render(
            Child<BbChartLegend>(),
            Bar("New", ("Name", "New")),
            Bar("Returning", ("Name", "Returning"), ("Hidden", true)));

        var selected = chart.Option.GetProperty("legend").GetProperty("selected");
        Assert.False(selected.GetProperty("Returning").GetBoolean());
        Assert.False(selected.TryGetProperty("New", out _));
        Assert.True(chart.Option.GetProperty("legend").GetProperty("show").GetBoolean());
    }

    [Fact]
    public void WithoutALegendAHiddenSeriesGetsOneThatIsNotShown()
    {
        using var chart = Render(Bar("Returning", ("Name", "Returning"), ("Hidden", true)));

        var legend = chart.Option.GetProperty("legend");
        Assert.False(legend.GetProperty("show").GetBoolean());
        Assert.False(legend.GetProperty("selected").GetProperty("Returning").GetBoolean());
    }

    [Fact]
    public void ShowingTheSeriesAgainClearsTheSelection()
    {
        using var chart = Render(Bar("Returning", ("Name", "Returning"), ("Hidden", true)));
        chart.Update(p => p.Add(c => c.ChildContent, Children(Bar("Returning", ("Name", "Returning"), ("Hidden", false)))));

        Assert.False(chart.Option.TryGetProperty("legend", out var legend) && legend.ValueKind != System.Text.Json.JsonValueKind.Null);
    }

    [Fact]
    public void HiddenNamesHidePieSlices()
    {
        using var chart = new ChartHarness<BbPieChart>(p => p
            .Add(c => c.Data, Rows)
            .Add(c => c.ChildContent, Children(
                Child<BbChartLegend>(),
                Child<BbPie>(("DataKey", "Returning"), ("NameKey", "Month"), ("HiddenNames", (IReadOnlyCollection<string>)["Feb"])))));

        Assert.False(chart.Option.GetProperty("legend").GetProperty("selected").GetProperty("Feb").GetBoolean());
    }

    /// <summary>The colour ECharts gives a tooltip's dot: the fill, or a gradient's first stop.</summary>
    private static string? TooltipDot(JsonElement color) =>
        color.ValueKind == JsonValueKind.String
            ? color.GetString()
            : color.GetProperty("colorStops")[0].GetProperty("color").GetString();

    /// <summary>
    /// The one colour a fill paints a bar in. Of a gradient, the stops within the bar must agree,
    /// and any other colour must end before the bar's edge, where antialiasing would show it.
    /// </summary>
    private static string? BarFill(JsonElement color)
    {
        if (color.ValueKind == JsonValueKind.String)
        {
            return color.GetString();
        }

        double At(string name) => color.GetProperty(name).GetDouble();
        Assert.Equal(At("x"), At("x2"));
        var stops = color.GetProperty("colorStops").EnumerateArray()
            .Select(s => (
                Y: At("y") + (s.GetProperty("offset").GetDouble() * (At("y2") - At("y"))),
                Color: s.GetProperty("color").GetString()))
            .ToList();
        var fill = stops[^1].Color;
        var start = stops.FindIndex(s => s.Color == fill);
        Assert.All(stops.Skip(start), s => Assert.Equal(fill, s.Color));
        Assert.True(stops[start].Y < 0, "The full colour must end outside the bar.");
        return fill;
    }

    private static JsonElement Series(ChartHarness<BbBarChart> chart, int index) =>
        chart.Option.GetProperty("series")[index];

    private static RenderFragment Bar(string key, params (string, object?)[] more) =>
        Child<BbBar>([("DataKey", key), .. more]);

    private static ChartHarness<BbBarChart> Render(params RenderFragment[] children) =>
        new(p => p.Add(c => c.Data, Rows).Add(c => c.ChildContent, Children(
            [Child<BbXAxis>(("DataKey", "Month")), Child<BbYAxis>(), .. children])));

    private sealed record Row(string Month, double New, double Returning, string Fill);
}
