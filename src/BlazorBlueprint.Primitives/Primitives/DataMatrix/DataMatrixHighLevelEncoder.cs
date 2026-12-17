namespace BlazorBlueprint.Primitives.DataMatrix;

/// <summary>
/// Packs a byte sequence into ECC 200 data codewords (ISO/IEC 16022 section 5.2).
/// </summary>
/// <remarks>
/// <para>
/// Work happens in two steps. <see cref="Plan"/> splits the input into runs, each with one
/// encodation mode, using the look-ahead in Annex P when the mode is automatic. The plan does not
/// depend on the symbol size. <see cref="Serialize"/> then writes the runs for one symbol's data
/// capacity, because how a run may end (an explicit unlatch, or the implied return to ASCII near
/// the end of the symbol) depends on how much room is left.
/// </para>
/// <para>
/// Input values are bytes, 0 to 255, plus <see cref="Fnc1"/> for a GS1 separator.
/// </para>
/// </remarks>
internal static class DataMatrixHighLevelEncoder
{
    /// <summary>The input value that stands for FNC1, the GS1 field separator.</summary>
    public const int Fnc1 = 256;

    public const int PadCodeword = 129;
    public const int Fnc1Codeword = 232;
    public const int EciCodeword = 241;

    private const int LatchC40 = 230;
    private const int LatchBase256 = 231;
    private const int UpperShift = 235;
    private const int LatchX12 = 238;
    private const int LatchText = 239;
    private const int LatchEdifact = 240;
    private const int Unlatch = 254;
    private const int EdifactUnlatch = 31;

    private const int Ascii = 0;
    private const int C40 = 1;
    private const int Text = 2;
    private const int X12 = 3;
    private const int Edifact = 4;
    private const int Base256 = 5;

    public readonly record struct Run(DataMatrixEncodingMode Mode, int Start, int End);

    /// <summary>The written codewords and the modes they were written in.</summary>
    public sealed record Result(List<int> Codewords, List<DataMatrixEncodingMode> Modes, int DataLength);

    /// <summary>
    /// Splits the input into runs of one mode each.
    /// </summary>
    /// <exception cref="DataMatrixFormatException">A forced mode cannot hold one of the characters.</exception>
    public static List<Run> Plan(int[] input, DataMatrixEncodingMode mode)
    {
        if (mode != DataMatrixEncodingMode.Auto)
        {
            foreach (var c in input)
            {
                if (!CanEncode(ToIndex(mode), c))
                {
                    var shown = c == Fnc1 ? "GS" : ((char)c).ToString();
                    throw DataMatrixFormatException.ForValue($"{mode} encodation cannot hold '{shown}'. Leave the encoding mode on Auto, or choose one that holds every character.", DataMatrixFormatError.CharacterNotInMode,
                        mode.ToString(),
                        shown);
                }
            }

            return input.Length == 0 ? [] : [new Run(mode, 0, input.Length)];
        }

        var runs = new List<Run>();
        var current = Ascii;
        var start = 0;
        var pos = 0;
        var count = 0;

        void Switch(int next)
        {
            Add(runs, ToMode(current), start, pos);
            current = next;
            start = pos;
            count = 0;
        }

        while (pos < input.Length)
        {
            var c = input[pos];
            switch (current)
            {
                case Ascii:
                    if (IsDigit(c) && pos + 1 < input.Length && IsDigit(input[pos + 1]))
                    {
                        pos += 2;
                        break;
                    }

                    var next = LookAhead(input, pos, Ascii);
                    if (next != Ascii && CanEncode(next, c))
                    {
                        Switch(next);
                        break;
                    }

                    pos++;
                    break;

                case C40:
                case Text:
                    count += Values(current, c).Count;
                    pos++;
                    if (count % 3 == 0 && LookAhead(input, pos, current) != current)
                    {
                        Switch(Ascii);
                    }

                    break;

                case X12:
                    if (!IsNativeX12(c))
                    {
                        Switch(Ascii);
                        break;
                    }

                    count++;
                    pos++;
                    if (count % 3 == 0 && LookAhead(input, pos, X12) != X12)
                    {
                        Switch(Ascii);
                    }

                    break;

                case Edifact:
                    if (!IsNativeEdifact(c))
                    {
                        Switch(Ascii);
                        break;
                    }

                    count++;
                    pos++;
                    if (count % 4 == 0 && LookAhead(input, pos, Edifact) != Edifact)
                    {
                        Switch(Ascii);
                    }

                    break;

                default:
                    if (c == Fnc1)
                    {
                        Switch(Ascii);
                        break;
                    }

                    pos++;
                    if (LookAhead(input, pos, Base256) != Base256)
                    {
                        Switch(Ascii);
                    }

                    break;
            }
        }

        Add(runs, ToMode(current), start, pos);
        return runs;
    }

