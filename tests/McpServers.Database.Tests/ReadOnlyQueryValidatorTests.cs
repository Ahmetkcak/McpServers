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
}
