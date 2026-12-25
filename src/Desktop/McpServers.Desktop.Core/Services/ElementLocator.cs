using FlaUI.Core.AutomationElements;
using FlaUI.Core.Conditions;
using FlaUI.Core.Definitions;

namespace McpServers.Desktop.Core.Services;

internal static class ElementLocator
{
    public static AutomationElement? Find(
        AppSession session,
        string identifier,
        ControlType[] preferred,
        Func<ControlType, bool>? accept = null)
    {
        var windows = session.GetWindows();
        return FindBy(cf => cf.ByAutomationId(identifier)) ?? FindBy(cf => cf.ByName(identifier));

        AutomationElement? FindBy(Func<ConditionFactory, ConditionBase> condition) => windows
            .SelectMany(window => window.FindAllDescendants(condition))
            .Where(element => accept?.Invoke(ElementReader.TypeOf(element)) ?? true)
            .OrderBy(element => preferred.Contains(ElementReader.TypeOf(element)) ? 0 : 1)
            .ThenBy(element => ElementReader.IsOffscreen(element) ? 1 : 0)
            .FirstOrDefault(session.Owns);
    }
}
