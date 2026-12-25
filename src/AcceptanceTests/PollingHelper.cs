namespace ClearMeasure.Bootcamp.AcceptanceTests;

/// <summary>
/// Helper for polling with exponential backoff to avoid busy-wait Task.Delay loops.
/// </summary>
public static class PollingHelper
{
    /// <summary>
    /// Polls an async operation with exponential backoff until it returns a non-null result or max attempts reached.
    /// </summary>
    /// <param name="operation">The async operation to poll</param>
    /// <param name="maxAttempts">Maximum number of polling attempts</param>
    /// <param name="initialDelayMs">Initial delay in milliseconds (doubles each attempt)</param>
    /// <param name="maxDelayMs">Maximum delay in milliseconds (caps the exponential growth)</param>
    /// <returns>The result of the operation, or null if all attempts exhausted</returns>
    public static async Task<T?> PollUntilAsync<T>(
        Func<Task<T?>> operation,
        int maxAttempts = 10,
        int initialDelayMs = 100,
        int maxDelayMs = 2000) where T : class
    {
        var delay = initialDelayMs;
        T? result = null;

        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            result = await operation();
            if (result != null)
            {
                return result;
            }

            if (attempt < maxAttempts - 1)
            {
                await Task.Delay(delay);
                delay = Math.Min(delay * 2, maxDelayMs);
            }
        }

        return result;
    }

    /// <summary>
    /// Polls an async predicate with exponential backoff until it returns true or max attempts reached.
    /// </summary>
    /// <param name="predicate">The async predicate to poll</param>
    /// <param name="maxAttempts">Maximum number of polling attempts</param>
    /// <param name="initialDelayMs">Initial delay in milliseconds (doubles each attempt)</param>
    /// <param name="maxDelayMs">Maximum delay in milliseconds (caps the exponential growth)</param>
    /// <returns>True if the predicate succeeded, false otherwise</returns>
    public static async Task PollUntilAsync(
        Func<Task<bool>> predicate,
        int maxAttempts = 10,
        int initialDelayMs = 100,
        int maxDelayMs = 2000)
    {
        var delay = initialDelayMs;

        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            if (await predicate())
            {
                return;
            }

            if (attempt < maxAttempts - 1)
            {
                await Task.Delay(delay);
                delay = Math.Min(delay * 2, maxDelayMs);
            }
        }
    }
}