using Bunit;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;

public class WorkOrderPrintTests
{
    private static BunitContext CreateContext(params (string Key, string Value)[] flagOverrides)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.SetupVoid("window.print", _ => true);
        ctx.Services.AddSingleton<ClearMeasure.Bootcamp.Core.IBus>(new StubBus());
        ctx.Services.AddSingleton<Palermo.BlazorMvc.IUiBus>(new StubUiBus());

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(flagOverrides.ToDictionary(o => o.Key, o => (string?)o.Value))
            .Build();
        ctx.Services.AddSingleton(new FeatureFlagService(configuration));

        return ctx;
    }

    [Test]
    public async Task ShouldRenderWorkOrderFields_When_WorkOrderFound()
    {
        await using var ctx = CreateContext();

        var component = ctx.Render<WorkOrderPrint>(p => p.Add(x => x.Id, "WO-001"));

        component.Find($"[data-testid='{WorkOrderPrint.Elements.WorkOrderNumber}']").TextContent.ShouldBe("WO-001");
        component.Find($"[data-testid='{WorkOrderPrint.Elements.Title}']").TextContent.ShouldBe("Fix broken door");
        component.Find($"[data-testid='{WorkOrderPrint.Elements.Status}']").TextContent
            .ShouldBe(WorkOrderStatus.Draft.FriendlyName);
    }

    [Test]
    public async Task ShouldRenderQrCode_When_QrCodesFlagEnabled()
    {
        await using var ctx = CreateContext();

        var component = ctx.Render<WorkOrderPrint>(p => p.Add(x => x.Id, "WO-001"));

        var qr = component.Find($"[data-testid='{WorkOrderPrint.Elements.QrCode}']");
        qr.ShouldNotBeNull();
        component.FindAll("svg").ShouldNotBeEmpty();
    }

    [Test]
    public async Task ShouldNotRenderQrCode_When_QrCodesFlagDisabled()
    {
        await using var ctx = CreateContext(("FeatureFlags:qr-codes", "false"));

        var component = ctx.Render<WorkOrderPrint>(p => p.Add(x => x.Id, "WO-001"));

        component.Find($"[data-testid='{WorkOrderPrint.Elements.Title}']").TextContent.ShouldBe("Fix broken door");
        component.FindAll($"[data-testid='{WorkOrderPrint.Elements.QrCode}']").ShouldBeEmpty();
        component.FindAll("svg").ShouldBeEmpty();
    }
}