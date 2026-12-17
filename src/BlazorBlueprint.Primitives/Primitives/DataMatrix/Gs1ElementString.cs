using System.Globalization;
using System.Text;

namespace BlazorBlueprint.Primitives.DataMatrix;

/// <summary>
/// Converts GS1 data between the printed <c>(AI)value</c> notation and the element string a GS1
/// symbol carries, and checks the GS1 rules that do not change from year to year.
/// </summary>
/// <remarks>
/// <para>
/// An element string is the application identifiers (AIs) and their values run together. An element
/// whose length is predefined by its first two digits (GTIN, SSCC, dates, measures and so on)
/// needs nothing after it; every other element is followed by a separator, <see cref="Separator"/>,
/// unless it is last.
/// </para>
/// <para>
/// What is checked: the character set 82, the digit counts of the predefined-length elements,
/// real dates in AIs 11 to 17, and the check digit of an SSCC (00), a GTIN (01, 02) and a GLN
/// (410 to 417). What is not: whether an AI is assigned, and the exact format of each
/// variable-length value, which GS1 revises every year.
/// </para>
/// </remarks>
public static class Gs1ElementString
{
    /// <summary>The group separator, U+001D, that ends a variable-length element.</summary>
    public const char Separator = '\u001D';

    private const string CharacterSet82 = "!\"%&'()*+,-./0123456789:;<=>?ABCDEFGHIJKLMNOPQRSTUVWXYZ_abcdefghijklmnopqrstuvwxyz";

    // Total length, AI included, of the elements whose length is predefined by the first two digits.
    private static readonly Dictionary<string, int> PredefinedLengths = new(StringComparer.Ordinal)
    {
        ["00"] = 20, ["01"] = 16, ["02"] = 16, ["03"] = 16, ["04"] = 18,
        ["11"] = 8, ["12"] = 8, ["13"] = 8, ["14"] = 8, ["15"] = 8, ["16"] = 8, ["17"] = 8, ["18"] = 8, ["19"] = 8,
        ["20"] = 4,
        ["31"] = 10, ["32"] = 10, ["33"] = 10, ["34"] = 10, ["35"] = 10, ["36"] = 10,
        ["41"] = 16,
    };

    /// <summary>
    /// Converts printed GS1 notation, such as <c>(01)09501101530003(10)ABC123(21)XYZ</c>, into an
    /// element string with separators after the variable-length elements.
    /// </summary>
    /// <param name="value">The data in <c>(AI)value</c> notation.</param>
    /// <returns>The element string, without a leading FNC1.</returns>
    /// <exception cref="DataMatrixFormatException">The notation is malformed, or an element breaks a GS1 rule.</exception>
    public static string FromHumanReadable(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var elements = Parse(value);
        var builder = new StringBuilder(value.Length);
        for (var i = 0; i < elements.Count; i++)
        {
            var (ai, data) = elements[i];
            Check(ai, data);
            builder.Append(ai).Append(data);
            if (i < elements.Count - 1 && !PredefinedLengths.ContainsKey(ai[..2]))
            {
                builder.Append(Separator);
            }
        }

        return builder.ToString();
    }

    /// <summary>
    /// Checks an element string: the character set, and that it starts with an AI.
    /// </summary>
    /// <param name="elementString">The element string, with <see cref="Separator"/> between elements.</param>
    /// <exception cref="DataMatrixFormatException">The element string breaks a GS1 rule.</exception>
    /// <remarks>
    /// Without the AI dictionary an element string cannot be split back into its elements, so only
    /// the character set and the leading AI are checked. Use <see cref="FromHumanReadable"/> where
    /// the data is available in <c>(AI)value</c> form, which checks far more.
    /// </remarks>
    public static void Validate(string elementString)
    {
        ArgumentNullException.ThrowIfNull(elementString);

        if (elementString.Length < 3
            || !char.IsAsciiDigit(elementString[0])
            || !char.IsAsciiDigit(elementString[1])
            || elementString[^1] == Separator)
        {
            throw Syntax(elementString);
        }

        foreach (var c in elementString)
        {
            if (c != Separator && !CharacterSet82.Contains(c, StringComparison.Ordinal))
            {
                throw InvalidCharacter(c);
            }
        }
    }

