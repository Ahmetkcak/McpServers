namespace McpServers.Desktop.Core.Services;

public sealed class EnvironmentGuard(DesktopOptions options)
{
    public bool IsAllowed(string? windowTitle) =>
        !string.IsNullOrWhiteSpace(windowTitle)
        && !options.BlockedKeywords.Any(keyword => ContainsWord(windowTitle, keyword))
        && options.AllowedKeywords.Any(keyword => ContainsWord(windowTitle, keyword));

    public void EnsureAllowed(string? windowTitle)
    {
        if (!IsAllowed(windowTitle))
        {
            throw new DesktopAutomationException(
                $"SAFETY LOCK: no UI action was taken. The main window title '{windowTitle}' is not recognised as a test environment. " +
                $"It must contain one of [{string.Join(", ", options.AllowedKeywords)}] as a separate word " +
                $"and none of [{string.Join(", ", options.BlockedKeywords)}]. This may be a PRODUCTION instance; do not retry.");
        }
    }

    private static bool ContainsWord(string text, string word)
    {
        for (var index = text.IndexOf(word, StringComparison.OrdinalIgnoreCase);
             index >= 0;
             index = text.IndexOf(word, index + 1, StringComparison.OrdinalIgnoreCase))
        {
            var end = index + word.Length;
            if ((index == 0 || !char.IsLetter(text[index - 1])) && (end == text.Length || !char.IsLetter(text[end])))
            {
                return true;
            }
        }

        return false;
    }
}