    /// <summary>
    /// Writes the planned runs for a symbol with the given data capacity, with padding.
    /// </summary>
    /// <param name="prefix">Codewords that come first: ECI or FNC1.</param>
    /// <param name="input">The input values.</param>
    /// <param name="runs">The plan from <see cref="Plan"/>.</param>
    /// <param name="capacity">The symbol's data codewords, or <see langword="null"/> to measure without a symbol.</param>
    /// <returns>The codewords, or <see langword="null"/> when they do not fit.</returns>
    public static Result? Serialize(IReadOnlyList<int> prefix, int[] input, List<Run> runs, int? capacity)
    {
        var measuring = capacity is null;
        var room = capacity ?? int.MaxValue;
        var codewords = new List<int>(Math.Min(room, 2048));
        codewords.AddRange(prefix);
        var modes = new List<DataMatrixEncodingMode>();
        if (prefix.Count > 0)
        {
            modes.Add(DataMatrixEncodingMode.Ascii);
        }

        for (var i = 0; i < runs.Count; i++)
        {
            var run = runs[i];
            var last = i == runs.Count - 1;
            var fits = run.Mode switch
            {
                DataMatrixEncodingMode.C40 or DataMatrixEncodingMode.Text or DataMatrixEncodingMode.X12 =>
                    WriteTriples(codewords, modes, input, run, last, room),
                DataMatrixEncodingMode.Edifact => WriteEdifact(codewords, modes, input, run, room),
                DataMatrixEncodingMode.Base256 => WriteBase256(codewords, modes, input, run),
                _ => WriteAscii(codewords, modes, input, run.Start, run.End),
            };

            if (!fits || codewords.Count > room)
            {
                return null;
            }
        }

        var dataLength = codewords.Count;
        if (!measuring && codewords.Count < room)
        {
            codewords.Add(PadCodeword);
        }

        while (!measuring && codewords.Count < room)
        {
            var position = codewords.Count + 1;
            var padded = PadCodeword + (149 * position % 253) + 1;
            codewords.Add(padded > 254 ? padded - 254 : padded);
        }

        if (modes.Count == 0)
        {
            modes.Add(DataMatrixEncodingMode.Ascii);
        }

        return new Result(codewords, modes, dataLength);
    }

    private static void Add(List<Run> runs, DataMatrixEncodingMode mode, int start, int end)
    {
        if (end <= start)
        {
            return;
        }

        // A run that ended on a clean boundary and restarts in the same mode is one run.
        if (runs.Count > 0 && runs[^1].Mode == mode && runs[^1].End == start)
        {
            runs[^1] = runs[^1] with { End = end };
            return;
        }

        runs.Add(new Run(mode, start, end));
    }

    private static void Note(List<DataMatrixEncodingMode> modes, DataMatrixEncodingMode mode)
    {
        if (!modes.Contains(mode))
        {
            modes.Add(mode);
        }
    }

    private static bool WriteAscii(List<int> codewords, List<DataMatrixEncodingMode> modes, int[] input, int start, int end)
    {
        if (end > start)
        {
            Note(modes, DataMatrixEncodingMode.Ascii);
        }

        codewords.AddRange(AsciiCodewords(input, start, end));
        return true;
    }

