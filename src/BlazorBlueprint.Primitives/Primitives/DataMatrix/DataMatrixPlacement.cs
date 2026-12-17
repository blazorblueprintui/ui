namespace BlazorBlueprint.Primitives.DataMatrix;

/// <summary>
/// Lays codewords into the module grid (ISO/IEC 16022 Annex F) and adds the finder and alignment patterns.
/// </summary>
internal static class DataMatrixPlacement
{
    public static bool[] Draw(byte[] codewords, DataMatrixSymbolInfo info)
    {
        var rows = info.RegionRows * info.VerticalRegions;
        var columns = info.RegionColumns * info.HorizontalRegions;
        var mapping = Map(rows, columns, codewords);

        var modules = new bool[info.Rows * info.Columns];
        var blockHeight = info.RegionRows + 2;
        var blockWidth = info.RegionColumns + 2;

        for (var y = 0; y < info.Rows; y++)
        {
            for (var x = 0; x < info.Columns; x++)
            {
                var inY = y % blockHeight;
                var inX = x % blockWidth;
                bool dark;
                if (inX == 0 || inY == blockHeight - 1)
                {
                    // The solid L along the left and bottom of every region.
                    dark = true;
                }
                else if (inY == 0)
                {
                    // The clock track along the top: dark, light, dark...
                    dark = inX % 2 == 0;
                }
                else if (inX == blockWidth - 1)
                {
                    // The clock track down the right: light at the top, then alternating.
                    dark = inY % 2 == 1;
                }
                else
                {
                    var row = (y / blockHeight * info.RegionRows) + inY - 1;
                    var column = (x / blockWidth * info.RegionColumns) + inX - 1;
                    dark = mapping[(row * columns) + column];
                }

                modules[(y * info.Columns) + x] = dark;
            }
        }

        return modules;
    }

    /// <summary>Places the codeword bits in the mapping matrix, the data regions without their patterns.</summary>
    private static bool[] Map(int rows, int columns, byte[] codewords)
    {
        var placed = new bool[rows * columns];
        var dark = new bool[rows * columns];

        void Module(int row, int column, int codeword, int bit)
        {
            if (row < 0)
            {
                row += rows;
                column += 4 - ((rows + 4) % 8);
            }

            if (column < 0)
            {
                column += columns;
                row += 4 - ((columns + 4) % 8);
            }

            // Only reached in some DMRE sizes, whose wrap from the left edge can run off the bottom.
            if (row >= rows)
            {
                row -= rows;
            }

            var index = (row * columns) + column;
            placed[index] = true;

            // Bit 1 is the most significant.
            dark[index] = ((codewords[codeword] >> (8 - bit)) & 1) == 1;
        }

        void Utah(int row, int column, int codeword)
        {
            Module(row - 2, column - 2, codeword, 1);
            Module(row - 2, column - 1, codeword, 2);
            Module(row - 1, column - 2, codeword, 3);
            Module(row - 1, column - 1, codeword, 4);
            Module(row - 1, column, codeword, 5);
            Module(row, column - 2, codeword, 6);
            Module(row, column - 1, codeword, 7);
            Module(row, column, codeword, 8);
        }

        void Corner1(int codeword)
        {
            Module(rows - 1, 0, codeword, 1);
            Module(rows - 1, 1, codeword, 2);
            Module(rows - 1, 2, codeword, 3);
            Module(0, columns - 2, codeword, 4);
            Module(0, columns - 1, codeword, 5);
            Module(1, columns - 1, codeword, 6);
            Module(2, columns - 1, codeword, 7);
            Module(3, columns - 1, codeword, 8);
        }

        void Corner2(int codeword)
        {
            Module(rows - 3, 0, codeword, 1);
            Module(rows - 2, 0, codeword, 2);
            Module(rows - 1, 0, codeword, 3);
            Module(0, columns - 4, codeword, 4);
            Module(0, columns - 3, codeword, 5);
            Module(0, columns - 2, codeword, 6);
            Module(0, columns - 1, codeword, 7);
            Module(1, columns - 1, codeword, 8);
        }

        void Corner3(int codeword)
        {
            Module(rows - 3, 0, codeword, 1);
            Module(rows - 2, 0, codeword, 2);
            Module(rows - 1, 0, codeword, 3);
            Module(0, columns - 2, codeword, 4);
            Module(0, columns - 1, codeword, 5);
            Module(1, columns - 1, codeword, 6);
            Module(2, columns - 1, codeword, 7);
            Module(3, columns - 1, codeword, 8);
        }

        void Corner4(int codeword)
        {
            Module(rows - 1, 0, codeword, 1);
            Module(rows - 1, columns - 1, codeword, 2);
            Module(0, columns - 3, codeword, 3);
            Module(0, columns - 2, codeword, 4);
            Module(0, columns - 1, codeword, 5);
            Module(1, columns - 3, codeword, 6);
            Module(1, columns - 2, codeword, 7);
            Module(1, columns - 1, codeword, 8);
        }

        var next = 0;
        var r = 4;
        var c = 0;
        do
        {
            if (r == rows && c == 0)
            {
                Corner1(next++);
            }

            if (r == rows - 2 && c == 0 && columns % 4 != 0)
            {
                Corner2(next++);
            }

            if (r == rows - 2 && c == 0 && columns % 8 == 4)
            {
                Corner3(next++);
            }

            if (r == rows + 4 && c == 2 && columns % 8 == 0)
            {
                Corner4(next++);
            }

            // Sweep up and to the right.
            do
            {
                if (r < rows && c >= 0 && !placed[(r * columns) + c])
                {
                    Utah(r, c, next++);
                }

                r -= 2;
                c += 2;
            }
            while (r >= 0 && c < columns);

            r += 1;
            c += 3;

            // Sweep down and to the left.
            do
            {
                if (r >= 0 && c < columns && !placed[(r * columns) + c])
                {
                    Utah(r, c, next++);
                }

                r += 2;
                c -= 2;
            }
            while (r < rows && c >= 0);

            r += 3;
            c += 1;
        }
        while (r < rows || c < columns);

        // Sizes whose region does not divide into codewords leave the bottom-right 2 x 2 unfilled;
        // it is fixed as dark, light / light, dark.
        if (!placed[(rows * columns) - 1])
        {
            dark[(rows * columns) - 1] = true;
            dark[(rows * columns) - columns - 2] = true;
        }

        return dark;
    }
}
