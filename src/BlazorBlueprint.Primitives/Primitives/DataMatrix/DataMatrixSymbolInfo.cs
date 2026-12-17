namespace BlazorBlueprint.Primitives.DataMatrix;

/// <summary>
/// The geometry and codeword split of one ECC 200 symbol size (ISO/IEC 16022 Table 7, ISO/IEC 21471 Table 7).
/// </summary>
internal sealed record DataMatrixSymbolInfo(
    DataMatrixSymbolSize Size,
    int Rows,
    int Columns,
    int RegionRows,
    int RegionColumns,
    int DataCodewords,
    int ErrorCodewordsPerBlock,
    int Blocks)
{
    public int VerticalRegions => Rows / (RegionRows + 2);

    public int HorizontalRegions => Columns / (RegionColumns + 2);

    public int ErrorCodewords => ErrorCodewordsPerBlock * Blocks;

    public bool IsSquare => Rows == Columns;

    public bool IsDmre => Size >= DataMatrixSymbolSize.Dmre8x48;

    /// <summary>Every size, squares first, then the classic rectangles, then DMRE.</summary>
    public static readonly IReadOnlyList<DataMatrixSymbolInfo> All =
    [
        new(DataMatrixSymbolSize.Square10, 10, 10, 8, 8, 3, 5, 1),
        new(DataMatrixSymbolSize.Square12, 12, 12, 10, 10, 5, 7, 1),
        new(DataMatrixSymbolSize.Square14, 14, 14, 12, 12, 8, 10, 1),
        new(DataMatrixSymbolSize.Square16, 16, 16, 14, 14, 12, 12, 1),
        new(DataMatrixSymbolSize.Square18, 18, 18, 16, 16, 18, 14, 1),
        new(DataMatrixSymbolSize.Square20, 20, 20, 18, 18, 22, 18, 1),
        new(DataMatrixSymbolSize.Square22, 22, 22, 20, 20, 30, 20, 1),
        new(DataMatrixSymbolSize.Square24, 24, 24, 22, 22, 36, 24, 1),
        new(DataMatrixSymbolSize.Square26, 26, 26, 24, 24, 44, 28, 1),
        new(DataMatrixSymbolSize.Square32, 32, 32, 14, 14, 62, 36, 1),
        new(DataMatrixSymbolSize.Square36, 36, 36, 16, 16, 86, 42, 1),
        new(DataMatrixSymbolSize.Square40, 40, 40, 18, 18, 114, 48, 1),
        new(DataMatrixSymbolSize.Square44, 44, 44, 20, 20, 144, 56, 1),
        new(DataMatrixSymbolSize.Square48, 48, 48, 22, 22, 174, 68, 1),
        new(DataMatrixSymbolSize.Square52, 52, 52, 24, 24, 204, 42, 2),
        new(DataMatrixSymbolSize.Square64, 64, 64, 14, 14, 280, 56, 2),
        new(DataMatrixSymbolSize.Square72, 72, 72, 16, 16, 368, 36, 4),
        new(DataMatrixSymbolSize.Square80, 80, 80, 18, 18, 456, 48, 4),
        new(DataMatrixSymbolSize.Square88, 88, 88, 20, 20, 576, 56, 4),
        new(DataMatrixSymbolSize.Square96, 96, 96, 22, 22, 696, 68, 4),
        new(DataMatrixSymbolSize.Square104, 104, 104, 24, 24, 816, 56, 6),
        new(DataMatrixSymbolSize.Square120, 120, 120, 18, 18, 1050, 68, 6),
        new(DataMatrixSymbolSize.Square132, 132, 132, 20, 20, 1304, 62, 8),
        new(DataMatrixSymbolSize.Square144, 144, 144, 22, 22, 1558, 62, 10),

        new(DataMatrixSymbolSize.Rectangle8x18, 8, 18, 6, 16, 5, 7, 1),
        new(DataMatrixSymbolSize.Rectangle8x32, 8, 32, 6, 14, 10, 11, 1),
        new(DataMatrixSymbolSize.Rectangle12x26, 12, 26, 10, 24, 16, 14, 1),
        new(DataMatrixSymbolSize.Rectangle12x36, 12, 36, 10, 16, 22, 18, 1),
        new(DataMatrixSymbolSize.Rectangle16x36, 16, 36, 14, 16, 32, 24, 1),
        new(DataMatrixSymbolSize.Rectangle16x48, 16, 48, 14, 22, 49, 28, 1),

        new(DataMatrixSymbolSize.Dmre8x48, 8, 48, 6, 22, 18, 15, 1),
        new(DataMatrixSymbolSize.Dmre8x64, 8, 64, 6, 14, 24, 18, 1),
        new(DataMatrixSymbolSize.Dmre8x80, 8, 80, 6, 18, 32, 22, 1),
        new(DataMatrixSymbolSize.Dmre8x96, 8, 96, 6, 22, 38, 28, 1),
        new(DataMatrixSymbolSize.Dmre8x120, 8, 120, 6, 18, 49, 32, 1),
        new(DataMatrixSymbolSize.Dmre8x144, 8, 144, 6, 22, 63, 36, 1),
        new(DataMatrixSymbolSize.Dmre12x64, 12, 64, 10, 14, 43, 27, 1),
        new(DataMatrixSymbolSize.Dmre12x88, 12, 88, 10, 20, 64, 36, 1),
        new(DataMatrixSymbolSize.Dmre16x64, 16, 64, 14, 14, 62, 36, 1),
        new(DataMatrixSymbolSize.Dmre20x36, 20, 36, 18, 16, 44, 28, 1),
        new(DataMatrixSymbolSize.Dmre20x44, 20, 44, 18, 20, 56, 34, 1),
        new(DataMatrixSymbolSize.Dmre20x64, 20, 64, 18, 14, 84, 42, 1),
        new(DataMatrixSymbolSize.Dmre22x48, 22, 48, 20, 22, 72, 38, 1),
        new(DataMatrixSymbolSize.Dmre24x48, 24, 48, 22, 22, 80, 41, 1),
        new(DataMatrixSymbolSize.Dmre24x64, 24, 64, 22, 14, 108, 46, 1),
        new(DataMatrixSymbolSize.Dmre26x40, 26, 40, 24, 18, 70, 38, 1),
        new(DataMatrixSymbolSize.Dmre26x48, 26, 48, 24, 22, 90, 42, 1),
        new(DataMatrixSymbolSize.Dmre26x64, 26, 64, 24, 14, 118, 50, 1),
    ];

    public static DataMatrixSymbolInfo For(DataMatrixSymbolSize size) => All.First(info => info.Size == size);

    /// <summary>The sizes a shape may use, smallest data capacity first.</summary>
    public static IEnumerable<DataMatrixSymbolInfo> ForShape(DataMatrixSymbolShape shape) =>
        All.Where(info => shape switch
            {
                DataMatrixSymbolShape.Rectangle => !info.IsSquare && !info.IsDmre,
                DataMatrixSymbolShape.RectangleExtended => !info.IsSquare,
                _ => info.IsSquare,
            })
            .OrderBy(info => info.DataCodewords)
            .ThenBy(info => info.Rows * info.Columns);
}
