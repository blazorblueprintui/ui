using BlazorBlueprint.Components;
using BlazorBlueprint.Tests.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;
using DashboardGridState = BlazorBlueprint.Primitives.DashboardGrid.DashboardGridState;

namespace BlazorBlueprint.Tests.DashboardGrid;

/// <summary>
/// The grid's script reports a finished compact through <c>JsOnCompactComplete</c>. The grid must
/// not answer that report with another <c>requestCompact</c>, or the two call each other for ever
/// (#658). The grid's state-changed handler can run after the report has returned: when the
/// dispatcher posts it (MAUI Blazor Hybrid), or when a <c>StateChanged</c> handler awaits.
/// </summary>
public class DashboardGridCompactLoopTests
{
    [Fact]
    public async Task CompactReportHandledAfterItReturnsDoesNotRequestAnotherCompact()
    {
        await using var context = CreateContext();
        var stateSaved = new TaskCompletionSource();
        var cut = RenderGrid(context, new DashboardGridState(), () => stateSaved.Task);

        await cut.InvokeAsync(() => cut.Instance.JsOnCompactComplete([Position(column: 3)]));
        await cut.InvokeAsync(stateSaved.SetResult);
        await cut.InvokeAsync(() => { });

        Assert.Equal(3, cut.Instance.GetConfig().Widgets.Single().Column);
        Assert.Empty(RequestCompactCalls(context));
    }

    [Fact]
    public async Task CompactReportThatChangesNothingDoesNotRenderAgain()
    {
        await using var context = CreateContext();
        var cut = RenderGrid(context);
        await cut.InvokeAsync(() => cut.Instance.JsOnCompactComplete([Position(column: 3)]));
        var renders = cut.RenderCount;

        await cut.InvokeAsync(() => cut.Instance.JsOnCompactComplete([Position(column: 3)]));

        Assert.Equal(renders, cut.RenderCount);
        Assert.Empty(RequestCompactCalls(context));
    }

    [Fact]
    public async Task DragEndStillRequestsACompact()
    {
        await using var context = CreateContext();
        var cut = RenderGrid(context);

        await cut.InvokeAsync(() => cut.Instance.JsOnWidgetDragEnd("a", 5, 1));

        cut.WaitForAssertion(() => Assert.Single(RequestCompactCalls(context)));
    }

    private static BbDashboardGrid.PositionDto Position(int column) =>
        new() { WidgetId = "a", Col = column, Row = 1, ColSpan = 4, RowSpan = 4 };

    private static IEnumerable<JSRuntimeInvocation> RequestCompactCalls(ComponentBunitContext context) =>
        context.JSInterop.Invocations.Where(i => i.Identifier == "requestCompact");

    private static IRenderedComponent<BbDashboardGrid> RenderGrid(
        ComponentBunitContext context,
        DashboardGridState? state = null,
        Func<Task>? onStateChanged = null) =>
        context.Render<BbDashboardGrid>(parameters => parameters
            .Add(p => p.State, state)
            .Add(p => p.StateChanged, _ => onStateChanged?.Invoke() ?? Task.CompletedTask)
            .Add(p => p.Columns, 12)
            .Add(p => p.Compact, false)
            .AddChildContent<BbDashboardWidget>(widget => widget
                .Add(p => p.Id, "a")
                .Add(p => p.Column, 1)
                .Add(p => p.Row, 1)
                .Add(p => p.ColumnSpan, 4)
                .Add(p => p.RowSpan, 4)));

    private static ComponentBunitContext CreateContext()
    {
        var context = new ComponentBunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        return context;
    }
}
