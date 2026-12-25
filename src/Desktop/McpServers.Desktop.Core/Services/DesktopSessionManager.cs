using System.ComponentModel;
using System.Diagnostics;
using FlaUI.UIA3;
using Microsoft.Extensions.Logging;
using Application = FlaUI.Core.Application;

namespace McpServers.Desktop.Core.Services;

public sealed partial class DesktopSessionManager(
    DesktopOptions options,
    EnvironmentGuard guard,
    ILogger<DesktopSessionManager> logger) : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private UIA3Automation? _automation;
    private Application? _application;

    public async Task<T> RunAsync<T>(Func<T> operation, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            return await Task.Run(operation, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public AppSession Connect()
    {
        _automation ??= new UIA3Automation
        {
            ConnectionTimeout = TimeSpan.FromSeconds(5),
            TransactionTimeout = TimeSpan.FromSeconds(15),
        };

        if (_application is not null && HasExited(_application))
        {
            _application.Dispose();
            _application = null;
        }

        _application ??= Attach();

        var window = _application.GetMainWindow(_automation, TimeSpan.FromSeconds(2))
            ?? throw new DesktopAutomationException($"'{options.ProcessName}' has no visible main window.");
        var title = window.Title;
        guard.EnsureAllowed(title);

        return new AppSession(_automation, _application.ProcessId, window, title);
    }

    public void Dispose()
    {
        _application?.Dispose();
        _automation?.Dispose();
        _gate.Dispose();
    }

    private Application Attach()
    {
        var name = options.ProcessName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? options.ProcessName[..^4]
            : options.ProcessName;
        var processes = Process.GetProcessesByName(name);
        try
        {
            var candidates = processes.Where(p => p.MainWindowHandle != IntPtr.Zero).ToList();
            if (candidates.Count == 0)
            {
                throw new DesktopAutomationException(
                    $"No running '{name}' process with a visible window was found. Start the application and try again.");
            }

            var target = candidates.FirstOrDefault(p => guard.IsAllowed(p.MainWindowTitle));
            if (target is null)
            {
                guard.EnsureAllowed(candidates[0].MainWindowTitle);
            }

            LogAttached(name, target!.Id);
            return Application.Attach(target.Id);
        }
        finally
        {
            foreach (var process in processes)
            {
                process.Dispose();
            }
        }
    }

    private static bool HasExited(Application application)
    {
        try
        {
            return application.HasExited;
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception)
        {
            return true;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Attached to {ProcessName} (PID {ProcessId})")]
    private partial void LogAttached(string processName, int processId);
}
