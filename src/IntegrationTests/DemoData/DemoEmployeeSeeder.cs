using ClearMeasure.Bootcamp.DataAccess.Mappings;
using ClearMeasure.Bootcamp.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

// ReSharper disable once CheckNamespace -- outside ClearMeasure.Bootcamp.IntegrationTests on purpose: that namespace's
// SetUpFixture starts the test host (an NServiceBus endpoint that installs its queues), which must never run against
// the database of a deployed environment.
namespace ClearMeasure.Bootcamp.DemoData;

/// <summary>
/// NUnit-discoverable entry point for the demo data seeding. The insertion logic itself lives in
/// <see cref="DemoDataSeeder"/> (TestSupport library); this fixture exists so the explicit seed test stays discoverable
/// by the NUnit adapter, which only scans test assemblies. <see cref="SeedDemoEmployees"/> adds the demo data to the
/// database of any environment, for example from a deployment step. Seeding only inserts: a role whose name exists, an
/// employee whose user name exists and an existing employee-role link are left as they are, and nothing is updated or
/// deleted.
/// </summary>
[TestFixture]
public class DemoEmployeeSeeder
{
    /// <summary>
    /// Adds the demo employees to the database in ConnectionStrings:SqlConnectionString (appsettings.test.json, or the
    /// environment variable ConnectionStrings__SqlConnectionString) and writes the counts to the test output. Explicit:
    /// it runs only when selected by name, for example
    /// <c>dotnet test --filter FullyQualifiedName=ClearMeasure.Bootcamp.DemoData.DemoEmployeeSeeder.SeedDemoEmployees</c>.
    /// </summary>
    [Test]
    [Explicit("Writes to the database in ConnectionStrings:SqlConnectionString; run it by name to seed an environment.")]
    public void SeedDemoEmployees()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.test.json", true)
            .AddEnvironmentVariables()
            .Build();
        using var context = new DataContext(new TestDatabaseConfiguration(configuration));

        var result = Seed(context);

        TestContext.Out.WriteLine(result.ToSummary());
    }

    /// <summary>
    /// Inserts the demo roles, employees and employee-role links that the database does not have yet, in one
    /// transaction. Roles are matched by name and employees by user name; existing rows are never changed.
    /// </summary>
    public static DemoEmployeeSeedResult Seed(DbContext context) => DemoDataSeeder.Seed(context);
}