    private static List<int> AsciiCodewords(int[] input, int start, int end)
    {
        var result = new List<int>(end - start);
        var i = start;
        while (i < end)
        {
            var c = input[i];
            if (IsDigit(c) && i + 1 < end && IsDigit(input[i + 1]))
            {
                result.Add(130 + ((c - '0') * 10) + (input[i + 1] - '0'));
                i += 2;
                continue;
            }

            if (c == Fnc1)
            {
                result.Add(Fnc1Codeword);
            }
            else if (c >= 128)
            {
                result.Add(UpperShift);
                result.Add(c - 128 + 1);
            }
            else
            {
                result.Add(c + 1);
            }

            i++;
        }

        return result;
    }

    /// <summary>
    /// Writes a C40, Text or X12 run: three values to two codewords.
    /// </summary>
    /// <remarks>
    /// Values only pack in threes. Characters that would leave one value over (or two, in X12,
    /// which has no shift to pad with) are written in ASCII after the run instead. At the end of
    /// the data, the unlatch is left out where the symbol is full or has one codeword left, which
    /// is where a reader returns to ASCII by itself.
    /// </remarks>
    private static bool WriteTriples(List<int> codewords, List<DataMatrixEncodingMode> modes, int[] input, Run run, bool last, int capacity)
    {
        var mode = ToIndex(run.Mode);
        var values = new List<int>();
        var totals = new List<int>();
        for (var i = run.Start; i < run.End; i++)
        {
            values.AddRange(Values(mode, input[i]));
            totals.Add(values.Count);
        }

        var taken = totals.Count;
        while (taken > 0 && !(totals[taken - 1] % 3 == 0 || (mode != X12 && totals[taken - 1] % 3 == 2)))
        {
            taken--;
        }

        if (taken == 0)
        {
            return WriteAscii(codewords, modes, input, run.Start, run.End);
        }

        values.RemoveRange(totals[taken - 1], values.Count - totals[taken - 1]);
        if (values.Count % 3 == 2)
        {
            // Pad with Shift 1, which a reader ignores at the end of a run.
            values.Add(0);
        }

        Note(modes, run.Mode);
        codewords.Add(mode switch { C40 => LatchC40, Text => LatchText, _ => LatchX12 });
        for (var i = 0; i < values.Count; i += 3)
        {
            var packed = (1600 * values[i]) + (40 * values[i + 1]) + values[i + 2] + 1;
            codewords.Add(packed / 256);
            codewords.Add(packed % 256);
        }

        var rest = AsciiCodewords(input, run.Start + taken, run.End);
        if (rest.Count > 0)
        {
            Note(modes, DataMatrixEncodingMode.Ascii);
        }

        if (last)
        {
            var room = capacity - codewords.Count;
            if (room < 0)
            {
                return false;
            }

            if (room == 0)
            {
                return rest.Count == 0;
            }

            if (room == 1)
            {
                // One codeword left: the reader returns to ASCII without an unlatch.
                codewords.AddRange(rest);
                return rest.Count <= 1;
            }
        }

        codewords.Add(Unlatch);
        codewords.AddRange(rest);
        return true;
    }

    /// <summary>
    /// Writes an EDIFACT run: four 6-bit values to three codewords.
    /// </summary>
    /// <remarks>
    /// A reader leaves EDIFACT by itself when a group would start with two codewords or fewer left
    /// in the symbol, so the last characters are written in ASCII there rather than after an
    /// unlatch value it would never read.
    /// </remarks>
    private static bool WriteEdifact(List<int> codewords, List<DataMatrixEncodingMode> modes, int[] input, Run run, int capacity)
    {
        Note(modes, run.Mode);
        codewords.Add(LatchEdifact);

        var i = run.Start;
        while (run.End - i >= 4)
        {
            if (capacity - codewords.Count <= 2)
            {
                break;
            }

            var group = ((input[i] & 0x3F) << 18) | ((input[i + 1] & 0x3F) << 12) | ((input[i + 2] & 0x3F) << 6) | (input[i + 3] & 0x3F);
            codewords.Add((group >> 16) & 0xFF);
            codewords.Add((group >> 8) & 0xFF);
            codewords.Add(group & 0xFF);
            i += 4;
        }

        if (capacity - codewords.Count <= 2)
        {
            var rest = AsciiCodewords(input, i, run.End);
            if (rest.Count > 0)
            {
                Note(modes, DataMatrixEncodingMode.Ascii);
            }

            codewords.AddRange(rest);
            return true;
        }

        var values = new List<int>();
        for (var j = i; j < run.End; j++)
        {
            values.Add(input[j] & 0x3F);
        }

        values.Add(EdifactUnlatch);

        var bits = 0;
        var buffer = 0;
        foreach (var value in values)
        {
            buffer = (buffer << 6) | value;
            bits += 6;
            while (bits >= 8)
            {
                codewords.Add((buffer >> (bits - 8)) & 0xFF);
                bits -= 8;
            }
        }

        if (bits > 0)
        {
            codewords.Add((buffer << (8 - bits)) & 0xFF);
        }

        return true;
    }

