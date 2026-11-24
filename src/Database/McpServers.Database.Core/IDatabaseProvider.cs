namespace McpServers.Database.Core;

public interface IDatabaseProvider
{
    string Name { get; }

    Task<IReadOnlyList<TableInfo>> ListTablesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ColumnInfo>> GetTableSchemaAsync(
        string schema,
        string table,
        CancellationToken cancellationToken = default);

    Task<QueryResult> ExecuteQueryAsync(string sql, CancellationToken cancellationToken = default);
}
