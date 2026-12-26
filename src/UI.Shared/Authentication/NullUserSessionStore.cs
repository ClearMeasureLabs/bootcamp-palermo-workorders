namespace ClearMeasure.Bootcamp.UI.Shared.Authentication;

/// <summary>
/// Server-side <see cref="IUserSessionStore"/> used during Blazor Web App server-side
/// prerender (the SSR half of InteractiveAuto). There is no browser during prerender, so
/// there is no persisted username — this store is a no-op that always reports "anonymous".
/// <para>
/// This is deliberate graceful degradation, not a replacement for
/// <see cref="LocalStorageUserSessionStore"/>: after the InteractiveAuto hand-off to
/// WebAssembly, client components are activated from the WASM container, which binds
/// <see cref="IUserSessionStore"/> to the real localStorage-backed store. DI decides the
/// implementation per hosting side; screens only ever depend on the abstraction.
/// </para>
/// </summary>
public sealed class NullUserSessionStore : IUserSessionStore
{
    /// <inheritdoc />
    public Task<string?> GetAsync() => Task.FromResult<string?>(null);

    /// <inheritdoc />
    public Task SetAsync(string username) => Task.CompletedTask;

    /// <inheritdoc />
    public Task ClearAsync() => Task.CompletedTask;
}