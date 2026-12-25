using System.ComponentModel;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.McpServer.Contracts;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ClearMeasure.Bootcamp.McpServer.Tools;

[McpServerToolType]
public class EmployeeTools
{
    [McpServerTool(Name = "list-employees", UseStructuredContent = true), Description("Lists all employees in the system with their username, name, email, and roles.")]
    public static async Task<IReadOnlyList<EmployeeDto>> ListEmployees(IBus bus)
    {
        var employees = await bus.Send(new EmployeeGetAllQuery());
        return employees.Select(EmployeeDto.FromEmployee).ToArray();
    }

    [McpServerTool(Name = "get-employee", UseStructuredContent = true), Description("Retrieves a single employee by username.")]
    public static async Task<EmployeeDto> GetEmployee(
        IBus bus,
        [Description("The employee's username")] string username)
    {
        try
        {
            var employee = await bus.Send(new EmployeeByUserNameQuery(username));
            return EmployeeDto.FromEmployee(employee);
        }
        catch (InvalidOperationException)
        {
            throw new McpException($"No employee found with username '{username}'.");
        }
    }
}