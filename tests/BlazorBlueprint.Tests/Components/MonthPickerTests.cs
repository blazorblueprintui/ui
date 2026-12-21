using System.ComponentModel.DataAnnotations;
using System.Globalization;
using AngleSharp.Dom;
using BlazorBlueprint.Components;
using BlazorBlueprint.Primitives;
using BlazorBlueprint.Primitives.Floating;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorBlueprint.Tests.Components;

/// <summary>
/// <see cref="BbMonthPicker"/>: picking, limits, keyboard, typing, forms and languages. What needs
/// a real browser (focus, clipping, Escape in a dialog) is in <c>tests/browser/month-picker.spec.mjs</c>.
/// </summary>
public sealed class MonthPickerTests : IDisposable
{
    // The assertions name months in English, whatever the machine's culture.
    private readonly CultureScope english = new("en-US");

    public void Dispose() => english.Dispose();

    private static readonly DateOnly Today = new(2026, 12, 17);

    // The limits from the specification: March 2026 to February 2027.
    private static readonly DateOnly March2026 = new(2026, 3, 1);
    private static readonly DateOnly February2027 = new(2027, 2, 1);

    private static DateOnly Month(int year, int month) => new(year, month, 1);

    // --- Trigger ---

    [Fact]
    public async Task ClosedShowsTheMonthOrAMutedPlaceholder()
    {
        await using var picker = new Harness();
        Assert.Equal("Pick a month", picker.TriggerText);
        Assert.NotNull(picker.Trigger.QuerySelector("span.bb\\:text-muted-foreground"));

        picker.Set(p => p.Add(x => x.Value, Month(2026, 12)));
        Assert.Equal("Dec 2026", picker.TriggerText);
        Assert.Null(picker.Trigger.QuerySelector("span.bb\\:text-muted-foreground"));
    }

    [Fact]
    public async Task TriggerHasTheSameClassesAsTheDatePicker()
    {
        await using var picker = new Harness(p => p.Add(x => x.Class, "bb:h-8").Add(x => x.Value, Today));
        var date = picker.Context.Render<BbDatePicker>(p => p
            .Add(x => x.Class, "bb:h-8").Add(x => x.Value, new DateTime(2026, 12, 17)));

        // The month picker also has a style for the invalid state; otherwise they must not differ.
        Assert.Equal(
            date.Find("button").ClassList.Order(StringComparer.Ordinal),
            picker.Trigger.ClassList.Where(c => !c.Contains("aria-[invalid", StringComparison.Ordinal)).Order(StringComparer.Ordinal));
        Assert.Equal(date.Find("svg").InnerHtml, picker.Trigger.QuerySelector("svg")!.InnerHtml);
    }

    [Fact]
    public async Task AttributesReachTheTrigger()
    {
        await using var picker = new Harness(p => p
            .Add(x => x.Id, "period")
            .Add(x => x.AriaLabel, "Pay period")
            .Add(x => x.Required, true)
            .AddUnmatched("data-testid", "period-picker"));

        var trigger = picker.Trigger;
        Assert.Equal("period", trigger.Id);
        Assert.Equal("period-picker", trigger.GetAttribute("data-testid"));
        Assert.Equal("Pay period", trigger.GetAttribute("aria-label"));
        Assert.Equal("true", trigger.GetAttribute("aria-required"));
        Assert.Equal("dialog", trigger.GetAttribute("aria-haspopup"));
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
    }

    [Fact]
    public async Task WithoutAnIdTheTriggerKeepsTheOneFocusReturnsTo()
    {
        await using var picker = new Harness();
        Assert.Equal(picker.Portal.RestoreFocusToId, picker.Trigger.Id);
    }

    [Fact]
    public async Task DisabledDoesNotOpen()
    {
        await using var picker = new Harness(p => p.Add(x => x.Disabled, true));
        Assert.True(picker.Trigger.HasAttribute("disabled"));

        await picker.Trigger.KeyDownAsync(Key.Down);
        Assert.False(picker.IsOpen);
    }

    // --- Opening and picking ---

