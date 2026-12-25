namespace McpServers.Desktop.Core;

public sealed class DesktopOptions
{
    public const string SectionName = "Desktop";

    public string ProcessName { get; set; } = string.Empty;

    public string AllowedTitleKeywords { get; set; } = "TEST,UAT";

    public string BlockedTitleKeywords { get; set; } = "PROD,PRODUCTION,CANLI,CANLı";

    public int ElementTimeoutSeconds { get; set; } = 3;

    public int MaxElements { get; set; } = 150;

    public IReadOnlyList<string> AllowedKeywords => Split(AllowedTitleKeywords);

    public IReadOnlyList<string> BlockedKeywords => Split(BlockedTitleKeywords);

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ProcessName))
        {
            throw new InvalidOperationException($"'{EnvName(nameof(ProcessName))}' is not configured.");
        }

        if (AllowedKeywords.Count == 0)
        {
            throw new InvalidOperationException($"'{EnvName(nameof(AllowedTitleKeywords))}' must contain at least one keyword.");
        }

        if (ElementTimeoutSeconds <= 0)
        {
            throw new InvalidOperationException($"'{EnvName(nameof(ElementTimeoutSeconds))}' must be greater than 0.");
        }

        if (MaxElements <= 0)
        {
            throw new InvalidOperationException($"'{EnvName(nameof(MaxElements))}' must be greater than 0.");
        }
    }

    private static string[] Split(string? value) =>
        (value ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static string EnvName(string property) => $"{SectionName}__{property}";
}
