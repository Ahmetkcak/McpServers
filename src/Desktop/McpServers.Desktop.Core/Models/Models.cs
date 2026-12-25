namespace McpServers.Desktop.Core.Models;

public sealed record UiElement(
    string ControlType,
    string? AutomationId,
    string? Name,
    bool IsEnabled,
    string? Value = null,
    bool? IsOffscreen = null);

public sealed record UiWindow(string Title, IReadOnlyList<UiElement> Elements);

public sealed record UiTree(string MainWindowTitle, int ElementCount, bool Truncated, IReadOnlyList<UiWindow> Windows);

public sealed record ActionResult(string Message, UiElement? Element = null);

public sealed record GridData(
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyList<string>> Rows,
    int ReturnedRowCount,
    int TotalRowCount);

public sealed record WaitResult(bool Found, double ElapsedSeconds, UiElement? Element = null);
