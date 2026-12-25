using System.ComponentModel;
using McpServers.Desktop.Core.Models;
using McpServers.Desktop.Core.Services;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace McpServers.Desktop.Server.Tools;

[McpServerToolType]
public sealed class DesktopTools(DesktopAutomationService automation)
{
    private const string Identifier = "AutomationId of the element, or its Name if it has none (see get_ui_tree)";

    [McpServerTool(Name = "get_ui_tree", ReadOnly = true)]
    [Description("Lists the interactive elements and texts of the application under test, grouped by window (dialogs first). Call this to see the screen.")]
    public Task<UiTree> GetUiTree(
        [Description("Optional: Button, Edit, ComboBox, CheckBox, RadioButton, TabItem, MenuItem, DataGrid, Table or Text")]
        string? filterControlType = null,
        CancellationToken cancellationToken = default) =>
        Execute(automation.GetUiTreeAsync(filterControlType, cancellationToken));

    [McpServerTool(Name = "click_element", Destructive = true)]
    [Description("Clicks (invokes) a button, menu item, tab, check box or similar element.")]
    public Task<ActionResult> ClickElement(
        [Description(Identifier)] string identifier,
        CancellationToken cancellationToken = default) =>
        Execute(automation.ClickAsync(identifier, cancellationToken));

    [McpServerTool(Name = "enter_text", Destructive = true)]
    [Description("Writes text into a text box. Use press_key TAB afterwards if the application validates on leaving the field.")]
    public Task<ActionResult> EnterText(
        [Description(Identifier)] string identifier,
        [Description("Text to write")] string text,
        [Description("Replace the current content (true) or append to it (false)")] bool clearFirst = true,
        CancellationToken cancellationToken = default) =>
        Execute(automation.EnterTextAsync(identifier, text, clearFirst, cancellationToken));

    [McpServerTool(Name = "select_combobox_item", Destructive = true)]
    [Description("Opens a combo box and selects the item with the given text.")]
    public Task<ActionResult> SelectComboBoxItem(
        [Description(Identifier)] string identifier,
        [Description("Visible text of the item")] string itemText,
        CancellationToken cancellationToken = default) =>
        Execute(automation.SelectComboBoxItemAsync(identifier, itemText, cancellationToken));

    [McpServerTool(Name = "read_grid_data", ReadOnly = true)]
    [Description("Returns the column headers and cell values of a DataGrid or Table.")]
    public Task<GridData> ReadGridData(
        [Description(Identifier)] string gridIdentifier,
        [Description("Maximum number of rows to read (1-500)")] int maxRows = 20,
        CancellationToken cancellationToken = default) =>
        Execute(automation.ReadGridAsync(gridIdentifier, maxRows, cancellationToken));

    [McpServerTool(Name = "wait_for_element", ReadOnly = true)]
    [Description("Waits for an element, dialog or message to become visible, e.g. after a slow service call. Messages and window titles also match partially.")]
    public Task<WaitResult> WaitForElement(
        [Description("AutomationId, Name, or part of a message/window title")] string identifier,
        [Description("Maximum time to wait (1-120 seconds)")] int timeoutSeconds = 10,
        CancellationToken cancellationToken = default) =>
        Execute(automation.WaitForElementAsync(identifier, timeoutSeconds, cancellationToken));

    [McpServerTool(Name = "press_key", Destructive = true)]
    [Description("Sends a key or shortcut to the active window of the application, e.g. ENTER, TAB, ESC, F5, CTRL+S.")]
    public Task<ActionResult> PressKey(
        [Description("Key names joined with '+'")] string keyCombination,
        CancellationToken cancellationToken = default) =>
        Execute(automation.PressKeyAsync(keyCombination, cancellationToken));

    // The SDK hides exception messages unless they are McpException; the agent needs them to recover.
    private static async Task<T> Execute<T>(Task<T> operation)
    {
        try
        {
            return await operation;
        }
        catch (Exception exception) when (exception is not (OperationCanceledException or McpException))
        {
            throw new McpException(exception.Message, exception);
        }
    }
}
