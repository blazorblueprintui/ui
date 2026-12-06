using BlazorBlueprint.Components;
using BlazorBlueprint.Primitives;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace BlazorBlueprint.Tests.Components;

/// <summary>
/// <c>@bind-SearchQuery</c> on the multi select, its form field and the command dialog only flowed
/// outwards: each had a <c>SearchQueryChanged</c> callback but no <c>SearchQuery</c> parameter, so
/// text set from code landed in the unmatched attributes and was ignored. The same defect as
/// <c>@bind-SelectedItems</c> on the data grid (#659).
/// </summary>
public class SearchQueryBindingTests
{
    public static TheoryData<Kind> Kinds => [Kind.MultiSelect, Kind.FormFieldMultiSelect, Kind.CommandDialog];

    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task QuerySetFromCodeShowsInTheSearchBox(Kind kind)
    {
        await using var harness = await Harness.OpenAsync(kind);

        await harness.SetQueryFromCode("be");

        Assert.Equal("be", await harness.SearchBoxValue());
        Assert.Empty(harness.Host.Reported);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task QuerySetBeforeOpeningShowsInTheSearchBox(Kind kind)
    {
        await using var harness = await Harness.OpenAsync(kind, initialQuery: "al");

        Assert.Equal("al", await harness.SearchBoxValue());
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task TypingFlowsOutAndSurvivesTheParentRender(Kind kind)
    {
        await using var harness = await Harness.OpenAsync(kind);

        await harness.Type("alp");
        await harness.RenderParent();

        Assert.Equal("alp", harness.Host.Query);
        Assert.Equal(["alp"], harness.Host.Reported);
        Assert.Equal("alp", await harness.SearchBoxValue());
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task QueryClearedFromCodeEmptiesTheSearchBox(Kind kind)
    {
        await using var harness = await Harness.OpenAsync(kind);
        await harness.Type("alp");

        await harness.SetQueryFromCode(string.Empty);

        Assert.Equal(string.Empty, await harness.SearchBoxValue());
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task ParentThatOnlyListensDoesNotWipeTheTyping(Kind kind)
    {
        // SearchQueryChanged alone, as every caller wrote it before the parameter existed.
        await using var harness = await Harness.OpenAsync(kind, bind: false);

        await harness.Type("alp");
        await harness.RenderParent();

        Assert.Equal(["alp"], harness.Host.Reported);
        Assert.Equal("alp", await harness.SearchBoxValue());
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task ParentWithoutTheParameterOrCallbackKeepsTheTyping(Kind kind)
    {
        await using var harness = await Harness.OpenAsync(kind, bind: false, listen: false);

        await harness.Type("alp");
        await harness.RenderParent();

        Assert.Equal("alp", await harness.SearchBoxValue());
    }

    [Fact]
    public async Task ClosingTheCommandDialogReportsAnEmptySearch()
    {
        await using var harness = await Harness.OpenAsync(Kind.CommandDialog);
        await harness.Type("alp");

        await harness.CloseDialogFromCode();

        Assert.Equal(string.Empty, harness.Host.Query);
        Assert.Equal(["alp", string.Empty], harness.Host.Reported);
    }

    [Fact]
    public async Task ClosingTheCommandDialogWithNoSearchReportsNothing()
    {
        await using var harness = await Harness.OpenAsync(Kind.CommandDialog);

        await harness.CloseDialogFromCode();

        Assert.Empty(harness.Host.Reported);
    }

    public enum Kind
    {
        MultiSelect,
        FormFieldMultiSelect,
        CommandDialog
    }

    private sealed class Harness : IAsyncDisposable
    {
        private readonly ComponentBunitContext context = new();
        private readonly IRenderedComponent<BbPortalHost> portal;
        private readonly IRenderedComponent<Host> host;

        private Harness(Kind kind, string initialQuery, bool bind, bool listen)
        {
            context.JSInterop.Mode = JSRuntimeMode.Loose;
            portal = context.Render<BbPortalHost>();
            host = context.Render<Host>(p => p
                .Add(x => x.Kind, kind)
                .Add(x => x.InitialQuery, initialQuery)
                .Add(x => x.Bind, bind)
                .Add(x => x.Listen, listen));
        }

        public Host Host => host.Instance;

        public static async Task<Harness> OpenAsync(Kind kind, string initialQuery = "", bool bind = true, bool listen = true)
        {
            var harness = new Harness(kind, initialQuery, bind, listen);
            if (kind != Kind.CommandDialog)
            {
                await harness.host.InvokeAsync(() => harness.host.Find("[role=combobox]").Click());
            }
            return harness;
        }

        public Task SetQueryFromCode(string query) => host.InvokeAsync(() => Host.SetQuery(query));

        public Task RenderParent() => host.InvokeAsync(() => Host.Refresh());

        public Task CloseDialogFromCode() => host.InvokeAsync(() => Host.CloseDialog());

        public Task Type(string text) => portal.InvokeAsync(() =>
        {
            portal.Render();
            portal.Find(Host.SearchBoxSelector).Input(text);
        });

        public async Task<string> SearchBoxValue()
        {
            var value = string.Empty;
            await portal.InvokeAsync(() =>
            {
                portal.Render();
                value = portal.Find(Host.SearchBoxSelector).GetAttribute("value") ?? string.Empty;
            });
            return value;
        }

        public ValueTask DisposeAsync() => context.DisposeAsync();
    }

    /// <summary>A page that binds the search the way <c>@bind-SearchQuery</c> does.</summary>
    public sealed class Host : ComponentBase
    {
        public const string SearchBoxSelector = "input[type=text]";

        private static readonly SelectOption<string>[] Options =
        [
            new("a", "Alpha"),
            new("b", "Beta")
        ];

        private bool dialogOpen = true;

        [Parameter]
        public Kind Kind { get; set; }

        [Parameter]
        public string InitialQuery { get; set; } = string.Empty;

        /// <summary>Pass <c>SearchQuery</c> to the component.</summary>
        [Parameter]
        public bool Bind { get; set; } = true;

        /// <summary>Pass <c>SearchQueryChanged</c> to the component.</summary>
        [Parameter]
        public bool Listen { get; set; } = true;

        public string Query { get; private set; } = string.Empty;

        public List<string> Reported { get; } = [];

        public void SetQuery(string query)
        {
            Query = query;
            StateHasChanged();
        }

        public void Refresh() => StateHasChanged();

        public void CloseDialog()
        {
            dialogOpen = false;
            StateHasChanged();
        }

        protected override void OnInitialized() => Query = InitialQuery;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            switch (Kind)
            {
                case Kind.MultiSelect:
                    builder.OpenComponent<BbMultiSelect<string>>(0);
                    builder.AddAttribute(1, nameof(BbMultiSelect<string>.Options), Options);
                    AddSearchQuery(builder);
                    builder.CloseComponent();
                    break;

                case Kind.FormFieldMultiSelect:
                    builder.OpenComponent<BbFormFieldMultiSelect<string>>(10);
                    builder.AddAttribute(11, nameof(BbFormFieldMultiSelect<string>.Options), Options);
                    AddSearchQuery(builder);
                    builder.CloseComponent();
                    break;

                default:
                    builder.OpenComponent<BbCommandDialog>(20);
                    builder.AddAttribute(21, nameof(BbCommandDialog.Open), dialogOpen);
                    AddSearchQuery(builder);
                    builder.AddAttribute(24, nameof(BbCommandDialog.ChildContent), (RenderFragment)(b =>
                    {
                        b.OpenComponent<BbCommandInput>(0);
                        b.AddAttribute(1, nameof(BbCommandInput.DisableDebounce), true);
                        b.CloseComponent();
                    }));
                    builder.CloseComponent();
                    break;
            }
        }

        private void AddSearchQuery(RenderTreeBuilder builder)
        {
            if (Bind)
            {
                builder.AddAttribute(22, "SearchQuery", Query);
            }

            if (Listen)
            {
                builder.AddAttribute(23, "SearchQueryChanged", EventCallback.Factory.Create<string>(this, query =>
                {
                    Query = query;
                    Reported.Add(query);
                }));
            }
        }
    }
}
