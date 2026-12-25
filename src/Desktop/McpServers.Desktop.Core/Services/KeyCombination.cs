using FlaUI.Core.WindowsAPI;

namespace McpServers.Desktop.Core.Services;

public static class KeyCombination
{
    private static readonly Dictionary<string, VirtualKeyShort> Keys = CreateKeys();

    public static VirtualKeyShort[] Parse(string combination)
    {
        var parts = (combination ?? string.Empty).Split('+', StringSplitOptions.TrimEntries);
        var keys = parts
            .Select(part => Keys.TryGetValue(part, out var key)
                ? key
                : throw new DesktopAutomationException(
                    $"Unknown key '{part}' in '{combination}'. Examples: ENTER, TAB, ESC, F5, CTRL+S, ALT+F4."))
            .ToArray();

        var control = keys.Contains(VirtualKeyShort.CONTROL);
        var alt = keys.Contains(VirtualKeyShort.ALT);
        if (((control || alt) && keys.Contains(VirtualKeyShort.ESCAPE)) || (alt && keys.Contains(VirtualKeyShort.TAB)))
        {
            throw new DesktopAutomationException($"'{combination}' is blocked because it switches away from the application.");
        }

        return keys;
    }

    private static Dictionary<string, VirtualKeyShort> CreateKeys()
    {
        var keys = new Dictionary<string, VirtualKeyShort>(StringComparer.OrdinalIgnoreCase)
        {
            ["CTRL"] = VirtualKeyShort.CONTROL,
            ["CONTROL"] = VirtualKeyShort.CONTROL,
            ["SHIFT"] = VirtualKeyShort.SHIFT,
            ["ALT"] = VirtualKeyShort.ALT,
            ["ENTER"] = VirtualKeyShort.RETURN,
            ["TAB"] = VirtualKeyShort.TAB,
            ["ESC"] = VirtualKeyShort.ESCAPE,
            ["ESCAPE"] = VirtualKeyShort.ESCAPE,
            ["SPACE"] = VirtualKeyShort.SPACE,
            ["BACKSPACE"] = VirtualKeyShort.BACK,
            ["DELETE"] = VirtualKeyShort.DELETE,
            ["DEL"] = VirtualKeyShort.DELETE,
            ["INSERT"] = VirtualKeyShort.INSERT,
            ["HOME"] = VirtualKeyShort.HOME,
            ["END"] = VirtualKeyShort.END,
            ["PAGEUP"] = VirtualKeyShort.PRIOR,
            ["PAGEDOWN"] = VirtualKeyShort.NEXT,
            ["UP"] = VirtualKeyShort.UP,
            ["DOWN"] = VirtualKeyShort.DOWN,
            ["LEFT"] = VirtualKeyShort.LEFT,
            ["RIGHT"] = VirtualKeyShort.RIGHT,
        };

        foreach (var character in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789")
        {
            keys[character.ToString()] = (VirtualKeyShort)character;
        }

        for (var i = 0; i < 12; i++)
        {
            keys[$"F{i + 1}"] = (VirtualKeyShort)((int)VirtualKeyShort.F1 + i);
        }

        return keys;
    }
}
