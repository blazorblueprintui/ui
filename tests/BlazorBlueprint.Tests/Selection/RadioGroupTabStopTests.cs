using BlazorBlueprint.Components;
using BlazorBlueprint.Tests.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace BlazorBlueprint.Tests.Selection;

/// <summary>
/// A radio group with an enabled item always has exactly one tab stop (#686). With nothing
/// selected it used to have none, so Tab skipped the group.
/// </summary>
public class RadioGroupTabStopTests
{
    [Theory]
    [InlineData(null, "", "a")]
    [InlineData("b", "", "b")]
    [InlineData("unknown", "", "a")]
    [InlineData(null, "a", "b")]
    [InlineData("a", "a", "b")]
    [InlineData(null, "abc", "")]
    public async Task OneItemIsReachable(string? value, string disabled, string expected)
    {
        await using var context = new ComponentBunitContext();
        var group = context.Render<BbRadioGroup<string>>(p => p.Add(g => g.Value, value).Add(g => g.ChildContent, Items("abc", disabled)));

        Assert.Equal(expected, TabStops(group));
    }

    [Fact]
    public async Task ADisabledGroupIsNotReachable()
    {
        await using var context = new ComponentBunitContext();
        var group = context.Render<BbRadioGroup<string>>(p => p.Add(g => g.Disabled, true).Add(g => g.ChildContent, Items("abc", "")));

        Assert.Equal("", TabStops(group));
    }

    [Fact]
    public async Task TheTabStopFollowsTheItemsAndTheValue()
    {
        await using var context = new ComponentBunitContext();
        var group = context.Render<BbRadioGroup<string>>(p => p.Add(g => g.ChildContent, Items("abc", "")));

        group.Render(p => p.Add(g => g.ChildContent, Items("abc", "a")));
        Assert.Equal("b", TabStops(group));

        group.Render(p => p.Add(g => g.ChildContent, Items("c", "")));
        Assert.Equal("c", TabStops(group));

        group.Render(p => p.Add(g => g.ChildContent, Items("abc", "")).Add(g => g.Value, "b"));
        Assert.Equal("b", TabStops(group));

        group.Render(p => p.Add(g => g.Value, null));
        Assert.Single(TabStops(group));
    }

    [Theory]
    [InlineData("ArrowDown", "b")]
    [InlineData("ArrowUp", "c")]
    public async Task ArrowsMoveOnFromTheTabStop(string key, string expected)
    {
        await using var context = new ComponentBunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        string? selected = null;
        var group = context.Render<BbRadioGroup<string>>(p => p
            .Add(g => g.ValueChanged, value => selected = value)
            .Add(g => g.ChildContent, Items("abc", "")));

        await group.Find("[role=radiogroup]").KeyDownAsync(new KeyboardEventArgs { Key = key });

        Assert.Equal(expected, selected);
    }

    private static string TabStops(IRenderedComponent<BbRadioGroup<string>> group) =>
        string.Concat(group.FindAll("[role=radio][tabindex='0']").Select(radio => radio.Id));

    private static RenderFragment Items(string values, string disabled) => builder =>
    {
        foreach (var value in values.Select(c => c.ToString()))
        {
            builder.OpenComponent<BbRadioGroupItem<string>>(0);
            builder.SetKey(value);
            builder.AddAttribute(1, "Value", value);
            builder.AddAttribute(2, "Id", value);
            builder.AddAttribute(3, "Disabled", disabled.Contains(value, StringComparison.Ordinal));
            builder.CloseComponent();
        }
    };
}
