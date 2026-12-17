using System.Globalization;
using BlazorBlueprint.Components;
using Bunit;

namespace BlazorBlueprint.Tests.Components;

/// <summary>
/// #666: with <c>Culture</c> set, a currency input writes, edits and reads its amount in that
/// culture while the currency keeps its symbol and decimals. Without it, it writes the amount as
/// in the currency's home culture, as before.
/// </summary>
public sealed class CurrencyInputCultureTests
{
    [Theory]
    [InlineData("en-IE", "1,234.50", true)]
    [InlineData("nl-NL", "1.234,50", true)]
    [InlineData("fr-FR", "1 234,50", false)]
    public void EurosAreWrittenInTheCulture(string culture, string expected, bool symbolBefore)
    {
        using var context = Context();
        var cut = context.Render<BbCurrencyInput>(p => p
            .Add(c => c.Value, 1234.5m)
            .Add(c => c.CurrencyCode, "EUR")
            .Add(c => c.Culture, new CultureInfo(culture)));

        var shown = cut.Find("input").GetAttribute("value")!;
        Assert.Equal(Normalize(expected), Normalize(shown));

        var children = cut.Find("div").Children.Select(e => e.TagName.ToLowerInvariant()).ToArray();
        Assert.Equal(symbolBefore ? ["span", "input"] : ["input", "span"], children);
        Assert.Equal("€", cut.Find("span").TextContent);
    }

    [Fact]
    public void TheCurrencyStillDecidesTheDecimals()
    {
        using var context = Context();
        var cut = context.Render<BbCurrencyInput>(p => p
            .Add(c => c.Value, 1234m)
            .Add(c => c.CurrencyCode, "JPY")
            .Add(c => c.Culture, new CultureInfo("de-DE")));

        Assert.Equal("1.234", cut.Find("input").GetAttribute("value"));
    }

    [Theory]
    [InlineData("nl-NL", "1.234,5", 1234.5)]
    [InlineData("nl-NL", "12,75", 12.75)]
    [InlineData("en-IE", "1,234.5", 1234.5)]
    [InlineData("fr-FR", "1 234,5", 1234.5)]
    [InlineData("fr-FR", "1 234,5", 1234.5)]
    public async Task TypedAmountsAreReadInTheCulture(string culture, string typed, double expected)
    {
        using var context = Context();
        var value = 0m;
        var cut = context.Render<BbCurrencyInput>(p => p
            .Add(c => c.Value, value)
            .Add(c => c.ValueChanged, v => value = v)
            .Add(c => c.CurrencyCode, "EUR")
            .Add(c => c.Culture, new CultureInfo(culture)));

        await cut.InvokeAsync(() => cut.Instance.JsOnBlur(typed));

        Assert.Equal((decimal)expected, value);
    }

    [Fact]
    public async Task EditingUsesTheCulturesDecimalSeparator()
    {
        using var context = Context();
        var value = 1234.5m;
        var cut = context.Render<BbCurrencyInput>(p => p
            .Add(c => c.Value, value)
            .Add(c => c.ValueChanged, v => value = v)
            .Add(c => c.CurrencyCode, "USD")
            .Add(c => c.Culture, new CultureInfo("nl-NL")));

        await cut.InvokeAsync(cut.Instance.JsOnFocus);
        var editing = cut.Find("input").GetAttribute("value");
        await cut.InvokeAsync(() => cut.Instance.JsOnBlur(editing));

        Assert.Equal("1234,50", editing);
        Assert.Equal(1234.5m, value);
    }

    [Fact]
    public void WithoutACultureEurosAreWrittenAsInGermany()
    {
        using var context = Context();
        var cut = context.Render<BbCurrencyInput>(p => p
            .Add(c => c.Value, 1234.5m)
            .Add(c => c.CurrencyCode, "EUR"));

        Assert.Equal("1.234,50", cut.Find("input").GetAttribute("value"));
        Assert.Equal("span", cut.Find("div").Children[0].TagName.ToLowerInvariant());
    }

    [Fact]
    public void TheScriptGetsTheCulturesSeparators()
    {
        using var context = Context();
        var module = context.JSInterop.SetupModule(i =>
            i.Arguments.Count > 0 && i.Arguments[0]?.ToString()?.Contains("numeric-input.js", StringComparison.Ordinal) == true);
        module.Mode = JSRuntimeMode.Loose;

        context.Render<BbCurrencyInput>(p => p
            .Add(c => c.CurrencyCode, "USD")
            .Add(c => c.Culture, new CultureInfo("nl-NL")));

        var config = module.Invocations.Single(i => i.Identifier == "initialize").Arguments[3]!;
        Assert.Equal(",", config.GetType().GetProperty("decimalSeparator")!.GetValue(config));
        Assert.Equal(".", config.GetType().GetProperty("groupSeparator")!.GetValue(config));
    }

    private static string Normalize(string s) => s.Replace(' ', ' ').Replace(' ', ' ');

    private static ComponentBunitContext Context()
    {
        var context = new ComponentBunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        return context;
    }
}
