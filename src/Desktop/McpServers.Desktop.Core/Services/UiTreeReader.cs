using System.Runtime.InteropServices;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Exceptions;
using McpServers.Desktop.Core.Models;

namespace McpServers.Desktop.Core.Services;

internal static class UiTreeReader
{
    private const int MaxVisitedNodes = 5000;

    private static readonly HashSet<ControlType> IncludedTypes =
    [
        ControlType.Button, ControlType.Edit, ControlType.ComboBox, ControlType.CheckBox, ControlType.RadioButton,
        ControlType.TabItem, ControlType.MenuItem, ControlType.DataGrid, ControlType.Table, ControlType.Text,
    ];

    private static readonly HashSet<ControlType> LeafTypes =
    [
        ControlType.Button, ControlType.Edit, ControlType.ComboBox, ControlType.CheckBox, ControlType.RadioButton,
        ControlType.DataGrid, ControlType.Table, ControlType.Text,
    ];

    public static UiTree Read(AppSession session, string? filterControlType, int maxElements)
    {
        ControlType? filter = null;
        if (!string.IsNullOrWhiteSpace(filterControlType))
        {
            filter = Enum.TryParse<ControlType>(filterControlType, ignoreCase: true, out var parsed) && IncludedTypes.Contains(parsed)
                ? parsed
                : throw new DesktopAutomationException(
                    $"Unsupported control type '{filterControlType}'. Use one of: {string.Join(", ", IncludedTypes)}.");
        }

        var windows = new List<UiWindow>();
        var visited = new HashSet<string>();
        var count = 0;
        var truncated = false;

        foreach (var window in session.GetWindows())
        {
            var elements = new List<UiElement>();
            Visit(window, null, elements);
            if (elements.Count > 0)
            {
                windows.Add(new UiWindow(ElementReader.NameOf(window), elements));
            }
        }

        return new UiTree(session.Title, count, truncated, windows);

        void Visit(AutomationElement element, string? parentName, List<UiElement> elements)
        {
            if (truncated)
            {
                return;
            }

            try
            {
                var runtimeId = element.Properties.RuntimeId.ValueOrDefault;
                if (runtimeId is not null && !visited.Add(string.Join('.', runtimeId)))
                {
                    return;
                }

                if (visited.Count > MaxVisitedNodes)
                {
                    truncated = true;
                    return;
                }

                var type = ElementReader.TypeOf(element);
                var handle = element.Properties.NativeWindowHandle.ValueOrDefault;
                if (type is ControlType.TitleBar or ControlType.ScrollBar
                    || (handle != IntPtr.Zero && !NativeMethods.BelongsToProcess(handle, session.ProcessId)))
                {
                    return;
                }

                if (IncludedTypes.Contains(type) && (filter is null || type == filter))
                {
                    var info = ElementReader.Describe(element);
                    var isNoise = type == ControlType.Text
                        && string.IsNullOrEmpty(info.Value)
                        && (info.Name is null || info.Name == parentName);
                    if (!isNoise)
                    {
                        if (count == maxElements)
                        {
                            truncated = true;
                            return;
                        }

                        elements.Add(info);
                        count++;
                    }
                }

                if (!LeafTypes.Contains(type))
                {
                    var name = ElementReader.NameOf(element);
                    foreach (var child in element.FindAllChildren())
                    {
                        Visit(child, name, elements);
                    }
                }
            }
            catch (Exception exception) when (exception is COMException or ElementNotAvailableException)
            {
            }
        }
    }
}
