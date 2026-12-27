using ClearMeasure.Bootcamp.UI.Shared.Authentication;
using Microsoft.JSInterop;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Client.Authentication;

[TestFixture]
public class LocalStorageUserSessionStoreTests
{
    private const string StorageKey = "bootcamp.userSession.username";

    [Test]
    public async Task ClearAsync_AfterSet_ShouldYieldNull()
    {
        var js = new StubLocalStorageJsRuntime();
        var store = new LocalStorageUserSessionStore(js);
        await store.SetAsync("tlovejoy");

        await store.ClearAsync();

        (await store.GetAsync()).ShouldBeNullOrEmpty();
        js.RemoveItemCalls.ShouldBe(1);
        js.GetItemCalls.ShouldBeGreaterThanOrEqualTo(1);
    }

    [Test]
    public async Task ClearAsync_ShouldThrow_WhenGetItemStillReturnsUsername()
    {
        var js = new StubLocalStorageJsRuntime { RefuseToRemove = true };
        var store = new LocalStorageUserSessionStore(js);
        await store.SetAsync("tlovejoy");

        var ex = await Should.ThrowAsync<InvalidOperationException>(store.ClearAsync);

        ex.Message.ShouldContain(StorageKey);
        (await store.GetAsync()).ShouldBe("tlovejoy");
    }

    [Test]
    public async Task ClearAsync_WhenReadbackFails_ShouldThrowWithStorageContext()
    {
        var jsException = new JSException("localStorage unavailable");
        var js = new StubLocalStorageJsRuntime { GetItemException = jsException };
        var store = new LocalStorageUserSessionStore(js);

        var ex = await Should.ThrowAsync<InvalidOperationException>(store.ClearAsync);

        ex.Message.ShouldContain(StorageKey);
        ex.InnerException.ShouldBe(jsException);
    }

    [Test]
    public async Task SetAsync_WhenStorageInteropFails_ShouldThrowWithStorageContext()
    {
        var jsException = new JSException("localStorage unavailable");
        var js = new StubLocalStorageJsRuntime { SetItemException = jsException };
        var store = new LocalStorageUserSessionStore(js);

        var ex = await Should.ThrowAsync<InvalidOperationException>(() => store.SetAsync("tlovejoy"));

        ex.Message.ShouldContain(StorageKey);
        ex.InnerException.ShouldBe(jsException);
    }

    [Test]
    public async Task GetAsync_WhenJsUnavailable_ShouldReturnNull()
    {
        var js = new StubLocalStorageJsRuntime
        {
            InvokeException = new InvalidOperationException(
                "JavaScript interop calls cannot be issued at this time.")
        };
        var store = new LocalStorageUserSessionStore(js);

        (await store.GetAsync()).ShouldBeNull();
    }

    [Test]
    public async Task SetAsync_WhenJsUnavailable_ShouldThrow()
    {
        var js = new StubLocalStorageJsRuntime
        {
            InvokeException = new InvalidOperationException(
                "JavaScript interop calls cannot be issued at this time.")
        };
        var store = new LocalStorageUserSessionStore(js);

        var ex = await Should.ThrowAsync<InvalidOperationException>(() => store.SetAsync("tlovejoy"));

        ex.Message.ShouldContain(StorageKey);
    }

    [Test]
    public async Task SetAsync_WhenJsBecomesAvailable_ShouldPersistUsername()
    {
        var js = new StubLocalStorageJsRuntime { FailuresBeforeSuccess = 2 };
        var store = new LocalStorageUserSessionStore(js);

        await store.SetAsync("tlovejoy");

        (await store.GetAsync()).ShouldBe("tlovejoy");
    }

    [Test]
    public async Task GetAsync_WhenCircuitDisconnectsThenRecovers_ShouldReturnStoredUsername()
    {
        var js = new StubLocalStorageJsRuntime();
        var store = new LocalStorageUserSessionStore(js);
        await store.SetAsync("tlovejoy");
        js.DisconnectsBeforeSuccess = 2;

        (await store.GetAsync()).ShouldBe("tlovejoy");
    }

    private sealed class StubLocalStorageJsRuntime : IJSRuntime
    {
        private string? _value;

        public bool RefuseToRemove { get; init; }
        public JSException? GetItemException { get; init; }
        public JSException? SetItemException { get; init; }
        public Exception? InvokeException { get; init; }
        public int FailuresBeforeSuccess { get; set; }
        public int DisconnectsBeforeSuccess { get; set; }
        public int RemoveItemCalls { get; private set; }
        public int GetItemCalls { get; private set; }

#pragma warning disable BL0016 // test stub: JS interop is faked in-memory; the flagged call delegates between the stub's own IJSRuntime overloads
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            InvokeAsync<TValue>(identifier, CancellationToken.None, args);
#pragma warning restore BL0016

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken,
            object?[]? args)
        {
            if (InvokeException is not null)
            {
                throw InvokeException;
            }

            if (FailuresBeforeSuccess > 0)
            {
                FailuresBeforeSuccess--;
                throw new InvalidOperationException(
                    "JavaScript interop calls cannot be issued at this time.");
            }

            if (DisconnectsBeforeSuccess > 0)
            {
                DisconnectsBeforeSuccess--;
                throw new JSDisconnectedException("Circuit disconnected.");
            }

            switch (identifier)
            {
                case "localStorage.getItem":
                    GetItemCalls++;
                    if (GetItemException is not null)
                    {
                        throw GetItemException;
                    }

                    return ValueTask.FromResult((TValue)(object?)_value!);
                case "localStorage.setItem":
                    if (SetItemException is not null)
                    {
                        throw SetItemException;
                    }

                    _value = (string?)args![1];
                    return ValueTask.FromResult(default(TValue)!);
                case "localStorage.removeItem":
                    RemoveItemCalls++;
                    if (!RefuseToRemove)
                    {
                        _value = null;
                    }

                    return ValueTask.FromResult(default(TValue)!);
                default:
                    throw new InvalidOperationException($"Unexpected InvokeAsync: {identifier}");
            }
        }
    }
}
