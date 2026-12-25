using McpServers.Desktop.Core;
using McpServers.Desktop.Core.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// stdout carries the MCP protocol. FlaUI logs to Console by default, so send all Console writes to stderr.
// The stdio transport opens the raw stdout stream and is not affected.
Console.SetOut(Console.Error);

var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { Args = args });
builder.Configuration.AddEnvironmentVariables();

builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

var options = builder.Configuration.GetSection(DesktopOptions.SectionName).Get<DesktopOptions>() ?? new();
options.Validate();
builder.Services.AddSingleton(options);
builder.Services.AddSingleton<EnvironmentGuard>();
builder.Services.AddSingleton<DesktopSessionManager>();
builder.Services.AddSingleton<DesktopAutomationService>();

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();