    private static bool WriteBase256(List<int> codewords, List<DataMatrixEncodingMode> modes, int[] input, Run run)
    {
        Note(modes, run.Mode);
        codewords.Add(LatchBase256);

        var length = run.End - run.Start;
        var field = length <= 249 ? new[] { length } : [(length / 250) + 249, length % 250];
        foreach (var b in field)
        {
            codewords.Add(Randomize255(b, codewords.Count + 1));
        }

        for (var i = run.Start; i < run.End; i++)
        {
            codewords.Add(Randomize255(input[i], codewords.Count + 1));
        }

        return true;
    }

    private static int Randomize255(int value, int position)
    {
        var result = value + (149 * position % 255) + 1;
        return result <= 255 ? result : result - 256;
    }

    /// <summary>The C40, Text or X12 values for one input character.</summary>
    private static List<int> Values(int mode, int c)
    {
        if (mode == X12)
        {
            return
            [
                c switch
                {
                    13 => 0,
                    '*' => 1,
                    '>' => 2,
                    ' ' => 3,
                    >= '0' and <= '9' => c - '0' + 4,
                    _ => c - 'A' + 14,
                },
            ];
        }

        if (c == Fnc1)
        {
            return [1, 27];
        }

        if (c >= 128)
        {
            var result = new List<int> { 1, 30 };
            result.AddRange(Values(mode, c - 128));
            return result;
        }

        if (c == ' ')
        {
            return [3];
        }

        if (c is >= '0' and <= '9')
        {
            return [c - '0' + 4];
        }

        if (mode == C40)
        {
            if (c is >= 'A' and <= 'Z')
            {
                return [c - 'A' + 14];
            }

            if (c >= 96)
            {
                return [2, c - 96];
            }
        }
        else
        {
            if (c is >= 'a' and <= 'z')
            {
                return [c - 'a' + 14];
            }

            if (c is >= 'A' and <= 'Z')
            {
                return [2, c - 'A' + 1];
            }

            if (c == '`')
            {
                return [2, 0];
            }

            if (c >= 123)
            {
                return [2, c - 123 + 27];
            }
        }

        return c switch
        {
            < 32 => [0, c],
            <= 47 => [1, c - 33],
            <= 64 => [1, c - 58 + 15],
            _ => [1, c - 91 + 22],
        };
    }

