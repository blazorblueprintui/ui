using System.Text;

namespace BlazorBlueprint.Primitives.DataMatrix;

/// <summary>
/// Turns text into a Data Matrix ECC 200 symbol, following ISO/IEC 16022 and, for the rectangular
/// extensions, ISO/IEC 21471.
/// </summary>
/// <remarks>
/// <para>
/// Text that fits in ISO/IEC 8859-1 (Latin-1) is encoded as it is, which every reader expects.
/// Anything beyond that is encoded as UTF-8 behind ECI 26, which tells a reader to decode it as
/// UTF-8; most phone and handheld readers honour it.
/// </para>
/// <para>
/// The result is deterministic: the same arguments always produce the same grid.
/// </para>
/// </remarks>
public static class DataMatrixEncoder
{
    private const int Utf8Eci = 26;

    /// <summary>
    /// Encodes text as a Data Matrix symbol.
    /// </summary>
    /// <param name="value">The text to encode.</param>
    /// <param name="mode">The encodation mode, or <see cref="DataMatrixEncodingMode.Auto"/> to mix modes for the smallest symbol.</param>
    /// <param name="shape">Which sizes may be chosen. Ignored when <paramref name="size"/> is fixed.</param>
    /// <param name="isGs1">
    /// Whether this is GS1 DataMatrix. The symbol then starts with FNC1, and <paramref name="value"/>
    /// is either printed <c>(AI)value</c> notation or an element string with
    /// <see cref="Gs1ElementString.Separator"/> between elements.
    /// </param>
    /// <param name="size">A fixed symbol size, or <see cref="DataMatrixSymbolSize.Auto"/> to choose from <paramref name="shape"/>.</param>
    /// <returns>The finished symbol.</returns>
    /// <exception cref="DataMatrixFormatException">
    /// The value is empty or too long, does not fit the fixed size, has a character the forced mode
    /// cannot hold, or breaks a GS1 rule. <see cref="DataMatrixFormatException.Error"/> says which.
    /// </exception>
    public static DataMatrixSymbol Encode(
        string value,
        DataMatrixEncodingMode mode = DataMatrixEncodingMode.Auto,
        DataMatrixSymbolShape shape = DataMatrixSymbolShape.Auto,
        bool isGs1 = false,
        DataMatrixSymbolSize size = DataMatrixSymbolSize.Auto)
    {
        if (string.IsNullOrEmpty(value))
        {
            throw new DataMatrixFormatException("There is nothing to encode.", nameof(value), DataMatrixFormatError.Empty);
        }

        var prefix = new List<int>();
        int[] input;
        int? eci = null;

        if (isGs1)
        {
            string elements;
            if (value[0] == '(')
            {
                elements = Gs1ElementString.FromHumanReadable(value);
            }
            else
            {
                Gs1ElementString.Validate(value);
                elements = value;
            }

            prefix.Add(DataMatrixHighLevelEncoder.Fnc1Codeword);
            input = elements.Select(c => c == Gs1ElementString.Separator ? DataMatrixHighLevelEncoder.Fnc1 : c).ToArray();
        }
        else if (value.All(c => c <= 0xFF))
        {
            input = value.Select(c => (int)c).ToArray();
        }
        else
        {
            eci = Utf8Eci;
            prefix.Add(DataMatrixHighLevelEncoder.EciCodeword);
            prefix.Add(Utf8Eci + 1);
            input = Encoding.UTF8.GetBytes(value).Select(b => (int)b).ToArray();
        }

        var plans = Plans(input, mode);
        var candidates = size == DataMatrixSymbolSize.Auto
            ? DataMatrixSymbolInfo.ForShape(shape).ToList()
            : [DataMatrixSymbolInfo.For(size)];

        foreach (var info in candidates)
        {
            var result = plans
                .Select(plan => DataMatrixHighLevelEncoder.Serialize(prefix, input, plan, info.DataCodewords))
                .FirstOrDefault(r => r is not null);
            if (result is null)
            {
                continue;
            }

            var codewords = DataMatrixReedSolomon.AddErrorCorrection(result.Codewords, info);
            var modules = DataMatrixPlacement.Draw(codewords, info);
            return new DataMatrixSymbol(info, modules, codewords, result.DataLength, result.Modes, isGs1, eci);
        }

        var needed = plans.Min(plan => DataMatrixHighLevelEncoder.Serialize(prefix, input, plan, null)!.DataLength);
        if (size != DataMatrixSymbolSize.Auto)
        {
            var fixedInfo = candidates[0];
            var name = $"{fixedInfo.Rows} x {fixedInfo.Columns}";
            throw new DataMatrixFormatException(
                $"This value needs {needed} data codewords, and a {name} symbol holds {fixedInfo.DataCodewords}. Choose a larger size, or leave the size on Auto.",
                nameof(value),
                DataMatrixFormatError.DoesNotFitSize,
                needed,
                name,
                fixedInfo.DataCodewords);
        }

        var largest = candidates.Max(info => info.DataCodewords);
        throw new DataMatrixFormatException(
            $"This value needs {needed} data codewords, and the largest symbol of this shape holds {largest}. Shorten the value.",
            nameof(value),
            DataMatrixFormatError.TooLong,
            needed,
            largest);
    }

    /// <summary>
    /// The plans to try, best guess first: the Annex P look-ahead, then each single mode that holds
    /// every character.
    /// </summary>
    /// <remarks>
    /// The look-ahead is a heuristic. On a small share of values one mode throughout packs tighter,
    /// and trying those too costs a few microseconds and can save a symbol size.
    /// </remarks>
    private static List<List<DataMatrixHighLevelEncoder.Run>> Plans(int[] input, DataMatrixEncodingMode mode)
    {
        if (mode != DataMatrixEncodingMode.Auto)
        {
            return [DataMatrixHighLevelEncoder.Plan(input, mode)];
        }

        var plans = new List<List<DataMatrixHighLevelEncoder.Run>> { DataMatrixHighLevelEncoder.Plan(input, mode) };
        foreach (var single in Enum.GetValues<DataMatrixEncodingMode>().Where(m => m != DataMatrixEncodingMode.Auto))
        {
            try
            {
                plans.Add(DataMatrixHighLevelEncoder.Plan(input, single));
            }
            catch (DataMatrixFormatException)
            {
                // That mode cannot hold every character; skip it.
            }
        }

        return plans;
    }
}
