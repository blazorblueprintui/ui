using BlazorBlueprint.Primitives.DataMatrix;
using Xunit;

namespace BlazorBlueprint.Tests.DataMatrix;

public class DataMatrixEncoderTests
{
    [Fact]
    public void AnEmptyValueIsRefused()
    {
        var error = Assert.Throws<DataMatrixFormatException>(() => DataMatrixEncoder.Encode(""));

        Assert.Equal(DataMatrixFormatError.Empty, error.Error);
    }

    [Fact]
    public void AutoPicksTheSmallestSquare()
    {
        // Two digits to a codeword: 10 x 10 holds three, so six digits fit and eight do not.
        Assert.Equal(DataMatrixSymbolSize.Square10, DataMatrixEncoder.Encode("123456").SymbolSize);
        Assert.Equal(DataMatrixSymbolSize.Square12, DataMatrixEncoder.Encode("12345678").SymbolSize);

        var symbol = DataMatrixEncoder.Encode(new string('A', 300));
        Assert.Equal(symbol.Rows, symbol.Columns);
    }

    [Fact]
    public void RectangleNeverPicksADmreSize()
    {
        var classic = DataMatrixEncoder.Encode("PART 4471-B REV C", shape: DataMatrixSymbolShape.Rectangle);
        var extended = DataMatrixEncoder.Encode(new string('7', 120), shape: DataMatrixSymbolShape.RectangleExtended);

        Assert.True(classic.Rows < classic.Columns);
        Assert.True(classic.SymbolSize < DataMatrixSymbolSize.Dmre8x48);
        Assert.True(extended.SymbolSize >= DataMatrixSymbolSize.Dmre8x48);
    }

    [Fact]
    public void AFixedSizeIsUsedEvenWhenASmallerOneWouldDo()
    {
        var symbol = DataMatrixEncoder.Encode("LOT 7", size: DataMatrixSymbolSize.Square16);

        Assert.Equal(16, symbol.Rows);
        Assert.Equal(12, symbol.DataCapacity);
        Assert.True(symbol.DataCodewordsUsed < symbol.DataCapacity);
    }

    [Fact]
    public void AValueTooBigForTheFixedSizeSaysHowBig()
    {
        var error = Assert.Throws<DataMatrixFormatException>(
            () => DataMatrixEncoder.Encode("This sentence is longer than a 12 x 12 symbol holds.", size: DataMatrixSymbolSize.Square12));

        Assert.Equal(DataMatrixFormatError.DoesNotFitSize, error.Error);
        Assert.Equal("12 x 12", error.Arguments[1]);
        Assert.Equal(5, error.Arguments[2]);
        Assert.True((int)error.Arguments[0] > 5);
    }

    [Fact]
    public void AValueTooBigForAnySquareIsRefused()
    {
        var error = Assert.Throws<DataMatrixFormatException>(() => DataMatrixEncoder.Encode(new string('x', 3000), mode: DataMatrixEncodingMode.Base256));

        Assert.Equal(DataMatrixFormatError.TooLong, error.Error);
        Assert.Equal(1558, error.Arguments[1]);
    }

    [Fact]
    public void TheLargestSquareHoldsThe3116DigitsTheStandardPromises()
    {
        var symbol = DataMatrixEncoder.Encode(new string('9', 3116));

        Assert.Equal(DataMatrixSymbolSize.Square144, symbol.SymbolSize);
        Assert.Throws<DataMatrixFormatException>(() => DataMatrixEncoder.Encode(new string('9', 3117)));
    }

    [Theory]
    [InlineData(DataMatrixEncodingMode.X12, "abc")]
    [InlineData(DataMatrixEncodingMode.Edifact, "abc")]
    public void AForcedModeRefusesCharactersItCannotHold(DataMatrixEncodingMode mode, string value)
    {
        var error = Assert.Throws<DataMatrixFormatException>(() => DataMatrixEncoder.Encode(value, mode));

        Assert.Equal(DataMatrixFormatError.CharacterNotInMode, error.Error);
        Assert.Equal(mode.ToString(), error.Arguments[0]);
        Assert.Equal("a", error.Arguments[1]);
    }

    [Theory]
    [InlineData(DataMatrixEncodingMode.Ascii)]
    [InlineData(DataMatrixEncodingMode.C40)]
    [InlineData(DataMatrixEncodingMode.Text)]
    [InlineData(DataMatrixEncodingMode.Base256)]
    public void AForcedModeIsTheModeUsed(DataMatrixEncodingMode mode)
    {
        var symbol = DataMatrixEncoder.Encode("Hello World 2026", mode);

        Assert.Equal(mode, symbol.Modes[0]);
    }

    [Fact]
    public void AutoMixesModesWhereItPays()
    {
        var symbol = DataMatrixEncoder.Encode("ABCDEFGHIJKLMNOPQRSTUVWXYZ then lower case text");

        Assert.Contains(DataMatrixEncodingMode.C40, symbol.Modes);
        Assert.True(symbol.Modes.Count > 1);
    }

    [Fact]
    public void Latin1TextHasNoEci()
    {
        var symbol = DataMatrixEncoder.Encode("Café crème");

        Assert.Null(symbol.Eci);
        Assert.NotEqual(241, symbol.Codewords[0]);
    }

    [Fact]
    public void TextBeyondLatin1IsUtf8BehindEci26()
    {
        var symbol = DataMatrixEncoder.Encode("日本語");

        Assert.Equal(26, symbol.Eci);
        Assert.Equal(241, symbol.Codewords[0]);
        Assert.Equal(27, symbol.Codewords[1]);
    }

    [Fact]
    public void Gs1StartsWithFnc1AndSeparatesWithFnc1()
    {
        var symbol = DataMatrixEncoder.Encode("(10)AB(21)CD", mode: DataMatrixEncodingMode.Ascii, isGs1: true);

        Assert.True(symbol.IsGs1);
        // FNC1, "10" as a digit pair, A, B, FNC1 as the separator, "21", C, D.
        Assert.Equal(new byte[] { 232, 140, 66, 67, 232, 151, 68, 69 }, symbol.Codewords.Take(8));
    }

    [Fact]
    public void TheFinderPatternFramesEveryRegion()
    {
        var symbol = DataMatrixEncoder.Encode(new string('A', 200));
        Assert.Equal(2, symbol.HorizontalRegions);

        for (var y = 0; y < symbol.Rows; y++)
        {
            Assert.True(symbol[0, y]);
        }

        for (var x = 0; x < symbol.Columns; x++)
        {
            Assert.True(symbol[x, symbol.Rows - 1]);
            Assert.Equal(x % 2 == 0, symbol[x, 0]);
        }

        // The alignment pattern between the two regions: a solid column beside a clock column.
        var seam = symbol.RegionColumns + 2;
        Assert.True(symbol[seam, 5]);
        Assert.Equal(5 % 2 == 1, symbol[seam - 1, 5]);
    }

    [Fact]
    public void OutOfRangeModulesReadAsLight()
    {
        var symbol = DataMatrixEncoder.Encode("A");

        Assert.False(symbol[-1, 0]);
        Assert.False(symbol[0, symbol.Rows]);
        Assert.False(symbol[symbol.Columns, 0]);
    }

    [Fact]
    public void TheCodewordsAreTheDataThenTheErrorCorrection()
    {
        var symbol = DataMatrixEncoder.Encode("Hello");

        Assert.Equal(symbol.DataCapacity + symbol.ErrorCorrectionCodewords, symbol.Codewords.Count);
    }
}
