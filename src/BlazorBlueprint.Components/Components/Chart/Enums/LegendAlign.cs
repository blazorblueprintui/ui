namespace BlazorBlueprint.Components;

/// <summary>
/// Where a legend at the top or bottom of a chart sits along that edge.
/// </summary>
/// <remarks>
/// Start and End follow the text direction: in a right-to-left layout Start is the right edge.
/// </remarks>
public enum LegendAlign
{
    /// <summary>
    /// Along the start edge, in line with a card's title.
    /// </summary>
    Start,

    /// <summary>
    /// Centred. The default.
    /// </summary>
    Center,

    /// <summary>
    /// Along the end edge.
    /// </summary>
    End
}
