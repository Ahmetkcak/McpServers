using System.ComponentModel;
using McpServers.Database.Core;
using ModelContextProtocol.Server;

namespace McpServers.Database.Server.Tools;

[McpServerToolType]
public sealed class DatabaseTools(IDatabaseProvider provider)
{
    [McpServerTool(Name = "list_tables", ReadOnly = true)]
    [Description("Lists all tables and views in the connected database.")]
    public Task<IReadOnlyList<TableInfo>> ListTables(CancellationToken cancellationToken) =>
        provider.ListTablesAsync(cancellationToken);

    [McpServerTool(Name = "describe_table", ReadOnly = true)]
    [Description("Returns the columns (name, type, nullability, primary key) of a table.")]
    public Task<IReadOnlyList<ColumnInfo>> DescribeTable(
        [Description("Schema name, e.g. dbo")] string schema,
        [Description("Table or view name")] string table,
        CancellationToken cancellationToken) =>
        provider.GetTableSchemaAsync(schema, table, cancellationToken);

    [McpServerTool(Name = "execute_query", ReadOnly = true)]
    [Description("Runs a single read-only SELECT query. Row count is capped by configuration.")]
    public Task<QueryResult> ExecuteQuery(
        [Description("A single SELECT (or WITH ... SELECT) statement without comments")] string sql,
        CancellationToken cancellationToken) =>
        provider.ExecuteQueryAsync(sql, cancellationToken);
}
