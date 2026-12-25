using FlaUI.Core.WindowsAPI;
using McpServers.Desktop.Core;
using McpServers.Desktop.Core.Services;

namespace McpServers.Desktop.Tests;

[TestClass]
public sealed class KeyCombinationTests
{
    [TestMethod]
    public void Parse_Shortcut_ReturnsKeysInOrder()
    {
        var keys = KeyCombination.Parse("ctrl + Shift+s");

        CollectionAssert.AreEqual(
            new[] { VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_S },
            keys);
    }

    [TestMethod]
    public void Parse_LastFunctionKey_ReturnsF12() =>
        Assert.AreEqual(VirtualKeyShort.F12, KeyCombination.Parse("F12").Single());

    [TestMethod]
    [DataRow("")]
    [DataRow("CTRL+")]
    [DataRow("WIN+R")]
    [DataRow("ALT+TAB")]
    [DataRow("CTRL+SHIFT+ESC")]
    public void Parse_UnknownOrApplicationLeavingCombination_Throws(string combination) =>
        Assert.ThrowsExactly<DesktopAutomationException>(() => KeyCombination.Parse(combination));
}
