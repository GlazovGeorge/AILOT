using Ailot.Application;
using Ailot.Domain;

namespace Ailot.Web.ViewModels;

/// <summary>Модель для частичного представления сетки товаров с пагинацией; <paramref name="Prices"/> — цена к показу по идентификатору товара.</summary>
public sealed record ProductGridViewModel(
    Paged<Product> Products, IReadOnlyDictionary<int, PriceQuote> Prices, Func<int, string> PageUrl);
