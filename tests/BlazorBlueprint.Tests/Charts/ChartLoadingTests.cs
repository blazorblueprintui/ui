using BlazorBlueprint.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using static BlazorBlueprint.Tests.Charts.ChartHarness<BlazorBlueprint.Components.BbBarChart>;

namespace BlazorBlueprint.Tests.Charts;

/// <summary>
/// #662: a chart draws a skeleton of itself while its data loads.
/// </summary>
public sealed class ChartLoadingTests
{
    private static readonly object[] Rows = [new Row("Jan", 10)];

    [Fact]
    public void WhileLoadingTheChartIsBusyAndCoveredByASkeleton()
    {
        using var chart = Bar(p => p.Add(c => c.IsLoading, true));

        Assert.Equal("loading", chart.Container.GetAttribute("data-state"));
        Assert.Equal("true", chart.Container.GetAttribute("aria-busy"));
        var skeleton = chart.Chart.Find("[data-slot=chart-skeleton]");
        Assert.Equal("status", skeleton.GetAttribute("role"));
        Assert.Equal("shape", skeleton.GetAttribute("data-variant"));
        Assert.Contains("Loading chart", skeleton.TextContent, StringComparison.Ordinal);
        // Columns for a vertical bar chart.
        Assert.Equal(6, skeleton.QuerySelectorAll("rect").Length);
    }

    [Fact]
    public void AHorizontalBarChartDrawsBars()
    {
        using var chart = Bar(p => p.Add(c => c.IsLoading, true).Add(c => c.Horizontal, true));

        Assert.Equal(5, chart.Chart.FindAll("[data-slot=chart-skeleton] rect").Count);
    }

    [Fact]
    public void APieChartDrawsARing()
    {
        using var chart = new ChartHarness<BbPieChart>(p => p.Add(c => c.Data, Rows).Add(c => c.IsLoading, true));

        Assert.Single(chart.Chart.FindAll("[data-slot=chart-skeleton] circle"));
    }

    [Fact]
    public void TheBlockVariantDrawsOneBlock()
    {
        using var chart = Bar(p => p.Add(c => c.IsLoading, true).Add(c => c.LoadingVariant, ChartLoadingVariant.Block));

        var skeleton = chart.Chart.Find("[data-slot=chart-skeleton]");
        Assert.Equal("block", skeleton.GetAttribute("data-variant"));
        Assert.Empty(skeleton.QuerySelectorAll("svg"));
        Assert.NotNull(skeleton.QuerySelector(".bb\\:animate-pulse"));
    }

    [Fact]
    public void ALoadingTemplateReplacesTheSkeleton()
    {
        RenderFragment template = b => b.AddMarkupContent(0, "<p id=\"custom\">Fetching…</p>");
        using var chart = Bar(p => p.Add(c => c.IsLoading, true).Add(c => c.LoadingTemplate, template));

        var skeleton = chart.Chart.Find("[data-slot=chart-skeleton]");
        Assert.Equal("custom", skeleton.GetAttribute("data-variant"));
        Assert.NotNull(skeleton.QuerySelector("#custom"));
        Assert.Empty(skeleton.QuerySelectorAll("svg"));
    }

    [Fact]
    public void OnceLoadedTheSkeletonGoes()
    {
        using var chart = Bar(p => p.Add(c => c.IsLoading, true));
        chart.Update(p => p.Add(c => c.IsLoading, false));

        Assert.Empty(chart.Chart.FindAll("[data-slot=chart-skeleton]"));
        Assert.False(chart.Container.HasAttribute("aria-busy"));
        Assert.False(chart.Container.HasAttribute("data-state"));
    }

    private static ChartHarness<BbBarChart> Bar(Action<ComponentParameterCollectionBuilder<BbBarChart>> parameters) =>
        new(p =>
        {
            p.Add(c => c.Data, Rows).Add(c => c.ChildContent, Children(Child<BbBar>(("DataKey", "Value"))));
            parameters(p);
        });

    private sealed record Row(string Month, double Value);
}
