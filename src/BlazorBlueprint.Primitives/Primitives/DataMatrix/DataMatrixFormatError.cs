namespace BlazorBlueprint.Primitives.DataMatrix;

/// <summary>
/// What is wrong with a value a Data Matrix symbol cannot carry.
/// </summary>
/// <remarks>
/// Carried on <see cref="DataMatrixFormatException.Error"/>, with the values the message was
/// built from on <see cref="DataMatrixFormatException.Arguments"/>, so a component can say the
/// same thing in its own words and language.
/// </remarks>
public enum DataMatrixFormatError
{
    /// <summary>Not one of the cases below.</summary>
    Unspecified,

    /// <summary>The value is empty. No arguments.</summary>
    Empty,

    /// <summary>
    /// The value does not fit the largest symbol of the shape. Arguments: the data codewords it
    /// needs, and the most the shape holds.
    /// </summary>
    TooLong,

    /// <summary>
    /// The value does not fit the fixed symbol size. Arguments: the data codewords it needs, the
    /// size as rows x columns, and the data codewords that size holds.
    /// </summary>
    DoesNotFitSize,

    /// <summary>
    /// The forced encoding mode cannot hold a character. Arguments: the mode, and the character.
    /// </summary>
    CharacterNotInMode,

    /// <summary>
    /// GS1 data is not in <c>(AI)value</c> notation or element string form. Arguments: the value.
    /// </summary>
    Gs1Syntax,

    /// <summary>An application identifier has no value after it. Arguments: the AI.</summary>
    Gs1MissingValue,

    /// <summary>
    /// A character outside the GS1 character set 82. Arguments: the character.
    /// </summary>
    Gs1InvalidCharacter,

    /// <summary>
    /// A fixed-length element holds something other than digits. Arguments: the AI, and its value.
    /// </summary>
    Gs1NotDigits,

    /// <summary>
    /// A fixed-length element has the wrong number of digits. Arguments: the AI, the digits it
    /// needs, and the digits it has.
    /// </summary>
    Gs1WrongLength,

    /// <summary>
    /// The check digit of an SSCC, GTIN or GLN is wrong. Arguments: the AI, the digit it ends in,
    /// and the digit it should end in.
    /// </summary>
    Gs1WrongCheckDigit,

    /// <summary>A date element (AIs 11 to 17) is not a real date. Arguments: the AI, and its value.</summary>
    Gs1InvalidDate,
}
