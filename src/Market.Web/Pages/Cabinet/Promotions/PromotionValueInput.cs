using Market.Domain;

namespace Market.Web.Pages.Cabinet.Promotions;

/// <summary>
/// Разбор значения скидки из формы — общий для создания и правки акции: тип определяет,
/// какое из двух полей формы («Процент» или «Сумма, ₽») читать (форма показывает оба сразу,
/// без JS-переключения — та же простота, что у выбора ссылки баннера).
/// </summary>
internal static class PromotionValueInput
{
    public static bool TryResolve(
        DiscountType discountType, int? valuePercent, string? valueAmountRubles, out long value, out string? error)
    {
        if (discountType == DiscountType.Percent)
        {
            if (valuePercent is not int percent)
            {
                value = 0;
                error = "Укажите процент скидки.";
                return false;
            }

            value = percent;
            error = null;
            return true;
        }

        if (!RublesToKopecks.TryParse(valueAmountRubles, out var kopecks, out var rublesError))
        {
            value = 0;
            error = rublesError;
            return false;
        }

        value = kopecks;
        error = null;
        return true;
    }
}
