namespace Ailot.Application;

/// <summary>One request to an OpenAI-compatible model gateway.</summary>
public interface IAiChatClient
{
    /// <summary><c>false</c> when the gateway address or token is not configured; a call then throws.</summary>
    bool IsConfigured { get; }

    /// <summary>Sends one system and one user message and returns the raw answer text.</summary>
    /// <param name="systemPrompt">System prompt, always written by the application.</param>
    /// <param name="userPrompt">User prompt with the source data.</param>
    /// <param name="maxOutputTokens">Upper bound of the answer length.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="InvalidOperationException">The gateway is not configured or answered an error.</exception>
    Task<string> CompleteAsync(
        string systemPrompt, string userPrompt, int maxOutputTokens, CancellationToken cancellationToken);
}
