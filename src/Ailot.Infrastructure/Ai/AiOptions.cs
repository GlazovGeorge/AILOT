namespace Ailot.Infrastructure.Ai;

/// <summary>
/// Settings of the model gateway, configuration section <c>Ai</c>. The token is a secret: it lives in
/// user-secrets in development and in an environment variable on the server, never in the repository.
/// Without an address or a token the application registers the honest "not configured" client.
/// </summary>
public sealed class AiOptions
{
    /// <summary>Base address of the OpenAI-compatible gateway, e.g. <c>https://ai.glazov.tech/v1</c>.</summary>
    public string Address { get; set; } = "https://ai.glazov.tech/v1";

    /// <summary>Bearer token of the gateway; a secret, never logged and never committed.</summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>Model name passed to the gateway.</summary>
    public string Model { get; set; } = "qwen3.8-27b@q6_k";

    /// <summary>How long one model call may take.</summary>
    public int TimeoutSeconds { get; set; } = 120;

    /// <summary>Upper bound of the source text sent to the model in one prompt.</summary>
    public int MaxInputChars { get; set; } = 40_000;

    /// <summary>
    /// Optional reasoning effort passed to the gateway, e.g. <c>none</c> for models whose "thinking"
    /// consumes the whole answer budget. Empty means "do not send the field": gateways differ.
    /// </summary>
    public string ReasoningEffort { get; set; } = string.Empty;
}
