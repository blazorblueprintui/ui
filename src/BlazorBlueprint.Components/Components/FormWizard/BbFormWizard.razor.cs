using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorBlueprint.Components;

/// <summary>
/// A multi-step form wizard component that manages step navigation, progress indication,
/// and per-step validation. Compose with <see cref="BbWizardStep"/> children to define
/// each step in the wizard.
/// </summary>
/// <remarks>
/// <para>
/// The wizard supports both controlled (<c>@bind-CurrentStep</c>) and uncontrolled modes.
/// Place inside an <c>EditForm</c> to enable per-step validation via the
/// <see cref="BbWizardStep.FieldNames"/> parameter on each step.
/// </para>
/// <para>
/// Features:
/// - Horizontal and vertical step indicator layouts
/// - Per-step validation with EditContext integration
/// - Optional/skippable steps
/// - Built-in or custom navigation buttons
/// - Visual step states (pending, active, completed, invalid)
/// </para>
/// </remarks>
public partial class BbFormWizard : ComponentBase
{
    // --- Registration (instance-based deduplication) ---
    private readonly List<WizardStepInfo> steps = new();
    private readonly Dictionary<BbWizardStep, int> stepOwners = new();

    // --- State ---
    private int currentStep;
    private int lastRenderedStepCount = -1;
    private readonly HashSet<int> visitedSteps = new() { 0 };
    private readonly Dictionary<int, bool> stepValidationState = new();
    private readonly HashSet<int> skippedSteps = new();

    // --- Parameters ---

    /// <summary>
    /// The content to render inside the wizard. Should contain <see cref="BbWizardStep"/> components.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// The zero-based index of the current step. Supports two-way binding with <c>@bind-CurrentStep</c>.
    /// </summary>
    [Parameter]
    public int CurrentStep { get; set; }

    /// <summary>
    /// Event callback invoked when the current step changes.
    /// Use with <c>@bind-CurrentStep</c> for two-way binding.
    /// </summary>
    [Parameter]
    public EventCallback<int> CurrentStepChanged { get; set; }

    /// <summary>
    /// Event callback invoked when the user completes the wizard (clicks the final button on the last step).
    /// </summary>
    [Parameter]
    public EventCallback OnComplete { get; set; }

    /// <summary>
    /// Event callback invoked when the active step changes, receiving the new step index.
    /// Useful for analytics or side effects on navigation.
    /// </summary>
    [Parameter]
    public EventCallback<int> OnStepChanged { get; set; }

    /// <summary>
    /// The layout orientation of the step indicator.
    /// <c>Horizontal</c> (default) shows the indicator across the top.
    /// <c>Vertical</c> shows it along the left side.
    /// </summary>
    [Parameter]
    public WizardLayout Layout { get; set; } = WizardLayout.Horizontal;

    /// <summary>
    /// Whether to show the built-in Back/Next/Complete navigation buttons.
    /// Default is <c>true</c>. Set to <c>false</c> to hide them or use <see cref="NavigationTemplate"/>.
    /// </summary>
    [Parameter]
    public bool ShowNavigation { get; set; } = true;

    /// <summary>
    /// Optional custom navigation template that replaces the default Back/Next/Complete buttons.
    /// The wizard instance is accessible via the cascaded <c>BbFormWizard</c> parameter.
    /// </summary>
    [Parameter]
    public RenderFragment? NavigationTemplate { get; set; }

    /// <summary>
    /// Whether users can click on future (unvisited) steps in the step indicator to skip ahead.
    /// Default is <c>false</c> (users can only click visited steps).
    /// </summary>
    [Parameter]
    public bool AllowSkipAhead { get; set; }

    /// <summary>
    /// Whether completed steps retain their checked/visited state when navigating backwards.
    /// When <c>true</c> (default), steps keep their completed state.
    /// When <c>false</c>, navigating back clears the completed and visited state of all steps
    /// after the destination step.
    /// </summary>
    [Parameter]
    public bool RetainStepState { get; set; } = true;

