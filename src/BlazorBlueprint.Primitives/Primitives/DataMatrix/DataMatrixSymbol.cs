namespace BlazorBlueprint.Primitives.DataMatrix;

/// <summary>
/// A finished Data Matrix ECC 200 symbol as a grid of dark and light modules.
/// </summary>
/// <remarks>
/// <para>
/// This is the headless result: geometry and the facts about how it was built, with no colour,
/// size or quiet zone. Render it however suits; the styled <c>BbDataMatrix</c> component renders
/// it as SVG.
/// </para>
/// <para>
/// The grid includes the finder pattern (the solid L and the dotted clock track) and the
/// alignment patterns between data regions, but not the quiet zone. Leave at least one light
/// module on every side when rendering.
/// </para>
/// </remarks>
public sealed class DataMatrixSymbol
{
    private readonly bool[] modules;

    internal DataMatrixSymbol(
        DataMatrixSymbolInfo info,
        bool[] modules,
        IReadOnlyList<byte> codewords,
        int dataCodewordsUsed,
        IReadOnlyList<DataMatrixEncodingMode> modes,
        bool isGs1,
        int? eci)
    {
        this.modules = modules;
        SymbolSize = info.Size;
        Rows = info.Rows;
        Columns = info.Columns;
        RegionRows = info.RegionRows;
        RegionColumns = info.RegionColumns;
        VerticalRegions = info.VerticalRegions;
        HorizontalRegions = info.HorizontalRegions;
        DataCapacity = info.DataCodewords;
        ErrorCorrectionCodewords = info.ErrorCodewords;
        Codewords = codewords;
        DataCodewordsUsed = dataCodewordsUsed;
        Modes = modes;
        IsGs1 = isGs1;
        Eci = eci;
    }

    /// <summary>Gets the size the symbol was built at.</summary>
    public DataMatrixSymbolSize SymbolSize { get; }

    /// <summary>Gets the height of the grid in modules, excluding the quiet zone.</summary>
    public int Rows { get; }

    /// <summary>Gets the width of the grid in modules, excluding the quiet zone.</summary>
    public int Columns { get; }

    /// <summary>Gets the height of each data region in modules, inside its finder and alignment patterns.</summary>
    public int RegionRows { get; }

    /// <summary>Gets the width of each data region in modules, inside its finder and alignment patterns.</summary>
    public int RegionColumns { get; }

    /// <summary>Gets how many data regions are stacked vertically.</summary>
    public int VerticalRegions { get; }

    /// <summary>Gets how many data regions sit side by side.</summary>
    public int HorizontalRegions { get; }

    /// <summary>Gets how many data codewords this size holds.</summary>
    public int DataCapacity { get; }

    /// <summary>Gets how many of the data codewords carry the value; the rest are padding.</summary>
    public int DataCodewordsUsed { get; }

    /// <summary>Gets how many Reed-Solomon error correction codewords this size adds.</summary>
    public int ErrorCorrectionCodewords { get; }

    /// <summary>
    /// Gets every codeword in the order it is placed: the data codewords (with padding), then the
    /// interleaved error correction codewords.
    /// </summary>
    public IReadOnlyList<byte> Codewords { get; }

    /// <summary>Gets the encodation modes the value was packed with, in the order they were first used.</summary>
    public IReadOnlyList<DataMatrixEncodingMode> Modes { get; }

    /// <summary>Gets whether the symbol starts with FNC1, marking it as GS1 DataMatrix.</summary>
    public bool IsGs1 { get; }

    /// <summary>
    /// Gets the Extended Channel Interpretation the symbol declares, or <see langword="null"/> for
    /// the default (ISO/IEC 8859-1). Text beyond Latin-1 is encoded as UTF-8 behind ECI 26.
    /// </summary>
    public int? Eci { get; }

    /// <summary>
    /// Gets whether the module at the given position is dark.
    /// </summary>
    /// <param name="x">The column, 0 at the left. Out-of-range reads as light.</param>
    /// <param name="y">The row, 0 at the top. Out-of-range reads as light.</param>
    /// <returns><see langword="true"/> when the module is dark.</returns>
    /// <remarks>
    /// Out-of-range positions read as light rather than throwing, so a renderer can walk a grid
    /// that includes the quiet zone without bounds checks of its own.
    /// </remarks>
    public bool this[int x, int y] =>
        x >= 0 && x < Columns && y >= 0 && y < Rows && modules[(y * Columns) + x];
}
