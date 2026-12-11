using Market.Domain;

namespace Market.Application;

/// <summary>
/// Сценарий подбора: вызвать <see cref="IProductAdvisor"/>, сверить артикулы с БД — неизвестный
/// отбрасывается, а не подставляется похожий или досоздаётся, — вернуть найденные товары
/// в том же порядке.
/// </summary>
public interface IAdviceService
{
    Task<AdviceOutcome> GetAdviceAsync(string request, CancellationToken cancellationToken);
}

/// <summary>
/// Результат подбора для страницы. <see cref="FellBackToSearch"/> — служба недоступна, истёк
/// таймаут, вернула пусто или ни один артикул не нашёлся в нашей БД: показывать обычный поиск.
/// </summary>
public sealed record AdviceOutcome(IReadOnlyList<Product> Products, bool FellBackToSearch);
