using McpServers.Database.Core;
using Npgsql;

namespace McpServers.Database.PostgreSql;

public sealed class PostgreSqlDatabaseProvider(DatabaseOptions options) : IDatabaseProvider
{
    private static readonly string[] ExtraForbiddenKeywords =
    [
        "copy", "call", "do", "vacuum", "analyze", "lock", "listen", "notify",
        "prepare", "set", "reset", "refresh", "reindex", "cluster", "comment", "import",
    ];

    private const string ListTablesSql = """
        SELECT table_schema, table_name, table_type
        FROM information_schema.tables
        WHERE table_schema NOT IN ('pg_catalog', 'information_schema')
        ORDER BY table_schema, table_name
        """;

    private const string TableSchemaSql = """
        SELECT c.column_name, c.data_type, c.is_nullable, c.character_maximum_length,
               CASE WHEN EXISTS (
                   SELECT 1
                   FROM information_schema.table_constraints tc
                   JOIN information_schema.key_column_usage k
                     ON k.constraint_name = tc.constraint_name
                    AND k.constraint_schema = tc.constraint_schema
                    AND k.table_schema = tc.table_schema
                    AND k.table_name = tc.table_name
                   WHERE tc.constraint_type = 'PRIMARY KEY'
                     AND k.table_schema = c.table_schema
                     AND k.table_name = c.table_name
                     AND k.column_name = c.column_name) THEN 1 ELSE 0 END AS is_pk
        FROM information_schema.columns c
        WHERE c.table_schema = @schema AND c.table_name = @table
        ORDER BY c.ordinal_position
        """;

    public string Name => "PostgreSQL";

    public async Task<IReadOnlyList<TableInfo>> ListTablesAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = CreateCommand(connection, ListTablesSql);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var tables = new List<TableInfo>();
        while (await reader.ReadAsync(cancellationToken))
        {
            tables.Add(new TableInfo(reader.GetString(0), reader.GetString(1), reader.GetString(2)));
        }

        return tables;
    }

    public async Task<IReadOnlyList<ColumnInfo>> GetTableSchemaAsync(
        string schema,
        string table,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        ArgumentException.ThrowIfNullOrWhiteSpace(table);

        await using var connection = await OpenAsync(cancellationToken);
        await using var command = CreateCommand(connection, TableSchemaSql);
        command.Parameters.AddWithValue("schema", schema);
        command.Parameters.AddWithValue("table", table);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var columns = new List<ColumnInfo>();
        while (await reader.ReadAsync(cancellationToken))
        {
            columns.Add(new ColumnInfo(
                reader.GetString(0),
                reader.GetString(1),
                string.Equals(reader.GetString(2), "YES", StringComparison.OrdinalIgnoreCase),
                reader.IsDBNull(3) ? null : reader.GetInt32(3),
                reader.GetInt32(4) == 1));
        }

        return columns;
    }

    public async Task<QueryResult> ExecuteQueryAsync(string sql, CancellationToken cancellationToken = default)
    {
        ReadOnlyQueryValidator.EnsureReadOnly(sql, ExtraForbiddenKeywords);

        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using (var readOnly = CreateCommand(connection, "SET TRANSACTION READ ONLY"))
        {
            readOnly.Transaction = transaction;
            await readOnly.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var command = CreateCommand(connection, sql);
        command.Transaction = transaction;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var columns = new List<string>(reader.FieldCount);
        for (var i = 0; i < reader.FieldCount; i++)
        {
            columns.Add(reader.GetName(i));
        }

        var rows = new List<IReadOnlyList<object?>>();
        var truncated = false;
        while (await reader.ReadAsync(cancellationToken))
        {
            if (rows.Count >= options.MaxRows)
            {
                truncated = true;
                break;
            }

            var row = new object?[reader.FieldCount];
            for (var i = 0; i < row.Length; i++)
            {
                row[i] = await reader.IsDBNullAsync(i, cancellationToken) ? null : reader.GetValue(i);
            }

            rows.Add(row);
        }

        return new QueryResult(columns, rows, truncated);
    }

    private async Task<NpgsqlConnection> OpenAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            throw new InvalidOperationException(
                $"'{DatabaseOptions.SectionName}:{nameof(DatabaseOptions.ConnectionString)}' is not configured.");
        }

        var connection = new NpgsqlConnection(options.ConnectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private NpgsqlCommand CreateCommand(NpgsqlConnection connection, string sql) =>
        new(sql, connection) { CommandTimeout = options.CommandTimeoutSeconds };
}
