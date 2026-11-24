namespace McpServers.Database.Core;

public sealed record TableInfo(string Schema, string Name, string Type);

public sealed record ColumnInfo(
    string Name,
    string DataType,
    bool IsNullable,
    int? MaxLength,
    bool IsPrimaryKey);

public sealed record QueryResult(
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyList<object?>> Rows,
    bool Truncated);
