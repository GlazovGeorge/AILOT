using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Advice;

/// <summary>
/// Общий предел одновременных обращений к службе подбора — единственный на весь процесс,
/// не на IP: ответ подбора не кэшируется и дорого стоит, защищать нужно сам внешний вызов.
/// </summary>
internal sealed class AdviceConcurrencyGate
{
    private readonly SemaphoreSlim semaphore;

    public AdviceConcurrencyGate(IOptions<AdviceOptions> options)
    {
        var limit = Math.Max(1, options.Value.ConcurrencyLimit);
        semaphore = new SemaphoreSlim(limit, limit);
    }

    /// <summary>Занимает место, если оно есть, не дожидаясь освобождения.</summary>
    public bool TryEnter() => semaphore.Wait(0);

    public void Release() => semaphore.Release();
}
