using Microsoft.Extensions.Configuration;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests;

[TestFixture]
public class TestHostConfigurationTests
{
    [Test]
    public void ShouldReadVariableFromConfigFile()
    {
        var config = TestHost.GetRequiredService<IConfiguration>();
        var key = config.GetValue<string>("ConnectionStrings:SqlConnectionString");
        key.ShouldNotBeNullOrEmpty();
        TestContext.Out.WriteLine(key);
    }

    [Test]
    public void ShouldReadVariableFromEnvironmentVariable()
    {
        var keyName = "ConnectionStrings:TestConnectionString";
        var config = TestHost.GetRequiredService<IConfiguration>();
        var testValue = "test value " + Guid.NewGuid().ToString("N");
        config.GetValue<string>(keyName).ShouldNotBe(testValue);
        TestContext.Out.WriteLine(testValue);

        try
        {
            Environment.SetEnvironmentVariable(keyName, testValue, EnvironmentVariableTarget.Process);
            var foundVariable = Environment.GetEnvironmentVariable(keyName);
            foundVariable.ShouldBe(testValue);

            config = TestHost.GetRequiredService<IConfiguration>();
            (config as IConfigurationRoot)?.Reload();
            var key = config.GetValue<string>(keyName);
            key.ShouldBe(testValue);

            config.GetConnectionString("TestConnectionString").ShouldBe(testValue);
        }
        finally
        {
            Environment.SetEnvironmentVariable(keyName, null, EnvironmentVariableTarget.Process);
        }
    }
}