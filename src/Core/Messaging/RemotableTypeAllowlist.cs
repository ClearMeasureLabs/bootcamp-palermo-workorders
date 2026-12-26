using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ClearMeasure.Bootcamp.Core.Messaging;

/// <summary>
/// Allowlist of types that may be deserialized from a <see cref="WebServiceMessage"/>.
/// <para>
/// Security (S2): <see cref="WebServiceMessage.GetBodyObject"/> previously called
/// <c>Type.GetType(TypeName, true)</c> on a client-controlled string, letting an attacker
/// name any loadable type for deserialization. This allowlist restricts TypeName to
/// known remotable request/event types and the response DTOs that cross the same
/// remoting boundary.
/// </para>
/// <para>
/// Extensions register additional types via <see cref="Register"/>, called once at host
/// startup from the service-registry layer (UI.Server, Worker) so that assemblies which
/// Core cannot reference (e.g. LlmGateway, UI.Client) still participate.
/// </para>
/// </summary>
public static class RemotableTypeAllowlist
{
    private static readonly HashSet<string> AllowedTypeNames = new(StringComparer.Ordinal);
    private static readonly Lock RegistrationLock = new();
    private static bool _initialized;

    /// <summary>
    /// Returns <c>true</c> when <paramref name="typeName"/> names a type on the allowlist.
    /// </summary>
    internal static bool IsAllowed(string typeName)
    {
        EnsureInitialized();
        lock (RegistrationLock)
        {
            return AllowedTypeNames.Contains(typeName);
        }
    }

    /// <summary>
    /// Registers a type as remotable. Called once at host startup from the
    /// service-registry layer for types in assemblies Core cannot reference,
    /// and by test setups that need private stub types to round-trip.
    /// </summary>
    /// <typeparam name="T">The remotable type to register.</typeparam>
    public static void Register<T>()
    {
        var name = BuildTypeName(typeof(T));
        lock (RegistrationLock)
        {
            AllowedTypeNames.Add(name);
        }
    }

    /// <summary>
    /// Registers a set of remotable types.
    /// </summary>
    /// <param name="types">The types to register.</param>
    public static void Register(params Type[] types)
    {
        lock (RegistrationLock)
        {
            foreach (var type in types)
            {
                AllowedTypeNames.Add(BuildTypeName(type));
            }
        }
    }

    private static string BuildTypeName(Type type) =>
        type.FullName + ", " + type.Assembly.GetName().Name;

    private static void EnsureInitialized()
    {
        if (_initialized)
        {
            return;
        }

        lock (RegistrationLock)
        {
            if (_initialized)
            {
                return;
            }

            // --- IRemotableRequest implementations in Core ---
            Add<ClearMeasure.Bootcamp.Core.Queries.EmployeeByUserNameQuery>();
            Add<ClearMeasure.Bootcamp.Core.Queries.EmployeeGetAllQuery>();
            Add<ClearMeasure.Bootcamp.Core.Queries.ForecastQuery>();
            Add<ClearMeasure.Bootcamp.Core.Queries.WorkOrderAttachmentsQuery>();
            Add<ClearMeasure.Bootcamp.Core.Queries.WorkOrderByNumberQuery>();
            Add<ClearMeasure.Bootcamp.Core.Queries.WorkOrderSpecificationQuery>();
            Add<ClearMeasure.Bootcamp.Core.Queries.WorkOrderCountByStatusQuery>();
            Add<ClearMeasure.Bootcamp.Core.Queries.ApplicationChatQuery>();
            Add<ClearMeasure.Bootcamp.Core.HealthCheckRemotableRequest>();
            Add<ClearMeasure.Bootcamp.Core.Model.StateCommands.AddAttachmentMetadataCommand>();
            Add<ClearMeasure.Bootcamp.Core.Model.StateCommands.AssignedToCancelledCommand>();
            Add<ClearMeasure.Bootcamp.Core.Model.StateCommands.AssignedToInProgressCommand>();
            Add<ClearMeasure.Bootcamp.Core.Model.StateCommands.CreateDatedWorkOrdersCommand>();
            Add<ClearMeasure.Bootcamp.Core.Model.StateCommands.DraftToAssignedCommand>();
            Add<ClearMeasure.Bootcamp.Core.Model.StateCommands.InProgressToAssignedCommand>();
            Add<ClearMeasure.Bootcamp.Core.Model.StateCommands.InProgressToCompleteCommand>();
            Add<ClearMeasure.Bootcamp.Core.Model.StateCommands.SaveDraftCommand>();

            // --- IRemotableEvent implementations in Core ---
            Add<ClearMeasure.Bootcamp.Core.Model.Events.UserLoggedInEvent>();

            // --- Response DTOs that cross the remoting boundary ---
            // These are returned by the server inside WebServiceMessage.Body and
            // deserialized client-side via GetBodyObject().
            Add<ClearMeasure.Bootcamp.Core.Model.StateCommands.StateCommandResult>();
            Add<ClearMeasure.Bootcamp.Core.Model.StateCommands.CreateDatedWorkOrdersResult>();
            Add<ClearMeasure.Bootcamp.Core.Model.StateCommands.CreatedDatedWorkOrder>();
            Add<ClearMeasure.Bootcamp.Core.Queries.ApplicationChatResult>();
            Add<ClearMeasure.Bootcamp.Core.Queries.ChatHistoryMessage>();
            Add<ClearMeasure.Bootcamp.Core.Queries.WorkOrderChatResult>();
            Add<ClearMeasure.Bootcamp.Core.Model.WorkOrder>();
            Add<ClearMeasure.Bootcamp.Core.Model.WorkOrderAttachment>();
            Add<ClearMeasure.Bootcamp.Core.Model.WorkOrderStatus>();
            Add<ClearMeasure.Bootcamp.Core.Model.Employee>();
            Add<ClearMeasure.Bootcamp.Core.Model.Role>();
            Add<ClearMeasure.Bootcamp.Core.Model.WeatherForecast>();
            Add<HealthStatus>();

            // --- Primitive/common response payloads ---
            // Requests like EmployeeGetAllQuery return arrays (Employee[], WeatherForecast[])
            // and simple values (string) that cross the remoting boundary.
            Add<string>();
            Add<int>();
            Add<long>();
            Add<bool>();
            Add<double>();
            Add<float>();
            Add<decimal>();
            Add<Guid>();
            Add<DateTime>();
            Add<DateTimeOffset>();
            Add<DateOnly>();
            Add<TimeSpan>();
            Add<System.Collections.Generic.Dictionary<string, int>>();

            // --- LlmGateway remotable types (registered here via direct reference) ---
            // These live in LlmGateway which Core does not reference, but the
            // TypeName strings are well-known constants.
            AllowedTypeNames.Add("ClearMeasure.Bootcamp.LlmGateway.WorkOrderChatQuery, ClearMeasure.Bootcamp.LlmGateway");
            AllowedTypeNames.Add("ClearMeasure.Bootcamp.LlmGateway.ChatClientConfigQuery, ClearMeasure.Bootcamp.LlmGateway");
            AllowedTypeNames.Add("ClearMeasure.Bootcamp.LlmGateway.ChatClientConfig, ClearMeasure.Bootcamp.LlmGateway");
            AllowedTypeNames.Add("ClearMeasure.Bootcamp.UI.Client.HealthChecks.ServerHealthCheckQuery, ClearMeasure.Bootcamp.UI.Client");

            _initialized = true;
        }
    }

    private static void Add<T>()
    {
        AllowedTypeNames.Add(BuildTypeName(typeof(T)));
    }
}