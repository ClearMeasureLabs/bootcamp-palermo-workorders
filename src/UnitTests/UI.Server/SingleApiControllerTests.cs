using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.Events;
using ClearMeasure.Bootcamp.Core.Messaging;
using ClearMeasure.Bootcamp.UI.Server.Controllers;
using MediatR;
using Shouldly;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core.Queries;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

[TestFixture]
public class SingleApiControllerTests
{
    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        RemotableTypeAllowlist.Register(typeof(EmployeeGetAllQuery), typeof(UserLoggedInEvent));
    }

    [Test]
    public async Task Should_Post_ReturnSerializedResponse_ForRemotableRequest()
    {
        var expectedEmployees = new[] { new Employee("hsimpson", "Homer", "Simpson", "homer@test.com") };
        var stubBus = new StubBus();
        stubBus.SetSendResponse(expectedEmployees);
        var controller = new SingleApiController(stubBus);
        var request = new EmployeeGetAllQuery();
        var message = new WebServiceMessage(request);

        var json = await controller.Post(message);

        var responseMessage = JsonSerializer.Deserialize<WebServiceMessage>(json)!;
        var result = (Employee[])responseMessage.GetBodyObject();
        result.Length.ShouldBe(1);
        result[0].UserName.ShouldBe("hsimpson");
    }

    [Test]
    public async Task Should_Post_PublishAndReturnEmptyMessage_ForRemotableEvent()
    {
        var stubBus = new StubBus();
        var controller = new SingleApiController(stubBus);
        var loginEvent = new UserLoggedInEvent("testuser");
        var message = new WebServiceMessage(loginEvent);

        var json = await controller.Post(message);

        stubBus.LastPublishedNotification.ShouldBeOfType<UserLoggedInEvent>();
        ((UserLoggedInEvent)stubBus.LastPublishedNotification!).UserName.ShouldBe("testuser");
        var responseMessage = JsonSerializer.Deserialize<WebServiceMessage>(json)!;
        responseMessage.Body.ShouldBeEmpty();
    }

    [Test]
    public async Task Should_Post_PublishViaBusNotSend_ForRemotableEvent()
    {
        var stubBus = new StubBus();
        var controller = new SingleApiController(stubBus);
        var loginEvent = new UserLoggedInEvent("testuser");
        var message = new WebServiceMessage(loginEvent);

        await controller.Post(message);

        stubBus.LastPublishedNotification.ShouldNotBeNull();
        stubBus.LastSentObject.ShouldBeNull();
    }

    [Test]
    public async Task Should_Post_ReturnEmptyTypedWebServiceMessage_ForRemotableEvent()
    {
        var stubBus = new StubBus();
        var controller = new SingleApiController(stubBus);
        var loginEvent = new UserLoggedInEvent("testuser");
        var message = new WebServiceMessage(loginEvent);

        var json = await controller.Post(message);

        var responseMessage = JsonSerializer.Deserialize<WebServiceMessage>(json)!;
        responseMessage.Body.ShouldBeEmpty();
        responseMessage.TypeName.ShouldBeEmpty();
    }

    [Test]
    public async Task Should_Post_Throw_ForNonRemotableObject()
    {
        var stubBus = new StubBus();
        var controller = new SingleApiController(stubBus);
        var payload = new NonRemotableObject { Value = "test" };
        payload.Value.ShouldBe("test");
        var message = new WebServiceMessage(payload);

        // S2 fix: non-allowlisted type is rejected at deserialization time (400-equivalent)
        // instead of being deserialized and then rejected by the controller's type check.
        var thrown = await Should.ThrowAsync<InvalidOperationException>(
            async () => await controller.Post(message));
        thrown.Message.ShouldContain("not on the remotable type allowlist");
        stubBus.LastSentObject.ShouldBeNull();
    }

    [Test]
    public async Task Should_Post_SendBodyObjectToBus_ForRemotableRequest()
    {
        var stubBus = new StubBus();
        stubBus.SetSendResponse(Array.Empty<Employee>());
        var controller = new SingleApiController(stubBus);
        var request = new EmployeeGetAllQuery();
        var message = new WebServiceMessage(request);

        await controller.Post(message);

        stubBus.LastSentObject.ShouldBeOfType<EmployeeGetAllQuery>();
    }

    [Test]
    public async Task Should_Post_Throw_WhenBusReturnsNull_ForRemotableRequest()
    {
        var stubBus = new StubBus();
        stubBus.SetSendResponse(null);
        var controller = new SingleApiController(stubBus);
        var request = new EmployeeGetAllQuery();
        var message = new WebServiceMessage(request);

        await Should.ThrowAsync<InvalidOperationException>(async () => await controller.Post(message));
    }

    private class StubBus : IBus
    {
        private object? _sendResponse;
        public object? LastSentObject { get; private set; }
        public object? LastPublishedNotification { get; private set; }

        public void SetSendResponse(object? response)
        {
            _sendResponse = response;
        }

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            throw new NotImplementedException();
        }

        public Task<object?> Send(object request)
        {
            LastSentObject = request;
            return Task.FromResult(_sendResponse);
        }

        public Task Publish(INotification notification)
        {
            LastPublishedNotification = notification;
            return Task.CompletedTask;
        }
    }

    private class NonRemotableObject
    {
        public string Value { get; init; } = "";
    }
}
