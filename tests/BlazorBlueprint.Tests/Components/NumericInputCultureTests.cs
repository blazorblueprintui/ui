using System.Globalization;
using BlazorBlueprint.Components;
using Bunit;

namespace BlazorBlueprint.Tests.Components;

/// <summary>
/// #666: with <c>Culture</c> set, a numeric input shows, edits and reads its value in that culture.
/// Without it, it keeps the invariant notation it has always had.
/// </summary>
public sealed class NumericInputCultureTests
{
    private static readonly CultureInfo Dutch = new("nl-NL");

    [Fact]
    public void TheValueIsShownInTheCulture()
    {
        using var context = Context();
        var cut = context.Render<BbNumericInput<decimal>>(p => p
            .Add(c => c.Value, 1234.5m)
            .Add(c => c.Format, "N2")
            .Add(c => c.Culture, Dutch));

        Assert.Equal("1.234,50", cut.Find("input").GetAttribute("value"));
        // Screen readers parse this as a number, so it stays invariant.
        Assert.Equal("1234.5", cut.Find("input").GetAttribute("aria-valuenow"));
    }

    [Fact]
    public async Task EditingUsesTheCulturesDecimalSeparatorWithoutGrouping()
    {
        using var context = Context();
        var value = 1234.5m;
        var cut = context.Render<BbNumericInput<decimal>>(p => p
            .Add(c => c.Value, value)
            .Add(c => c.ValueChanged, v => value = v)
            .Add(c => c.Format, "N2")
            .Add(c => c.Culture, Dutch));

        await cut.InvokeAsync(cut.Instance.JsOnFocus);
        var editing = cut.Find("input").GetAttribute("value");
        await cut.InvokeAsync(() => cut.Instance.JsOnBlur(editing!));

        Assert.Equal("1234,5", editing);
        Assert.Equal(1234.5m, value);
    }

    [Theory]
    [InlineData("12,5", 12.5)]
    [InlineData("1234,5", 1234.5)]
    [InlineData("1.234,5", 1234.5)]
    [InlineData("-0,25", -0.25)]
    public async Task TypedTextIsReadInTheCulture(string typed, double expected)
    {
        using var context = Context();
        var value = 0d;
        var cut = context.Render<BbNumericInput<double>>(p => p
            .Add(c => c.Value, value)
            .Add(c => c.ValueChanged, v => value = v)
            .Add(c => c.Culture, Dutch));

        await cut.InvokeAsync(() => cut.Instance.JsOnBlur(typed));

        Assert.Equal(expected, value);
    }

    [Fact]
    public async Task ASpaceGroupedCultureDropsItsSpaces()
    {
        using var context = Context();
        var value = 0d;
        var cut = context.Render<BbNumericInput<double>>(p => p
            .Add(c => c.Value, value)
            .Add(c => c.ValueChanged, v => value = v)
            .Add(c => c.Culture, new CultureInfo("fr-FR")));

        await cut.InvokeAsync(() => cut.Instance.JsOnBlur("1 234,5"));

        Assert.Equal(1234.5, value);
    }

    [Fact]
    public async Task WithoutACultureTheInputStaysInvariant()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = Dutch;
        try
        {
            using var context = Context();
            var value = 1234.5m;
            var cut = context.Render<BbNumericInput<decimal>>(p => p
                .Add(c => c.Value, value)
                .Add(c => c.ValueChanged, v => value = v)
                .Add(c => c.Format, "N2"));

            Assert.Equal("1,234.50", cut.Find("input").GetAttribute("value"));
            await cut.InvokeAsync(() => cut.Instance.JsOnBlur("1,234.75"));
            Assert.Equal(1234.75m, value);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void TheScriptGetsTheCulturesSeparators()
    {
        using var context = Context();
        var module = context.JSInterop.SetupModule(i =>
            i.Arguments.Count > 0 && i.Arguments[0]?.ToString()?.Contains("numeric-input.js", StringComparison.Ordinal) == true);
        module.Mode = JSRuntimeMode.Loose;

        context.Render<BbNumericInput<double>>(p => p.Add(c => c.Culture, Dutch));

        var config = module.Invocations.Single(i => i.Identifier == "initialize").Arguments[3]!;
        var type = config.GetType();
        Assert.Equal(",", type.GetProperty("decimalSeparator")!.GetValue(config));
        Assert.Equal(".", type.GetProperty("groupSeparator")!.GetValue(config));
    }

    [Fact]
    public void WithoutACultureTheScriptGetsNoGroupSeparator()
    {
        using var context = Context();
        var module = context.JSInterop.SetupModule(i =>
            i.Arguments.Count > 0 && i.Arguments[0]?.ToString()?.Contains("numeric-input.js", StringComparison.Ordinal) == true);
        module.Mode = JSRuntimeMode.Loose;

        context.Render<BbNumericInput<double>>();

        var config = module.Invocations.Single(i => i.Identifier == "initialize").Arguments[3]!;
        Assert.Null(config.GetType().GetProperty("groupSeparator")!.GetValue(config));
        Assert.Equal(".", config.GetType().GetProperty("decimalSeparator")!.GetValue(config));
    }

    private static ComponentBunitContext Context()
    {
        var context = new ComponentBunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        return context;
    }
}