    /// <summary>
    /// Additional CSS classes for the root wizard container.
    /// </summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Additional CSS classes for the step indicator nav element.
    /// </summary>
    [Parameter]
    public string? IndicatorClass { get; set; }

    /// <summary>
    /// Additional CSS classes for the step content area.
    /// </summary>
    [Parameter]
    public string? ContentClass { get; set; }

    /// <summary>
    /// Additional CSS classes for the navigation button area.
    /// </summary>
    [Parameter]
    public string? NavigationClass { get; set; }

    /// <summary>
    /// Custom label for the "Next" button. Default is "Next".
    /// </summary>
    [Parameter]
    public string? NextLabel { get; set; }

    /// <summary>
    /// Custom label for the "Back" button. Default is "Back".
    /// </summary>
    [Parameter]
    public string? BackLabel { get; set; }

    /// <summary>
    /// Custom label for the "Complete" button shown on the last step. Default is "Complete".
    /// </summary>
    [Parameter]
    public string? CompleteLabel { get; set; }

    /// <summary>
    /// Additional HTML attributes applied to the root element.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    [CascadingParameter]
    private EditContext? EditContext { get; set; }

    // --- Internal API (accessed by BbWizardStep via CascadingParameter) ---

    /// <summary>
    /// Gets the zero-based index of the currently active step.
    /// </summary>
    internal int ActiveStepIndex => currentStep;

    /// <summary>
    /// Gets the total number of registered steps.
    /// </summary>
    internal int StepCount => steps.Count;

    /// <summary>
    /// Gets whether the current step is the first enabled step.
    /// </summary>
    internal bool IsFirstStep => FindPreviousEnabledStep(currentStep) == -1;

    /// <summary>
    /// Gets whether the current step is the last enabled step.
    /// </summary>
    internal bool IsLastStep => FindNextEnabledStep(currentStep) == -1;

    /// <summary>
    /// Gets whether backward navigation is possible.
    /// </summary>
    internal bool CanGoBack => FindPreviousEnabledStep(currentStep) != -1;

    /// <summary>
    /// Gets whether forward navigation is possible.
    /// </summary>
    internal bool CanGoNext => FindNextEnabledStep(currentStep) != -1;

    // --- Step Registration ---

    /// <summary>
    /// Registers a step with the wizard and returns its index.
    /// Uses the component instance as a key to prevent duplicate entries
    /// when <c>OnParametersSet</c> fires multiple times per render cycle.
    /// </summary>
    internal int RegisterStep(BbWizardStep owner, WizardStepInfo info)
    {
        if (stepOwners.TryGetValue(owner, out var existingIdx))
        {
            steps[existingIdx] = info;
            return existingIdx;
        }

        var idx = steps.Count;
        steps.Add(info);
        stepOwners[owner] = idx;
        return idx;
    }

    /// <summary>
    /// Unregisters a step when its component is disposed.
    /// Rebuilds indices so the step list stays contiguous.
    /// </summary>
    internal void UnregisterStep(BbWizardStep owner)
    {
        if (!stepOwners.TryGetValue(owner, out var removedIdx))
        {
            return;
        }

        steps.RemoveAt(removedIdx);
        stepOwners.Remove(owner);

        // Rebuild indices for steps after the removed one
        foreach (var kvp in stepOwners)
        {
            if (kvp.Value > removedIdx)
            {
                stepOwners[kvp.Key] = kvp.Value - 1;
            }
        }

        // Clean up state that referenced the removed index
        stepValidationState.Remove(removedIdx);
        skippedSteps.Remove(removedIdx);
        visitedSteps.Remove(removedIdx);

        // Shift state entries above the removed index down by one
        ShiftStateAfterRemoval(removedIdx);

        // Clamp current step if it's now out of range
        if (steps.Count > 0 && currentStep >= steps.Count)
        {
            currentStep = steps.Count - 1;
        }
    }

