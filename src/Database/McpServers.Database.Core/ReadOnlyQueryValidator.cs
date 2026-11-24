using System.Text.RegularExpressions;

namespace McpServers.Database.Core;

public static partial class ReadOnlyQueryValidator
{
    [GeneratedRegex(
        @"\b(insert|update|delete|merge|drop|alter|create|truncate|exec|execute|grant|revoke|deny|into|backup|restore|shutdown|dbcc|openrowset|opendatasource|bulk)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ForbiddenKeywords();

    public static void EnsureReadOnly(string sql)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        var statement = sql.Trim().TrimEnd(';').TrimEnd();

        if (statement.Contains("--", StringComparison.Ordinal) ||
            statement.Contains("/*", StringComparison.Ordinal))
        {
            throw new ArgumentException("SQL comments are not allowed.", nameof(sql));
        }

        if (statement.Contains(';', StringComparison.Ordinal))
        {
            throw new ArgumentException("Only a single statement is allowed.", nameof(sql));
        }

        if (!statement.StartsWith("select", StringComparison.OrdinalIgnoreCase) &&
            !statement.StartsWith("with", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Only SELECT queries are allowed.", nameof(sql));
        }

        var match = ForbiddenKeywords().Match(statement);
        if (match.Success)
        {
            throw new ArgumentException(
                $"Keyword '{match.Value}' is not allowed in read-only queries.", nameof(sql));
        }
    }
}
