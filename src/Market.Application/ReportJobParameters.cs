namespace Market.Application;

/// <summary>
/// Параметры отчётов площадки — период и необязательный фильтр по продавцу. Сериализуется в
/// <c>BackgroundJob.Parameters</c> при постановке в очередь, разбирается тем же типом обработчиком.
/// </summary>
public sealed record ReportJobParameters(DateOnly DateFrom, DateOnly DateTo, int? SellerId);
