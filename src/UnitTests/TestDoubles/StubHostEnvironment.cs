using Microsoft.Extensions.Hosting;

namespace ClearMeasure.Bootcamp.UnitTests.TestDoubles;

/// <summary>
/// Shared stub host environment for unit tests.
/// </summary>
public class StubHostEnvironment(string environmentName = "Test") : IHostEnvironment
{
    public string EnvironmentName { get; set; } = environmentName;
    public string ApplicationName { get; set; } = "TestApp";
    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
    public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = 
        new Microsoft.Extensions.FileProviders.NullFileProvider();
}