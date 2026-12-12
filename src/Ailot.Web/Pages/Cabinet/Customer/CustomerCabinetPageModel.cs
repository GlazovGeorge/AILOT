using System.Security.Claims;
using Ailot.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet.Customer;

/// <summary>
/// Базовый тип страниц кабинета заказчика: роль <c>Buyer</c> обязательна и на уровне атрибута
/// (defence in depth), и на уровне конвенции папки <c>/Cabinet/Customer</c> в Program.cs —
/// конвенция одна не видна по коду страницы, атрибут не зависит от регистрации конвенции.
/// </summary>
[Authorize(Roles = IdentityRoles.Buyer)]
public abstract class CustomerCabinetPageModel : PageModel
{
    /// <summary>Учётная запись вошедшего заказчика.</summary>
    protected string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
