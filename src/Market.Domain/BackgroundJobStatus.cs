namespace Market.Domain;

/// <summary>Состояние одной фоновой операции в очереди.</summary>
public enum BackgroundJobStatus
{
    Queued,
    Running,
    Done,
    Failed,
}
