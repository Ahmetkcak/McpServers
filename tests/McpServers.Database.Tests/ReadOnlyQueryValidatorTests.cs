using McpServers.Database.Core;

namespace McpServers.Database.Tests;

[TestClass]
public sealed class ReadOnlyQueryValidatorTests
{
    [TestMethod]
    [DataRow("SELECT * FROM dbo.Users")]
    [DataRow("select top 10 Id from Users;")]
    [DataRow("WITH t AS (SELECT 1 AS x) SELECT x FROM t")]
    public void EnsureReadOnly_AllowsSelectQueries(string sql)
    {
        try
        {
            ReadOnlyQueryValidator.EnsureReadOnly(sql);
        }
        catch (Exception exception)
        {
            Assert.Fail($"Expected the query to be allowed, but validation failed: {exception.Message}");
        }
    }

    [TestMethod]
    [DataRow("DELETE FROM Users")]
    [DataRow("UPDATE Users SET Name = 'x'")]
    [DataRow("DROP TABLE Users")]
    [DataRow("SELECT * INTO NewTable FROM Users")]
    [DataRow("SELECT 1; DROP TABLE Users")]
    [DataRow("SELECT 1 -- comment")]
    [DataRow("SELECT /* hidden */ 1")]
    [DataRow("EXEC sp_who")]
    [DataRow("")]
    [DataRow("   ")]
    public void EnsureReadOnly_RejectsUnsafeQueries(string sql)
    {
        Assert.ThrowsExactly<ArgumentException>(() => ReadOnlyQueryValidator.EnsureReadOnly(sql));
    }

    [TestMethod]
    [DataRow("SELECT * FROM public.users LIMIT 10")]
    [DataRow("SELECT id, name FROM users WHERE created_at > now() - interval '1 day'")]
    public void EnsureReadOnly_WithPostgreSqlKeywords_AllowsSelectQueries(string sql)
    {
        try
        {
            ReadOnlyQueryValidator.EnsureReadOnly(sql, ["copy", "call", "set", "do"]);
        }
        catch (Exception exception)
        {
            Assert.Fail($"Expected the query to be allowed, but validation failed: {exception.Message}");
        }
    }

    [TestMethod]
    [DataRow("SELECT 1 WHERE copy = 1")]
    [DataRow("SELECT set_config('x', 'y', false) WHERE set = 1")]
    [DataRow("WITH x AS (SELECT 1) CALL do_something()")]
    public void EnsureReadOnly_WithPostgreSqlKeywords_RejectsExtraKeywords(string sql)
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => ReadOnlyQueryValidator.EnsureReadOnly(sql, ["copy", "call", "set", "do"]));
    }
}
