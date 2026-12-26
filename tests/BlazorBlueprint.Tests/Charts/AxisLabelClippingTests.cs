using System.Text.Json;
using BlazorBlueprint.Components;
using Microsoft.AspNetCore.Components;

namespace BlazorBlueprint.Tests.Charts;

/// <summary>
/// #680: axis labels lost their tails at the bottom of a chart, and the first and last could run
/// past its sides.
/// </summary>
public sealed class AxisLabelClippingTests
{
    private static readonly object[] LongNames = [new Row("1 jun 2026", 9000), new Row("1 dec 2026", 25000)];
    private static readonly object[] ShortNames = [new Row("Jan", 9000), new Row("Feb", 25000)];

    [Fact]
    public void EveryGridChartLeavesRoomBelowTheLabels()
    {
        Assert.Equal("4", Bottom<BbBarChart>());
        Assert.Equal("4", Bottom<BbLineChart>());
        Assert.Equal("4", Bottom<BbAreaChart>());
        Assert.Equal("4", Bottom<BbScatterChart>());
        Assert.Equal("4", Bottom<BbCandlestickChart>());
        Assert.Equal("4", Bottom<BbChart>());
    }

    [Fact]
    public void AGridLeavesTheSameRoomUnlessTold()
    {
        Assert.Equal("4", Bottom<BbBarChart>(ChartHarness<BbBarChart>.Child<BbGrid>()));
        Assert.Equal("0", Bottom<BbBarChart>(ChartHarness<BbBarChart>.Child<BbGrid>(("Bottom", "0"))));
    }

    [Fact]
    public void AHorizontalBarChartKeepsItsEndNumbersInside()
    {
        using var chart = new ChartHarness<BbBarChart>(p => p
            .Add(c => c.Data, ShortNames)
            .Add(c => c.Horizontal, true)
            .Add(c => c.ChildContent, Axes<BbBarChart>()));

        AssertAligned(XLabel(chart.Option), "left", "right");
        AssertAligned(chart.Option.GetProperty("yAxis").GetProperty("axisLabel"), null, null);
    }

    [Fact]
    public void ALineChartKeepsLongEndCategoriesInside()
    {
        var label = LineLabel(LongNames);

        AssertAligned(label, "left", "right");
        Assert.True(label.GetProperty("showMinLabel").GetBoolean());
    }

    [Fact]
    public void ShortCategoriesThatFitStayCentred() =>
        AssertAligned(LineLabel(ShortNames), null, null);

    [Fact]
    public void ALargerFontNeedsMoreRoom() =>
        AssertAligned(LineLabel(ShortNames, ("LabelFontSize", (int?)20)), "left", "right");

    [Fact]
    public void RotatedLabelsAreLeftAlone() =>
        AssertAligned(LineLabel(LongNames, ("LabelRotate", (int?)45)), null, null);

    [Fact]
    public void CategoriesCentredInTheirBandsAreLeftAlone() =>
        AssertAligned(LineLabel(LongNames, ("BoundaryGap", (bool?)true)), null, null);

    [Fact]
    public void AWideEnoughMarginKeepsTheLabelCentred()
    {
        using var chart = new ChartHarness<BbLineChart>(p => p
            .Add(c => c.Data, LongNames)
            .Add(c => c.ChildContent, Axes<BbLineChart>(ChartHarness<BbLineChart>.Child<BbGrid>(("Right", "60")))));

        AssertAligned(XLabel(chart.Option), "left", null);
    }

    [Fact]
    public void ATimeAxisKeepsItsOwnChoiceOfFirstLabel()
    {
        var label = LineLabel(LongNames, ("Type", AxisType.Time));

        AssertAligned(label, "left", "right");
        Assert.False(label.TryGetProperty("showMinLabel", out _));
    }

    private static JsonElement LineLabel(object[] data, params (string, object?)[] axis)
    {
        using var chart = new ChartHarness<BbLineChart>(p => p
            .Add(c => c.Data, data)
            .Add(c => c.ChildContent, ChartHarness<BbLineChart>.Children(
                ChartHarness<BbLineChart>.Child<BbXAxis>([("DataKey", "Name"), .. axis]),
                ChartHarness<BbLineChart>.Child<BbYAxis>())));
        return XLabel(chart.Option);
    }

    private static string? Bottom<TChart>(params RenderFragment[] extra) where TChart : BbChartBase
    {
        using var chart = new ChartHarness<TChart>(p => p
            .Add(c => c.Data, ShortNames)
            .Add(c => c.ChildContent, Axes<TChart>(extra)));
        return chart.Option.GetProperty("grid").GetProperty("bottom").GetString();
    }

    private static RenderFragment Axes<TChart>(params RenderFragment[] extra) where TChart : BbChartBase =>
        ChartHarness<TChart>.Children(
        [
            ChartHarness<TChart>.Child<BbXAxis>(("DataKey", "Name")),
            ChartHarness<TChart>.Child<BbYAxis>(),
            .. extra,
        ]);

    private static JsonElement XLabel(JsonElement option) =>
        option.GetProperty("xAxis").GetProperty("axisLabel");

    private static void AssertAligned(JsonElement label, string? min, string? max)
    {
        Assert.Equal(min, label.TryGetProperty("alignMinLabel", out var first) ? first.GetString() : null);
        Assert.Equal(max, label.TryGetProperty("alignMaxLabel", out var last) ? last.GetString() : null);
    }

    private sealed record Row(string Name, double Revenue);
}
