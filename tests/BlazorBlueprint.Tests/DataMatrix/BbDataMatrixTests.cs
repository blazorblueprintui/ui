using BlazorBlueprint.Components;
using BlazorBlueprint.Primitives.DataMatrix;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazorBlueprint.Tests.DataMatrix;

public class BbDataMatrixTests
{
    private static BunitContext CreateContext(Action<DefaultBbLocalizer>? configureLocalizer = null)
    {
        var context = new BunitContext();
        context.Services.AddBlazorBlueprintComponents(configureLocalizer);
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        return context;
    }

    [Fact]
    public void RendersTheSymbolAsAnImageNamedByItsValue()
    {
        using var context = CreateContext();
        var cut = context.Render<BbDataMatrix>(p => p.Add(c => c.Value, "BB-2026-0917"));

        var svg = cut.Find("svg");
        Assert.Equal("img", svg.GetAttribute("role"));
        Assert.Equal("Data Matrix code for BB-2026-0917", svg.GetAttribute("aria-label"));
        Assert.Contains("width:12rem", svg.GetAttribute("style"), StringComparison.Ordinal);

        // A 14 x 14 symbol with the default one-module quiet zone.
        Assert.Equal(DataMatrixSymbolSize.Square14, cut.Instance.Symbol!.SymbolSize);
        Assert.Equal("0 0 16 16", svg.GetAttribute("viewBox"));
    }

    [Fact]
    public void ARectangleKeepsItsAspectRatio()
    {
        using var context = CreateContext();
        var cut = context.Render<BbDataMatrix>(p => p
            .Add(c => c.Value, "LOT 7")
            .Add(c => c.SymbolSize, DataMatrixSymbolSize.Rectangle8x32)
            .Add(c => c.QuietZone, 2));

        Assert.Equal("0 0 36 12", cut.Find("svg").GetAttribute("viewBox"));
    }

    [Fact]
    public void NothingRendersWithoutAValue()
    {
        using var context = CreateContext();
        var cut = context.Render<BbDataMatrix>();

        Assert.Empty(cut.FindAll("svg"));
        Assert.Empty(cut.FindAll("[role='alert']"));
        Assert.Null(cut.Instance.GetSvg());
    }

    [Fact]
    public void ShowValueWritesTheValueOut()
    {
        using var context = CreateContext();
        var cut = context.Render<BbDataMatrix>(p => p
            .Add(c => c.Value, "(01)09501101530003(10)ABC")
            .Add(c => c.IsGs1, true)
            .Add(c => c.ShowValue, true));

        Assert.Equal("(01)09501101530003(10)ABC", cut.Find("p").TextContent.Trim());
    }

    [Fact]
    public void AValueThatDoesNotFitShowsWhyInsteadOfThrowing()
    {
        using var context = CreateContext();
        var cut = context.Render<BbDataMatrix>(p => p
            .Add(c => c.Value, "This sentence is longer than a 12 x 12 symbol holds.")
            .Add(c => c.SymbolSize, DataMatrixSymbolSize.Square12));

        Assert.Empty(cut.FindAll("svg"));
        Assert.StartsWith("This value needs", cut.Find("[role='alert']").TextContent, StringComparison.Ordinal);
        Assert.Contains("a 12 x 12 symbol holds 5", cut.Find("[role='alert']").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void ErrorsAreWordedThroughTheLocalizer()
    {
        using var context = CreateContext(localizer =>
            localizer.Set("DataMatrix.Gs1WrongCheckDigit", "AI ({0}): Prüfziffer {1} ist falsch, richtig ist {2}."));

        var cut = context.Render<BbDataMatrix>(p => p
            .Add(c => c.Value, "(01)09501101530004")
            .Add(c => c.IsGs1, true));

        Assert.Equal("AI (01): Prüfziffer 4 ist falsch, richtig ist 3.", cut.Find("[role='alert']").TextContent);
    }

    [Fact]
    public void OnEncodedReportsTheSymbolAndThenNull()
    {
        using var context = CreateContext();
        DataMatrixSymbol? reported = null;
        var calls = 0;
        var cut = context.Render<BbDataMatrix>(p => p
            .Add(c => c.Value, "ABC")
            .Add(c => c.OnEncoded, s => { reported = s; calls++; }));

        Assert.NotNull(reported);
        Assert.Equal(1, calls);

        cut.Render(p => p.Add(c => c.Value, ""));
        Assert.Null(reported);
        Assert.Equal(2, calls);
    }

    [Fact]
    public void GetSvgIsAStandaloneDocument()
    {
        using var context = CreateContext();
        var cut = context.Render<BbDataMatrix>(p => p.Add(c => c.Value, "ABC"));

        var svg = cut.Instance.GetSvg();
        Assert.StartsWith("<svg xmlns=\"http://www.w3.org/2000/svg\"", svg, StringComparison.Ordinal);
        Assert.Contains("width=\"96\"", svg, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", DataMatrixFormatError.Empty)]
    [InlineData("TOO LONG", DataMatrixFormatError.DoesNotFitSize)]
    [InlineData("lower", DataMatrixFormatError.CharacterNotInMode)]
    [InlineData("X1234", DataMatrixFormatError.Gs1Syntax)]
    [InlineData("(10)(21)X", DataMatrixFormatError.Gs1MissingValue)]
    [InlineData("(10)A B", DataMatrixFormatError.Gs1InvalidCharacter)]
    [InlineData("(11)ABCDEF", DataMatrixFormatError.Gs1NotDigits)]
    [InlineData("(11)2612", DataMatrixFormatError.Gs1WrongLength)]
    [InlineData("(01)09501101530004", DataMatrixFormatError.Gs1WrongCheckDigit)]
    [InlineData("(11)261332", DataMatrixFormatError.Gs1InvalidDate)]
    public void EveryRefusalCarriesItsReasonAndTheDefaultKeyRepeatsTheMessage(string value, DataMatrixFormatError expected)
    {
        var error = Assert.Throws<DataMatrixFormatException>(() => expected switch
        {
            DataMatrixFormatError.DoesNotFitSize => DataMatrixEncoder.Encode(value, size: DataMatrixSymbolSize.Square10),
            DataMatrixFormatError.CharacterNotInMode => DataMatrixEncoder.Encode(value, DataMatrixEncodingMode.X12),
            DataMatrixFormatError.Empty => DataMatrixEncoder.Encode(value),
            _ => DataMatrixEncoder.Encode(value, isGs1: true),
        });
        Assert.Equal(expected, error.Error);

        var localizer = new DefaultBbLocalizer();
        Assert.Equal(error.Message, localizer[$"DataMatrix.{expected}", [.. error.Arguments]]);
    }

    [Fact]
    public void TooLongRepeatsTheMessageToo()
    {
        var error = Assert.Throws<DataMatrixFormatException>(() => DataMatrixEncoder.Encode(new string('x', 3000)));

        Assert.Equal(error.Message, new DefaultBbLocalizer()[$"DataMatrix.{error.Error}", [.. error.Arguments]]);
    }

    [Fact]
    public void EveryReasonHasAKey()
    {
        foreach (var error in Enum.GetValues<DataMatrixFormatError>().Where(e => e != DataMatrixFormatError.Unspecified))
        {
            Assert.True(DefaultBbLocalizer.EnglishDefaults.ContainsKey($"DataMatrix.{error}"), error.ToString());
        }
    }
}
