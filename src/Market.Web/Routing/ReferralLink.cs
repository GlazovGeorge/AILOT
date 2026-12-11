using Market.Application;
using Microsoft.AspNetCore.WebUtilities;

namespace Market.Web.Routing;

/// <summary>
/// Реферальная ссылка <c>?ref=код</c>: переход учитывается, посетитель получает отметку (куку
/// с кодом) на срок атрибуции программы, а затем уходит по тому же адресу без параметра — так
/// параметр не попадает в выходной кэш отдельным ключом и не размножает адреса страницы.
/// Регистрация покупателя и заявка продавца читают отметку и засчитываются программе.
/// </summary>
public static class ReferralLink
{
    /// <summary>Имя параметра адреса — часть публичной ссылки, у неё одно значение.</summary>
    public const string QueryParameter = "ref";

    /// <summary>Имя куки-отметки — внутреннее имя площадки.</summary>
    public const string CookieName = "market_ref";

    /// <summary>
    /// Принимает переход, если в адресе GET-запроса есть <c>ref</c>: учёт, отметка, переход на адрес
    /// без параметра. Неизвестный или недействующий код — отметки нет, переход всё равно на чистый адрес.
    /// </summary>
    public static async Task<bool> TryHandleAsync(HttpContext context, IReferralTracker tracker)
    {
        if (!HttpMethods.IsGet(context.Request.Method)
            || !context.Request.Query.TryGetValue(QueryParameter, out var values))
        {
            return false;
        }

        var code = values.ToString();
        var accepted = await tracker.RecordVisitAsync(
            code, context.Connection.RemoteIpAddress?.ToString(), context.RequestAborted);
        if (accepted is not null)
        {
            // Последний переход побеждает: отметка другой программы перезаписывается.
            context.Response.Cookies.Append(CookieName, accepted.Code, new CookieOptions
            {
                HttpOnly = true,
                Secure = context.Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Path = "/",
                MaxAge = TimeSpan.FromDays(accepted.AttributionDays),
                IsEssential = true,
            });
        }

        var rest = QueryHelpers.ParseQuery(context.Request.QueryString.Value)
            .Where(pair => !string.Equals(pair.Key, QueryParameter, StringComparison.OrdinalIgnoreCase));
        var target = QueryString.Create(rest.SelectMany(pair => pair.Value.Select(v => new KeyValuePair<string, string?>(pair.Key, v))));
        context.Response.Redirect(context.Request.PathBase + context.Request.Path + target);
        return true;
    }

    /// <summary>Программа по отметке посетителя — для засчёта регистрации; отметки нет — <c>null</c>.</summary>
    public static Task<int?> ResolveProgramIdAsync(HttpContext context, IReferralTracker tracker) =>
        tracker.ResolveProgramIdAsync(context.Request.Cookies[CookieName], context.RequestAborted);
}
