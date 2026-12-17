namespace BlazorBlueprint.Primitives.DataMatrix;

/// <summary>
/// How text is packed into Data Matrix codewords (ISO/IEC 16022 "encodation").
/// </summary>
/// <remarks>
/// A symbol can switch between modes as it goes. <see cref="Auto"/> lets the encoder do that,
/// using the look-ahead in ISO/IEC 16022 Annex P. Forcing a single mode is for matching a
/// specification that asks for one; characters a forced mode has no room for are an error.
/// </remarks>
public enum DataMatrixEncodingMode
{
    /// <summary>Switch between modes to keep the symbol small.</summary>
    Auto,

    /// <summary>One character per codeword, or two digits per codeword. Holds any byte.</summary>
    Ascii,

    /// <summary>Three upper-case letters, digits or spaces per two codewords. Holds any byte, with shifts.</summary>
    C40,

    /// <summary>As <see cref="C40"/>, with lower-case letters as the cheap set.</summary>
    Text,

    /// <summary>Three characters per two codewords from upper-case letters, digits, space, CR, <c>*</c> and <c>&gt;</c> (ANSI X12 EDI).</summary>
    X12,

    /// <summary>Four characters per three codewords from ASCII 32 to 94: upper-case letters, digits and most punctuation.</summary>
    Edifact,

    /// <summary>Raw bytes, one per codeword. Holds anything except a GS1 separator.</summary>
    Base256,
}
