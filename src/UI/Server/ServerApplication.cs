using System.Reflection;
using Asp.Versioning;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.DataAccess.Messaging;
using ClearMeasure.Bootcamp.McpServer;
using ClearMeasure.Bootcamp.McpServer.Resources;
using ClearMeasure.Bootcamp.McpServer.Tools;
using ClearMeasure.Bootcamp.UI.Api;
using ClearMeasure.Bootcamp.UI.Api.Controllers;
using ClearMeasure.Bootcamp.UI.Api.MinimalApi;
using ClearMeasure.Bootcamp.UI.Server.Components;
using ClearMeasure.Bootcamp.UI.Server.Grpc;
using ClearMeasure.Bootcamp.UI.Server.Middleware;
using ClearMeasure.Bootcamp.UI.Server.Notifications;
using ClearMeasure.Bootcamp.UI.Server.Testing;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using ChurchBulletin.ServiceDefaults;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.AspNetCore;
using Toolbelt.Blazor.Extensions.DependencyInjection;

namespace ClearMeasure.Bootcamp.UI.Server;

/// <summary>
/// Host bootstrap for UI.Server startup and pipeline configuration.
/// </summary>
public static class ServerApplication
{
    /// <summary>
    /// Builds and runs the web application host.
    /// </summary>
    public static async Task RunAsync(string[] args)
    {
        var app = BuildApplication(args);
        await app.Services.GetRequiredService<HealthCheckService>().CheckHealthAsync();
        await app.RunAsync();
    }

    internal static WebApplication BuildApplication(
        string[] args,
        Action<WebApplicationBuilder>? configureBuilder = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        ConfigureWebHost(builder);
        RegisterServices(builder);
        configureBuilder?.Invoke(builder);
        RegisterNServiceBus(builder);
        var app = builder.Build();
        ConfigurePipeline(app);
        return app;
    }

