namespace McpServers.Database.Core;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public DatabaseProviderType? Provider { get; set; }

    public string ConnectionString { get; set; } = string.Empty;

    public int MaxRows { get; set; } = 20000;

    public int CommandTimeoutSeconds { get; set; } = 30;

    public void Validate()
    {
        if (Provider is null || !Enum.IsDefined(Provider.Value))
        {
            throw new InvalidOperationException(
                $"'{EnvName(nameof(Provider))}' must be one of: {string.Join(", ", Enum.GetNames<DatabaseProviderType>())}.");
        }

        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            throw new InvalidOperationException($"'{EnvName(nameof(ConnectionString))}' is not configured.");
        }

        if (MaxRows <= 0)
        {
            throw new InvalidOperationException($"'{EnvName(nameof(MaxRows))}' must be greater than 0.");
        }

        if (CommandTimeoutSeconds < 0)
        {
            throw new InvalidOperationException($"'{EnvName(nameof(CommandTimeoutSeconds))}' cannot be negative.");
        }
    }

    private static string EnvName(string property) => $"{SectionName}__{property}";
}
