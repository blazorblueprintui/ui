namespace BlazorBlueprint.Primitives.DataMatrix;

/// <summary>
/// Which family of symbol sizes the encoder may choose from.
/// </summary>
public enum DataMatrixSymbolShape
{
    /// <summary>The smallest square symbol that holds the value. Never a rectangle.</summary>
    Auto,

    /// <summary>Square symbols only, 10 x 10 to 144 x 144.</summary>
    Square,

    /// <summary>The six classic rectangles from ISO/IEC 16022, 8 x 18 to 16 x 48.</summary>
    Rectangle,

    /// <summary>
    /// The classic rectangles plus the 18 rectangular extensions (DMRE) from ISO/IEC 21471, up to
    /// 26 x 64 and 8 x 144. Check that the scanners in use read DMRE before choosing this.
    /// </summary>
    RectangleExtended,
}
