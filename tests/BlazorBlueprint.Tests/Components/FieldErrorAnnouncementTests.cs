using BlazorBlueprint.Components;
using Bunit;

namespace BlazorBlueprint.Tests.Components;

/// <summary>
/// A form error is read out when it appears, by exactly one alert (#686).
/// </summary>
public class FieldErrorAnnouncementTests
{
    [Fact]
    public async Task AnErrorIsAnAlertOnlyWhileThereIsOne()
    {
        await using var context = CreateContext();
        var error = context.Render<BbFieldError>();
        Assert.Empty(error.FindAll("[role=alert]"));

        error.Render(p => p.Add(e => e.Errors, ["Email is required", "Email is too short"]));
        Assert.Single(error.FindAll("[role=alert]"));

        error.Render(p => p.Add(e => e.Errors, []));
        Assert.Empty(error.FindAll("[role=alert]"));
    }

    [Fact]
    public async Task TheRoleCanBeSoftened()
    {
        await using var context = CreateContext();
        var error = context.Render<BbFieldError>(p => p.AddChildContent("Email is required").AddUnmatched("role", "status"));

        Assert.Equal("status", error.Find("[data-slot=field-error]").GetAttribute("role"));
    }

    [Fact]
    public async Task AFormFieldAnnouncesItsErrorOnce()
    {
        await using var context = CreateContext();
        var field = context.Render<BbFormFieldInput<string>>(p => p.Add(f => f.Label, "Email"));
        Assert.Empty(field.FindAll("[role=alert]"));

        field.Render(p => p.Add(f => f.ErrorText, "Email is required"));

        var alert = Assert.Single(field.FindAll("[role=alert]"));
        Assert.Contains("Email is required", alert.TextContent);
        Assert.Equal(alert.Id, field.Find("input").GetAttribute("aria-describedby"));
    }

    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 1)]
    public async Task ASummaryReplacesTheFieldAlerts(bool summary, int alerts)
    {
        await using var context = CreateContext();
        var form = context.Render<BbDynamicForm>(p => p
            .Add(f => f.ShowValidationSummary, summary)
            .Add(f => f.Schema, new FormSchema
            {
                Fields =
                [
                    new FormFieldDefinition { Name = "email", Label = "Email", Required = true },
                    new FormFieldDefinition { Name = "volume", Label = "Notes", Type = FieldType.Textarea, Required = true }
                ]
            }));

        await form.Find("form").SubmitAsync();

        Assert.Equal(2, form.FindAll("[data-slot=field-error]").Count);
        Assert.Equal(alerts, form.FindAll("[role=alert]").Count);
    }

    private static ComponentBunitContext CreateContext()
    {
        var context = new ComponentBunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        return context;
    }
}
