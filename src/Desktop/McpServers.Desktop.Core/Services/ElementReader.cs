using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using McpServers.Desktop.Core.Models;

namespace McpServers.Desktop.Core.Services;

internal static class ElementReader
{
    private const int MaxTextLength = 200;

    public static ControlType TypeOf(AutomationElement element) => element.Properties.ControlType.ValueOrDefault;

    public static string NameOf(AutomationElement element) => element.Properties.Name.ValueOrDefault ?? string.Empty;

    public static bool IsOffscreen(AutomationElement element) => element.Properties.IsOffscreen.ValueOrDefault;

    public static bool IsEnabled(AutomationElement element) => element.Properties.IsEnabled.ValueOrDefault;

    public static bool IsPassword(AutomationElement element) => element.Properties.IsPassword.ValueOrDefault;

    public static UiElement Describe(AutomationElement element) => new(
        TypeOf(element).ToString(),
        NullIfEmpty(element.Properties.AutomationId.ValueOrDefault),
        NullIfEmpty(Truncate(NameOf(element))),
        IsEnabled(element),
        ValueOf(element),
        IsOffscreen(element) ? true : null);

    public static string? ValueOf(AutomationElement element)
    {
        if (IsPassword(element))
        {
            return "***";
        }

        if (element.Patterns.Toggle.PatternOrDefault is { } toggle)
        {
            return toggle.ToggleState.ValueOrDefault.ToString();
        }

        if (TypeOf(element) is ControlType.RadioButton or ControlType.TabItem
            && element.Patterns.SelectionItem.PatternOrDefault is { } selectionItem)
        {
            return selectionItem.IsSelected.ValueOrDefault ? "Selected" : "NotSelected";
        }

        if (element.Patterns.Value.PatternOrDefault is { } value)
        {
            return Truncate(value.Value.ValueOrDefault);
        }

        if (TypeOf(element) is ControlType.ComboBox or ControlType.List
            && element.Patterns.Selection.PatternOrDefault is { } selection)
        {
            return Truncate(string.Join(", ", (selection.Selection.ValueOrDefault ?? []).Select(NameOf)));
        }

        return TypeOf(element) is ControlType.Edit or ControlType.Document && element.Patterns.Text.PatternOrDefault is { } text
            ? Truncate(text.DocumentRange.GetText(MaxTextLength + 1))
            : null;
    }

    public static string? Truncate(string? text) =>
        text is { Length: > MaxTextLength } ? string.Concat(text.AsSpan(0, MaxTextLength), "…") : text;

    private static string? NullIfEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text;
}
