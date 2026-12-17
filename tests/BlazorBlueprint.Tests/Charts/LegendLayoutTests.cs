using System.Globalization;
using BlazorBlueprint.Components;
using BlazorBlueprint.Primitives;
using Bunit;
using Microsoft.AspNetCore.Components;
using static BlazorBlueprint.Tests.Charts.ChartHarness<BlazorBlueprint.Components.BbBarChart>;

namespace BlazorBlueprint.Tests.Charts;

/// <summary>
/// #669: a legend at the top or bottom can sit at either end, and one on a side no longer covers
/// the plot.
/// </summary>
public sealed class LegendLayoutTests
{
    private static readonly object[] Rows = [new Row("Jan", 10, 4), new Row("Feb", 12, 6)];

    [Theory]
    [InlineData(LegendAlign.Start, "left", "0")]
    [InlineData(LegendAlign.Center, "left", "center")]
    [InlineData(LegendAlign.End, "right", "0")]
    public void AlignPlacesATopLegendAlongItsEdge(LegendAlign align, string side, string value)
    {
        using var chart = Render(Legend(LegendPosition.Top, ("Align", align)));

        var legend = chart.Option.GetProperty("legend");
        Assert.Equal(value, legend.GetProperty(side).GetString());
        Assert.Equal("0", legend.GetProperty("top").GetString());
    }

    [Fact]
    public void StartIsTheRightEdgeInARightToLeftLayout()
    {
        var rtl = new DirectionContext { Direction = TextDirection.RightToLeft };
        using var chart = new ChartHarness<BbBarChart>(p => p
            .Add(c => c.Data, Rows)
            .Add(c => c.ChildContent, (RenderFragment)(b =>
            {
                b.OpenComponent<CascadingValue<DirectionContext>>(0);
                b.AddAttribute(1, "Value", rtl);
                b.AddAttribute(2, "ChildContent", Series(Legend(LegendPosition.Bottom, ("Align", LegendAlign.Start))));
                b.CloseComponent();
            })));

        var legend = chart.Option.GetProperty("legend");
        Assert.Equal("0", legend.GetProperty("right").GetString());
        Assert.False(legend.TryGetProperty("left", out _));
    }

    [Fact]
    public void ARightLegendLeavesRoomForItsLongestName()
    {
        using var chart = Render(Legend(LegendPosition.Right));

        // "Returning visitors" is 18 characters: 18 * 7 + 40, on top of the default 12px margin.
        var grid = chart.Option.GetProperty("grid");
        Assert.Equal((12 + (18 * 7) + 40).ToString(CultureInfo.InvariantCulture), grid.GetProperty("right").GetString());
        Assert.Equal("12", grid.GetProperty("left").GetString());
    }

    [Fact]
    public void WidthSetsTheRoomForALeftLegend()
    {
        using var chart = Render(Legend(LegendPosition.Left, ("Width", (int?)100)));

        Assert.Equal("112", chart.Option.GetProperty("grid").GetProperty("left").GetString());
    }

    [Fact]
    public void AGridSetByTheAppIsLeftAlone()
    {
        using var chart = Render(
            Legend(LegendPosition.Right),
            Child<BbGrid>(("Right", "40")));

        Assert.Equal("40", chart.Option.GetProperty("grid").GetProperty("right").GetString());
    }

    [Fact]
    public void ATopLegendStillPushesThePlotDown()
    {
        using var chart = Render(Legend(LegendPosition.Top));

        Assert.Equal("30", chart.Option.GetProperty("grid").GetProperty("top").GetString());
        Assert.Equal("12", chart.Option.GetProperty("grid").GetProperty("right").GetString());
    }

    private static RenderFragment Legend(LegendPosition position, params (string, object?)[] more) =>
        Child<BbChartLegend>([("Position", position), .. more]);

    private static RenderFragment Series(params RenderFragment[] extra) => Children(
        [
            Child<BbXAxis>(("DataKey", "Month")),
            Child<BbYAxis>(),
            Child<BbBar>(("DataKey", "New"), ("Name", "New visitors")),
            Child<BbBar>(("DataKey", "Returning"), ("Name", "Returning visitors")),
            .. extra,
        ]);

    private static ChartHarness<BbBarChart> Render(params RenderFragment[] extra) =>
        new(p => p.Add(c => c.Data, Rows).Add(c => c.ChildContent, Series(extra)));

    private sealed record Row(string Month, double New, double Returning);
}
