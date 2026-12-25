using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;

namespace McpServers.Desktop.Core.Services;

public sealed record AppSession(UIA3Automation Automation, int ProcessId, Window MainWindow, string Title)
{
    public IReadOnlyList<AutomationElement> GetWindows()
    {
        var mainHandle = MainWindow.Properties.NativeWindowHandle.ValueOrDefault;
        var windows = new List<AutomationElement>();

        foreach (var topLevel in Automation.GetDesktop().FindAllChildren(cf => cf.ByProcessId(ProcessId)))
        {
            if (topLevel.Properties.NativeWindowHandle.ValueOrDefault != mainHandle)
            {
                AddWithChildWindows(topLevel, windows);
            }
        }

        AddWithChildWindows(MainWindow, windows);
        return windows;
    }

    public bool Owns(AutomationElement element)
    {
        for (var current = element; current is not null; current = current.Parent)
        {
            var handle = current.Properties.NativeWindowHandle.ValueOrDefault;
            if (handle != IntPtr.Zero)
            {
                return NativeMethods.BelongsToProcess(handle, ProcessId);
            }
        }

        return false;
    }

    private void AddWithChildWindows(AutomationElement window, List<AutomationElement> windows)
    {
        foreach (var child in window.FindAllChildren(cf => cf.ByControlType(ControlType.Window)))
        {
            if (Owns(child))
            {
                AddWithChildWindows(child, windows);
            }
        }

        windows.Add(window);
    }
}
