namespace BlazorBlueprint.Primitives.DataMatrix;

/// <summary>
/// Reed-Solomon error correction for ECC 200, over GF(256) with the field polynomial
/// x^8 + x^5 + x^3 + x^2 + 1 and generator roots a^1 to a^n.
/// </summary>
internal static class DataMatrixReedSolomon
{
    private const int FieldPolynomial = 0x12D;

    private static readonly int[] Exp = new int[255];
    private static readonly int[] Log = new int[256];

    static DataMatrixReedSolomon()
    {
        var x = 1;
        for (var i = 0; i < 255; i++)
        {
            Exp[i] = x;
            Log[x] = i;
            x <<= 1;
            if (x >= 256)
            {
                x ^= FieldPolynomial;
            }
        }
    }

    /// <summary>
    /// Appends the interleaved error correction codewords to the data codewords.
    /// </summary>
    /// <remarks>
    /// Codewords go round the blocks in turn, data first and then error correction, without
    /// restarting the cycle. Every size but 144 x 144 has a whole number of rounds of data, so its
    /// error correction starts again at block 0; in 144 x 144 the data ends part-way through a
    /// round and the error correction carries on from block 8.
    /// </remarks>
    public static byte[] AddErrorCorrection(IReadOnlyList<int> data, DataMatrixSymbolInfo info)
    {
        var blocks = info.Blocks;
        var perBlock = info.ErrorCodewordsPerBlock;
        var generator = Generator(perBlock);
        var result = new byte[data.Count + (perBlock * blocks)];
        for (var i = 0; i < data.Count; i++)
        {
            result[i] = (byte)data[i];
        }

        var ecc = new int[blocks][];
        for (var b = 0; b < blocks; b++)
        {
            var blockData = new List<int>();
            for (var d = b; d < data.Count; d += blocks)
            {
                blockData.Add(data[d]);
            }

            ecc[b] = Remainder(blockData, generator);
        }

        var next = new int[blocks];
        for (var m = 0; m < perBlock * blocks; m++)
        {
            var block = (data.Count + m) % blocks;
            result[data.Count + m] = (byte)ecc[block][next[block]++];
        }

        return result;
    }

    /// <summary>The generator's coefficients after the leading 1, highest power first.</summary>
    private static int[] Generator(int degree)
    {
        // Start from 1 and multiply in (x + a^i) for i = 1..degree. Coefficients lowest power first.
        var poly = new int[degree + 1];
        poly[0] = 1;
        for (var i = 1; i <= degree; i++)
        {
            var root = Exp[i % 255];
            for (var j = i; j >= 1; j--)
            {
                poly[j] = poly[j - 1] ^ Multiply(poly[j], root);
            }

            poly[0] = Multiply(poly[0], root);
        }

        // poly is lowest-first with poly[degree] == 1. Return the rest highest-first.
        var result = new int[degree];
        for (var k = 0; k < degree; k++)
        {
            result[k] = poly[degree - 1 - k];
        }

        return result;
    }

    private static int[] Remainder(List<int> data, int[] generator)
    {
        var remainder = new int[generator.Length];
        foreach (var d in data)
        {
            var factor = d ^ remainder[0];
            Array.Copy(remainder, 1, remainder, 0, remainder.Length - 1);
            remainder[^1] = 0;
            for (var i = 0; i < remainder.Length; i++)
            {
                remainder[i] ^= Multiply(generator[i], factor);
            }
        }

        return remainder;
    }

    private static int Multiply(int a, int b) =>
        a == 0 || b == 0 ? 0 : Exp[(Log[a] + Log[b]) % 255];
}
