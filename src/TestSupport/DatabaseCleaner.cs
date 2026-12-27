using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.DemoData;
using Microsoft.EntityFrameworkCore;

namespace ClearMeasure.Bootcamp.TestSupport;

/// <summary>
/// Static helper for cleaning database state in integration tests.
/// Extracted from DatabaseTests to avoid using test class as utility.
/// </summary>
public static class DatabaseCleaner
{
    /// <summary>
    /// Removes all entities from the database context.
    /// </summary>
    public static void Clean(DbContext context)
    {
        // Remove all entities in reverse dependency order
        RemoveRange<WorkOrderAttachment>(context);
        RemoveRange<WorkOrder>(context);
        ClearEmployeeRoles(context);
        RemoveRange<Employee>(context);
        RemoveRange<Role>(context);
        context.SaveChanges();
    }

    /// <summary>
    /// Detaches every <see cref="Employee"/> from its <see cref="Role"/> join rows before the
    /// employees are deleted, so SQL Server's <c>FK_EmployeeRoles_Employee</c> constraint does
    /// not reject the delete.
    /// </summary>
    private static void ClearEmployeeRoles(DbContext context)
    {
        var employees = context.Set<Employee>()
            .Include(e => e.Roles)
            .ToList();
        foreach (var employee in employees)
        {
            employee.Roles.Clear();
        }

        context.SaveChanges();
    }

    private static void RemoveRange<TEntity>(DbContext context) where TEntity : class
    {
        var entities = context.Set<TEntity>().ToList();
        if (entities.Count > 0)
        {
            context.RemoveRange(entities);
        }
    }
}

/// <summary>
/// Static helper for loading demo data in integration tests.
/// Extracted from DatabaseTests to avoid using test class as utility.
/// </summary>
public static class DemoDataLoader
{
    /// <summary>
    /// Seeds demo employees and Christmas concert work orders.
    /// </summary>
    public static void Load(DbContext context)
    {
        DemoDataSeeder.Seed(context);
    }
}