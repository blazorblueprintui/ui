using System.Linq.Expressions;
using BlazorBlueprint.Components;
using BlazorBlueprint.Tests.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Xunit;
using StyledDataGrid = BlazorBlueprint.Components.BbDataGrid<BlazorBlueprint.Tests.DataGrid.SelectedItemsBindingTests.Person>;

namespace BlazorBlueprint.Tests.DataGrid;

/// <summary>
/// <c>@bind-SelectedItems</c> on the grid only flowed outwards: the grid had a
/// <c>SelectedItemsChanged</c> callback but no <c>SelectedItems</c> parameter, so a selection set
/// from code landed in the unmatched attributes and was ignored (#659).
/// </summary>
public class SelectedItemsBindingTests
{
    private static List<Person> People() =>
    [
        new(1, "Alice"),
        new(2, "Bob"),
        new(3, "Carol")
    ];

    [Fact]
    public async Task SelectionSetFromCodeSelectsTheRows()
    {
        await using var context = CreateContext();
        var people = People();
        var cut = context.Render<Host>(p => p.Add(x => x.Items, people));

        await cut.InvokeAsync(() => cut.Instance.Select(people[0], people[2]));

        Assert.Equal("101", SelectedFlags(cut));
        Assert.Equal(0, cut.Instance.ChangesReported);
    }

    [Fact]
    public async Task SelectionSetBeforeTheFirstRenderSelectsTheRows()
    {
        await using var context = CreateContext();
        var people = People();

        var cut = context.Render<Host>(p => p
            .Add(x => x.Items, people)
            .Add(x => x.InitialSelection, [people[1]]));

        Assert.Equal("010", SelectedFlags(cut));
    }

    [Fact]
    public async Task SelectionSetFromCodeReplacesWhatTheUserSelected()
    {
        await using var context = CreateContext();
        var people = People();
        var cut = context.Render<Host>(p => p.Add(x => x.Items, people));
        await cut.FindAll("tbody tr")[0].ClickAsync(new());
        Assert.Equal("100", SelectedFlags(cut));

        await cut.InvokeAsync(() => cut.Instance.Select(people[1]));
        Assert.Equal("010", SelectedFlags(cut));

        await cut.InvokeAsync(() => cut.Instance.Select());
        Assert.Equal("000", SelectedFlags(cut));
    }

    [Fact]
    public async Task UserSelectionStillFlowsOutAndSurvivesTheParentRender()
    {
        await using var context = CreateContext();
        var people = People();
        var cut = context.Render<Host>(p => p.Add(x => x.Items, people));

        await cut.FindAll("tbody tr")[0].ClickAsync(new());
        await cut.FindAll("tbody tr")[1].ClickAsync(new());

        Assert.Equal("110", SelectedFlags(cut));
        Assert.Equal(["Alice", "Bob"], cut.Instance.Selected.Select(p => p.Name).Order());
        Assert.Equal(2, cut.Instance.ChangesReported);
    }

    [Fact]
    public async Task RowsAreMatchedByItemKeyWhenOneIsSet()
    {
        await using var context = CreateContext();
        var cut = context.Render<Host>(p => p
            .Add(x => x.Items, People())
            .Add(x => x.UseItemKey, true));

        // A different instance with the same key, as after reloading the rows from a database.
        await cut.InvokeAsync(() => cut.Instance.Select(new Person(2, "Bob (reloaded)")));

        Assert.Equal("010", SelectedFlags(cut));
    }

    [Fact]
    public async Task GridWithoutTheParameterKeepsItsOwnSelection()
    {
        await using var context = CreateContext();
        var cut = context.Render<Host>(p => p
            .Add(x => x.Items, People())
            .Add(x => x.Bind, false));

        await cut.FindAll("tbody tr")[2].ClickAsync(new());
        cut.Render();

        Assert.Equal("001", SelectedFlags(cut));
    }

    /// <summary>One character per row: 1 when the row is selected, 0 when not.</summary>
    private static string SelectedFlags(IRenderedComponent<Host> cut) =>
        string.Concat(cut.FindAll("tbody tr").Select(r => r.GetAttribute("aria-selected") == "true" ? '1' : '0'));

    private static ComponentBunitContext CreateContext()
    {
        var context = new ComponentBunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        return context;
    }

    public sealed record Person(int Id, string Name)
    {
        // Reference equality, so only ItemKey can match two instances of the same person.
        public bool Equals(Person? other) => ReferenceEquals(this, other);

        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }

    /// <summary>A page that binds the grid's selection the way <c>@bind-SelectedItems</c> does.</summary>
    public sealed class Host : ComponentBase
    {
        [Parameter]
        public List<Person> Items { get; set; } = [];

        [Parameter]
        public IReadOnlyCollection<Person>? InitialSelection { get; set; }

        [Parameter]
        public bool UseItemKey { get; set; }

        [Parameter]
        public bool Bind { get; set; } = true;

        public IReadOnlyCollection<Person> Selected { get; private set; } = [];

        public int ChangesReported { get; private set; }

        public void Select(params Person[] people)
        {
            Selected = people;
            StateHasChanged();
        }

        protected override void OnInitialized() => Selected = InitialSelection ?? Selected;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<StyledDataGrid>(0);
            builder.AddAttribute(1, nameof(StyledDataGrid.Items), Items);
            builder.AddAttribute(2, nameof(StyledDataGrid.SelectionMode), DataTableSelectionMode.Multiple);
            if (UseItemKey)
            {
                builder.AddAttribute(3, nameof(StyledDataGrid.ItemKey), (Func<Person, object>)(p => p.Id));
            }
            if (Bind)
            {
                builder.AddAttribute(4, "SelectedItems", Selected);
                builder.AddAttribute(5, nameof(StyledDataGrid.SelectedItemsChanged),
                    EventCallback.Factory.Create<IReadOnlyCollection<Person>>(this, items =>
                    {
                        Selected = items;
                        ChangesReported++;
                    }));
            }
            builder.AddAttribute(6, nameof(StyledDataGrid.Columns), (RenderFragment)(b =>
            {
                b.OpenComponent<BbDataGridPropertyColumn<Person, string>>(0);
                b.AddAttribute(1, nameof(BbDataGridPropertyColumn<Person, string>.Property), (Expression<Func<Person, string>>)(p => p.Name));
                b.CloseComponent();
            }));
            builder.CloseComponent();
        }
    }
}