    private void ShiftStateAfterRemoval(int removedIdx)
    {
        var newValidation = new Dictionary<int, bool>();
        foreach (var kvp in stepValidationState)
        {
            newValidation[kvp.Key > removedIdx ? kvp.Key - 1 : kvp.Key] = kvp.Value;
        }
        stepValidationState.Clear();
        foreach (var kvp in newValidation)
        {
            stepValidationState[kvp.Key] = kvp.Value;
        }

        var newSkipped = new HashSet<int>();
        foreach (var idx in skippedSteps)
        {
            newSkipped.Add(idx > removedIdx ? idx - 1 : idx);
        }
        skippedSteps.Clear();
        foreach (var idx in newSkipped)
        {
            skippedSteps.Add(idx);
        }

        var newVisited = new HashSet<int>();
        foreach (var idx in visitedSteps)
        {
            newVisited.Add(idx > removedIdx ? idx - 1 : idx);
        }
        visitedSteps.Clear();
        foreach (var idx in newVisited)
        {
            visitedSteps.Add(idx);
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        // Sync controlled state
        if (CurrentStepChanged.HasDelegate && CurrentStep != currentStep)
        {
            currentStep = steps.Count > 0
                ? Math.Clamp(CurrentStep, 0, steps.Count - 1)
                : 0;
            visitedSteps.Add(currentStep);
        }
    }

    /// <inheritdoc />
    protected override void OnAfterRender(bool firstRender)
    {
        // Re-render if step count changed so the indicator reflects current steps
        if (steps.Count != lastRenderedStepCount)
        {
            lastRenderedStepCount = steps.Count;
            StateHasChanged();
        }
    }

    // --- Navigation ---

    /// <summary>
    /// Navigates to the next step after validating the current step.
    /// </summary>
    internal async Task GoToNextAsync()
    {
        if (!CanGoNext)
        {
            return;
        }

        if (!ValidateCurrentStep())
        {
            StateHasChanged();
            return;
        }

        stepValidationState[currentStep] = true;

        var nextIndex = FindNextEnabledStep(currentStep);
        if (nextIndex >= 0)
        {
            await SetCurrentStepAsync(nextIndex);
        }
    }

    /// <summary>
    /// Navigates to the previous step without validation.
    /// </summary>
    internal async Task GoToBackAsync()
    {
        if (!CanGoBack)
        {
            return;
        }

        var prevIndex = FindPreviousEnabledStep(currentStep);
        if (prevIndex >= 0)
        {
            await SetCurrentStepAsync(prevIndex);
        }
    }

    /// <summary>
    /// Navigates directly to a specific step by index.
    /// Only allowed if the step has been visited or <see cref="AllowSkipAhead"/> is true.
    /// </summary>
    internal async Task GoToStepAsync(int index)
    {
        if (index < 0 || index >= steps.Count || index == currentStep)
        {
            return;
        }

        if (steps[index].Disabled)
        {
            return;
        }

        if (!AllowSkipAhead && !visitedSteps.Contains(index))
        {
            return;
        }

        await SetCurrentStepAsync(index);
    }

    /// <summary>
    /// Skips the current step (only valid for optional steps) and navigates forward.
    /// </summary>
    internal async Task SkipCurrentStepAsync()
    {
        if (!CanGoNext)
        {
            return;
        }

        if (currentStep < steps.Count && steps[currentStep].IsOptional)
        {
            skippedSteps.Add(currentStep);
            stepValidationState.Remove(currentStep);
            var nextIndex = FindNextEnabledStep(currentStep);
            if (nextIndex >= 0)
            {
                await SetCurrentStepAsync(nextIndex);
            }
        }
    }

    /// <summary>
    /// Completes the wizard. Validates the current step and invokes <see cref="OnComplete"/>.
    /// </summary>
    internal async Task CompleteAsync()
    {
        if (!ValidateCurrentStep())
        {
            StateHasChanged();
            return;
        }

        stepValidationState[currentStep] = true;

        if (OnComplete.HasDelegate)
        {
            await OnComplete.InvokeAsync();
        }
    }

    // --- Validation ---

    private bool ValidateCurrentStep()
    {
        if (currentStep >= steps.Count)
        {
            return true;
        }

        var step = steps[currentStep];

        // Check EditContext-based field validation (per-step only)
        if (step.FieldNames is { Length: > 0 } && EditContext is not null)
        {
            var hasErrors = false;

            foreach (var fieldName in step.FieldNames)
            {
                var fieldIdentifier = new FieldIdentifier(EditContext.Model, fieldName);
                EditContext.NotifyFieldChanged(fieldIdentifier);

                if (EditContext.GetValidationMessages(fieldIdentifier).Any())
                {
                    hasErrors = true;
                }
            }

            if (hasErrors)
            {
                stepValidationState[currentStep] = false;
                return false;
            }
        }

        // Check custom validator
        if (step.Validator is not null && !step.Validator())
        {
            stepValidationState[currentStep] = false;
            return false;
        }

        return true;
    }

    // --- Step State ---

    /// <summary>
    /// Gets the visual state of a step at the given index.
    /// </summary>
    internal WizardStepState GetStepState(int index)
    {
        if (index == currentStep)
        {
            return WizardStepState.Active;
        }

        if (steps.Count > index && steps[index].Disabled)
        {
            return WizardStepState.Pending;
        }

        if (skippedSteps.Contains(index))
        {
            return WizardStepState.Skipped;
        }

        if (stepValidationState.TryGetValue(index, out var isValid))
        {
            return isValid ? WizardStepState.Completed : WizardStepState.Invalid;
        }

        return WizardStepState.Pending;
    }

    /// <summary>
    /// Returns whether a step indicator can be clicked to navigate.
    /// </summary>
    internal bool CanNavigateToStep(int index)
    {
        if (index == currentStep)
        {
            return false;
        }

        if (index < 0 || index >= steps.Count)
        {
            return false;
        }

        if (steps[index].Disabled)
        {
            return false;
        }

        return AllowSkipAhead || visitedSteps.Contains(index);
    }

    // --- Helpers ---

    private async Task SetCurrentStepAsync(int index)
    {
        if (!RetainStepState && index < currentStep)
        {
            ClearForwardStepState(index);
        }

        currentStep = index;
        visitedSteps.Add(index);

        if (CurrentStepChanged.HasDelegate)
        {
            await CurrentStepChanged.InvokeAsync(currentStep);
        }

        if (OnStepChanged.HasDelegate)
        {
            await OnStepChanged.InvokeAsync(currentStep);
        }

        StateHasChanged();
    }

    private void ClearForwardStepState(int fromIndex)
    {
        for (var i = fromIndex + 1; i < steps.Count; i++)
        {
            visitedSteps.Remove(i);
            stepValidationState.Remove(i);
            skippedSteps.Remove(i);
            ResetStepModelFields(steps[i]);
        }
    }

    private void ResetStepModelFields(WizardStepInfo step)
    {
        if (EditContext is null || step.FieldNames is not { Length: > 0 })
        {
            return;
        }

        var model = EditContext.Model;
        var modelType = model.GetType();

        foreach (var fieldName in step.FieldNames)
        {
            var property = modelType.GetProperty(fieldName, BindingFlags.Public | BindingFlags.Instance);
            if (property is { CanWrite: true })
            {
                var defaultValue = property.PropertyType.IsValueType
                    ? Activator.CreateInstance(property.PropertyType)
                    : null;
                property.SetValue(model, defaultValue);
            }
        }
    }

    private int FindNextEnabledStep(int fromIndex)
    {
        for (var i = fromIndex + 1; i < steps.Count; i++)
        {
            if (!steps[i].Disabled)
            {
                return i;
            }
        }
        return -1;
    }

    private int FindPreviousEnabledStep(int fromIndex)
    {
        for (var i = fromIndex - 1; i >= 0; i--)
        {
            if (!steps[i].Disabled)
            {
                return i;
            }
        }
        return -1;
    }

    // --- CSS ---

    private string CssClass => ClassNames.cn(
        Layout == WizardLayout.Vertical ? "bb:flex bb:gap-8" : "bb:flex bb:flex-col",
        Class
    );

    private string IndicatorCssClass => ClassNames.cn(
        Layout == WizardLayout.Horizontal
            ? "bb:flex bb:items-start bb:w-full"
            : "bb:flex bb:flex-col bb:shrink-0",
        IndicatorClass
    );

    private string ContentWrapperCssClass => ClassNames.cn(
        Layout == WizardLayout.Vertical ? "bb:flex-1 bb:min-w-0 bb:flex bb:flex-col" : null
    );

    private string ContentCssClass => ClassNames.cn(
        Layout == WizardLayout.Horizontal ? "bb:mt-6" : "bb:flex-1",
        ContentClass
    );

    private string NavigationCssClass => ClassNames.cn(
        "bb:flex bb:items-center bb:justify-between bb:pt-6 bb:pb-2",
        NavigationClass
    );

    private static string GetStepCircleClass(WizardStepState state) => ClassNames.cn(
        "bb:flex bb:h-8 bb:w-8 bb:shrink-0 bb:items-center bb:justify-center bb:rounded-full bb:border-2 bb:text-sm bb:font-medium bb:transition-colors",
        state switch
        {
            WizardStepState.Active => "bb-selected bb:border-primary bb:bg-primary bb:text-primary-foreground",
            WizardStepState.Completed => "bb-selected bb:border-primary bb:bg-primary bb:text-primary-foreground",
            WizardStepState.Invalid => "bb:border-destructive bb:bg-destructive bb:text-destructive-foreground",
            WizardStepState.Skipped => "bb:border-muted-foreground/50 bb:text-muted-foreground",
            _ => "bb:border-muted-foreground/25 bb:text-muted-foreground"
        }
    );

    private string GetStepButtonClass(int index) => ClassNames.cn(
        "bb:flex bb:group bb:cursor-default",
        // #459: rounded so the ring follows the step marker rather than boxing the label too.
        "bb:rounded-md bb:focus-visible:outline-none bb:focus-visible:ring-2 bb:focus-visible:ring-ring bb:focus-visible:ring-offset-2",
        Layout == WizardLayout.Vertical
            ? "bb:flex-row bb:items-center bb:gap-2"
            : "bb:flex-col bb:items-center bb:shrink-0 bb:gap-2",
        CanNavigateToStep(index) ? "bb:cursor-pointer" : null
    );

    private static string GetStepTitleClass(WizardStepState state) => ClassNames.cn(
        "bb:text-sm bb:font-medium bb:transition-colors bb:whitespace-nowrap",
        state == WizardStepState.Active ? "bb:text-foreground" : "bb:text-muted-foreground"
    );

    private static string GetConnectorClass(WizardStepState state, WizardLayout layout)
    {
        if (layout == WizardLayout.Horizontal)
        {
            return ClassNames.cn(
                "bb:flex-1 bb:mx-2 bb:mt-4 bb:transition-colors",
                state == WizardStepState.Completed ? "bb:h-0.5 bb:bg-primary bb:forced-colors:bg-[Highlight]!" : "bb:h-0.5 bb:bg-border bb:forced-colors:bg-[CanvasText]!"
            );
        }

        return ClassNames.cn(
            "bb:transition-colors bb:ms-[15px]",
            state == WizardStepState.Completed ? "bb:w-0.5 bb:h-8 bb:bg-primary bb:forced-colors:bg-[Highlight]!" : "bb:w-0.5 bb:h-8 bb:bg-border bb:forced-colors:bg-[CanvasText]!"
        );
    }
}
