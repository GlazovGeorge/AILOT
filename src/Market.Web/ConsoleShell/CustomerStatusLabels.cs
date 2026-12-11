using Market.Domain;

namespace Market.Web.ConsoleShell;

/// <summary>Человекочитаемые подписи статуса клиента — общие для списка, фильтра и карточки консоли.</summary>
public static class CustomerStatusLabels
{
    public static string Get(CustomerStatus status) => status switch
    {
        CustomerStatus.Active => "активен",
        CustomerStatus.Blocked => "заблокирован",
        CustomerStatus.Archived => "в архиве",
        _ => status.ToString(),
    };
}
