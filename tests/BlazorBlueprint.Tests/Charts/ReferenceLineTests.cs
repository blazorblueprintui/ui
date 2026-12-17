using System.Text.Json;
using BlazorBlueprint.Components;
using Microsoft.AspNetCore.Components;
using static BlazorBlueprint.Tests.Charts.ChartHarness<BlazorBlueprint.Components.BbBarChart>;

namespace BlazorBlueprint.Tests.Charts;

/// <summary>
/// #667: a reference line runs across the plot, outside the tooltip and the legend.
/// </summary>
public sealed class ReferenceLineTests
{
    private static readonly object[] Rows = [new Row("W1", 30), new Row("W2", 35)];

    [Fact]
    public void AValueLineIsAMarkLineOnTheValueAxis()
    {
        using var chart = Render(false, Child<BbReferenceLine>(("Value", 32d), ("Label", "Planned")));

        var mark = MarkLine(chart);
        Assert.True(mark.GetProperty("silent").GetBoolean());
        var line = mark.GetProperty("data")[0];
        Assert.Equal(32, line.GetProperty("yAxis").GetDouble());
        Assert.Equal("dashed", line.GetProperty("lineStyle").GetProperty("type").GetString());
        Assert.Equal("var(--muted-foreground)", line.GetProperty("lineStyle").GetProperty("color").GetString());
        Assert.Equal("Planned", line.GetProperty("label").GetProperty("formatter").GetString());
        Assert.Equal("insideEndTop", line.GetProperty("label").GetProperty("position").GetString());
    }

    [Fact]
    public void OnAHorizontalBarChartTheValueAxisIsX()
    {
        using var chart = Render(true, Child<BbReferenceLine>(("Value", 32d)));

        Assert.Equal(32, MarkLine(chart).GetProperty("data")[0].GetProperty("xAxis").GetDouble());
    }

    [Fact]
    public void ACategoryLineMarksTheCategory()
    {
        using var chart = Render(false, Child<BbReferenceLine>(("Axis", ReferenceLineAxis.Category), ("Category", "W2"), ("Dashed", false)));

        var line = MarkLine(chart).GetProperty("data")[0];
        Assert.Equal("W2", line.GetProperty("xAxis").GetString());
        Assert.Equal("solid", line.GetProperty("lineStyle").GetProperty("type").GetString());
        Assert.False(line.GetProperty("label").GetProperty("show").GetBoolean());
    }

    [Fact]
    public void TheValueAxisGrowsToShowALineBeyondTheData()
    {
        using var chart = Render(false, Child<BbReferenceLine>(("Value", 50d)));

        var point = Holder(chart).GetProperty("data")[0];
        Assert.Equal(50, point[1].GetDouble());
    }

    [Fact]
    public void TheLineStaysOutOfTheTooltipAndTheLegend()
    {
        using var chart = Render(false, Child<BbChartLegend>(), Child<BbReferenceLine>(("Value", 32d)));

        var holder = Holder(chart);
        Assert.False(holder.GetProperty("tooltip").GetProperty("show").GetBoolean());
        Assert.False(holder.TryGetProperty("name", out _));
        var legend = chart.Option.GetProperty("legend").GetProperty("data");
        Assert.Equal(["Hours"], legend.EnumerateArray().Select(n => n.GetString()));
    }

    [Fact]
    public void HidingTheDataSeriesLeavesTheLine()
    {
        using var chart = Render(false, Child<BbReferenceLine>(("Value", 32d)));
        chart.Update(p => p.Add(c => c.ChildContent, Children(
            Child<BbXAxis>(("DataKey", "Week")), Child<BbYAxis>(),
            Child<BbBar>(("DataKey", "Hours"), ("Name", "Hours"), ("Hidden", true)),
            Child<BbReferenceLine>(("Value", 32d)))));

        Assert.Equal(2, chart.Option.GetProperty("series").GetArrayLength());
        Assert.Equal(JsonValueKind.Object, MarkLine(chart).ValueKind);
    }

    private static JsonElement Holder(ChartHarness<BbBarChart> chart) =>
        chart.Option.GetProperty("series").EnumerateArray().Single(s => s.TryGetProperty("markLine", out _));

    private static JsonElement MarkLine(ChartHarness<BbBarChart> chart) =>
        Holder(chart).GetProperty("markLine");

    private static ChartHarness<BbBarChart> Render(bool horizontal, params RenderFragment[] children) =>
        new(p => p.Add(c => c.Data, Rows).Add(c => c.Horizontal, horizontal).Add(c => c.ChildContent, Children(
            [Child<BbXAxis>(("DataKey", "Week")), Child<BbYAxis>(), Child<BbBar>(("DataKey", "Hours"), ("Name", "Hours")), .. children])));

    private sealed record Row(string Week, double Hours);
}
