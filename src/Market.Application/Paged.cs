namespace Market.Application;

/// <summary>Одна страница выборки — то, что уже отобрано и сосчитано, без повторного запроса.</summary>
public sealed record Paged<T>(IReadOnlyList<T> Items, int Page, int TotalPages);
