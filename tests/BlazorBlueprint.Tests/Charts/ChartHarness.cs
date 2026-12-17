using System.Text.Json;
using BlazorBlueprint.Components;
using BlazorBlueprint.Tests.Components;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace BlazorBlueprint.Tests.Charts;

/// <summary>
/// Renders a chart with its composables and reads back the ECharts option it hands to
/// echarts-renderer.js, so a test sees exactly what the browser would get.
/// </summary>
internal sealed class ChartHarness<TChart> : IDisposable where TChart : BbChartBase
{
    private readonly ComponentBunitContext context = new();
    private readonly BunitJSModuleInterop module;

    public ChartHarness(Action<ComponentParameterCollectionBuilder<TChart>> parameters)
    {
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        module = context.JSInterop.SetupModule(invocation =>
            invocation.Arguments.Count > 0
            && invocation.Arguments[0]?.ToString()?.Contains("echarts-renderer.js", StringComparison.Ordinal) == true);
        Chart = context.Render(parameters);
    }

    public IRenderedComponent<TChart> Chart { get; }

    /// <summary>The option of the latest initialize or update call.</summary>
    public JsonElement Option
    {
        get
        {
            var call = module.Invocations
                .Where(i => i.Identifier is "initialize" or "update")
                .Last();
            return (JsonElement)call.Arguments[1]!;
        }
    }

    /// <summary>The chart's container element.</summary>
    public AngleSharp.Dom.IElement Container => Chart.Find("[data-slot]");

    public void Update(Action<ComponentParameterCollectionBuilder<TChart>> parameters) =>
        Chart.Render(parameters);

    public void Dispose() => context.Dispose();

    /// <summary>Wraps markup-built children for <c>ChildContent</c>.</summary>
    public static RenderFragment Children(params RenderFragment[] parts) => builder =>
    {
        foreach (var part in parts)
        {
            builder.AddContent(0, part);
        }
    };

    /// <summary>A child component with its parameters, for <see cref="Children"/>.</summary>
    public static RenderFragment Child<TComponent>(params (string Name, object? Value)[] parameters)
        where TComponent : IComponent => builder =>
    {
        builder.OpenComponent<TComponent>(0);
        var sequence = 1;
        foreach (var (name, value) in parameters)
        {
            builder.AddAttribute(sequence++, name, value);
        }
        builder.CloseComponent();
    };
}