    [Fact]
    public async Task OpensOnThePickedMonthsYear()
    {
        await using var picker = new Harness(p => p.Add(x => x.Value, Month(2019, 5)));
        await picker.Open();

        Assert.Equal("2019", await picker.Heading());
        Assert.Equal("May 2019", await picker.Active());
        Assert.Equal(["May 2019"], await picker.Selected());
    }

    [Theory]
    [InlineData(null, null, "December 2026")]
    [InlineData(null, "2024-06-30", "June 2024")]
    [InlineData("2028-02-01", null, "February 2028")]
    public async Task EmptyOpensOnTheCurrentMonthOrTheNearestAllowed(string? min, string? max, string expected)
    {
        await using var picker = new Harness(p => p.Add(x => x.MinMonth, Parse(min)).Add(x => x.MaxMonth, Parse(max)));
        await picker.Open();

        Assert.Equal(expected, await picker.Active());
        Assert.Equal(await picker.ActiveId(), picker.Portal.AutoFocusId);
    }

    [Fact]
    public async Task ClickPicksTheFirstOfTheMonthClosesAndReturnsFocus()
    {
        await using var picker = new Harness();
        await picker.Open();
        await picker.ClickCell("March 2026");

        Assert.Equal([Month(2026, 3)], picker.Changes);
        Assert.Equal("Mar 2026", picker.TriggerText);
        Assert.False(picker.IsOpen);
        Assert.True(picker.Portal.RestoreFocusOnClose);
    }

    [Fact]
    public async Task AValueWithAnotherDayIsReadAsItsMonth()
    {
        await using var picker = new Harness(p => p.Add(x => x.Value, new DateOnly(2026, 3, 31)));
        Assert.Equal("Mar 2026", picker.TriggerText);
        Assert.Empty(picker.Changes);

        await picker.Open();
        Assert.Equal(["March 2026"], await picker.Selected());
    }

    [Fact]
    public async Task TheCurrentMonthIsOutlinedAndThePickedOneFilled()
    {
        await using var picker = new Harness(p => p.Add(x => x.Value, Month(2026, 3)));
        await picker.Open();

        await picker.InPortal(content =>
        {
            var current = content.Find("[aria-current]");
            Assert.Equal("December 2026", current.GetAttribute("aria-label"));
            Assert.Contains("bb:border-ring", current.ClassList);
            Assert.DoesNotContain("bb:bg-primary", current.ClassList);
            Assert.Contains("bb:bg-primary", content.Find("[aria-selected='true']").ClassList);
        });
    }

    [Fact]
    public async Task YearsAreTwoClicksAwayHoweverFar()
    {
        await using var picker = new Harness();
        await picker.Open();
        await picker.Click("2026, choose a year");
        Assert.Equal("2016 – 2027", await picker.Heading());

        await picker.ClickCell("2016");
        Assert.Equal("2016", await picker.Heading());
        Assert.Equal("December 2016", await picker.Active());
        Assert.Empty(picker.Changes);
    }

    [Fact]
    public async Task FooterPicksThisMonthAndClears()
    {
        await using var picker = new Harness(p => p.Add(x => x.Value, Month(2020, 1)));
        await picker.Open();
        await picker.Click("This month");
        Assert.Equal("Dec 2026", picker.TriggerText);

        await picker.Open();
        await picker.Click("Clear");
        Assert.Equal("Pick a month", picker.TriggerText);
        Assert.Equal([Month(2026, 12), null], picker.Changes);
        Assert.False(picker.IsOpen);
    }

    [Fact]
    public async Task FooterButtonsCanBeHidden()
    {
        await using var picker = new Harness(p => p.Add(x => x.Clearable, false).Add(x => x.ShowThisMonth, false));
        await picker.Open();

        Assert.DoesNotContain("Clear", await picker.Buttons());
        Assert.DoesNotContain("This month", await picker.Buttons());
    }

    [Fact]
    public async Task ReopeningStartsOverOnThePickedYear()
    {
        await using var picker = new Harness(p => p.Add(x => x.Value, Month(2026, 3)));
        await picker.Open();
        await picker.Click("Go to next year");
        await picker.Click("2027, choose a year");
        await picker.Escape();
        Assert.Empty(picker.Changes);

        await picker.Open();
        Assert.Equal("March 2026", await picker.Active());
    }

