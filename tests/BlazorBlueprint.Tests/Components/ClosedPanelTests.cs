using BlazorBlueprint.Components;
using Bunit;

namespace BlazorBlueprint.Tests.Components;

/// <summary>
/// Closed Collapsible and Accordion content stays mounted for the animation, so it needs
/// <c>visibility: hidden</c>: at zero height alone, Tab still stops on the controls inside it.
/// </summary>
public class ClosedPanelTests
{
    [Fact]
    public void ClosedCollapsibleContentIsInvisible()
    {
        using var context = new ComponentBunitContext();

        var panel = context.Render<BbCollapsible>(parameters => parameters
            .AddChildContent<BbCollapsibleContent>(content => content.AddChildContent("<button>Inside</button>")))
            .Find("[role=region]");

        Assert.Equal("closed", panel.GetAttribute("data-state"));
        Assert.Contains("bb:data-[state=closed]:invisible", panel.ClassList);
    }

    [Fact]
    public void ClosedAccordionContentIsInvisible()
    {
        using var context = new ComponentBunitContext();

        var panel = context.Render<BbAccordion>(parameters => parameters
            .AddChildContent<BbAccordionItem>(item => item
                .Add(i => i.Value, "one")
                .AddChildContent<BbAccordionContent>(content => content.AddChildContent("<button>Inside</button>"))))
            .Find("[role=region]");

        Assert.Equal("closed", panel.GetAttribute("data-state"));
        Assert.Contains("bb:data-[state=closed]:invisible", panel.ClassList);
    }
}