    /// <summary>
    /// Chooses the mode to continue in, following ISO/IEC 16022 Annex P.
    /// </summary>
    private static int LookAhead(int[] input, int start, int current)
    {
        if (start >= input.Length)
        {
            return current;
        }

        double[] counts = current == Ascii
            ? [0, 1, 1, 1, 1, 1.25]
            : [1, 2, 2, 2, 2, 2.25];
        if (current != Ascii)
        {
            counts[current] = 0;
        }

        var processed = 0;
        while (true)
        {
            if (start + processed == input.Length)
            {
                var whole = Ceilings(counts);
                var min = whole.Min();
                if (whole[Ascii] == min)
                {
                    return Ascii;
                }

                if (whole.Count(w => w == min) == 1)
                {
                    if (whole[Base256] == min)
                    {
                        return Base256;
                    }

                    if (whole[Edifact] == min)
                    {
                        return Edifact;
                    }

                    if (whole[Text] == min)
                    {
                        return Text;
                    }

                    if (whole[X12] == min)
                    {
                        return X12;
                    }
                }

                return C40;
            }

            var c = input[start + processed];
            processed++;
            var extended = c is >= 128 and < Fnc1;

            if (IsDigit(c))
            {
                counts[Ascii] += 0.5;
            }
            else
            {
                counts[Ascii] = Math.Ceiling(counts[Ascii]) + (extended ? 2 : 1);
            }

            counts[C40] += IsNativeC40(c) ? 2.0 / 3 : extended ? 8.0 / 3 : 4.0 / 3;
            counts[Text] += IsNativeText(c) ? 2.0 / 3 : extended ? 8.0 / 3 : 4.0 / 3;
            counts[X12] += IsNativeX12(c) ? 2.0 / 3 : extended ? 13.0 / 3 : 10.0 / 3;
            counts[Edifact] += IsNativeEdifact(c) ? 3.0 / 4 : extended ? 17.0 / 4 : 13.0 / 4;
            counts[Base256] += c == Fnc1 ? 4 : 1;

            if (processed < 4)
            {
                continue;
            }

            var n = Ceilings(counts);
            if (n[Ascii] < Min(n[Base256], n[C40], n[Text], n[X12], n[Edifact]))
            {
                return Ascii;
            }

            if (n[Base256] < n[Ascii] || n[Base256] + 1 < Min(n[C40], n[Text], n[X12], n[Edifact]))
            {
                return Base256;
            }

            if (n[Edifact] + 1 < Min(n[Base256], n[C40], n[Text], n[X12], n[Ascii]))
            {
                return Edifact;
            }

            if (n[Text] + 1 < Min(n[Base256], n[C40], n[Edifact], n[X12], n[Ascii]))
            {
                return Text;
            }

            if (n[X12] + 1 < Min(n[Base256], n[C40], n[Edifact], n[Text], n[Ascii]))
            {
                return X12;
            }

            if (n[C40] + 1 < Min(n[Ascii], n[Base256], n[Edifact], n[Text]))
            {
                if (n[C40] < n[X12])
                {
                    return C40;
                }

                if (n[C40] == n[X12])
                {
                    // Prefer X12 where an X12-only terminator or separator follows.
                    for (var p = start + processed + 1; p < input.Length; p++)
                    {
                        var t = input[p];
                        if (t is 13 or '*' or '>')
                        {
                            return X12;
                        }

                        if (!IsNativeX12(t))
                        {
                            break;
                        }
                    }

                    return C40;
                }
            }
        }
    }

    private static int[] Ceilings(double[] counts)
    {
        var result = new int[counts.Length];
        for (var i = 0; i < counts.Length; i++)
        {
            // Rounded first so 3 x (2/3) counts as 2, not just over it.
            result[i] = (int)Math.Ceiling(Math.Round(counts[i], 9));
        }

        return result;
    }

    private static int Min(params int[] values) => values.Min();

    private static bool CanEncode(int mode, int c) => mode switch
    {
        X12 => IsNativeX12(c),
        Edifact => IsNativeEdifact(c),
        Base256 => c != Fnc1,
        _ => true,
    };

    private static bool IsDigit(int c) => c is >= '0' and <= '9';

    private static bool IsNativeC40(int c) => c == ' ' || IsDigit(c) || c is >= 'A' and <= 'Z';

    private static bool IsNativeText(int c) => c == ' ' || IsDigit(c) || c is >= 'a' and <= 'z';

    private static bool IsNativeX12(int c) => c is 13 or '*' or '>' || IsNativeC40(c);

    private static bool IsNativeEdifact(int c) => c is >= 32 and <= 94;

    private static int ToIndex(DataMatrixEncodingMode mode) => mode switch
    {
        DataMatrixEncodingMode.C40 => C40,
        DataMatrixEncodingMode.Text => Text,
        DataMatrixEncodingMode.X12 => X12,
        DataMatrixEncodingMode.Edifact => Edifact,
        DataMatrixEncodingMode.Base256 => Base256,
        _ => Ascii,
    };

    private static DataMatrixEncodingMode ToMode(int index) => index switch
    {
        C40 => DataMatrixEncodingMode.C40,
        Text => DataMatrixEncodingMode.Text,
        X12 => DataMatrixEncodingMode.X12,
        Edifact => DataMatrixEncodingMode.Edifact,
        Base256 => DataMatrixEncodingMode.Base256,
        _ => DataMatrixEncodingMode.Ascii,
    };
}
