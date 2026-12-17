using System.Globalization;
using BlazorBlueprint.Components;
using Microsoft.AspNetCore.Components;
using static BlazorBlueprint.Tests.Charts.ChartHarness<BlazorBlueprint.Components.BbBarChart>;

namespace BlazorBlueprint.Tests.Charts;

/// <summary>
/// #666: a chart tells the browser its culture, and the formats the app set, so numbers are
/// formatted there in the app's culture.
/// </summary>
public sealed class NumberFormatTests
{
    private static readonly object[] Rows = [new Row("Jan", 1200.5)];

    [Fact]
    public void TheChartSendsItsCultureAndCurrency()
    {
        using var chart = Render(new CultureInfo("nl-NL"));

        var format = chart.Option.GetProperty("bbNumberFormat");
        Assert.Equal("nl-NL", format.GetProperty("culture").GetString());
        Assert.Equal("EUR", format.GetProperty("currency").GetString());
    }

    [Fact]
    public void WithoutACultureTheCurrentOneIsUsed()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("ja-JP");
        try
        {
            using var chart = Render(null);
            Assert.Equal("ja-JP", chart.Option.GetProperty("bbNumberFormat").GetProperty("culture").GetString());
            Assert.Equal("JPY", chart.Option.GetProperty("bbNumberFormat").GetProperty("currency").GetString());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void TheInvariantCultureFormatsAsEnglish()
    {
        using var chart = Render(CultureInfo.InvariantCulture);

        Assert.Equal("en-US", chart.Option.GetProperty("bbNumberFormat").GetProperty("culture").GetString());
    }

    [Fact]
    public void ANeutralCultureHasNoCurrency()
    {
        using var chart = Render(new CultureInfo("fr"));

        Assert.False(chart.Option.GetProperty("bbNumberFormat").TryGetProperty("currency", out var currency)
            && currency.ValueKind == System.Text.Json.JsonValueKind.String);
    }

    [Fact]
    public void FormatsReachTheAxisTooltipAndLabels()
    {
        using var chart = Render(null,
            Child<BbYAxis>(("ValueFormat", "c0")),
            Child<BbChartTooltip>(("ValueFormat", "N2")),
            Child<BbBar>(("DataKey", "Amount"), ("ShowLabel", true), ("LabelValueFormat", "P1")));

        Assert.Equal("C0", chart.Option.GetProperty("yAxis").GetProperty("axisLabel").GetProperty("bbValueFormat").GetString());
        Assert.Equal("N2", chart.Option.GetProperty("tooltip").GetProperty("bbValueFormat").GetString());
        Assert.Equal("P1", chart.Option.GetProperty("series")[0].GetProperty("label").GetProperty("bbValueFormat").GetString());
    }

    [Theory]
    [InlineData("0.00")]
    [InlineData("D2")]
    [InlineData("N123")]
    public void FormatsTheBrowserCantApplyAreDropped(string format)
    {
        using var chart = Render(null, Child<BbYAxis>(("ValueFormat", format)));

        Assert.False(chart.Option.GetProperty("yAxis").GetProperty("axisLabel").TryGetProperty("bbValueFormat", out _));
    }

    private static ChartHarness<BbBarChart> Render(CultureInfo? culture, params RenderFragment[] children) =>
        new(p => p.Add(c => c.Data, Rows).Add(c => c.Culture, culture).Add(c => c.ChildContent, Children(
            [Child<BbXAxis>(("DataKey", "Month")), .. children.Length > 0 ? children : [Child<BbBar>(("DataKey", "Amount"))]])));

    private sealed record Row(string Month, double Amount);
}
