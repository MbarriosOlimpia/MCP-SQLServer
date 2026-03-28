using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Server;
using SqlServerDocMcp;

var builder = Host.CreateApplicationBuilder(args);

builder.Services
    .AddSingleton<SqlConnectionFactory>()
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();