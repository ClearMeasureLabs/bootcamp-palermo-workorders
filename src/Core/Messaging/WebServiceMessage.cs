// ReSharper disable PropertyCanBeMadeInitOnly.Global -- Qodana P5 (#9440): NHibernate proxy / System.Text.Json set-by-convention requires mutable setters

using System.Text.Json;

namespace ClearMeasure.Bootcamp.Core.Messaging;

public class WebServiceMessage
{
    private readonly JsonSerializerOptions _jsonSerializerOptions =
        new(JsonSerializerDefaults.General) { IncludeFields = false };

    public string Body { get; set; } = "";
    public string TypeName { get; set; } = "";

    public WebServiceMessage()
    {
    }

    public WebServiceMessage(object request)
    {
        Body = GetBody(request);
        TypeName = request.GetType().FullName + ", " + request.GetType().Assembly.GetName().Name;
    }

    public string GetBody(object request)
    {
        var body = JsonSerializer.Serialize(request, request.GetType(),
            _jsonSerializerOptions);
        return body;
    }

    public string GetJson()
    {
        return JsonSerializer.Serialize(this, GetType(), _jsonSerializerOptions);
    }

    public object GetBodyObject()
    {
        var type = ResolveType();
        var value = Body;
        return JsonSerializer.Deserialize(value, type, _jsonSerializerOptions)!;
    }

    /// <summary>
    /// Resolves <see cref="TypeName"/> against the <see cref="RemotableTypeAllowlist"/>.
    /// Rejects unknown types with a <see cref="InvalidOperationException"/> so callers
    /// (SingleApiController, validation middleware) can map it to 400 Bad Request.
    /// </summary>
    internal Type ResolveType()
    {
        if (string.IsNullOrWhiteSpace(TypeName))
        {
            throw new InvalidOperationException(
                "WebServiceMessage.TypeName is required to resolve the deserialization target type.");
        }

        if (!RemotableTypeAllowlist.IsAllowed(TypeName))
        {
            throw new InvalidOperationException(
                $"Message type '{TypeName}' is not on the remotable type allowlist.");
        }

        var type = Type.GetType(TypeName, throwOnError: true)
            ?? throw new InvalidOperationException(
                $"Allowlisted type '{TypeName}' could not be resolved.");

        return type;
    }
}
