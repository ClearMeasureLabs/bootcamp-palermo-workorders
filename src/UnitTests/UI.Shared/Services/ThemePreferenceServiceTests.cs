using ClearMeasure.Bootcamp.UI.Shared.Services;
using Microsoft.JSInterop;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Services;

[TestFixture]
public class ThemePreferenceServiceTests
{
    [Test]
    public async Task InitializeAsync_ShouldReadStoredPreferenceFromInterop()
    {
        var js = new StubThemeJsRuntime { InitialTheme = "dark" };
        var sut = new ThemePreferenceService(js);

        await sut.InitializeAsync();

        sut.IsDarkMode.ShouldBeTrue();
    }

    [Test]
    public async Task SetDarkModeAsync_ShouldUpdateStateAndCallSetTheme()
    {
        var js = new StubThemeJsRuntime { InitialTheme = "light" };
        var sut = new ThemePreferenceService(js);
        await sut.InitializeAsync();

        await sut.SetDarkModeAsync(true);

        sut.IsDarkMode.ShouldBeTrue();
        js.SetThemeCalls.ShouldBe(1);
        js.LastSetThemeArg.ShouldNotBeNull();
        js.LastSetThemeArg!.Value.ShouldBeTrue();
    }

    [Test]
    public async Task SetDarkModeAsync_WhenAlreadySet_ShouldNotCallSetThemeAgain()
    {
        var js = new StubThemeJsRuntime { InitialTheme = "dark" };
        var sut = new ThemePreferenceService(js);
        await sut.InitializeAsync();

        await sut.SetDarkModeAsync(true);

        js.SetThemeCalls.ShouldBe(0);
        sut.IsDarkMode.ShouldBeTrue();
    }

    [Test]
    public async Task SetDarkModeAsync_WhenJsUnavailable_ShouldNotThrow()
    {
        var js = new StubThemeJsRuntime { ThrowInvalidOperationUntilCall = 99 };
        var sut = new ThemePreferenceService(js);

        await sut.SetDarkModeAsync(true);

        sut.IsDarkMode.ShouldBeTrue();
    }

    [Test]
    public async Task WhenJsInteropThrowsDisconnected_ShouldNotCrashOnInitialize()
    {
        var js = new StubDisconnectedJsRuntime();
        var sut = new ThemePreferenceService(js);

        await sut.InitializeAsync();

        sut.IsDarkMode.ShouldBeFalse();
    }

    [Test]
    public async Task InitializeAsync_WhenPrerenderJsUnavailable_ShouldRetryOnLaterCall()
    {
        var js = new StubThemeJsRuntime { InitialTheme = "dark", ThrowInvalidOperationUntilCall = 1 };
        var sut = new ThemePreferenceService(js);

        await sut.InitializeAsync();
        sut.IsDarkMode.ShouldBeFalse();

        await sut.InitializeAsync();
        sut.IsDarkMode.ShouldBeTrue();
    }

    private sealed class StubDisconnectedJsRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            throw new JSDisconnectedException("circuit disconnected");

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken,
            object?[]? args) =>
            throw new JSDisconnectedException("circuit disconnected");
    }

    private sealed class StubThemeJsRuntime : IJSRuntime
    {
        public string InitialTheme { get; init; } = "light";
        public int ThrowInvalidOperationUntilCall { get; init; }
        public int SetThemeCalls { get; private set; }
        public bool? LastSetThemeArg { get; private set; }
        private int _importCalls;

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            if (identifier == "import")
            {
                _importCalls++;
                if (_importCalls <= ThrowInvalidOperationUntilCall)
                {
                    throw new InvalidOperationException(
                        "JavaScript interop calls cannot be issued at this time.");
                }
            }

            if (identifier == "import" && typeof(TValue) == typeof(IJSObjectReference))
            {
                var module = new StubThemeModule(InitialTheme, this);
                return ValueTask.FromResult((TValue)(object)module);
            }

            throw new InvalidOperationException($"Unexpected InvokeAsync: {identifier}");
        }

#pragma warning disable BL0016 // test stub: JS interop is faked in-memory; the flagged call delegates between the stub's own IJSRuntime overloads
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken,
            object?[]? args) =>
            InvokeAsync<TValue>(identifier, args);
#pragma warning restore BL0016

        private sealed class StubThemeModule : IJSObjectReference
        {
            private readonly StubThemeJsRuntime _parent;
            private string _theme;

            // ReSharper disable once ConvertToPrimaryConstructor -- epic guardrail: no mass primary-constructor conversion
            public StubThemeModule(string theme, StubThemeJsRuntime parent)
            {
                _theme = theme;
                _parent = parent;
            }

            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
            {
                if (identifier == "getTheme" && typeof(TValue) == typeof(string))
                    return ValueTask.FromResult((TValue)(object)_theme);

                if (identifier == "syncDomFromTheme")
                {
                    _theme = (string)args![0]!;
                    return ValueTask.FromResult(default(TValue)!);
                }

                if (identifier == "setTheme")
                {
                    _parent.LastSetThemeArg = (bool)args![0]!;
                    _parent.SetThemeCalls++;
                    _theme = _parent.LastSetThemeArg.Value ? "dark" : "light";
                    return ValueTask.FromResult(default(TValue)!);
                }

                throw new InvalidOperationException($"Unexpected module InvokeAsync: {identifier}");
            }

#pragma warning disable BL0016 // test stub: JS interop is faked in-memory; the flagged call delegates between the stub's own IJSObjectReference overloads
            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken,
                object?[]? args) =>
                InvokeAsync<TValue>(identifier, args);
#pragma warning restore BL0016

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
