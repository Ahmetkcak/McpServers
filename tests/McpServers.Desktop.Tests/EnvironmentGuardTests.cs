using McpServers.Desktop.Core;
using McpServers.Desktop.Core.Services;

namespace McpServers.Desktop.Tests;

[TestClass]
public sealed class EnvironmentGuardTests
{
    private readonly EnvironmentGuard _guard = new(new DesktopOptions());

    [TestMethod]
    [DataRow("App - TEST")]
    [DataRow("App [uat] - Main")]
    [DataRow("App_UAT2")]
    public void IsAllowed_TestEnvironmentTitle_ReturnsTrue(string title) =>
        Assert.IsTrue(_guard.IsAllowed(title));

    [TestMethod]
    [DataRow("")]
    [DataRow("App")]
    [DataRow("App - Situation Report")]
    [DataRow("App - Latest Changes")]
    [DataRow("App PROD - Test Data")]
    [DataRow("App Canlı - UAT")]
    public void EnsureAllowed_PossiblyProductionTitle_Throws(string title)
    {
        var exception = Assert.ThrowsExactly<DesktopAutomationException>(() => _guard.EnsureAllowed(title));

        Assert.Contains("SAFETY LOCK", exception.Message);
    }
}
