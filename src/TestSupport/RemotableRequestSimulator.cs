using System.Text.Json;
using ClearMeasure.Bootcamp.Core.Messaging;

namespace ClearMeasure.Bootcamp.TestSupport;

/// <summary>
/// Round-trips an object through the <see cref="WebServiceMessage"/> JSON payload so tests can assert that a type
/// survives serialization the same way remote requests do. Extracted from RemotableRequestTests so UnitTests and
/// IntegrationTests can share it without referencing each other's test projects.
/// </summary>
public static class RemotableRequestSimulator
{
    public static object SimulateRemoteObject(object theObject)
    {
        var json = new WebServiceMessage(theObject).GetJson();
        var message = JsonSerializer.Deserialize<WebServiceMessage>(json);
        var rehydratedQuery = message!.GetBodyObject();
        return rehydratedQuery;
    }

    public static T SimulateRemoteObject<T>(T theObject)
    {
        return (T)SimulateRemoteObject((object)theObject! ?? throw new InvalidOperationException());
    }
}