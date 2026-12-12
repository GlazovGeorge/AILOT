using Ailot.Application;
using Ailot.Web.Catalog;

namespace Ailot.Web.ViewModels;

/// <summary>
/// Панель фильтров списка витрины: что доступно (фасеты), что выбрано (адрес), куда отправлять
/// форму. <paramref name="Text"/> — запрос поиска, который панель обязана сохранить скрытым полем;
/// <paramref name="ShowSeller"/> — ложь на странице продавца, где продавец уже задан.
/// </summary>
public sealed record CatalogFiltersViewModel(
    CatalogFacets Facets, CatalogFilterInput Input, string BasePath, bool ShowSeller, string? Text = null);