    // --- Limits ---

    [Fact]
    public async Task EveryWayInRefusesAMonthOutside()
    {
        // Today is inside the limits here, so This month is checked on its own below.
        await using var picker = new Harness(p => p
            .Add(x => x.MinMonth, March2026).Add(x => x.MaxMonth, new DateOnly(2027, 2, 28)));
        await picker.Open();

        // Click
        Assert.Equal(["January 2026", "February 2026"], await picker.Unavailable());
        await picker.ClickCell("February 2026");
        Assert.True(picker.IsOpen);

        // Year arrows
        Assert.True(await picker.IsDisabled("Go to previous year"));
        await picker.Click("Go to next year");
        Assert.True(await picker.IsDisabled("Go to next year"));
        Assert.Equal(10, (await picker.Unavailable()).Length);
        await picker.ClickCell("March 2027");

        // Arrow keys stop at both ends
        Assert.Equal("February 2027", await picker.Active());
        foreach (var key in new[] { "ArrowRight", "ArrowDown", "PageDown", "End" })
        {
            await picker.Key(key);
            Assert.Equal("February 2027", await picker.Active());
        }

        await picker.Key("PageUp");
        Assert.Equal("March 2026", await picker.Active());
        foreach (var key in new[] { "ArrowLeft", "ArrowUp", "PageUp", "Home" })
        {
            await picker.Key(key);
            Assert.Equal("March 2026", await picker.Active());
        }

        // Years
        await picker.Click("2026, choose a year");
        await picker.ClickCell("2025");
        Assert.Equal("2016 – 2027", await picker.Heading());

        Assert.Empty(picker.Changes);

        await picker.ClickCell("2027");
        await picker.ClickCell("February 2027");
        Assert.Equal([February2027], picker.Changes);
    }

    [Theory]
    [InlineData("2026-02-28", true)]
    [InlineData("2026-03-01", false)]
    [InlineData("2027-02-28", false)]
    [InlineData("2027-03-01", true)]
    public async Task ThisMonthIsRefusedOutsideTheLimits(string today, bool refused)
    {
        await using var picker = new Harness(p => p
            .Add(x => x.MinMonth, March2026).Add(x => x.MaxMonth, February2027), today: Parse(today));
        await picker.Open();

        Assert.Equal(refused, await picker.IsDisabled("This month"));
    }

    [Theory]
    [InlineData("2026-02", false)]
    [InlineData("2026-03", true)]
    [InlineData("Feb 2027", true)]
    [InlineData("Mar 2027", false)]
    public async Task TypingIsRefusedOutsideTheLimits(string text, bool accepted)
    {
        await using var picker = new Harness(p => p
            .Add(x => x.Editable, true)
            .Add(x => x.Value, Month(2026, 6))
            .Add(x => x.MinMonth, March2026).Add(x => x.MaxMonth, February2027));

        await picker.Type(text);

        Assert.Equal(accepted ? 1 : 0, picker.Changes.Count);
        if (!accepted)
        {
            Assert.Equal("Jun 2026", picker.InputText);
        }
    }

    [Fact]
    public async Task DisabledMonthsCanBeReachedButNotPicked()
    {
        await using var picker = new Harness(p => p
            .Add(x => x.Value, Month(2026, 3))
            .Add(x => x.DisabledMonths, month => month == Month(2026, 4)));
        await picker.Open();
        await picker.Key("ArrowRight");

        Assert.Equal("April 2026", await picker.Active());
        Assert.Equal(["April 2026"], await picker.Unavailable());
        await picker.ClickCell("April 2026");
        Assert.Empty(picker.Changes);
        Assert.True(picker.IsOpen);
    }

    [Fact]
    public async Task APickedMonthOutsideTheLimitsHasAWayBackIn()
    {
        await using var picker = new Harness(p => p.Add(x => x.Value, Month(2020, 5)).Add(x => x.MinMonth, March2026));
        await picker.Open();

        Assert.Equal("2020", await picker.Heading());
        Assert.True(await picker.IsDisabled("Go to previous year"));
        await picker.Key("ArrowLeft");
        Assert.Equal("May 2020", await picker.Active());
        await picker.Click("Go to next year");
        Assert.Equal("March 2026", await picker.Active());
    }