    internal static bool ShouldUseLearningTransport(string? sqlConnectionString) =>
        !string.IsNullOrEmpty(sqlConnectionString)
        && sqlConnectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase);

    private static void ConfigureWebHost(WebApplicationBuilder builder)
    {
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.ConfigureEndpointDefaults(listenOptions =>
            {
                listenOptions.Protocols = HttpProtocols.Http1AndHttp2;
            });
        });
    }

    private static void RegisterServices(WebApplicationBuilder builder)
    {
        builder.AddServiceDefaults();
        builder.Configuration.AddEnvironmentVariables();
        builder.Services.AddProblemDetails();
        // Blazor Web App (unified model): server-hosted components with InteractiveAuto
        // (InteractiveServer + InteractiveWebAssembly render modes). Screens stay in the
        // UI.Client/UI.Shared libraries; data flows through IBus (RemotableBus on WASM,
        // in-process bus when server-rendered) — onion preserved.
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents()
            .AddInteractiveWebAssemblyComponents();
        builder.Services.AddSpeechSynthesis();
        builder.Services.AddSpeechRecognition();
        builder.Services.AddControllersWithViews()
            .AddApplicationPart(typeof(DetailedHealthController).Assembly);
        builder.Services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = true;
            options.ApiVersionReader = new UrlSegmentApiVersionReader();
            options.UnsupportedApiVersionStatusCode = StatusCodes.Status400BadRequest;
        }).AddMvc();
        builder.Services.AddRazorPages();
        builder.Host.UseLamar(registry => { registry.IncludeRegistry<UiServiceRegistry>(); });
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<IDistributedBus, DistributedBus>();
        builder.Services.AddMemoryCache();
        builder.Services.Configure<IdempotencyOptions>(
            builder.Configuration.GetSection(IdempotencyOptions.SectionName));
        builder.Services.AddSingleton<IdempotencyProbeState>();
        builder.Services.AddApiRateLimiting(builder.Configuration);
        builder.Services.AddApiRequestTimeouts(builder.Configuration);
        builder.Services.AddAuthentication()
            .AddScheme<ApiKeyAuthenticationHandlerOptions, ApiKeyAuthenticationHandler>(
                ApiKeyAuthenticationHandler.SchemeName,
                options =>
                {
                    builder.Configuration
                        .GetSection(ApiKeyAuthenticationHandlerOptions.SectionName)
                        .Bind(options);
                    options.ValidationKey = options.ValidationKey?.Trim() ?? string.Empty;
                });
        builder.Services.AddAuthorization(options =>
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .AddAuthenticationSchemes(ApiKeyAuthenticationHandler.SchemeName)
                .AddRequirements(ApiKeyFallbackAuthorizationRequirement.Instance)
                .Build());
        builder.Services.AddSingleton<IAuthorizationHandler, ApiKeyFallbackAuthorizationHandler>();
        builder.Services.Configure<DiagnosticsFeatureFlagsOptions>(
            builder.Configuration.GetSection(DiagnosticsFeatureFlagsOptions.SectionName));
        builder.Services.AddRequestDecompression();
        builder.Services.Configure<RequestBodyBufferingOptions>(
            builder.Configuration.GetSection(RequestBodyBufferingOptions.SectionName));
        builder.Services.Configure<LlmHealthCheckOptions>(
            builder.Configuration.GetSection("LlmHealthCheck"));
        builder.Services.AddServerCors(builder.Configuration);
        builder.Services.AddOutputCache(options =>
        {
            options.AddBasePolicy(policy => policy.NoCache());
            options.AddPolicy(OutputCachePolicyNames.VersionMetadata, policy => policy
                .Expire(TimeSpan.FromMinutes(10))
                .SetVaryByQuery("*")
                .SetVaryByHeader("Accept"));
            options.AddPolicy(OutputCachePolicyNames.WeatherSample, policy => policy
                .Expire(TimeSpan.FromSeconds(30))
                .SetVaryByQuery("*")
                .SetVaryByHeader("Accept"));
        });
        builder.Services.AddGrpc();
        builder.Services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.Providers.Add<BrotliCompressionProvider>();
            options.Providers.Add<GzipCompressionProvider>();
        });
        builder.Services
            .AddMcpServer(options =>
            {
                options.ServerInfo = new() { Name = "ChurchBulletin", Version = McpServerApplication.ResolveServerVersion() };
            })
            .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless)
            .WithTools<WorkOrderTools>()
            .WithTools<EmployeeTools>()
            .WithResources<ReferenceResources>();
    }

    private static void RegisterNServiceBus(WebApplicationBuilder builder)
    {
        var endpointConfiguration = new EndpointConfiguration("UI.Server");
        endpointConfiguration.UseSerialization<SystemJsonSerializer>();
        endpointConfiguration.EnableInstallers();
        endpointConfiguration.EnableOpenTelemetry();

        var sqlConnectionString = builder.Configuration.GetConnectionString("SqlConnectionString") ?? "";
        if (ShouldUseLearningTransport(sqlConnectionString))
        {
            endpointConfiguration.UseTransport<LearningTransport>();
        }
        else
        {
            var transport = endpointConfiguration.UseTransport<SqlServerTransport>();
            transport.ConnectionString(sqlConnectionString);
            transport.DefaultSchema("nServiceBus");
            transport.Transactions(TransportTransactionMode.TransactionScope);
        }

        var conventions = new MessagingConventions();
        endpointConfiguration.Conventions().Add(conventions);
        // Worker hosts WorkOrderProcessing; scanning Worker.dll here discovers sagas without
        // matching persistence when LearningTransport is used (unit/integration hosts).
        endpointConfiguration.AssemblyScanner().ExcludeAssemblies("Worker.dll");
        builder.Host.UseNServiceBus(_ => endpointConfiguration);
    }

    private static void ConfigurePipeline(WebApplication app)
    {
        app.UseSerilogShutdown();
        app.MapDefaultEndpoints();
        app.UseMiddleware<HttpRequestMetricsMiddleware>();
        app.UseCorrelationId();
        app.UseWhen(
            context => ProblemDetailsPaths.IsMachineOriented(context.Request.Path),
            branch => branch.UseExceptionHandler(new ExceptionHandlerOptions
            {
                ExceptionHandler = context =>
                    ProblemDetailsExceptionHandler.HandleAsync(context, app.Environment)
            }));

        UseProductionExceptionHandling(app);
        app.UseRequestDecompression();
        app.UseResponseCompression();
        // Static web assets (incl. _framework/blazor.web.js + app css/js) are served by
        // MapStaticAssets() below — Blazor Web App unified model, not standalone WASM.
        // Blazor Web App maps only declared @page routes. Unmatched browser URLs
        // otherwise return an empty 404. Re-execute before routing so /not-found
        // is selected. API and MCP paths keep their problem-details 404 responses.
        app.UseWhen(
            context => !ProblemDetailsPaths.IsMachineOriented(context.Request.Path),
            branch => branch.UseStatusCodePagesWithReExecute("/not-found"));
        app.UseRouting();
        app.UseWhen(
            context => ApiRateLimitingExtensions.ShouldApplyToPath(context.Request.Path),
            branch => branch.UseRequestTimeouts());
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseMachineClientStatusCodeProblemDetails();

        if (app.Services.IsServerCorsActive())
        {
            app.UseCors(ServerCorsOptions.PolicyName);
        }

        app.UseWebSockets();
        app.UseMiddleware<RealtimeNotificationWebSocketMiddleware>();
        MapTestingEndpoints(app);
        app.UseRequestBodyBuffering();
        app.UseMiddleware<IdempotencyMiddleware>();
        app.UseMiddleware<WebServiceMessageValidationMiddleware>();
        app.UseRateLimiter();
        app.UseOutputCache();
        app.MapRazorPages();
        MapTrivialApiEndpoints(app);
        MapApiControllers(app);
        MapIdempotencyProbes(app);
        app.MapGrpcService<WorkOrdersGrpcService>();
        app.MapMcp("/mcp");

        MapBlazorWebApp(app);
        MapDemoAndHealthEndpoints(app);
    }

    private static void UseProductionExceptionHandling(WebApplication app)
    {
        if (app.Environment.IsEnvironment("Testing"))
        {
            return;
        }

        app.UseExceptionHandler("/Error");
        app.UseHsts();
        app.UseHttpsRedirection();
    }

    private static void MapBlazorWebApp(WebApplication app)
    {
        // Blazor Web App (unified model): serve fingerprinted static web assets
        // (@Assets in App.razor renders the matching URLs, incl. _framework/blazor.web.js)
        // and map the component routes. InteractiveAuto = InteractiveServer (prerender /
        // fallback) + InteractiveWebAssembly (hand-off). AdditionalAssemblies lets the
        // server discover + prerender the client-side screens (UI.Client) and shared
        // components (UI.Shared). Screens stay in those libraries; data flows via IBus.
        app.MapStaticAssets();
        app.UseAntiforgery();
        // Page [Authorize] is enforced by AuthorizeRouteView after the browser session
        // is restored. HTTP authorization stays anonymous here so a hard navigation to
        // an authorized page is not rejected by the API-key scheme with 401.
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode()
            .AddInteractiveWebAssemblyRenderMode()
            .AddAdditionalAssemblies(
                typeof(ClearMeasure.Bootcamp.UI.Client.Routes).Assembly,
                typeof(ClearMeasure.Bootcamp.UI.Shared.MainLayout).Assembly)
            .AllowAnonymous();
    }

    private static void MapDemoAndHealthEndpoints(WebApplication app)
    {
        // S5: Only expose demo endpoints in Development or Testing environments
        if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
        {
            app.MapGet("/_demo/setneedsreboot/{value:bool}", (bool value) =>
            {
                NeedsRebootHealthCheck.NeedsReboot = value;
                return Results.Text($"NeedsReboot set to {value}");
            });
        }

        app.MapGet("/_version", () =>
        {
            var version = Assembly.GetExecutingAssembly()
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            return Results.Json(new { version });
        }).CacheOutput(OutputCachePolicyNames.VersionMetadata);
        app.MapHealthChecks("_healthcheck");
        app.MapHealthChecks("_healthcheck/detailed", new HealthCheckOptions
        {
            ResponseWriter = DetailedHealthCheckResponseWriter.WriteAsync
        });
    }

    private static void MapTestingEndpoints(WebApplication app)
    {
        if (!string.Equals(app.Environment.EnvironmentName, "Testing", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        app.MapGet("/_test/compression-probe", () => Results.Text(new string('A', 4096), "text/plain; charset=utf-8"));
        app.MapGet(
            "/_test/realtime/connection-count",
            (IRealtimeNotificationHub hub) => Results.Json(new { count = hub.ConnectionCount }));
        app.MapPost("/_test/body-buffer-probe", async (HttpRequest request, CancellationToken cancellationToken) =>
        {
            using var firstReader = new StreamReader(request.Body, leaveOpen: true);
            var first = await firstReader.ReadToEndAsync(cancellationToken);
            if (request.Body.CanSeek)
            {
                request.Body.Position = 0;
            }

            using var secondReader = new StreamReader(request.Body, leaveOpen: true);
            var second = await secondReader.ReadToEndAsync(cancellationToken);
            return Results.Json(new { first, second });
        });
        app.MapPost("/__test/request-body-echo", EchoRequestBodyAsync);
        app.MapGet(
                "/api/_test/request-timeout-probe",
                async (HttpContext httpContext) =>
                {
                    await Task.Delay(TimeSpan.FromSeconds(30), httpContext.RequestAborted);
                    return Results.Ok();
                })
            .WithRequestTimeout(TimeSpan.FromMilliseconds(500));
    }

    private static async Task EchoRequestBodyAsync(HttpContext httpContext)
    {
        httpContext.Response.ContentType = "text/plain; charset=utf-8";
        using var reader = new StreamReader(httpContext.Request.Body);
        await httpContext.Response.WriteAsync(await reader.ReadToEndAsync());
    }

    private static void MapApiControllers(WebApplication app)
    {
        var apiControllers = app.MapControllers();
        ApiControllerMapping.ApplyRequestTimeout(app, apiControllers);
        ApiControllerMapping.ApplyCorsWhenActive(app, apiControllers);
    }

    private static void MapTrivialApiEndpoints(WebApplication app)
    {
        app.MapTrivialEndpoints();
    }

    private static void MapIdempotencyProbes(WebApplication app)
    {
        if (!string.Equals(app.Environment.EnvironmentName, "Testing", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        static IResult Probe(IdempotencyProbeState state) =>
            Results.Text($"count={state.Next()}", "text/plain; charset=utf-8");
        app.MapPost("/api/_test/idempotency-probe", Probe);
        app.MapPut("/api/_test/idempotency-probe", Probe);
    }

}
