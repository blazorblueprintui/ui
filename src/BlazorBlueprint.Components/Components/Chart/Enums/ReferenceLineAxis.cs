namespace BlazorBlueprint.Components;

/// <summary>
/// Which axis a <see cref="BbReferenceLine"/> marks a position on.
/// </summary>
public enum ReferenceLineAxis
{
    /// <summary>
    /// A value, such as a target. Level on a vertical chart, upright on a horizontal bar chart.
    /// </summary>
    Value,

    /// <summary>
    /// A category, such as "today". Upright on a vertical chart, level on a horizontal bar chart.
    /// </summary>
    Category
}
