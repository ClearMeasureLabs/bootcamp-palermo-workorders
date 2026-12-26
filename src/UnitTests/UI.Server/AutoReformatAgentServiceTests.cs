using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.UI.Server;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

[TestFixture]
public class AutoReformatAgentServiceTests
{
    [Test]
    public void IsDisabled_ReturnsTrue_WhenConfigurationTrue()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["DISABLE_AUTO_REFORMAT_AGENT"] = "true" })
            .Build();

        AutoReformatAgentService.IsDisabled(config).ShouldBeTrue();
    }

    [Test]
    public void IsDisabled_ReturnsFalse_WhenConfigurationMissing()
    {
        var config = new ConfigurationBuilder().Build();
        AutoReformatAgentService.IsDisabled(config).ShouldBeFalse();
    }

    [Test]
    public async Task LoadDraftWorkOrdersAsync_ReturnsDraftOrders()
    {
        var workOrder = new WorkOrder { Number = "WO-1", Status = WorkOrderStatus.Draft };
        var bus = new StubDraftWorkOrderBus([workOrder]);

        var results = await AutoReformatAgentService.LoadDraftWorkOrdersAsync(bus);

        results.Length.ShouldBe(1);
        results[0].Number.ShouldBe("WO-1");
    }

    [Test]
    public async Task ReformatWorkOrdersAsync_DoesNotThrow_WhenNoDraftOrders()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IBus>(new StubDraftWorkOrderBus([]));
        services.AddSingleton(new WorkOrderReformatAgent(new ChatClientFactory(new StubUnavailableBus()), NullLogger<WorkOrderReformatAgent>.Instance));
        var provider = services.BuildServiceProvider();
        var service = new AutoReformatAgentService(
            provider,
            NullLogger<AutoReformatAgentService>.Instance,
            new ConfigurationBuilder().Build(),
            TimeProvider.System);

        await service.ReformatWorkOrdersAsync();
    }

    [Test]
    public async Task ExecuteAsync_ReturnsImmediately_WhenDisabled()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IBus>(new StubDraftWorkOrderBus([]));
        services.AddSingleton(new WorkOrderReformatAgent(new ChatClientFactory(new StubUnavailableBus()), NullLogger<WorkOrderReformatAgent>.Instance));
        var provider = services.BuildServiceProvider();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["DISABLE_AUTO_REFORMAT_AGENT"] = "true" })
            .Build();
        var service = new AutoReformatAgentService(
            provider,
            NullLogger<AutoReformatAgentService>.Instance,
            config,
            TimeProvider.System);

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);
    }

    [Test]
    public async Task ExecuteAsync_ExitsLoop_WhenCancelledDuringDelay()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IBus>(new StubDraftWorkOrderBus([]));
        services.AddSingleton(new WorkOrderReformatAgent(new ChatClientFactory(new StubUnavailableBus()), NullLogger<WorkOrderReformatAgent>.Instance));
        var provider = services.BuildServiceProvider();
        var service = new AutoReformatAgentService(
            provider,
            NullLogger<AutoReformatAgentService>.Instance,
            new ConfigurationBuilder().Build(),
            TimeProvider.System);

        using var cts = new CancellationTokenSource();
        var start = service.StartAsync(cts.Token);
        await Task.Delay(50, CancellationToken.None);
        await cts.CancelAsync();
        await service.StopAsync(CancellationToken.None);
        await start;
    }

    [Test]
    public async Task ExecuteAsync_Continues_WhenDraftQueryThrowsHttpRequestException()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IBus>(new StubHttpRequestBus());
        services.AddSingleton(new WorkOrderReformatAgent(new ChatClientFactory(new StubUnavailableBus()), NullLogger<WorkOrderReformatAgent>.Instance));
        var provider = services.BuildServiceProvider();
        var service = new AutoReformatAgentService(
            provider,
            NullLogger<AutoReformatAgentService>.Instance,
            new ConfigurationBuilder().Build(),
            TimeProvider.System);

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        await service.StartAsync(cts.Token);
        await Task.Delay(80, CancellationToken.None);
        await service.StopAsync(CancellationToken.None);
    }

    [Test]
    public async Task ExecuteAsync_Continues_WhenReformatThrowsThenCancelled()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IBus>(new StubThrowingBus());
        services.AddSingleton(new WorkOrderReformatAgent(new ChatClientFactory(new StubUnavailableBus()), NullLogger<WorkOrderReformatAgent>.Instance));
        var provider = services.BuildServiceProvider();
        var service = new AutoReformatAgentService(
            provider,
            NullLogger<AutoReformatAgentService>.Instance,
            new ConfigurationBuilder().Build(),
            TimeProvider.System);

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        await service.StartAsync(cts.Token);
        await Task.Delay(50, CancellationToken.None);
        await service.StopAsync(CancellationToken.None);
    }

    [Test]
    public async Task ReformatWorkOrdersAsync_ProcessesDrafts_WhenAgentReturnsNull()
    {
        var workOrder = new WorkOrder { Number = "WO-2", Status = WorkOrderStatus.Draft, Title = "t", Description = "d" };
        var services = new ServiceCollection();
        services.AddSingleton<IBus>(new StubDraftWorkOrderBus([workOrder]));
        services.AddSingleton(new WorkOrderReformatAgent(new ChatClientFactory(new StubUnavailableBus()), NullLogger<WorkOrderReformatAgent>.Instance));
        var provider = services.BuildServiceProvider();
        var service = new AutoReformatAgentService(
            provider,
            NullLogger<AutoReformatAgentService>.Instance,
            new ConfigurationBuilder().Build(),
            TimeProvider.System);

        await service.ReformatWorkOrdersAsync();
    }

    private sealed class StubHttpRequestBus : IBus
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request) =>
            throw new HttpRequestException("draft-query-unavailable");

        public Task<object?> Send(object request) => throw new NotSupportedException();

        public Task Publish(INotification notification) => throw new NotSupportedException();
    }

    private sealed class StubThrowingBus : IBus
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request) =>
            throw new InvalidOperationException("reformat-query-failed");

        public Task<object?> Send(object request) => throw new NotSupportedException();

        public Task Publish(INotification notification) => throw new NotSupportedException();
    }

    private sealed class StubDraftWorkOrderBus(WorkOrder[] workOrders) : IBus
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            if (request is WorkOrderSpecificationQuery)
            {
                return Task.FromResult((TResponse)(object)workOrders);
            }

            throw new NotSupportedException();
        }

        public Task<object?> Send(object request) => throw new NotSupportedException();

        public Task Publish(INotification notification) => throw new NotSupportedException();
    }

    private sealed class StubUnavailableBus : IBus
    {
        // B4 (53b7ae0d): WorkOrderReformatAgent.RunAsync now only catches HttpRequestException,
        // so the stub must throw that type for the agent to return null gracefully.
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request) =>
            throw new HttpRequestException("chat client unavailable");

        public Task<object?> Send(object request) => throw new HttpRequestException("chat client unavailable");

        public Task Publish(INotification notification) => throw new NotSupportedException();
    }
}
