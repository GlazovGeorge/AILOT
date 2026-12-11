using Market.Domain;

namespace Market.Web.ConsoleShell;

/// <summary>Человекочитаемые подписи состояний продавца — общие для списка и карточки консоли.</summary>
public static class SellerStateLabels
{
    public static string Get(SellerState state) => state switch
    {
        SellerState.Pending => "Ожидает решения",
        SellerState.Active => "Активен",
        SellerState.Rejected => "Отклонён",
        SellerState.Blocked => "Заблокирован",
        _ => state.ToString(),
    };
}
