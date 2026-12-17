using BlazorBlueprint.Components;
using BlazorBlueprint.Primitives;
using BlazorBlueprint.Primitives.Services;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using PrimitiveDialogContent = BlazorBlueprint.Primitives.Dialog.BbDialogContent;

namespace BlazorBlueprint.Tests.Components;

/// <summary>
/// Closing <see cref="BbCommandDialog"/> with a search typed in reports an empty search. The
/// parent that binds the search renders on that report, and if it still holds <c>Open = true</c>
/// at that moment the dialog takes it as an instruction to stay open (#659).
/// </summary>
public class CommandDialogCloseWithSearchTests
{
    [Fact]
    public async Task ShortcutClosesTheDialogWhenASearchIsTypedIn()
    {
        await using var harness = new Harness();
        await harness.Type("alp");

        await harness.PressShortcut();

        Assert.False(harness.DialogOpen());
        Assert.False(harness.Host.IsOpen);
        Assert.Equal(string.Empty, harness.Host.Query);
    }

    [Fact]
    public async Task ShortcutOpeningTellsTheParent()
    {
        await using var harness = new Harness(startOpen: false);

        await harness.PressShortcut();

        Assert.True(harness.Host.IsOpen);
        Assert.True(harness.DialogOpen());
    }

    [Fact]
    public async Task EscapeReportsTheCloseBeforeTheClearedSearch()
    {
        await using var harness = new Harness();
        await harness.Type("alp");

        await harness.PressEscape();

        Assert.Equal(["query:alp", "open:False", "query:"], harness.Host.Log);
        Assert.False(harness.DialogOpen());
    }

    private sealed class Harness : IAsyncDisposable
    {
        private readonly ComponentBunitContext context = new();
        private readonly FakeShortcuts shortcuts = new();
        private readonly IRenderedComponent<BbPortalHost> portal;
        private readonly IRenderedComponent<Host> host;

        public Harness(bool startOpen = true)
        {
            context.JSInterop.Mode = JSRuntimeMode.Loose;
            context.Services.AddSingleton<IKeyboardShortcutService>(shortcuts);
            portal = context.Render<BbPortalHost>();
            host = context.Render<Host>(p => p.Add(x => x.StartOpen, startOpen));
        }

        public Host Host => host.Instance;

        public Task Type(string text) => portal.InvokeAsync(() =>
        {
            portal.Render();
            portal.Find("input[type=text]").Input(text);
        });

        public Task PressShortcut() => host.InvokeAsync(() => shortcuts.Callback!());

        public Task PressEscape() => portal.InvokeAsync(() =>
        {
            portal.Render();
            return portal.FindComponent<PrimitiveDialogContent>().Instance.JsOnEscapeKey();
        });

        public bool DialogOpen() => host.FindComponent<BbDialog>().Instance.Open == true;

        public ValueTask DisposeAsync() => context.DisposeAsync();
    }

    /// <summary>A page that binds both the open state and the search.</summary>
    public sealed class Host : ComponentBase
    {
        [Parameter]
        public bool StartOpen { get; set; } = true;

        public bool IsOpen { get; private set; }

        public string Query { get; private set; } = string.Empty;

        public List<string> Log { get; } = [];

        protected override void OnInitialized() => IsOpen = StartOpen;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<BbCommandDialog>(0);
            builder.AddAttribute(1, nameof(BbCommandDialog.Open), IsOpen);
            builder.AddAttribute(2, nameof(BbCommandDialog.OpenChanged), EventCallback.Factory.Create<bool>(this, open =>
            {
                IsOpen = open;
                Log.Add($"open:{open}");
            }));
            builder.AddAttribute(3, nameof(BbCommandDialog.SearchQuery), Query);
            builder.AddAttribute(4, nameof(BbCommandDialog.SearchQueryChanged), EventCallback.Factory.Create<string>(this, query =>
            {
                Query = query;
                Log.Add($"query:{query}");
            }));
            builder.AddAttribute(5, nameof(BbCommandDialog.Shortcut), "Ctrl+K");
            builder.AddAttribute(6, nameof(BbCommandDialog.ChildContent), (RenderFragment)(b =>
            {
                b.OpenComponent<BbCommandInput>(0);
                b.AddAttribute(1, nameof(BbCommandInput.DisableDebounce), true);
                b.CloseComponent();
            }));
            builder.CloseComponent();
        }
    }

    private sealed class FakeShortcuts : IKeyboardShortcutService
    {
        public Func<Task>? Callback { get; private set; }

        public bool IsSuspended => false;

        public Task<IDisposable> RegisterAsync(string shortcut, Func<Task> callback)
        {
            Callback = callback;
            return Task.FromResult<IDisposable>(new Registration());
        }

        public Task<IDisposable> RegisterAsync(string shortcut, Func<Task> callback, string id) =>
            RegisterAsync(shortcut, callback);

        public Task<IDisposable> RegisterAsync(string shortcut, Func<Task> callback, bool allowInEditable, string? id = null) =>
            RegisterAsync(shortcut, callback);

        public void Unregister(string id)
        {
        }

        public void Suspend()
        {
        }

        public void Resume()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        private sealed class Registration : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }
}
