using Microsoft.JSInterop;

namespace ClearMeasure.Bootcamp.UI.Shared.Authentication;

/// <summary>
/// WASM <see cref="IUserSessionStore"/> that reads and writes browser localStorage via <see cref="IJSRuntime"/>.
/// </summary>
public sealed class LocalStorageUserSessionStore : IUserSessionStore
{
    private const string StorageKey = "bootcamp.userSession.username";
    private readonly IJSRuntime _js;

    /// <summary>
    /// Creates a store backed by browser localStorage.
    /// </summary>
    /// <param name="js">JavaScript runtime used to access localStorage.</param>
    public LocalStorageUserSessionStore(IJSRuntime js) => _js = js;

    /// <inheritdoc />
    public async Task<string?> GetAsync()
    {
        try
        {
            return await _js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
        }
        catch (JSException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            // Prerender (Interactive Server SSR) has no JS runtime.
            return null;
        }
        catch (JSDisconnectedException)
        {
            // Circuit lost during prerender — no JS available.
            return null;
        }
    }

    /// <inheritdoc />
    public async Task SetAsync(string username)
    {
        try
        {
            await _js.InvokeVoidAsync("localStorage.setItem", StorageKey, username);
        }
        catch (JSException exception)
        {
            throw new InvalidOperationException(
                $"Failed to persist user session to '{StorageKey}'.", exception);
        }
        catch (InvalidOperationException)
        {
            // Prerender (Interactive Server SSR) has no JS runtime — persistence is a no-op.
        }
        catch (JSDisconnectedException)
        {
            // Circuit lost during prerender — persistence is a no-op.
        }
    }

    /// <inheritdoc />
    public async Task ClearAsync()
    {
        string? remaining = null;
        try
        {
            await _js.InvokeVoidAsync("localStorage.removeItem", StorageKey);
            remaining = await _js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
        }
        catch (JSException exception)
        {
            throw new InvalidOperationException(
                $"Failed to clear user session from '{StorageKey}'.", exception);
        }
        catch (InvalidOperationException)
        {
            // Prerender (Interactive Server SSR) has no JS runtime — clearing is a no-op.
        }
        catch (JSDisconnectedException)
        {
            // Circuit lost during prerender — clearing is a no-op.
        }

        if (!string.IsNullOrEmpty(remaining))
        {
            throw new InvalidOperationException(
                $"Failed to clear user session; '{StorageKey}' still contains a value.");
        }
    }
}
