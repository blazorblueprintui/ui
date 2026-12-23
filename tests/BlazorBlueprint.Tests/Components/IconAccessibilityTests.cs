using AngleSharp.Dom;
using BlazorBlueprint.Icons.Feather.Components;
using BlazorBlueprint.Icons.FontAwesome.Components;
using BlazorBlueprint.Icons.Heroicons.Components;
using BlazorBlueprint.Icons.Lucide.Components;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace BlazorBlueprint.Tests.Components;

/// <summary>
/// An icon with no accessible name is decorative and hidden from screen readers; a named one is an
/// image. Every icon package follows the same rule, including its missing-icon fallback.
/// </summary>
public class IconAccessibilityTests
{
    public static TheoryData<Type, string, string?> Icons => new()
    {
        { typeof(LucideIcon), "camera", null },
        { typeof(FeatherIcon), "camera", null },
        { typeof(FontAwesomeIcon), "camera", null },
        { typeof(HeroIcon), "camera", "Outline" },
        { typeof(HeroIcon), "camera", "Solid" },
        // Not in any set, so these render the fallback.
        { typeof(LucideIcon), "no-such-icon", null },
        { typeof(FeatherIcon), "no-such-icon", null },
        { typeof(FontAwesomeIcon), "no-such-icon", null },
        { typeof(HeroIcon), "no-such-icon", null },
    };

    [Theory]
    [MemberData(nameof(Icons))]
    public void UnnamedIconIsHidden(Type icon, string name, string? variant)
    {
        var element = Render(icon, name, variant);

        Assert.Equal("true", element.GetAttribute("aria-hidden"));
        Assert.False(element.HasAttribute("role"));
        Assert.False(element.HasAttribute("aria-label"));
    }

    [Theory]
    [MemberData(nameof(Icons))]
    public void AriaLabelNamesTheIcon(Type icon, string name, string? variant) =>
        AssertNamed(Render(icon, name, variant, ("AriaLabel", "Take photo")), "aria-label");

    [Theory]
    [MemberData(nameof(Icons))]
    public void NamingAttributesNameTheIcon(Type icon, string name, string? variant)
    {
        foreach (var attribute in new[] { "aria-label", "aria-labelledby", "title" })
        {
            AssertNamed(Render(icon, name, variant, (attribute, "Take photo")), attribute);
        }
    }

    [Theory]
    [MemberData(nameof(Icons))]
    public void BlankNameLeavesTheIconHidden(Type icon, string name, string? variant)
    {
        Assert.Equal("true", Render(icon, name, variant, ("AriaLabel", " ")).GetAttribute("aria-hidden"));
        Assert.Equal("true", Render(icon, name, variant, ("title", "")).GetAttribute("aria-hidden"));
    }

    [Theory]
    [MemberData(nameof(Icons))]
    public void ExplicitAttributesWin(Type icon, string name, string? variant)
    {
        Assert.Equal("true", Render(icon, name, variant, ("AriaLabel", "Camera"), ("aria-hidden", "true")).GetAttribute("aria-hidden"));
        Assert.Equal("presentation", Render(icon, name, variant, ("role", "presentation")).GetAttribute("role"));
    }

    private static void AssertNamed(IElement element, string attribute)
    {
        Assert.Equal("img", element.GetAttribute("role"));
        Assert.Equal("Take photo", element.GetAttribute(attribute));
        Assert.False(element.HasAttribute("aria-hidden"));
    }

    private static IElement Render(Type icon, string name, string? variant, params (string Name, object Value)[] attributes)
    {
        using var context = new BunitContext();
        RenderFragment fragment = builder =>
        {
            builder.OpenComponent(0, icon);
            builder.AddAttribute(1, "Name", name);
            if (variant is not null)
            {
                builder.AddAttribute(2, "Variant", Enum.Parse(icon.GetProperty("Variant")!.PropertyType, variant));
            }

            foreach (var (attribute, value) in attributes)
            {
                builder.AddAttribute(3, attribute, value);
            }

            builder.CloseComponent();
        };
        return context.Render(fragment).Find(name == "no-such-icon" ? "span" : "svg");
    }
}
