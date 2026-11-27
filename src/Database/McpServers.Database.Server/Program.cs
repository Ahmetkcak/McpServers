using McpServers.Database.Core;
using McpServers.Database.PostgreSql;
using McpServers.Database.SqlServer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});

builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

var options = builder.Configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>() ?? new();
builder.Services.AddSingleton(options);
builder.Services.AddSingleton<IDatabaseProvider>(sp => options.Provider switch
{
    DatabaseProviderType.SqlServer => new SqlServerDatabaseProvider(options),
    DatabaseProviderType.PostgreSql => new PostgreSqlDatabaseProvider(options),
    _ => throw new InvalidOperationException($"Unsupported database provider '{options.Provider}'."),
});

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();
