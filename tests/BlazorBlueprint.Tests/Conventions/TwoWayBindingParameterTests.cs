using System.Reflection;
using Microsoft.AspNetCore.Components;

namespace BlazorBlueprint.Tests.Conventions;

/// <summary>
/// A component that captures unmatched attributes and has an <c>XChanged</c> callback must also
/// have an <c>X</c> parameter.
/// <para>
/// <c>@bind-X</c> sets both <c>X</c> and <c>XChanged</c>. Without an <c>X</c> parameter the value
/// falls into the unmatched attributes and is rendered as an HTML attribute: the binding compiles,
/// flows outwards only, and ignores a value set from code without any error. That is how
/// <c>@bind-SelectedItems</c> on the data grid failed (#659).
/// </para>
/// </summary>
public class TwoWayBindingParameterTests
{
    /// <summary>
    /// Callbacks with the same defect that are not fixed yet. Do not add to this list.
    /// </summary>
    private static readonly string[] KnownOffenders =
    [
        "BlazorBlueprint.Components.BbCommandDialog.SearchQueryChanged",
        "BlazorBlueprint.Components.BbFormFieldMultiSelect`1.SearchQueryChanged",
        "BlazorBlueprint.Components.BbMultiSelect`1.SearchQueryChanged",
    ];

    [Fact]
    public void ChangedCallbacksOnAttributeCapturingComponentsHaveAValueParameter()
    {
        var offenders = new List<string>();

        foreach (var type in ComponentTypes())
        {
            var parameters = type
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.GetCustomAttribute<ParameterAttribute>() != null)
                .ToList();

            if (!parameters.Any(p => p.GetCustomAttribute<ParameterAttribute>()!.CaptureUnmatchedValues))
            {
                continue;
            }

            var names = parameters.Select(p => p.Name).ToHashSet(StringComparer.Ordinal);

            foreach (var callback in parameters.Where(IsChangedCallback))
            {
                var valueName = callback.Name[..^"Changed".Length];
                if (!names.Contains(valueName) && !KnownOffenders.Contains($"{type.FullName}.{callback.Name}"))
                {
                    offenders.Add($"{type.FullName}.{callback.Name} has no {valueName} parameter");
                }
            }
        }

        Assert.True(offenders.Count == 0,
            "@bind- on these compiles but only flows outwards:\n" + string.Join("\n", offenders.Order()));
    }

    private static bool IsChangedCallback(PropertyInfo property) =>
        property.Name.EndsWith("Changed", StringComparison.Ordinal)
        && !property.Name.StartsWith("On", StringComparison.Ordinal)
        && property.PropertyType.IsGenericType
        && property.PropertyType.GetGenericTypeDefinition() == typeof(EventCallback<>);

    private static IEnumerable<Type> ComponentTypes() =>
        new[]
            {
                typeof(BlazorBlueprint.Components.BbButton).Assembly,
                typeof(BlazorBlueprint.Primitives.DataGrid.DataGridState<>).Assembly
            }
            .SelectMany(a => a.GetExportedTypes())
            .Where(t => typeof(IComponent).IsAssignableFrom(t) && !t.IsAbstract);
}
