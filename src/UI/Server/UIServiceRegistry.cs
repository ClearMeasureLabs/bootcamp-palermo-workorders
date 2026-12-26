using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.Core.Validation;
using ClearMeasure.Bootcamp.UI.Server.Validation;
using ClearMeasure.Bootcamp.Core.Services.Impl;
using ClearMeasure.Bootcamp.DataAccess;
using ClearMeasure.Bootcamp.DataAccess.Mappings;
using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.McpServer;
using ClearMeasure.Bootcamp.UI.Api;
using ClearMeasure.Bootcamp.UI.Client;
using ClearMeasure.Bootcamp.UI.Server.Notifications;
using ClearMeasure.Bootcamp.UI.Shared.Authentication;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using FluentValidation;
using Lamar;
using MediatR;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using FunJeffreyCustomEventHealthCheck = ClearMeasure.Bootcamp.UI.Shared.FunJeffreyCustomEventHealthCheck;

namespace ClearMeasure.Bootcamp.UI.Server;

public class UiServiceRegistry : ServiceRegistry
{
    public UiServiceRegistry()
    {
        this.AddSingleton<IStartupFilter, TestingDatabaseStartupFilter>();
        this.AddValidatorsFromAssemblyContaining<WebServiceMessageValidator>();
        this.AddValidatorsFromAssemblyContaining<EmployeeGetAllQueryValidator>();

        this.AddScoped<DbContext, DataContext>(serviceRegistry =>
        {
            var env = serviceRegistry.GetService<IHostEnvironment>();
            var enableSensitiveDataLogging = env?.IsDevelopment() ?? false;
            return new DataContext(
                serviceRegistry.GetService<IDatabaseConfiguration>()!,
                enableSensitiveDataLogging,
                serviceRegistry.GetService<ILogger<DataContext>>());
        });

        this.AddSingleton<RealtimeNotificationHub>();
        this.AddSingleton<IRealtimeNotificationHub>(sp => sp.GetRequiredService<RealtimeNotificationHub>());

        // Register MediatR handlers from UI.Server assembly
        this.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<UiServiceRegistry>();
        });
        this.AddTransient<IBus>(provider =>
        {
            var mediator = provider.GetRequiredService<IMediator>();
            var hub = provider.GetRequiredService<IRealtimeNotificationHub>();
            return new ServerRealtimeBus(mediator, hub);
        });

        // Blazor Web App (InteractiveAuto): screens derive from AppComponentBase :
        // MvcComponentBase, which [Inject]s Palermo.BlazorMvc.IUiBus. The client registers
        // IUiBus→MvcBus for WASM activation; the SERVER must register it too so server-side
        // prerender (SSR half of the hand-off) can activate AppComponentBase-derived
        // components (Routes, layout, pages). Same DI-binding model as IBus above: screens
        // depend only on the abstraction; DI decides the implementation per hosting side.
        // LocalStorageUserSessionStore is safe during prerender: GetAsync returns null when
        // no JS runtime is available (anonymous session). After the Interactive Server circuit
        // starts, browser localStorage persists the login across page reload and WASM hand-off.
        this.AddScoped<Palermo.BlazorMvc.IUiBus>(_ =>
            new Palermo.BlazorMvc.MvcBus(
                Microsoft.Extensions.Logging.Abstractions.NullLogger<Palermo.BlazorMvc.MvcBus>.Instance));

        // Blazor Web App (InteractiveAuto) server-side prerender: UI.Shared components
        // (NavMenu, MainLayout, pages) inject the auth + UI services below. The client
        // registers them in UIClientServiceRegistry for WASM activation; the server must
        // register them too so the SSR/prerender half can activate the component tree.
        // Onion preserved — these are UI.Shared/UI.Client abstractions; no DataAccess reaches a screen.
        // Scoped: Interactive Server IJSRuntime is circuit-scoped, so a singleton store
        // would capture the first circuit and break later logins.
        this.AddScoped<IUserSessionStore, LocalStorageUserSessionStore>();
        this.AddScoped<CustomAuthenticationStateProvider>();
        this.AddScoped<AuthenticationStateProvider>(provider =>
            provider.GetRequiredService<CustomAuthenticationStateProvider>());
        this.AddScoped<IUserSession, UserSession>();
        // Scoped: each Interactive Server circuit has its own IJSRuntime. A singleton
        // would share one circuit's JS runtime and theme state across parallel users.
        this.AddScoped<ThemePreferenceService>();
        // Scoped: Interactive Server circuits must not share one user's search filters.
        this.AddScoped<WorkOrderSearchState>();

        this.AddTransient<IWorkOrderNumberGenerator, WorkOrderNumberGenerator>();
        // InteractiveAuto prerender activates UI.Shared screens on the server. Client
        // convention scanning registers Core services; the server scan does not include Core.
        this.AddTransient<IWorkOrderBuilder, WorkOrderBuilder>();

        // Register AI agent and background service
        this.AddTransient<WorkOrderReformatAgent>();
        this.AddHostedService<AutoReformatAgentService>();

        Scan(scanner =>
        {
            scanner.WithDefaultConventions();
            scanner.AssemblyContainingType<CanConnectToDatabaseHealthCheck>();
            scanner.AssemblyContainingType<HealthCheck>();
            scanner.AssemblyContainingType<Is64BitProcessHealthCheck>();
            scanner.AssemblyContainingType<CanConnectToLlmServerHealthCheck>();
            scanner.AssemblyContainingType<FunJeffreyCustomEventHealthCheck>();
            scanner.AssemblyContainingType<ToolProvider>();
            scanner.ConnectImplementationsToTypesClosing(typeof(IRequestHandler<,>));
            scanner.ConnectImplementationsToTypesClosing(typeof(INotificationHandler<>));
        });

        this.AddHealthChecks()
            .AddCheck<CanConnectToLlmServerHealthCheck>("LlmGateway")
            .AddCheck<CanConnectToDatabaseHealthCheck>("DataAccess")
            .AddCheck<Is64BitProcessHealthCheck>("Server")
            .AddCheck<HealthCheck>("API")
            .AddCheck<FunJeffreyCustomEventHealthCheck>("Jeffrey")
            .AddCheck<NeedsRebootHealthCheck>("NeedsReboot")
            .AddCheck<ProcessThreadCountHealthCheck>("ProcessThreadCount");

        this.AddSingleton<ILlmHealthCheckCache>(_ => new LlmHealthCheckCache());

        this.AddSingleton<IDetailedHealthReportProvider, DetailedHealthReportProvider>();
        this.AddSingleton<IHttpRequestMetricsCounter, HttpRequestMetricsCounter>();
    }
}