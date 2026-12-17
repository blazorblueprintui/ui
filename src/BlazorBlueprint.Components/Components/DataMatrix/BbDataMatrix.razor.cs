using System.Globalization;
using System.Net;
using System.Text;
using BlazorBlueprint.Primitives.DataMatrix;
using Microsoft.AspNetCore.Components;

namespace BlazorBlueprint.Components;

/// <summary>
/// A Data Matrix ECC 200 symbol drawn as SVG.
/// </summary>
/// <remarks>
/// <para>
/// Data Matrix is the 2D symbol for small part marking, healthcare and pharmaceutical packaging
/// (GS1 DataMatrix), electronics and logistics labels: places where the scanner or the standard
/// expects it rather than a QR code. The encoding happens in C# through
/// <see cref="DataMatrixEncoder"/>, so the symbol is part of the rendered markup and prints, scales
/// and copies like any other vector.
/// </para>
/// <para>
/// The default colours are dark on white rather than the theme's own, and they stay that way in a
/// dark theme, because a scanner expects a dark symbol on a light field.
/// </para>
/// <para>
/// A value that cannot be encoded (too long, too long for a fixed size, or GS1 data that breaks a
/// rule) renders an alert that says what is wrong, rather than throwing, which on Blazor Server
/// would take the circuit down.
/// </para>
/// </remarks>
public partial class BbDataMatrix : ComponentBase
{
    private const int MinQuietZone = 0;
    private const int MaxQuietZone = 16;

    /// <summary>The longest value that still reads well as part of the accessible name.</summary>
    private const int AriaLabelValueLimit = 60;

    /// <summary>Pixels per module for the SVG's own width and height, the size a saved file opens at.</summary>
    private const int StandaloneModulePixels = 8;

    private string? svg;
    private string? encodeError;
    private DataMatrixSymbol? symbol;

    /// <summary>
    /// Gets or sets the text to encode. Nothing renders while this is empty.
    /// </summary>
    /// <remarks>
    /// Latin-1 text is encoded as it is. Text beyond Latin-1 is encoded as UTF-8 behind ECI 26,
    /// which most readers honour. With <see cref="IsGs1"/> on, this is GS1 data; see there.
    /// </remarks>
    [Parameter]
    public string? Value { get; set; }

    /// <summary>
    /// Gets or sets how the text is packed into codewords.
    /// </summary>
    /// <remarks>
    /// Leave this on <see cref="DataMatrixEncodingMode.Auto"/>, which mixes modes to keep the
    /// symbol small. Force one only where a specification asks for it; a character the forced
    /// mode cannot hold shows an error.
    /// </remarks>
    [Parameter]
    public DataMatrixEncodingMode EncodingMode { get; set; } = DataMatrixEncodingMode.Auto;

    /// <summary>
    /// Gets or sets which family of sizes the symbol may use.
    /// </summary>
    /// <remarks>
    /// <see cref="DataMatrixSymbolShape.Auto"/> picks the smallest square. Choose
    /// <see cref="DataMatrixSymbolShape.Rectangle"/> for a strip, and
    /// <see cref="DataMatrixSymbolShape.RectangleExtended"/> to add the DMRE sizes, which not every
    /// scanner reads. Ignored when <see cref="SymbolSize"/> is set.
    /// </remarks>
    [Parameter]
    public DataMatrixSymbolShape Shape { get; set; } = DataMatrixSymbolShape.Auto;

    /// <summary>
    /// Gets or sets a fixed symbol size, such as <see cref="DataMatrixSymbolSize.Square16"/>.
    /// </summary>
    /// <remarks>
    /// Fix the size to keep a run of labels identical, or to fit a strip of known height. It
    /// overrides <see cref="Shape"/>. A value that does not fit shows an error rather than growing.
    /// </remarks>
    [Parameter]
    public DataMatrixSymbolSize SymbolSize { get; set; } = DataMatrixSymbolSize.Auto;

    /// <summary>
    /// Gets or sets whether this is GS1 DataMatrix.
    /// </summary>
    /// <remarks>
    /// The symbol then starts with FNC1. <see cref="Value"/> can be the printed notation, such as
    /// <c>(01)09501101530003(17)261231(10)ABC123</c>, or an element string with U+001D between
    /// elements. Printed notation is checked against the GS1 rules that do not change: the
    /// character set, fixed lengths, real dates and the check digit of an SSCC, GTIN or GLN.
    /// </remarks>
    [Parameter]
    public bool IsGs1 { get; set; }

    /// <summary>
    /// Gets or sets the rendered width as a CSS length. The height follows the symbol's shape.
    /// </summary>
    [Parameter]
    public string Size { get; set; } = "12rem";

    /// <summary>
    /// Gets or sets the colour of the dark modules as a CSS colour.
    /// </summary>
    [Parameter]
    public string Foreground { get; set; } = "#18181b";

    /// <summary>
    /// Gets or sets the colour behind the symbol as a CSS colour, including the quiet zone.
    /// </summary>
    [Parameter]
    public string Background { get; set; } = "#ffffff";

    /// <summary>
    /// Gets or sets the width of the light margin around the symbol, in modules, 0 to 16.
    /// </summary>
    /// <remarks>
    /// One module is the specified minimum and the default. Widen it where the symbol sits close
    /// to other print.
    /// </remarks>
    [Parameter]
    public int QuietZone { get; set; } = 1;

