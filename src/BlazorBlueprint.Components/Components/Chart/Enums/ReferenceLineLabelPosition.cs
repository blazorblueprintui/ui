namespace BlazorBlueprint.Components;

/// <summary>
/// Where a <see cref="BbReferenceLine"/>'s label sits along the line.
/// </summary>
public enum ReferenceLineLabelPosition
{
    /// <summary>
    /// At the start of the line, by the axis.
    /// </summary>
    Start,

    /// <summary>
    /// In the middle of the line.
    /// </summary>
    Middle,

    /// <summary>
    /// At the end of the line. The default.
    /// </summary>
    End
}
