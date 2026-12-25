using System.Drawing;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;

namespace McpServers.Desktop.Core.Services;

internal static class SafeInput
{
    public static void EnsureForeground(AppSession session)
    {
        if (IsForeground(session))
        {
            return;
        }

        var main = session.MainWindow.Properties.NativeWindowHandle.Value;
        if (NativeMethods.IsIconic(main))
        {
            NativeMethods.ShowWindow(main, NativeMethods.Restore);
        }

        var target = NativeMethods.GetLastActivePopup(main);
        NativeMethods.SetForegroundWindow(target);
        if (WaitForForeground(session))
        {
            return;
        }

        session.Automation.FromHandle(target).Focus();
        if (!WaitForForeground(session))
        {
            throw new DesktopAutomationException(
                "Windows did not allow bringing the application to the foreground, so no input was sent. " +
                "Click on the application window once and retry.");
        }
    }

    public static void Click(AppSession session, AutomationElement element)
    {
        EnsureForeground(session);
        if (!element.TryGetClickablePoint(out var point))
        {
            var bounds = element.BoundingRectangle;
            point = new Point(bounds.X + (bounds.Width / 2), bounds.Y + (bounds.Height / 2));
        }

        if (!NativeMethods.BelongsToProcess(NativeMethods.WindowFromPoint(point), session.ProcessId))
        {
            throw new DesktopAutomationException(
                "The element is covered by another application's window or is outside the screen, so it was not clicked.");
        }

        Mouse.Click(point);
        Wait.UntilInputIsProcessed();
    }

    private static bool IsForeground(AppSession session) =>
        NativeMethods.BelongsToProcess(NativeMethods.GetForegroundWindow(), session.ProcessId);

    private static bool WaitForForeground(AppSession session) =>
        Retry.WhileFalse(() => IsForeground(session), TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(50)).Success;
}