    [Theory]
    [InlineData("0001-01-01", "ArrowLeft", "PageUp")]
    [InlineData("9999-12-01", "ArrowRight", "PageDown")]
    public async Task TheEndsOfTheCalendarHold(string value, string arrow, string page)
    {
        await using var picker = new Harness(p => p.Add(x => x.Value, Parse(value)));
        await picker.Open();
        var start = await picker.Active();

        await picker.Key(arrow);
        await picker.Key(page);
        Assert.Equal(start, await picker.Active());

        // The page of years runs past the end: 0 to 11, or 9996 to 10007.
        await picker.Click($"{await picker.Heading()}, choose a year");
        await picker.Key(arrow);
        await picker.Key(page);
        Assert.Single(await picker.Selected());
    }

    [Fact]
    public async Task LimitsTheWrongWayRoundAllowNothingAndDoNotThrow()
    {
        await using var picker = new Harness(p => p.Add(x => x.MinMonth, February2027).Add(x => x.MaxMonth, March2026));
        await picker.Open();

        Assert.Equal(12, (await picker.Unavailable()).Length);
        Assert.True(await picker.IsDisabled("This month"));
    }

    // --- Changes from code ---

    [Fact]
    public async Task ChangesFromCodeShowWhileOpen()
    {
        await using var picker = new Harness(p => p.Add(x => x.Value, Month(2026, 3)));
        await picker.Open();

        picker.Set(p => p.Add(x => x.Value, Month(2028, 7)));
        Assert.Equal("Jul 2028", picker.TriggerText);
        Assert.Equal("July 2028", await picker.Active());
        Assert.Equal(["July 2028"], await picker.Selected());

        picker.Set(p => p.Add(x => x.MaxMonth, Month(2028, 8)));
        Assert.Equal(["September 2028", "October 2028", "November 2028", "December 2028"], await picker.Unavailable());

        picker.Set(p => p.Add(x => x.MinMonth, Month(2028, 8)));
        Assert.Equal(11, (await picker.Unavailable()).Length);
        Assert.Equal("August 2028", await picker.Active());
        Assert.True(picker.IsOpen);
    }

    [Fact]
    public async Task AnUnrelatedRenderLeavesTheViewAlone()
    {
        await using var picker = new Harness(p => p.Add(x => x.Value, Month(2026, 3)));
        await picker.Open();
        await picker.Click("Go to next year");

        picker.Set(p => p.Add(x => x.AriaLabel, "Period"));
        Assert.Equal("March 2027", await picker.Active());
    }

    [Fact]
    public async Task ChangesFromCodeReachTheTextInput()
    {
        await using var picker = new Harness(p => p.Add(x => x.Editable, true).Add(x => x.Value, Month(2026, 3)));
        picker.Set(p => p.Add(x => x.Value, Month(2026, 4)));
        Assert.Equal("Apr 2026", picker.InputText);
    }

    // --- Keyboard ---

    [Theory]
    [InlineData("ArrowRight", "July 2026")]
    [InlineData("ArrowLeft", "May 2026")]
    [InlineData("ArrowDown", "September 2026")]
    [InlineData("ArrowUp", "March 2026")]
    [InlineData("PageDown", "June 2027")]
    [InlineData("PageUp", "June 2025")]
    [InlineData("Home", "January 2026")]
    [InlineData("End", "December 2026")]
    public async Task KeysMoveBetweenMonths(string key, string expected)
    {
        await using var picker = new Harness(p => p.Add(x => x.Value, Month(2026, 6)));
        await picker.Open();
        await picker.Key(key);
        Assert.Equal(expected, await picker.Active());
        Assert.Empty(picker.Changes);
    }

