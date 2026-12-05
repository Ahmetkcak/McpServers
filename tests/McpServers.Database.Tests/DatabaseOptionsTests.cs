using McpServers.Database.Core;

namespace McpServers.Database.Tests;

[TestClass]
public sealed class DatabaseOptionsTests
{
    [TestMethod]
    [DataRow(DatabaseProviderType.SqlServer)]
    [DataRow(DatabaseProviderType.PostgreSql)]
    public void Validate_WithRequiredSettings_DoesNotThrow(DatabaseProviderType provider)
    {
        var options = new DatabaseOptions { Provider = provider, ConnectionString = "Host=localhost" };

        try
        {
            options.Validate();
        }
        catch (Exception exception)
        {
            Assert.Fail($"Expected the options to be valid, but validation failed: {exception.Message}");
        }
    }

    [TestMethod]
    public void Validate_WithoutProvider_Throws()
    {
        var options = new DatabaseOptions { ConnectionString = "Host=localhost" };

        var exception = Assert.ThrowsExactly<InvalidOperationException>(options.Validate);
        Assert.Contains("Database__Provider", exception.Message);
    }

    [TestMethod]
    public void Validate_WithUndefinedProvider_Throws()
    {
        var options = new DatabaseOptions { Provider = (DatabaseProviderType)99, ConnectionString = "Host=localhost" };

        Assert.ThrowsExactly<InvalidOperationException>(options.Validate);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void Validate_WithoutConnectionString_Throws(string connectionString)
    {
        var options = new DatabaseOptions { Provider = DatabaseProviderType.SqlServer, ConnectionString = connectionString };

        var exception = Assert.ThrowsExactly<InvalidOperationException>(options.Validate);
        Assert.Contains("Database__ConnectionString", exception.Message);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void Validate_WithNonPositiveMaxRows_Throws(int maxRows)
    {
        var options = new DatabaseOptions
        {
            Provider = DatabaseProviderType.SqlServer,
            ConnectionString = "Server=.",
            MaxRows = maxRows,
        };

        Assert.ThrowsExactly<InvalidOperationException>(options.Validate);
    }

    [TestMethod]
    public void Validate_WithNegativeCommandTimeout_Throws()
    {
        var options = new DatabaseOptions
        {
            Provider = DatabaseProviderType.SqlServer,
            ConnectionString = "Server=.",
            CommandTimeoutSeconds = -1,
        };

        Assert.ThrowsExactly<InvalidOperationException>(options.Validate);
    }
}