    /// <summary>
    /// Gets or sets whether the value is also written as text under the symbol.
    /// </summary>
    [Parameter]
    public bool ShowValue { get; set; }

    /// <summary>
    /// Gets or sets a label shown above the symbol.
    /// </summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>
    /// Gets or sets the accessible name of the symbol.
    /// </summary>
    /// <remarks>
    /// Defaults to the value where it is short enough to read aloud usefully, and to a plain
    /// "Data Matrix code" where it is not.
    /// </remarks>
    [Parameter]
    public string? AriaLabel { get; set; }

    /// <summary>
    /// Gets or sets the callback invoked whenever the encoded symbol changes.
    /// </summary>
    /// <remarks>
    /// Carries the new symbol, or <see langword="null"/> where the value is empty or cannot be
    /// encoded. Use this rather than <see cref="Symbol"/> to show the size or modes in markup.
    /// </remarks>
    [Parameter]
    public EventCallback<DataMatrixSymbol?> OnEncoded { get; set; }

    /// <summary>
    /// Gets or sets additional CSS classes for the root element.
    /// </summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Gets or sets additional attributes splatted onto the root element.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    /// <summary>
    /// Gets the encoded symbol, or <see langword="null"/> while the value is empty or cannot be encoded.
    /// </summary>
    /// <remarks>
    /// Read this from an event handler or from <c>OnAfterRender</c>, where it is current. Reading it
    /// from a parent's markup gives the previous symbol; use <see cref="OnEncoded"/> there.
    /// </remarks>
    public DataMatrixSymbol? Symbol => symbol;

    private string RootClass => ClassNames.cn("bb:inline-flex bb:flex-col bb:items-center", Class);

    private int EffectiveQuietZone => Math.Clamp(QuietZone, MinQuietZone, MaxQuietZone);

    private string? DisplayValue => Value?.Replace(Gs1ElementString.Separator.ToString(), " ", StringComparison.Ordinal);

    private string EffectiveAriaLabel =>
        AriaLabel
        ?? (DisplayValue is not null && DisplayValue.Length <= AriaLabelValueLimit
            ? Localizer["DataMatrix.AriaLabelWithValue", DisplayValue]
            : Localizer["DataMatrix.AriaLabel"]);

    /// <summary>
    /// Returns the rendered SVG markup, or <see langword="null"/> while nothing is drawn.
    /// </summary>
    /// <returns>The SVG document, ready to write to a file, print, or hand to a download.</returns>
    public string? GetSvg() => svg;

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        var previous = svg;

        svg = null;
        encodeError = null;
        symbol = null;

        if (!string.IsNullOrEmpty(Value))
        {
            try
            {
                symbol = DataMatrixEncoder.Encode(Value, EncodingMode, Shape, IsGs1, SymbolSize);
                svg = BuildSvg(symbol);
            }
            catch (ArgumentException error)
            {
                // A value the symbol cannot carry is a content problem, not a bug. Say what is
                // wrong in the markup, through the localizer so it can be translated.
                encodeError = error is DataMatrixFormatException { Error: not DataMatrixFormatError.Unspecified } format
                    ? Localizer[$"DataMatrix.{format.Error}", [.. format.Arguments]]
                    : error.Message;
            }
        }

        if (OnEncoded.HasDelegate && !string.Equals(previous, svg, StringComparison.Ordinal))
        {
            await OnEncoded.InvokeAsync(symbol);
        }
    }

    private string BuildSvg(DataMatrixSymbol code)
    {
        var quiet = EffectiveQuietZone;
        var width = code.Columns + (quiet * 2);
        var height = code.Rows + (quiet * 2);
        var builder = new StringBuilder(1024);

        // Unitless width and height give a saved file an intrinsic size; the style sets the size on
        // the page, where a CSS length is valid and wins over the attributes.
        builder.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {width} {height}\"");
        builder.Append(CultureInfo.InvariantCulture, $" width=\"{width * StandaloneModulePixels}\" height=\"{height * StandaloneModulePixels}\" role=\"img\"");
        builder.Append(CultureInfo.InvariantCulture, $" aria-label=\"{WebUtility.HtmlEncode(EffectiveAriaLabel)}\"");
        builder.Append(CultureInfo.InvariantCulture, $" style=\"width:{WebUtility.HtmlEncode(Size)};height:auto;max-width:100%\">");
        builder.Append(CultureInfo.InvariantCulture, $"<rect width=\"{width}\" height=\"{height}\" fill=\"{WebUtility.HtmlEncode(Background)}\"/>");
        builder.Append(CultureInfo.InvariantCulture, $"<path fill=\"{WebUtility.HtmlEncode(Foreground)}\" shape-rendering=\"crispEdges\" d=\"");

        // Merged horizontal runs keep the node count down on a large symbol.
        for (var y = 0; y < code.Rows; y++)
        {
            var x = 0;
            while (x < code.Columns)
            {
                if (!code[x, y])
                {
                    x++;
                    continue;
                }

                var run = 0;
                while (x + run < code.Columns && code[x + run, y])
                {
                    run++;
                }

                builder.Append(CultureInfo.InvariantCulture, $"M{x + quiet} {y + quiet}h{run}v1h-{run}z");
                x += run;
            }
        }

        builder.Append("\"/></svg>");
        return builder.ToString();
    }
}
