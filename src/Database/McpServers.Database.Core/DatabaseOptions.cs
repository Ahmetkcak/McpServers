namespace McpServers.Database.Core;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public DatabaseProviderType Provider { get; set; } = DatabaseProviderType.SqlServer;

    public string ConnectionString { get; set; } = string.Empty;

    public int MaxRows { get; set; } = 20000;

    public int CommandTimeoutSeconds { get; set; } = 30;
}