    private static List<(string Ai, string Data)> Parse(string value)
    {
        var elements = new List<(string, string)>();
        var i = 0;
        if (!TryReadAi(value, 0, out var ai, out i))
        {
            throw Syntax(value);
        }

        while (true)
        {
            var start = i;
            var next = -1;
            string? nextAi = null;
            var after = 0;
            for (var j = i; j < value.Length; j++)
            {
                if (value[j] == '(' && TryReadAi(value, j, out var candidate, out var end))
                {
                    next = j;
                    nextAi = candidate;
                    after = end;
                    break;
                }
            }

            var data = value[start..(next < 0 ? value.Length : next)];
            if (data.Length == 0)
            {
                throw DataMatrixFormatException.ForValue($"AI ({ai}) has no value after it.", DataMatrixFormatError.Gs1MissingValue, ai);
            }

            elements.Add((ai, data));
            if (next < 0)
            {
                return elements;
            }

            ai = nextAi!;
            i = after;
        }
    }

    private static bool TryReadAi(string value, int start, out string ai, out int end)
    {
        ai = string.Empty;
        end = start;
        if (start >= value.Length || value[start] != '(')
        {
            return false;
        }

        var j = start + 1;
        while (j < value.Length && char.IsAsciiDigit(value[j]))
        {
            j++;
        }

        var digits = j - start - 1;
        if (digits is < 2 or > 4 || j >= value.Length || value[j] != ')')
        {
            return false;
        }

        ai = value[(start + 1)..j];
        end = j + 1;
        return true;
    }

    private static void Check(string ai, string data)
    {
        foreach (var c in data)
        {
            if (!CharacterSet82.Contains(c, StringComparison.Ordinal))
            {
                throw InvalidCharacter(c);
            }
        }

        if (!PredefinedLengths.TryGetValue(ai[..2], out var total))
        {
            return;
        }

        if (!data.All(char.IsAsciiDigit))
        {
            throw DataMatrixFormatException.ForValue($"AI ({ai}) holds digits only, and its value is \"{data}\".", DataMatrixFormatError.Gs1NotDigits, ai, data);
        }

        var expected = total - ai.Length;
        if (data.Length != expected)
        {
            throw DataMatrixFormatException.ForValue($"AI ({ai}) needs {expected} digits, and this value has {data.Length}.", DataMatrixFormatError.Gs1WrongLength,
                ai,
                expected,
                data.Length);
        }

        var prefix = ai[..2];
        if (ai is "00" or "01" or "02" || (prefix == "41" && ai.Length == 3))
        {
            var check = CheckDigit(data[..^1]);
            if (data[^1] - '0' != check)
            {
                throw DataMatrixFormatException.ForValue($"The check digit of AI ({ai}) is wrong: it ends in {data[^1]}, not {check}.", DataMatrixFormatError.Gs1WrongCheckDigit,
                    ai,
                    data[^1] - '0',
                    check);
            }
        }

        if (prefix is "11" or "12" or "13" or "14" or "15" or "16" or "17" && !IsDate(data))
        {
            throw DataMatrixFormatException.ForValue($"AI ({ai}) holds a date as YYMMDD, and {data} is not a real date.", DataMatrixFormatError.Gs1InvalidDate, ai, data);
        }
    }

    /// <summary>The GS1 mod-10 check digit: weights 3 and 1 alternating from the right.</summary>
    private static int CheckDigit(string digits)
    {
        var sum = 0;
        for (var i = 0; i < digits.Length; i++)
        {
            var weight = (digits.Length - i) % 2 == 1 ? 3 : 1;
            sum += (digits[i] - '0') * weight;
        }

        return (10 - (sum % 10)) % 10;
    }

    /// <summary>YYMMDD, where DD may be 00 for "no particular day".</summary>
    private static bool IsDate(string data)
    {
        var year = int.Parse(data[..2], CultureInfo.InvariantCulture);
        var month = int.Parse(data[2..4], CultureInfo.InvariantCulture);
        var day = int.Parse(data[4..], CultureInfo.InvariantCulture);
        if (month is < 1 or > 12)
        {
            return false;
        }

        // GS1 dates sit within about 50 years of today, so years 00 to 99 are 1951 to 2099 at the
        // most; a year divisible by four is a leap year everywhere in that range.
        return day == 0 || day <= DateTime.DaysInMonth(2000 + year, month);
    }

    private static DataMatrixFormatException Syntax(string value) =>
        DataMatrixFormatException.ForValue($"GS1 data is written as (AI) followed by its value, such as (01)09501101530003(10)ABC123. This value is \"{value}\".", DataMatrixFormatError.Gs1Syntax,
            value);

    private static DataMatrixFormatException InvalidCharacter(char c)
    {
        var shown = char.IsControl(c) ? $"U+{(int)c:X4}" : c.ToString();
        return DataMatrixFormatException.ForValue($"GS1 data allows letters, digits and ! \" % & ' ( ) * + , - . / : ; < = > ? _, and this value contains '{shown}'.", DataMatrixFormatError.Gs1InvalidCharacter,
            shown);
    }
}
