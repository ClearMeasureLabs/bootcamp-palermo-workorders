using ClearMeasure.Bootcamp.Core.Messaging;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Messaging;

[TestFixture]
public class RemotableTypeAllowlistResponseTests
{
    [Test]
    public void GetBodyObject_DictionaryStringInt_ShouldRoundTrip()
    {
        var payload = new Dictionary<string, int> { ["Draft"] = 2 };
        var message = new WebServiceMessage(payload);

        var result = message.GetBodyObject().ShouldBeOfType<Dictionary<string, int>>();

        result.Count.ShouldBe(1);
        result["Draft"].ShouldBe(2);
    }

    [Test]
    public void GetBodyObject_ChatClientConfigTypeName_ShouldPassAllowlist()
    {
        var message = new WebServiceMessage
        {
            TypeName = "ClearMeasure.Bootcamp.LlmGateway.ChatClientConfig, ClearMeasure.Bootcamp.LlmGateway",
            Body = """{"AiOpenAiApiKey":"","AiOpenAiUrl":"","AiOpenAiModel":""}"""
        };

        try
        {
            var result = message.GetBodyObject();
            result.ShouldNotBeNull();
        }
        catch (Exception ex) when (ex is not InvalidOperationException ||
                                   !ex.Message.Contains("allowlist", StringComparison.Ordinal))
        {
            // Type.GetType needs the LlmGateway assembly loaded. A resolve failure is
            // acceptable here; an allowlist rejection is not.
            ex.Message.ShouldNotContain("not on the remotable type allowlist");
        }
    }

    [Test]
    public void GetBodyObject_EmployeeArray_ShouldRoundTrip()
    {
        var payload = new[] { new ClearMeasure.Bootcamp.Core.Model.Employee { UserName = "tlovejoy" } };
        var message = new WebServiceMessage(payload);

        var result = message.GetBodyObject().ShouldBeOfType<ClearMeasure.Bootcamp.Core.Model.Employee[]>();

        result.Length.ShouldBe(1);
        result[0].UserName.ShouldBe("tlovejoy");
    }

    [Test]
    public void GetBodyObject_UnknownType_ShouldThrow()
    {
        var message = new WebServiceMessage
        {
            TypeName = "System.IO.FileInfo, System.Private.CoreLib",
            Body = "{}"
        };

        var ex = Should.Throw<InvalidOperationException>(() => message.GetBodyObject());
        ex.Message.ShouldContain("allowlist");
    }
}
