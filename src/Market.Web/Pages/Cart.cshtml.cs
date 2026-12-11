using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages;

/// <summary>
/// Страница корзины. Разметка — пустой каркас: корзина персональна и её не место в общем
/// output-кэше, поэтому здесь кэш вовсе не подключён, а строки дорисовывает скрипт по ответу
/// <c>POST /cart/lines</c>.
/// </summary>
public class CartModel : PageModel
{
    public void OnGet()
    {
    }
}
