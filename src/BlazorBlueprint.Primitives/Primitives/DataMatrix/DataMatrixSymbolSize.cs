namespace BlazorBlueprint.Primitives.DataMatrix;

/// <summary>
/// A fixed Data Matrix symbol size, as rows by columns of modules including the finder pattern.
/// </summary>
/// <remarks>
/// Fix the size to keep a run of labels identical, or to fit a strip of a known height. The value
/// still has to fit; one that does not is an error rather than a silently larger symbol.
/// <c>Dmre</c> sizes are the rectangular extensions from ISO/IEC 21471.
/// </remarks>
public enum DataMatrixSymbolSize
{
    /// <summary>Let the encoder choose from the shape.</summary>
    Auto,

    /// <summary>10 x 10 modules.</summary>
    Square10,

    /// <summary>12 x 12 modules.</summary>
    Square12,

    /// <summary>14 x 14 modules.</summary>
    Square14,

    /// <summary>16 x 16 modules.</summary>
    Square16,

    /// <summary>18 x 18 modules.</summary>
    Square18,

    /// <summary>20 x 20 modules.</summary>
    Square20,

    /// <summary>22 x 22 modules.</summary>
    Square22,

    /// <summary>24 x 24 modules.</summary>
    Square24,

    /// <summary>26 x 26 modules.</summary>
    Square26,

    /// <summary>32 x 32 modules.</summary>
    Square32,

    /// <summary>36 x 36 modules.</summary>
    Square36,

    /// <summary>40 x 40 modules.</summary>
    Square40,

    /// <summary>44 x 44 modules.</summary>
    Square44,

    /// <summary>48 x 48 modules.</summary>
    Square48,

    /// <summary>52 x 52 modules.</summary>
    Square52,

    /// <summary>64 x 64 modules.</summary>
    Square64,

    /// <summary>72 x 72 modules.</summary>
    Square72,

    /// <summary>80 x 80 modules.</summary>
    Square80,

    /// <summary>88 x 88 modules.</summary>
    Square88,

    /// <summary>96 x 96 modules.</summary>
    Square96,

    /// <summary>104 x 104 modules.</summary>
    Square104,

    /// <summary>120 x 120 modules.</summary>
    Square120,

    /// <summary>132 x 132 modules.</summary>
    Square132,

    /// <summary>144 x 144 modules.</summary>
    Square144,

    /// <summary>8 rows by 18 columns.</summary>
    Rectangle8x18,

    /// <summary>8 rows by 32 columns.</summary>
    Rectangle8x32,

    /// <summary>12 rows by 26 columns.</summary>
    Rectangle12x26,

    /// <summary>12 rows by 36 columns.</summary>
    Rectangle12x36,

    /// <summary>16 rows by 36 columns.</summary>
    Rectangle16x36,

    /// <summary>16 rows by 48 columns.</summary>
    Rectangle16x48,

    /// <summary>8 rows by 48 columns (DMRE).</summary>
    Dmre8x48,

    /// <summary>8 rows by 64 columns (DMRE).</summary>
    Dmre8x64,

    /// <summary>8 rows by 80 columns (DMRE).</summary>
    Dmre8x80,

    /// <summary>8 rows by 96 columns (DMRE).</summary>
    Dmre8x96,

    /// <summary>8 rows by 120 columns (DMRE).</summary>
    Dmre8x120,

    /// <summary>8 rows by 144 columns (DMRE).</summary>
    Dmre8x144,

    /// <summary>12 rows by 64 columns (DMRE).</summary>
    Dmre12x64,

    /// <summary>12 rows by 88 columns (DMRE).</summary>
    Dmre12x88,

    /// <summary>16 rows by 64 columns (DMRE).</summary>
    Dmre16x64,

    /// <summary>20 rows by 36 columns (DMRE).</summary>
    Dmre20x36,

    /// <summary>20 rows by 44 columns (DMRE).</summary>
    Dmre20x44,

    /// <summary>20 rows by 64 columns (DMRE).</summary>
    Dmre20x64,

    /// <summary>22 rows by 48 columns (DMRE).</summary>
    Dmre22x48,

    /// <summary>24 rows by 48 columns (DMRE).</summary>
    Dmre24x48,

    /// <summary>24 rows by 64 columns (DMRE).</summary>
    Dmre24x64,

    /// <summary>26 rows by 40 columns (DMRE).</summary>
    Dmre26x40,

    /// <summary>26 rows by 48 columns (DMRE).</summary>
    Dmre26x48,

    /// <summary>26 rows by 64 columns (DMRE).</summary>
    Dmre26x64,
}
