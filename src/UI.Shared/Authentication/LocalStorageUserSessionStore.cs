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
        for (var attempt = 0; attempt < 8; attempt++)
        {
            var (available, username) = await TryReadAsync();
            if (available)
            {
                return username;
            }

            await Task.Delay(50);
        }

        return null;
    }

    private async Task<(bool Available, string? Username)> TryReadAsync()
    {
        try
        {
            var username = await _js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            return (true, username);
        }
        catch (JSException)
        {
            return (true, null);
        }
        catch (InvalidOperationException)
        {
            // Prerender (Interactive Server SSR) has no JS runtime.
            return (true, null);
        }
        catch (JSDisconnectedException)
        {
            // InteractiveAuto can drop the server circuit while WASM starts.
            return (false, null);
        }
    }

    /// <inheritdoc />
    public async Task SetAsync(string username)
    {
        Exception? lastFailure = null;
        for (var attempt = 0; attempt < 20; attempt++)
        {
            try
            {
                await PersistAndConfirmAsync(username);
                return;
            }
            catch (JSException exception)
            {
                throw new InvalidOperationException(
                    $"Failed to persist user session to '{StorageKey}'.", exception);
            }
            catch (Exception exception) when (exception is InvalidOperationException or JSDisconnectedException)
            {
                lastFailure = exception;
                await Task.Delay(100);
            }
        }

        throw new InvalidOperationException(
            $"Failed to persist user session to '{StorageKey}'.", lastFailure);
    }

    private async Task PersistAndConfirmAsync(string username)
    {
        try
        {
            await _js.InvokeVoidAsync("localStorage.setItem", StorageKey, username);
            var stored = await _js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            if (stored != username)
            {
                throw new InvalidOperationException(
                    $"Failed to persist user session to '{StorageKey}'.");
            }
        }
        catch (JSException)
        {
            throw;
        }
        catch (JSDisconnectedException)
        {
            throw;
        }
        catch (InvalidOperationException)
        {
            throw;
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
