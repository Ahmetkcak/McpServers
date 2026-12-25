using System.Drawing;
using System.Runtime.InteropServices;

namespace McpServers.Desktop.Core.Services;

internal static class NativeMethods
{
    public const int Restore = 9;

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll")]
    public static extern IntPtr GetLastActivePopup(IntPtr window);

    [DllImport("user32.dll")]
    public static extern IntPtr WindowFromPoint(Point point);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr window, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetComboBoxInfo(IntPtr comboBox, ref ComboBoxInfo info);

    public static IntPtr GetComboBoxList(IntPtr comboBox)
    {
        var info = new ComboBoxInfo { Size = Marshal.SizeOf<ComboBoxInfo>() };
        return comboBox != IntPtr.Zero && GetComboBoxInfo(comboBox, ref info) ? info.List : IntPtr.Zero;
    }

    public static bool BelongsToProcess(IntPtr window, int processId)
    {
        const uint root = 2;
        _ = GetWindowThreadProcessId(GetAncestor(window, root), out var owner);
        return window != IntPtr.Zero && owner == processId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ComboBoxInfo
    {
        public int Size;
        public Rectangle Item;
        public Rectangle Button;
        public int ButtonState;
        public IntPtr ComboBox;
        public IntPtr Edit;
        public IntPtr List;
    }
}
