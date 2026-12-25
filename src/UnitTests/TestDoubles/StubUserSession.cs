using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Services;

namespace ClearMeasure.Bootcamp.UnitTests.TestDoubles;

/// <summary>
/// Shared stub user session for unit tests.
/// </summary>
public class StubUserSession(Employee? user = null) : IUserSession
{
    public Task<Employee?> GetCurrentUserAsync() => Task.FromResult<Employee?>(user);
}