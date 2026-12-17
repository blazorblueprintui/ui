using BlazorBlueprint.Primitives.DataMatrix;
using Xunit;

namespace BlazorBlueprint.Tests.DataMatrix;

public class Gs1ElementStringTests
{
    [Fact]
    public void SeparatorsFollowOnlyVariableLengthElementsThatAreNotLast()
    {
        var elements = Gs1ElementString.FromHumanReadable("(01)09501101530003(10)ABC123(17)261231(21)XYZ");

        Assert.Equal("0109501101530003" + "10ABC123\u001D" + "17261231" + "21XYZ", elements);
    }

    [Theory]
    [InlineData("(00)106141412345678908")]
    [InlineData("(01)09501101530003")]
    [InlineData("(02)09501101530003(37)12")]
    [InlineData("(414)9501101530003")]
    [InlineData("(3103)000189")]
    [InlineData("(17)240229")]
    [InlineData("(17)261200")]
    public void ValidElementsAreAccepted(string value) =>
        Assert.NotEmpty(Gs1ElementString.FromHumanReadable(value));

    [Fact]
    public void AWrongCheckDigitSaysWhichDigitIsRight()
    {
        var error = Assert.Throws<DataMatrixFormatException>(() => Gs1ElementString.FromHumanReadable("(01)09501101530004"));

        Assert.Equal(DataMatrixFormatError.Gs1WrongCheckDigit, error.Error);
        Assert.Equal(new object[] { "01", 4, 3 }, error.Arguments);
    }

    [Theory]
    [InlineData("(00)106141412345678907")]
    [InlineData("(414)9501101530004")]
    public void SsccAndGlnCheckDigitsAreChecked(string value)
    {
        var error = Assert.Throws<DataMatrixFormatException>(() => Gs1ElementString.FromHumanReadable(value));

        Assert.Equal(DataMatrixFormatError.Gs1WrongCheckDigit, error.Error);
    }

    [Fact]
    public void AFixedLengthElementOfTheWrongLengthSaysHowLong()
    {
        var error = Assert.Throws<DataMatrixFormatException>(() => Gs1ElementString.FromHumanReadable("(01)0950110153000"));

        Assert.Equal(DataMatrixFormatError.Gs1WrongLength, error.Error);
        Assert.Equal(new object[] { "01", 14, 13 }, error.Arguments);
    }

    [Fact]
    public void AFixedLengthElementHoldsDigitsOnly()
    {
        var error = Assert.Throws<DataMatrixFormatException>(() => Gs1ElementString.FromHumanReadable("(11)26AB01"));

        Assert.Equal(DataMatrixFormatError.Gs1NotDigits, error.Error);
    }

    [Theory]
    [InlineData("(17)261331")]
    [InlineData("(11)250229")]
    [InlineData("(15)260431")]
    [InlineData("(13)260000")]
    public void ImpossibleDatesAreRefused(string value)
    {
        var error = Assert.Throws<DataMatrixFormatException>(() => Gs1ElementString.FromHumanReadable(value));

        Assert.Equal(DataMatrixFormatError.Gs1InvalidDate, error.Error);
    }

    [Theory]
    [InlineData("(10)LOT 7", " ")]
    [InlineData("(10)LOT#7", "#")]
    [InlineData("(21)é", "é")]
    public void CharactersOutsideSet82AreRefused(string value, string character)
    {
        var error = Assert.Throws<DataMatrixFormatException>(() => Gs1ElementString.FromHumanReadable(value));

        Assert.Equal(DataMatrixFormatError.Gs1InvalidCharacter, error.Error);
        Assert.Equal(character, error.Arguments[0]);
    }

    [Theory]
    [InlineData("01095011015300031")]
    [InlineData("(1)23")]
    [InlineData("(10")]
    public void ValuesNotInAiNotationAreRefused(string value)
    {
        var error = Assert.Throws<DataMatrixFormatException>(() => Gs1ElementString.FromHumanReadable(value));

        Assert.Equal(DataMatrixFormatError.Gs1Syntax, error.Error);
    }

    [Fact]
    public void AnAiWithNoValueIsRefused()
    {
        var error = Assert.Throws<DataMatrixFormatException>(() => Gs1ElementString.FromHumanReadable("(10)(21)ABC"));

        Assert.Equal(DataMatrixFormatError.Gs1MissingValue, error.Error);
        Assert.Equal("10", error.Arguments[0]);
    }

    [Fact]
    public void ParenthesesInsideAValueAreData() =>
        Assert.Equal("10A(B)C", Gs1ElementString.FromHumanReadable("(10)A(B)C"));

    [Fact]
    public void AnElementStringIsCheckedForItsCharacters()
    {
        Gs1ElementString.Validate("0109501101530003" + "10ABC\u001D21XYZ");

        var error = Assert.Throws<DataMatrixFormatException>(() => Gs1ElementString.Validate("10ABC DEF"));
        Assert.Equal(DataMatrixFormatError.Gs1InvalidCharacter, error.Error);
        Assert.Equal(DataMatrixFormatError.Gs1Syntax, Assert.Throws<DataMatrixFormatException>(() => Gs1ElementString.Validate("AB123")).Error);
    }
}
