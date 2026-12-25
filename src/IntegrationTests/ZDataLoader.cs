using ClearMeasure.Bootcamp.TestSupport;

namespace ClearMeasure.Bootcamp.IntegrationTests;

/// <summary>
/// NUnit <see cref="SetUpFixture"/> that seeds demo data before any IntegrationTests test runs. The seeding logic
/// itself lives in <see cref="ZDataLoader"/> (TestSupport library) so AcceptanceTests can reuse it without
/// referencing this test project; this wrapper keeps the fixture discoverable by the NUnit adapter, which only
/// scans SetUpFixtures in the test assembly under test.
/// </summary>
[SetUpFixture]
public class ZDataLoaderFixture
{
    /// <summary>
    /// Cleans the database, seeds demo employees and Christmas concert work orders.
    /// Called automatically by <see cref="RunBeforeAnyTests"/> and available for
    /// tests that need to reset shared state explicitly.
    /// </summary>
    public static void LoadData() => ZDataLoader.LoadData();

    [OneTimeSetUp]
    public void RunBeforeAnyTests() => LoadData();
}