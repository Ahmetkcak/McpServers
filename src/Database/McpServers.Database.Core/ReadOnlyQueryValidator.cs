using System.Text.RegularExpressions;

namespace McpServers.Database.Core;

public static partial class ReadOnlyQueryValidator
{
    private const int RegexTimeoutMilliseconds = 1000;

    [GeneratedRegex(
        @"\b(insert|update|delete|merge|drop|alter|create|truncate|exec|execute|grant|revoke|deny|into|backup|restore|shutdown|dbcc|openrowset|opendatasource|bulk)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: RegexTimeoutMilliseconds)]
    private static partial Regex ForbiddenKeywords();

    public static void EnsureReadOnly(string sql) => EnsureReadOnly(sql, []);

    public static void EnsureReadOnly(string sql, IReadOnlyCollection<string> extraForbiddenKeywords)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        ArgumentNullException.ThrowIfNull(extraForbiddenKeywords);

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
        if (!match.Success && extraForbiddenKeywords.Count > 0)
        {
            var pattern = $@"\b({string.Join('|', extraForbiddenKeywords.Select(Regex.Escape))})\b";
            match = Regex.Match(
                statement,
                pattern,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                TimeSpan.FromMilliseconds(RegexTimeoutMilliseconds));
        }

        if (match.Success)
        {
            throw new ArgumentException(
                $"Keyword '{match.Value}' is not allowed in read-only queries.", nameof(sql));
        }
    }
}
