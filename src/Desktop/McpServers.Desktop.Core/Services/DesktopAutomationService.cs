using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Exceptions;
using FlaUI.Core.Input;
using FlaUI.Core.Patterns;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using McpServers.Desktop.Core.Models;
using Microsoft.Extensions.Logging;

namespace McpServers.Desktop.Core.Services;

public sealed partial class DesktopAutomationService(
    DesktopSessionManager sessions,
    DesktopOptions options,
    ILogger<DesktopAutomationService> logger)
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);
    private static readonly CompareInfo TurkishCompare = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;

    private static readonly ControlType[] ClickableTypes =
    [
        ControlType.Button, ControlType.SplitButton, ControlType.MenuItem, ControlType.TabItem, ControlType.CheckBox,
        ControlType.RadioButton, ControlType.Hyperlink, ControlType.ListItem, ControlType.TreeItem, ControlType.DataItem,
    ];

    private static readonly ControlType[] InputTypes =
        [ControlType.Edit, ControlType.ComboBox, ControlType.Document, ControlType.Spinner];

    private static readonly ControlType[] GridTypes = [ControlType.DataGrid, ControlType.Table];

    public Task<UiTree> GetUiTreeAsync(string? filterControlType, CancellationToken cancellationToken) =>
        sessions.RunAsync(
            () => UiTreeReader.Read(sessions.Connect(), filterControlType, options.MaxElements),
            cancellationToken);

    public Task<ActionResult> ClickAsync(string identifier, CancellationToken cancellationToken) =>
        sessions.RunAsync(
            () =>
            {
                LogAction("click_element", identifier);
                var (session, element) = WaitForActionable(identifier, ClickableTypes, null, cancellationToken);
                var info = ElementReader.Describe(element);

                if (RaisesEventsAsynchronously(element) && element.Patterns.Invoke.PatternOrDefault is { } invoke)
                {
                    invoke.Invoke();
                    return new ActionResult("Invoked.", info);
                }

                SafeInput.Click(session, element);
                return new ActionResult("Clicked with the mouse.", TryDescribe(element));
            },
            cancellationToken);

    public Task<ActionResult> EnterTextAsync(string identifier, string text, bool clearFirst, CancellationToken cancellationToken) =>
        sessions.RunAsync(
            () =>
            {
                LogAction("enter_text", identifier);
                var (session, element) = WaitForActionable(
                    identifier, InputTypes, type => type is not (ControlType.Text or ControlType.Button), cancellationToken);

                if (ElementReader.TypeOf(element) is ControlType.Pane or ControlType.Custom or ControlType.Group)
                {
                    element = element.FindFirstDescendant(cf => cf.ByControlType(ControlType.Edit)) ?? element;
                }

                var value = element.Patterns.Value.PatternOrDefault;
                if (value?.IsReadOnly.ValueOrDefault == true)
                {
                    throw new DesktopAutomationException($"'{identifier}' is read-only.");
                }

                if (value is null || (!clearFirst && ElementReader.IsPassword(element)) || !TrySetValue(value, text, clearFirst))
                {
                    TypeText(session, element, text, clearFirst);
                }

                return new ActionResult("Text entered. Verify the returned value.", ElementReader.Describe(element));
            },
            cancellationToken);

    public Task<ActionResult> SelectComboBoxItemAsync(string identifier, string itemText, CancellationToken cancellationToken) =>
        sessions.RunAsync(
            () =>
            {
                LogAction("select_combobox_item", identifier);
                var (session, combo) = WaitForActionable(
                    identifier, [ControlType.ComboBox], type => type is not ControlType.Text, cancellationToken);

                var expandCollapse = combo.Patterns.ExpandCollapse.PatternOrDefault;
                if (expandCollapse is null)
                {
                    SafeInput.Click(session, combo);
                }
                else
                {
                    expandCollapse.Expand();
                }

                var item = Retry.WhileNull(
                    () => FindItem(session, combo, itemText),
                    TimeSpan.FromSeconds(options.ElementTimeoutSeconds),
                    PollInterval).Result;

                if (item is null)
                {
                    var available = string.Join(", ", ListItems(session, combo).Select(ItemText).Take(30));
                    expandCollapse?.Collapse();
                    throw new DesktopAutomationException(
                        $"Item '{itemText}' was not found in '{identifier}'. Visible items: [{available}].");
                }

                SelectItem(session, item);

                if (expandCollapse?.ExpandCollapseState.ValueOrDefault == ExpandCollapseState.Expanded)
                {
                    expandCollapse.Collapse();
                }

                return new ActionResult($"Selected '{itemText}'.", ElementReader.Describe(combo));
            },
            cancellationToken);

    public Task<GridData> ReadGridAsync(string gridIdentifier, int maxRows, CancellationToken cancellationToken) =>
        sessions.RunAsync(
            () =>
            {
                var grid = Retry.WhileNull(
                    () => Poll(
                        session => ElementLocator.Find(session, gridIdentifier, GridTypes, type => type is not ControlType.Text),
                        cancellationToken),
                    TimeSpan.FromSeconds(options.ElementTimeoutSeconds),
                    PollInterval).Result
                    ?? throw new DesktopAutomationException($"Grid '{gridIdentifier}' was not found.");

                return GridReader.Read(grid, Math.Clamp(maxRows, 1, 500));
            },
            cancellationToken);

    public Task<WaitResult> WaitForElementAsync(string identifier, int timeoutSeconds, CancellationToken cancellationToken) =>
        sessions.RunAsync(
            () =>
            {
                var stopwatch = Stopwatch.StartNew();
                var element = Retry.WhileNull(
                    () => Poll(session => FindVisible(session, identifier), cancellationToken),
                    TimeSpan.FromSeconds(Math.Clamp(timeoutSeconds, 1, 120)),
                    PollInterval).Result;

                return new WaitResult(
                    element is not null,
                    Math.Round(stopwatch.Elapsed.TotalSeconds, 2),
                    element is null ? null : ElementReader.Describe(element));
            },
            cancellationToken);

    public Task<ActionResult> PressKeyAsync(string keyCombination, CancellationToken cancellationToken) =>
        sessions.RunAsync(
            () =>
            {
                var keys = KeyCombination.Parse(keyCombination);
                LogAction("press_key", keyCombination);
                SafeInput.EnsureForeground(sessions.Connect());

                if (keys.Length == 1)
                {
                    Keyboard.Type(keys[0]);
                }
                else
                {
                    Keyboard.TypeSimultaneously(keys);
                }

                Wait.UntilInputIsProcessed();
                return new ActionResult($"Pressed {keyCombination}.");
            },
            cancellationToken);

    private T? Poll<T>(Func<AppSession, T?> probe, CancellationToken cancellationToken)
        where T : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        var session = sessions.Connect();
        try
        {
            return probe(session);
        }
        catch (Exception exception) when (exception is COMException or ElementNotAvailableException)
        {
            return null;
        }
    }

    private (AppSession Session, AutomationElement Element) WaitForActionable(
        string identifier,
        ControlType[] preferred,
        Func<ControlType, bool>? accept,
        CancellationToken cancellationToken)
    {
        var problem = "was not found";
        var result = Retry.WhileNull(
            () => Poll<Tuple<AppSession, AutomationElement>>(
                session =>
                {
                    var element = ElementLocator.Find(session, identifier, preferred, accept);
                    if (element is null)
                    {
                        problem = "was not found";
                        return null;
                    }

                    if (ElementReader.IsOffscreen(element))
                    {
                        element.Patterns.ScrollItem.PatternOrDefault?.ScrollIntoView();
                        if (ElementReader.IsOffscreen(element))
                        {
                            problem = "is not visible";
                            return null;
                        }
                    }

                    if (!ElementReader.IsEnabled(element))
                    {
                        problem = "is disabled";
                        return null;
                    }

                    return Tuple.Create(session, element);
                },
                cancellationToken),
            TimeSpan.FromSeconds(options.ElementTimeoutSeconds),
            PollInterval).Result;

        return result is null
            ? throw new DesktopAutomationException(
                $"Element '{identifier}' {problem} after {options.ElementTimeoutSeconds}s. Use get_ui_tree to inspect the screen.")
            : (result.Item1, result.Item2);
    }

    private static AutomationElement? FindVisible(AppSession session, string identifier)
    {
        var exact = ElementLocator.Find(session, identifier, []);
        if (exact is not null && !ElementReader.IsOffscreen(exact))
        {
            return exact;
        }

        var windows = session.GetWindows();
        return windows
            .Concat(windows.SelectMany(window => window.FindAllDescendants(cf => cf.ByControlType(ControlType.Text))))
            .FirstOrDefault(element => !ElementReader.IsOffscreen(element)
                && TurkishCompare.IndexOf(ElementReader.NameOf(element), identifier, CompareOptions.IgnoreCase) >= 0
                && session.Owns(element));
    }

    private static bool RaisesEventsAsynchronously(AutomationElement element) =>
        element.Properties.FrameworkId.ValueOrDefault == "WPF";

    private static void SelectItem(AppSession session, AutomationElement item)
    {
        var selectionItem = item.Patterns.SelectionItem.PatternOrDefault;
        if (selectionItem is not null && RaisesEventsAsynchronously(item))
        {
            selectionItem.Select();
            return;
        }

        item.Patterns.ScrollItem.PatternOrDefault?.ScrollIntoView();
        if (selectionItem is not null && ElementReader.IsOffscreen(item))
        {
            selectionItem.Select();
            return;
        }

        SafeInput.Click(session, item);
    }

    private static UiElement? TryDescribe(AutomationElement element)
    {
        try
        {
            return ElementReader.Describe(element);
        }
        catch (Exception exception) when (exception is COMException or ElementNotAvailableException)
        {
            return null;
        }
    }

    private static bool TrySetValue(IValuePattern value, string text, bool clearFirst)
    {
        try
        {
            value.SetValue(clearFirst ? text : value.Value.ValueOrDefault + text);
            return true;
        }
        catch (Exception exception) when (exception is COMException or InvalidOperationException or ElementNotEnabledException)
        {
            return false;
        }
    }

    private static void TypeText(AppSession session, AutomationElement element, string text, bool clearFirst)
    {
        if (text.Any(char.IsControl))
        {
            throw new DesktopAutomationException("Line breaks and control characters cannot be typed; use press_key instead.");
        }

        SafeInput.EnsureForeground(session);
        element.Focus();
        Wait.UntilInputIsProcessed();
        if (!HasKeyboardFocus(session, element))
        {
            throw new DesktopAutomationException("The element did not receive keyboard focus, so nothing was typed.");
        }

        if (clearFirst)
        {
            Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A);
            Keyboard.Type(VirtualKeyShort.DELETE);
        }
        else
        {
            Keyboard.Type(VirtualKeyShort.END);
        }

        Keyboard.Type(text);
        Wait.UntilInputIsProcessed();
    }
    private static bool HasKeyboardFocus(AppSession session, AutomationElement element)
    {
        var current = session.Automation.FocusedElement();
        for (var depth = 0; current is not null && depth < 4; depth++, current = current.Parent)
        {
            if (current.Equals(element))
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<AutomationElement> ListItems(AppSession session, AutomationElement combo)
    {
        var nativeList = NativeMethods.GetComboBoxList(combo.Properties.NativeWindowHandle.ValueOrDefault);
        if (NativeMethods.BelongsToProcess(nativeList, session.ProcessId))
        {
            return session.Automation.FromHandle(nativeList).FindAllChildren(cf => cf.ByControlType(ControlType.ListItem));
        }

        var own = combo.FindAllDescendants(cf => cf.ByControlType(ControlType.ListItem)).Where(session.Owns).ToList();
        if (own.Count > 0)
        {
            return own;
        }

        var mainHandle = session.MainWindow.Properties.NativeWindowHandle.ValueOrDefault;
        return session.GetWindows()
            .Where(window => window.Properties.NativeWindowHandle.ValueOrDefault != mainHandle)
            .SelectMany(window => window.FindAllDescendants(cf => cf.ByControlType(ControlType.ListItem)))
            .Where(session.Owns);
    }

    private static AutomationElement? FindItem(AppSession session, AutomationElement combo, string itemText)
    {
        var items = ListItems(session, combo).ToList();
        var item = items.FirstOrDefault(i => string.Equals(ItemText(i), itemText, StringComparison.Ordinal))
            ?? items.FirstOrDefault(i => TurkishCompare.Compare(ItemText(i), itemText, CompareOptions.IgnoreCase) == 0)
            ?? items.FirstOrDefault(i => string.Equals(ItemText(i), itemText, StringComparison.OrdinalIgnoreCase));
        if (item is not null)
        {
            return item;
        }

        var virtualized = combo.Patterns.ItemContainer.PatternOrDefault?
            .FindItemByProperty(null, session.Automation.PropertyLibrary.Element.Name, itemText);
        virtualized?.Patterns.VirtualizedItem.PatternOrDefault?.Realize();
        return virtualized;
    }

    private static string ItemText(AutomationElement item)
    {
        var label = item.FindFirstChild(cf => cf.ByControlType(ControlType.Text));
        return label is null ? ElementReader.NameOf(item) : ElementReader.NameOf(label);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{Tool}: {Target}")]
    private partial void LogAction(string tool, string target);
}