    [Theory]
    [InlineData(12, "ArrowRight", "January 2027")]
    [InlineData(11, "ArrowDown", "February 2027")]
    [InlineData(1, "ArrowLeft", "December 2025")]
    [InlineData(2, "ArrowUp", "November 2025")]
    public async Task ArrowsCarryOnIntoTheNextYearAndItIsAnnounced(int month, string key, string expected)
    {
        await using var picker = new Harness(p => p.Add(x => x.Value, Month(2026, month)));
        await picker.Open();
        await picker.Key(key);

        Assert.Equal(expected, await picker.Active());
        await picker.InPortal(content =>
            Assert.Equal(expected[^4..], content.Find("[aria-live='polite']").TextContent.Trim()));
    }

    [Theory]
    [InlineData("ArrowRight", "2027")]
    [InlineData("ArrowUp", "2023")]
    [InlineData("PageUp", "2014")]
    [InlineData("Home", "2016")]
    [InlineData("End", "2027")]
    public async Task KeysMoveBetweenYears(string key, string expected)
    {
        await using var picker = new Harness();
        await picker.Open();
        await picker.Click("2026, choose a year");
        await picker.Key(key);
        Assert.Equal(expected, await picker.Active());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DownOpensThePicker(bool editable)
    {
        await using var picker = new Harness(p => p.Add(x => x.Editable, editable));
        await picker.Cut.Find(editable ? "input" : "[role='combobox']").KeyDownAsync(Key.Down);
        Assert.True(picker.IsOpen);
        Assert.Equal("December 2026", await picker.Active());
    }

    [Fact]
    public async Task TheGridIsAccessible()
    {
        await using var picker = new Harness();
        await picker.Open();

        await picker.InPortal(content =>
        {
            var grid = content.Find("[role='grid']");
            Assert.Equal("2026", grid.GetAttribute("aria-label"));
            Assert.Equal(4, grid.Children.Length);
            Assert.All(grid.Children, row =>
            {
                Assert.Equal("row", row.GetAttribute("role"));
                Assert.Equal(3, row.QuerySelectorAll(":scope > [role='gridcell']").Length);
            });
            Assert.Single(grid.QuerySelectorAll("[tabindex='0']"));
            Assert.Equal("Pick a month", content.Find("[role='dialog']").GetAttribute("aria-label"));
        });
    }

    // --- Typing ---

    [Theory]
    [InlineData("Mar 2027", null)]
    [InlineData("mar 2027", null)]
    [InlineData(" 2027-03 ", null)]
    [InlineData("2027-03", "MM/yyyy")]
    [InlineData("03/2027", "MM/yyyy")]
    [InlineData("3/27", "MM/yyyy|M/yy")]
    public async Task TypedMonthsAreRead(string text, string? formats)
    {
        await using var picker = new Harness(p => p.Add(x => x.Editable, true).Add(x => x.InputFormats, formats?.Split('|')));
        await picker.Type(text);

        Assert.Equal([Month(2027, 3)], picker.Changes);
        Assert.Equal("Mar 2027", picker.InputText);
    }

    [Fact]
    public async Task UnreadableTextGoesBackToTheValue()
    {
        await using var picker = new Harness(p => p.Add(x => x.Editable, true).Add(x => x.Value, Month(2026, 3)));
        await picker.Type("next spring");
        Assert.Equal("Mar 2026", picker.InputText);
        Assert.Empty(picker.Changes);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EmptyTextClearsOnlyWhenTheValueMayBeEmpty(bool clearable)
    {
        await using var picker = new Harness(p => p
            .Add(x => x.Editable, true).Add(x => x.Clearable, clearable).Add(x => x.Value, Month(2026, 3)));
        await picker.Type(string.Empty);

        Assert.Equal(clearable ? string.Empty : "Mar 2026", picker.InputText ?? string.Empty);
        Assert.Equal(clearable ? 1 : 0, picker.Changes.Count);
    }

    [Fact]
    public async Task EditableWiresTheInputAndReturnsFocusToTheCalendarButton()
    {
        await using var picker = new Harness(p => p
            .Add(x => x.Editable, true)
            .Add(x => x.Id, "period")
            .Add(x => x.AriaDescribedBy, "help")
            .AddUnmatched("data-testid", "period-picker"));

        var input = picker.Cut.Find("input");
        Assert.Equal("period", input.Id);
        Assert.Equal("help", input.GetAttribute("aria-describedby"));
        Assert.Equal("DIV", picker.Cut.Find("[data-testid='period-picker']").TagName);

        // The wrapper anchors the popover but can't take focus.
        Assert.Equal(picker.Portal.RestoreFocusToId, picker.Cut.Find("button").Id);
    }

    // --- Forms ---

    private sealed class Model
    {
        [Required(ErrorMessage = "Pick the period.")]
        public DateOnly? Period { get; set; }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ARequiredEmptyMonthShowsItsErrorAndAPickClearsIt(bool editable)
    {
        await using var context = NewContext();
        var portal = context.Render<BbPortalHost>();
        var model = new Model();

        var form = context.Render<EditForm>(p => p
            .Add(x => x.Model, model)
            .Add(x => x.ChildContent, _ => builder =>
            {
                builder.OpenComponent<DataAnnotationsValidator>(0);
                builder.CloseComponent();
                builder.OpenComponent<BbFormFieldMonthPicker>(1);
                builder.AddComponentParameter(2, nameof(BbFormFieldMonthPicker.Label), "Period");
                builder.AddComponentParameter(3, nameof(BbFormFieldMonthPicker.HelperText), "The month to pay");
                builder.AddComponentParameter(4, nameof(BbFormFieldMonthPicker.Today), (DateOnly?)Today);
                builder.AddComponentParameter(5, nameof(BbFormFieldMonthPicker.Editable), editable);
                builder.AddComponentParameter(6, nameof(BbFormFieldMonthPicker.Value), model.Period);
                builder.AddComponentParameter(7, nameof(BbFormFieldMonthPicker.ValueChanged),
                    EventCallback.Factory.Create<DateOnly?>(this, value => model.Period = value));
                builder.AddComponentParameter(8, nameof(BbFormFieldMonthPicker.ValueExpression),
                    (System.Linq.Expressions.Expression<Func<DateOnly?>>)(() => model.Period));
                builder.CloseComponent();
            }));

        IElement Control() => form.Find(editable ? "input" : "[role='combobox']");
        string Description() => form.Find($"[id='{Control().GetAttribute("aria-describedby")}']").TextContent;

        Assert.Equal(form.Find("label").GetAttribute("for"), Control().Id);
        Assert.Contains("The month to pay", Description(), StringComparison.Ordinal);
        Assert.Null(Control().GetAttribute("aria-invalid"));

        await form.Find("form").SubmitAsync();
        Assert.Contains("Pick the period.", Description(), StringComparison.Ordinal);
        Assert.Equal("true", Control().GetAttribute("aria-invalid"));

        await form.Find("button").ClickAsync(new());
        await portal.InvokeAsync(() =>
        {
            portal.Render();
            portal.Find("[aria-label='March 2026']").Click();
        });

        Assert.Equal(Month(2026, 3), model.Period);
        Assert.DoesNotContain("Pick the period.", form.Markup, StringComparison.Ordinal);
        Assert.Null(Control().GetAttribute("aria-invalid"));
    }

    // --- Languages ---

    [Theory]
    [InlineData("en-US", "Dec 2026", "December 2026", "2026")]
    [InlineData("ja-JP", "2026年12月", "2026年12月", "2026")]
    [InlineData("zh-CN", "2026年12月", "2026年12月", "2026")]
    [InlineData("de-DE", null, "Dezember 2026", "2026")]
    [InlineData("vi-VN", null, "Tháng 12 năm 2026", "2026")]
    [InlineData("th-TH", null, "ธันวาคม 2569", "2569")]
    [InlineData("ar-EG", null, "ديسمبر 2026", "2026")]
    [InlineData("he-IL", null, "דצמבר 2026", "2026")]
    // Their own calendars divide the year differently, so the months are Gregorian ones.
    [InlineData("ar-SA", null, null, "2026")]
    [InlineData("fa-IR", null, null, "2026")]
    public async Task MonthsFollowTheCulture(string culture, string? display, string? full, string year)
    {
        using var scope = new CultureScope(culture);
        await using var picker = new Harness(p => p.Add(x => x.Value, Month(2026, 12)).Add(x => x.Editable, false));

        if (display is not null)
        {
            Assert.Equal(display, picker.TriggerText);
        }

        Assert.Contains(year, picker.TriggerText, StringComparison.Ordinal);

        await picker.Open();
        Assert.Equal(year, await picker.Heading());
        var selected = Assert.Single(await picker.Selected());
        if (full is not null)
        {
            Assert.Equal(full, selected);
        }

        // Twelve months, twelve names, both in full and as shown.
        await picker.InPortal(content =>
        {
            var cells = content.FindAll("[role='gridcell']");
            Assert.Equal(12, cells.Select(c => c.GetAttribute("aria-label")).Distinct(StringComparer.Ordinal).Count());
            Assert.Equal(12, cells.Select(c => c.TextContent.Trim()).Distinct(StringComparer.Ordinal).Count());
        });
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("ja-JP")]
    [InlineData("zh-CN")]
    [InlineData("vi-VN")]
    [InlineData("th-TH")]
    [InlineData("ar-SA")]
    [InlineData("fa-IR")]
    [InlineData("hu-HU")]
    [InlineData("cs-CZ")]
    [InlineData("ru-RU")]
    public async Task EveryMonthShownCanBeTypedBack(string culture)
    {
        using var scope = new CultureScope(culture);
        for (var month = 1; month <= 12; month++)
        {
            await using var source = new Harness(p => p.Add(x => x.Editable, true).Add(x => x.Value, Month(2026, month)));
            await using var target = new Harness(p => p.Add(x => x.Editable, true));
            await target.Type(source.InputText!);
            Assert.Equal([Month(2026, month)], target.Changes);
        }
    }

    [Fact]
    public async Task IsoTextIsReadAsWrittenInThai()
    {
        using var scope = new CultureScope("th-TH");
        await using var picker = new Harness(p => p.Add(x => x.Editable, true));
        await picker.Type("2026-12");
        Assert.Equal([Month(2026, 12)], picker.Changes);
        Assert.Contains("2569", picker.InputText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ThaiYearsAreBuddhistInTheYearGrid()
    {
        using var scope = new CultureScope("th-TH");
        await using var picker = new Harness();
        await picker.Open();
        await picker.Click("2569, choose a year");
        Assert.Equal("2569", await picker.Active());
        await picker.ClickCell("2568");
        Assert.Equal("2568", await picker.Heading());
    }

    [Theory]
    [InlineData("ar-EG", "ArrowLeft", "ديسمبر 2026")]
    [InlineData("he-IL", "ArrowLeft", "דצמבר 2026")]
    [InlineData("en-US", "ArrowLeft", "October 2026")]
    public async Task HorizontalArrowsFollowTheDirection(string culture, string key, string expected)
    {
        using var scope = new CultureScope(culture);
        await using var picker = new Harness(p => p.Add(x => x.Value, Month(2026, 11)));
        await picker.Open();
        await picker.Key(key);
        Assert.Equal(expected, await picker.Active());
    }

    [Fact]
    public async Task WordsGoThroughTheLocalizer()
    {
        await using var picker = new Harness(localizer: localizer =>
        {
            localizer.Set("MonthPicker.Placeholder", "Monat auswählen");
            localizer.Set("MonthPicker.ThisMonth", "Dieser Monat");
            localizer.Set("MonthPicker.Clear", "Leeren");
            localizer.Set("MonthPicker.NextYear", "Nächstes Jahr");
        });
        Assert.Equal("Monat auswählen", picker.TriggerText);

        await picker.Open();
        var buttons = await picker.Buttons();
        Assert.Contains("Dieser Monat", buttons);
        Assert.Contains("Leeren", buttons);
        Assert.Contains("Nächstes Jahr", buttons);
    }

    [Fact]
    public async Task AnExplicitFormatIsUsedAsItIs()
    {
        using var scope = new CultureScope("ja-JP");
        await using var picker = new Harness(p => p.Add(x => x.Value, Month(2026, 12)).Add(x => x.DisplayFormat, "yyyy/MM"));
        Assert.Equal("2026/12", picker.TriggerText);
    }

    private static DateOnly? Parse(string? date) =>
        date is null ? null : DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static BunitContext NewContext(Action<DefaultBbLocalizer>? localizer = null)
    {
        var context = new BunitContext();
        context.Services.AddBlazorBlueprintComponents(localizer);
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        return context;
    }

    private sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo previous = CultureInfo.CurrentCulture;

        public CultureScope(string name)
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
        }

        public void Dispose() => CultureInfo.CurrentCulture = previous;
    }

    private sealed class Harness : IAsyncDisposable
    {
        private readonly IRenderedComponent<BbPortalHost> portal;

        public Harness(
            Action<ComponentParameterCollectionBuilder<BbMonthPicker>>? configure = null,
            Action<DefaultBbLocalizer>? localizer = null,
            DateOnly? today = null)
        {
            Context = NewContext(localizer);
            portal = Context.Render<BbPortalHost>();
            Cut = Context.Render<BbMonthPicker>(parameters =>
            {
                parameters.Add(p => p.ValueChanged, value => Changes.Add(value));
                parameters.Add(p => p.Today, today ?? Today);
                configure?.Invoke(parameters);
            });
        }

        public BunitContext Context { get; }

        public IRenderedComponent<BbMonthPicker> Cut { get; }

        public List<DateOnly?> Changes { get; } = [];

        public BbFloatingPortal Portal => Cut.FindComponent<BbFloatingPortal>().Instance;

        public bool IsOpen => Portal.IsOpen;

        public IElement Trigger => Cut.Find("[role='combobox']");

        public string TriggerText => Trigger.TextContent.Trim();

        public string? InputText => Cut.Find("input").GetAttribute("value");

        public async Task Open()
        {
            await Cut.Find("button").ClickAsync(new());
            Assert.True(IsOpen);
        }

        public void Set(Action<ComponentParameterCollectionBuilder<BbMonthPicker>> parameters) => Cut.Render(parameters);

        public Task Type(string text) => Cut.Find("input").ChangeAsync(new ChangeEventArgs { Value = text });

        public Task Escape() => Cut.InvokeAsync(Portal.JsOnDismissEscape);

        public Task Key(string key) => InPortal(content => content.Find("[role='grid']").KeyDown(key));

        public Task ClickCell(string name) => InPortal(content => content.FindAll("[role='gridcell']").Single(c => Name(c) == name).Click());

        public Task Click(string button) => InPortal(content => content.FindAll("button").Single(b => Name(b) == button).Click());

        public async Task<string> Heading()
        {
            var heading = string.Empty;
            await InPortal(content => heading = content.Find("[role='grid']").GetAttribute("aria-label")!);
            return heading;
        }

        public async Task<string> Active() => Assert.Single(await Cells("[tabindex='0']"));

        public async Task<string?> ActiveId()
        {
            string? id = null;
            await InPortal(content => id = content.Find("[role='gridcell'][tabindex='0']").Id);
            return id;
        }

        public Task<string[]> Selected() => Cells("[aria-selected='true']");

        public Task<string[]> Unavailable() => Cells("[aria-disabled='true']");

        public async Task<string[]> Buttons()
        {
            string[] names = [];
            await InPortal(content => names = content.FindAll("button:not([role])").Select(Name).ToArray());
            return names;
        }

        public async Task<bool> IsDisabled(string button)
        {
            var disabled = false;
            await InPortal(content => disabled = content.FindAll("button").Single(b => Name(b) == button).HasAttribute("disabled"));
            return disabled;
        }

        // Re-rendered first, in the same dispatcher turn, so the test reads the current tree: the
        // portal host otherwise refreshes on a deferred turn that bUnit doesn't pick up.
        public Task InPortal(Action<IRenderedComponent<BbPortalHost>> action) => portal.InvokeAsync(() =>
        {
            portal.Render();
            action(portal);
        });

        public ValueTask DisposeAsync() => Context.DisposeAsync();

        private async Task<string[]> Cells(string selector)
        {
            string[] names = [];
            await InPortal(content => names = content.FindAll("[role='gridcell']" + selector).Select(Name).ToArray());
            return names;
        }

        private static string Name(IElement element) => element.GetAttribute("aria-label") ?? element.TextContent.Trim();
    }
}
