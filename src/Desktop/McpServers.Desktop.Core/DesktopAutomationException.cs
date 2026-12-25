namespace McpServers.Desktop.Core;

public sealed class DesktopAutomationException : Exception
{
    public DesktopAutomationException()
    {
    }

    public DesktopAutomationException(string message)
        : base(message)
    {
    }

    public DesktopAutomationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
