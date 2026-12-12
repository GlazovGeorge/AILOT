using Ailot.Application;

namespace Ailot.Infrastructure.Ai;

/// <summary>
/// Honest "not configured" implementation: the analysis scenario asks <see cref="IsConfigured"/> and
/// says that the gateway is not configured instead of showing an empty answer. This is not a silent
/// fallback: a call fails with a sentence that names the missing settings.
/// </summary>
internal sealed class NotConfiguredAiChatClient : IAiChatClient
{
    /// <inheritdoc />
    public bool IsConfigured => false;

    /// <inheritdoc />
    public Task<string> CompleteAsync(
        string systemPrompt, string userPrompt, int maxOutputTokens, CancellationToken cancellationToken) =>
        throw new InvalidOperationException(
            "Шлюз ИИ не настроен: задайте Ai:Address и Ai:Token в настройках.");
}
