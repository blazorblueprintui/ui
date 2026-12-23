using BlazorBlueprint.Components;
using BlazorBlueprint.Primitives;
using BlazorBlueprint.Primitives.Services;
using BlazorBlueprint.Tests.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;

namespace BlazorBlueprint.Tests.Focus;

/// <summary>
/// When a modal gives focus back (#686): on a close, never because the page is going away, and
/// always when it closed before its trap was ready, since an open trap keeps the page hidden.
/// </summary>
public class FocusReturnTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ClosingReturnsFocus(bool sheet)
    {
        await using var context = CreateContext(out var focus);
        context.Render<BbPortalHost>();
        var modal = RenderModal(context, sheet);
        modal.WaitForAssertion(() => Assert.Equal(1, focus.Traps));

        modal.Render(parameters => parameters.Add(p => p.Open, false));

        modal.WaitForAssertion(() => Assert.Equal([true], focus.Releases));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LeavingThePageWhileOpenDoesNotReturnFocus(bool sheet)
    {
        await using var context = CreateContext(out var focus);
        context.Render<BbPortalHost>();
        var modal = RenderModal(context, sheet);
        modal.WaitForAssertion(() => Assert.Equal(1, focus.Traps));

        modal.Render(parameters => parameters.Add(p => p.Present, false));

        modal.WaitForAssertion(() => Assert.Equal([false], focus.Releases));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ClosingBeforeTheTrapIsReadyStillEndsIt(bool sheet)
    {
        await using var context = CreateContext(out var focus);
        var ready = focus.HoldTraps();
        context.Render<BbPortalHost>();
        var modal = RenderModal(context, sheet);
        modal.WaitForAssertion(() => Assert.Equal(1, focus.Traps));

        modal.Render(parameters => parameters.Add(p => p.Open, false));
        Assert.Empty(focus.Releases);
        _ = modal.InvokeAsync(ready.SetResult);

        modal.WaitForAssertion(() => Assert.Equal([true], focus.Releases));
    }

    [Fact]
    public async Task AServiceDialogClosedBeforeItsTrapIsReadyStillEndsIt()
    {
        await using var context = CreateContext(out var focus);
        var ready = focus.HoldTraps();
        var provider = context.Render<BbDialogProvider>();
        var service = context.Services.GetRequiredService<DialogService>();
        _ = provider.InvokeAsync(() => service.ConfirmAsync("Delete it?"));
        provider.WaitForAssertion(() => Assert.Equal(1, focus.Traps));

        _ = provider.InvokeAsync(service.CancelAll);
        provider.WaitForAssertion(() => Assert.Empty(provider.FindAll("[role='alertdialog']")));
        _ = provider.InvokeAsync(ready.SetResult);

        provider.WaitForAssertion(() => Assert.Equal([true], focus.Releases));
    }

    [Fact]
    public async Task ACustomFocusManagerThatPredatesReleaseTrapStillReturnsToTheFallback()
    {
        var manager = new OlderFocusManager();
        var trap = await manager.TrapFocus(default);

        await ((IFocusManager)manager).ReleaseTrap(trap, returnFocus: true, new ElementReference("trigger"));

        Assert.True(manager.Released);
        Assert.Equal("trigger", manager.Restored?.Id);
    }

    private static IRenderedComponent<Host> RenderModal(ComponentBunitContext context, bool sheet) =>
        context.Render<Host>(parameters => parameters.Add(p => p.Sheet, sheet).Add(p => p.Open, true));

    private static ComponentBunitContext CreateContext(out RecordingFocusManager focus)
    {
        var context = new ComponentBunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        focus = new RecordingFocusManager();
        context.Services.AddSingleton<IFocusManager>(focus);
        return context;
    }

    private sealed class Host : ComponentBase
    {
        [Parameter] public bool Sheet { get; set; }

        [Parameter] public bool Open { get; set; }

        [Parameter] public bool Present { get; set; } = true;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            if (!Present)
            {
                return;
            }

            var changed = EventCallback.Factory.Create<bool>(this, value => Open = value);
            if (Sheet)
            {
                builder.OpenComponent<BbSheet>(0);
                builder.AddAttribute(1, nameof(BbSheet.Open), (bool?)Open);
                builder.AddAttribute(2, nameof(BbSheet.OpenChanged), changed);
                builder.AddAttribute(3, nameof(BbSheet.ChildContent), (RenderFragment)(content =>
                {
                    content.OpenComponent<BbSheetContent>(0);
                    content.CloseComponent();
                }));
            }
            else
            {
                builder.OpenComponent<BbDialog>(4);
                builder.AddAttribute(5, nameof(BbDialog.Open), (bool?)Open);
                builder.AddAttribute(6, nameof(BbDialog.OpenChanged), changed);
                builder.AddAttribute(7, nameof(BbDialog.ChildContent), (RenderFragment)(content =>
                {
                    content.OpenComponent<BbDialogContent>(0);
                    content.CloseComponent();
                }));
            }
            builder.CloseComponent();
        }
    }

    private sealed class RecordingFocusManager : IFocusManager
    {
        private Task ready = Task.CompletedTask;

        public int Traps { get; private set; }

        public List<bool> Releases { get; } = [];

        public TaskCompletionSource HoldTraps()
        {
            var source = new TaskCompletionSource();
            ready = source.Task;
            return source;
        }

        public async Task<IAsyncDisposable> TrapFocus(ElementReference container)
        {
            Traps++;
            await ready;
            return new Trap();
        }

        public Task ReleaseTrap(IAsyncDisposable trap, bool returnFocus, ElementReference? fallbackElement = null)
        {
            Releases.Add(returnFocus);
            return Task.CompletedTask;
        }

        public Task RestoreFocus(ElementReference? previousElement) => Task.CompletedTask;

        public Task FocusFirst(ElementReference container) => Task.CompletedTask;

        public Task FocusLast(ElementReference container) => Task.CompletedTask;

        private sealed class Trap : IAsyncDisposable
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    private sealed class OlderFocusManager : IFocusManager, IAsyncDisposable
    {
        public bool Released { get; private set; }

        public ElementReference? Restored { get; private set; }

        public Task<IAsyncDisposable> TrapFocus(ElementReference container) => Task.FromResult<IAsyncDisposable>(this);

        public Task RestoreFocus(ElementReference? previousElement)
        {
            Restored = previousElement;
            return Task.CompletedTask;
        }

        public Task FocusFirst(ElementReference container) => Task.CompletedTask;

        public Task FocusLast(ElementReference container) => Task.CompletedTask;

        public ValueTask DisposeAsync()
        {
            Released = true;
            return ValueTask.CompletedTask;
        }
    }
}
