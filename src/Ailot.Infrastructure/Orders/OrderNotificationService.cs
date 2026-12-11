using System.Globalization;
using System.Net;
using System.Text;
using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Orders;

/// <inheritdoc cref="IOrderNotificationService"/>
internal sealed class OrderNotificationService(
    AilotDbContext db, IEmailSender emailSender, ITelegramNotifier telegramNotifier,
    IOptions<OrderNotificationOptions> options, ILogger<OrderNotificationService> logger)
    : IOrderNotificationService
{
    public async Task NotifyAsync(Guid checkoutReference, string doneUrl, CancellationToken cancellationToken)
    {
        var orders = await db.Orders.AsNoTracking()
            .Where(o => o.CheckoutReference == checkoutReference)
            .Include(o => o.Lines)
            .OrderBy(o => o.Id)
            .ToListAsync(cancellationToken);

        if (orders.Count == 0)
        {
            // Ловушка-honeypot отвечает тем же редиректом, что успех, но заказа не создаёт —
            // сюда попадает и этот случай, и битая/устаревшая ссылка. Уведомлять некого и не о чём.
            return;
        }

        var sellerIds = orders.Select(o => o.SellerId).Distinct().ToList();
        var sellers = await db.Sellers.AsNoTracking()
            .Where(s => sellerIds.Contains(s.Id))
            .Select(s => new
            {
                s.Id, s.TelegramChatId,
                Email = db.Users.Where(u => u.Id == s.UserId).Select(u => u.Email).FirstOrDefault(),
            })
            .ToDictionaryAsync(s => s.Id, cancellationToken);

        var ownerEmail = options.Value.OwnerEmail;
        // Второй канал того же уведомления — своя ссылка в кабинете, не страница «заказ принят»
        // покупателя; тот же хост, что уже открыт письмом (сам сервис маршрутов не знает).
        var siteOrigin = new Uri(doneUrl).GetLeftPart(UriPartial.Authority);

        foreach (var order in orders)
        {
            var subject = $"Заявка {order.Number}";
            var body = BuildSellerBody(order);

            sellers.TryGetValue(order.SellerId, out var seller);

            if (!string.IsNullOrWhiteSpace(seller?.Email))
            {
                await SendAsync(seller.Email!, subject, body, order.Number, "исполнителю", cancellationToken);
            }
            else
            {
                logger.LogWarning("Письмо продавцу не отправлено: у заказа {Number} нет адреса учётной записи продавца.", order.Number);
            }

            if (!string.IsNullOrWhiteSpace(ownerEmail))
            {
                await SendAsync(ownerEmail!, subject, body, order.Number, "владельцу (копия)", cancellationToken);
            }

            if (seller?.TelegramChatId is { } chatId)
            {
                var text = BuildTelegramText(order, $"{siteOrigin}/cabinet/orders/{order.Id}");
                var sent = await telegramNotifier.SendAsync(chatId, text, cancellationToken);
                if (!sent)
                {
                    logger.LogWarning("Telegram-уведомление продавцу не отправлено для заказа {Number}.", order.Number);
                }
            }
        }

        var buyerNumbers = string.Join(", ", orders.Select(o => o.Number));
        var buyerBody = BuildBuyerBody(orders, doneUrl);
        await SendAsync(orders[0].Contact.Email, $"Заявка {buyerNumbers}", buyerBody, buyerNumbers, "заказчику", cancellationToken);
    }

    private async Task SendAsync(
        string toAddress, string subject, string body, string orderNumber, string recipientKind,
        CancellationToken cancellationToken)
    {
        var sent = await emailSender.SendAsync(toAddress, subject, body, cancellationToken);
        if (!sent)
        {
            logger.LogWarning("Не удалось отправить письмо {RecipientKind} о заказе {Number}.", recipientKind, orderNumber);
        }
    }

    // Только номер, число позиций, сумма и ссылка в кабинет — контакты покупателя в Telegram
    // не уходят вовсе (они уже в кабинете под входом продавца), не только замаскированы.
    private static string BuildTelegramText(Order order, string orderUrl)
    {
        var sb = new StringBuilder();
        sb.Append("Новая заявка ").Append(order.Number).Append('\n');
        sb.Append(order.Lines.Count).Append(" поз. — ").Append(FormatRubles(order.TotalKopecks)).Append(" ₽\n");
        sb.Append(orderUrl);
        return sb.ToString();
    }

    private static string BuildSellerBody(Order order)
    {
        var sb = new StringBuilder();
        sb.Append("Номер заявки: ").Append(Encode(order.Number)).Append("<br>");
        sb.Append("Дата: ").Append(order.CreatedAtUtc.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture)).Append(" UTC<br><br>");
        sb.Append("Состав:<br>");
        foreach (var line in order.Lines)
        {
            sb.Append("- ").Append(Encode(line.ProductName));
            if (!string.IsNullOrEmpty(line.VariantName))
            {
                sb.Append(" (").Append(Encode(line.VariantName)).Append(')');
            }

            sb.Append(" × ").Append(line.Quantity).Append(" — ").Append(FormatRubles(line.TotalKopecks)).Append(" ₽");
            if (line.DiscountKopecks > 0)
            {
                sb.Append(" (скидка ").Append(FormatRubles(line.DiscountKopecks)).Append(" ₽/шт)");
            }

            sb.Append("<br>");
        }

        if (order.PromoCode.Length > 0)
        {
            sb.Append("Промокод ").Append(Encode(order.PromoCode)).Append(" — −").Append(FormatRubles(order.PromoDiscountKopecks)).Append(" ₽<br>");
        }

        sb.Append("<br>Сумма: ").Append(FormatRubles(order.TotalKopecks)).Append(" ₽<br><br>");
        sb.Append("Контакты покупателя:<br>");
        sb.Append("Имя: ").Append(Encode(order.Contact.Name)).Append("<br>");
        sb.Append("Телефон: ").Append(Encode(order.Contact.Phone)).Append("<br>");
        sb.Append("Почта: ").Append(Encode(order.Contact.Email)).Append("<br>");
        if (!string.IsNullOrWhiteSpace(order.Contact.Comment))
        {
            sb.Append("Комментарий: ").Append(Encode(order.Contact.Comment)).Append("<br>");
        }

        return sb.ToString();
    }

    private static string BuildBuyerBody(IReadOnlyList<Order> orders, string doneUrl)
    {
        var sb = new StringBuilder();
        sb.Append("Спасибо! Ваша заявка передана исполнителям — они свяжутся с вами напрямую.<br><br>");
        foreach (var order in orders)
        {
            sb.Append(Encode(order.Number)).Append(" — ").Append(FormatRubles(order.TotalKopecks)).Append(" ₽");
            if (order.PromoCode.Length > 0)
            {
                sb.Append(" (промокод ").Append(Encode(order.PromoCode)).Append(" — −").Append(FormatRubles(order.PromoDiscountKopecks)).Append(" ₽)");
            }

            sb.Append("<br>");
        }

        sb.Append("<br>Все номера и условия — на странице заказа: ").Append(Encode(doneUrl)).Append("<br>");
        return sb.ToString();
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);

    private static string FormatRubles(long kopecks) => (kopecks / 100m).ToString("0.00", CultureInfo.InvariantCulture);
}
