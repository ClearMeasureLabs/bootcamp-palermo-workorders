using System.Reflection;
using ClearMeasure.Bootcamp.McpServer.Resources;
using ClearMeasure.Bootcamp.McpServer.Tools;
using Lamar.Microsoft.DependencyInjection;
using ChurchBulletin.ServiceDefaults;

namespace ClearMeasure.Bootcamp.McpServer;

/// <summary>
/// Host bootstrap for standalone MCP server startup.
/// </summary>
public static class McpServerApplication
{
    /// <summary>
    /// Resolves the MCP server version from the assembly informational version,
    /// stripping any source-commit suffix (e.g. "1.2.3+abcdef" -> "1.2.3").
    /// Falls back to "1.0.0" when the attribute is absent.
    /// </summary>
    public static string ResolveServerVersion()
    {
        var informational = typeof(McpServerApplication).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (string.IsNullOrWhiteSpace(informational))
        {
            return "1.0.0";
        }

        var plusIndex = informational.IndexOf('+');
        return plusIndex >= 0 ? informational[..plusIndex] : informational;
    }

    /// <summary>
    /// Determines whether the MCP server should use HTTP transport.
    /// </summary>
    public static bool ShouldUseHttpTransport(string[] args, IConfiguration configuration) =>
        args.Contains("--http") ||
        string.Equals(configuration["Transport"], "http", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Builds and runs the MCP server host.
    /// </summary>
    public static async Task RunAsync(string[] args)
    {
        var app = BuildApplication(args);
        await app.RunAsync();
    }

    internal static WebApplication BuildApplication(string[] args, Action<WebApplicationBuilder>? configureBuilder = null)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddSerilogJsonConsole();

        builder.Host.UseLamar(registry => { registry.IncludeRegistry<McpServiceRegistry>(); });

        var mcpBuilder = builder.Services
            .AddMcpServer(options =>
            {
                options.ServerInfo = new()
                {
                    Name = "ChurchBulletin",
                    Version = ResolveServerVersion()
                };
            })
            .WithTools<WorkOrderTools>()
            .WithTools<EmployeeTools>()
            .WithResources<ReferenceResources>();

        configureBuilder?.Invoke(builder);

        var useHttp = ShouldUseHttpTransport(args, builder.Configuration);
        ConfigureTransport(mcpBuilder, useHttp);

        var app = builder.Build();

        app.UseSerilogShutdown();
        ConfigurePipeline(app, useHttp);

        return app;
    }

    private static void ConfigureTransport(IMcpServerBuilder mcpBuilder, bool useHttp)
    {
        if (useHttp)
        {
            mcpBuilder.WithHttpTransport();
        }
        else
        {
            mcpBuilder.WithStdioServerTransport();
        }
    }

    private static void ConfigurePipeline(WebApplication app, bool useHttp)
    {
        if (useHttp)
        {
            app.UseCorrelationId();
            app.MapMcp("/mcp");
        }
    }
}
