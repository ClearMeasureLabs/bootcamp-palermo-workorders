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

        if (RemotableTypeAllowlist.IsAllowed(TypeName))
        {
            return ResolveAllowed(TypeName);
        }

        // Array payloads (e.g. Employee[], WeatherForecast[]) carry the element type name;
        // validate the element against the allowlist before resolving the array type.
        var elementType = GetArrayElementTypeOrNull(TypeName);
        if (elementType is not null && RemotableTypeAllowlist.IsAllowed(elementType))
        {
            return ResolveAllowed(TypeName);
        }

        throw new InvalidOperationException(
            $"Message type '{TypeName}' is not on the remotable type allowlist.");
    }

    private static Type ResolveAllowed(string typeName)
    {
        var type = Type.GetType(typeName, throwOnError: true)
            ?? throw new InvalidOperationException(
                $"Allowlisted type '{typeName}' could not be resolved.");
        return type;
    }

    private static string? GetArrayElementTypeOrNull(string typeName)
    {
        // TypeName format: "Namespace.ElementType[], AssemblyName" or "Namespace.ElementType[][], AssemblyName"
        if (!typeName.Contains("[]", StringComparison.Ordinal))
        {
            return null;
        }

        var typePart = StripArrayRanks(TypeNameWithoutAssembly(typeName));
        if (string.IsNullOrWhiteSpace(typePart))
        {
            return null;
        }

        return AttachAssemblyName(typeName, typePart);
    }

    private static string TypeNameWithoutAssembly(string typeName)
    {
        var commaIndex = typeName.IndexOf(',', StringComparison.Ordinal);
        return commaIndex >= 0 ? typeName[..commaIndex] : typeName;
    }

    private static string StripArrayRanks(string typePart)
    {
        while (typePart.EndsWith("[]", StringComparison.Ordinal))
        {
            typePart = typePart[..^2];
        }

        return typePart;
    }

    private static string AttachAssemblyName(string typeName, string typePart)
    {
        var commaIndex = typeName.IndexOf(',', StringComparison.Ordinal);
        if (commaIndex < 0)
        {
            return typePart;
        }

        return typePart + ", " + typeName[(commaIndex + 1)..].Trim();
    }
}
