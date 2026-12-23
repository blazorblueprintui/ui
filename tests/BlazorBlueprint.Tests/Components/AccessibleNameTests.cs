using BlazorBlueprint.Components;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace BlazorBlueprint.Tests.Components;

/// <summary>
/// The name has to land on the element with the role (#686): on a wrapper, screen readers ignore it.
/// </summary>
public class AccessibleNameTests
{
    [Fact]
    public async Task SliderNamesItsThumb()
    {
        await using var context = CreateContext();
        var slider = context.Render<BbSlider>(p => p.Add(s => s.AriaLabel, "Volume").Add(s => s.AriaLabelledBy, "heading"));

        var thumb = slider.Find("[role=slider]");
        Assert.Equal("Volume", thumb.GetAttribute("aria-label"));
        Assert.Equal("heading", thumb.GetAttribute("aria-labelledby"));
        Assert.Single(slider.FindAll("[aria-label]"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ProgressNamesItsBar(bool showLabel)
    {
        await using var context = CreateContext();
        var progress = context.Render<BbProgress>(p => p
            .Add(s => s.ShowLabel, showLabel)
            .Add(s => s.AriaLabel, "Upload")
            .Add(s => s.AriaLabelledBy, "heading"));

        var bar = progress.Find("[role=progressbar]");
        Assert.Equal("Upload", bar.GetAttribute("aria-label"));
        Assert.Equal("heading", bar.GetAttribute("aria-labelledby"));
    }

    [Fact]
    public async Task ProgressStillTakesAPlainAttribute()
    {
        await using var context = CreateContext();
        var progress = context.Render<BbProgress>(p => p.AddUnmatched("aria-label", "Upload"));

        Assert.Equal("Upload", progress.Find("[role=progressbar]").GetAttribute("aria-label"));
    }

    [Fact]
    public async Task DynamicFormNamesItsSlider()
    {
        await using var context = CreateContext();
        var form = context.Render<BbDynamicForm>(p => p.Add(f => f.Schema, new FormSchema
        {
            Fields = [new FormFieldDefinition { Name = "volume", Label = "Volume", Type = FieldType.Slider }]
        }));

        Assert.Equal("Volume", form.Find("[role=slider]").GetAttribute("aria-label"));
    }

    [Fact]
    public async Task DrawerIsNamedByItsTitle()
    {
        await using var context = CreateContext();
        var drawer = RenderDrawer(context, title: true);

        var dialog = drawer.Find("[role=dialog]");
        Assert.Equal("Filters", drawer.Find($"[id='{dialog.GetAttribute("aria-labelledby")}']").TextContent);
        Assert.Equal("Narrow the list", drawer.Find($"[id='{dialog.GetAttribute("aria-describedby")}']").TextContent);
    }

    [Fact]
    public async Task DrawerPointsAtNothingWithoutATitle()
    {
        await using var context = CreateContext();
        var dialog = RenderDrawer(context, title: false).Find("[role=dialog]");

        Assert.False(dialog.HasAttribute("aria-labelledby"));
        Assert.False(dialog.HasAttribute("aria-describedby"));
    }

    [Fact]
    public async Task DrawerFollowsATitleThatComesAndGoes()
    {
        await using var context = CreateContext();
        var drawer = RenderDrawer(context, title: true);

        drawer.Render(p => p.Add(d => d.ChildContent, DrawerContent(title: false)));
        Assert.False(drawer.Find("[role=dialog]").HasAttribute("aria-labelledby"));

        drawer.Render(p => p.Add(d => d.ChildContent, DrawerContent(title: true, titleId: "mine")));
        Assert.Equal("mine", drawer.Find("[role=dialog]").GetAttribute("aria-labelledby"));
        Assert.Equal("Filters", drawer.Find("#mine").TextContent);
    }

    [Fact]
    public async Task ANameOnTheDrawerItselfBeatsItsTitle()
    {
        await using var context = CreateContext();
        var drawer = RenderDrawer(context, title: true, label: "Refine results");

        var dialog = drawer.Find("[role=dialog]");
        Assert.Equal("Refine results", dialog.GetAttribute("aria-label"));
        Assert.False(dialog.HasAttribute("aria-labelledby"));
    }

    private static ComponentBunitContext CreateContext()
    {
        var context = new ComponentBunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        return context;
    }

    private static IRenderedComponent<BbDrawer> RenderDrawer(ComponentBunitContext context, bool title, string? label = null) =>
        context.Render<BbDrawer>(p => p.Add(d => d.DefaultOpen, true).Add(d => d.ChildContent, DrawerContent(title, label: label)));

    private static RenderFragment DrawerContent(bool title, string? titleId = null, string? label = null) => builder =>
    {
        builder.OpenComponent<BbDrawerContent>(0);
        if (label is not null)
        {
            builder.AddAttribute(1, "aria-label", label);
        }

        builder.AddAttribute(2, "ChildContent", (RenderFragment)(content =>
        {
            if (title)
            {
                content.OpenComponent<BbDrawerTitle>(0);
                if (titleId is not null)
                {
                    content.AddAttribute(1, "id", titleId);
                }

                content.AddAttribute(2, "ChildContent", (RenderFragment)(b => b.AddContent(0, "Filters")));
                content.CloseComponent();
                content.OpenComponent<BbDrawerDescription>(3);
                content.AddAttribute(4, "ChildContent", (RenderFragment)(b => b.AddContent(0, "Narrow the list")));
                content.CloseComponent();
            }
        }));
        builder.CloseComponent();
    };
}
