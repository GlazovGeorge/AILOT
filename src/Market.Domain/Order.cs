namespace Market.Domain;

/// <summary>
/// Заказ одного продавца — заявка, не резерв: остаток не списывается, статусы ведёт продавец
/// в кабинете. Одно оформление корзины с товарами нескольких продавцов даёт несколько заказов
/// с общим <see cref="CheckoutReference"/> — расщепление по продавцам.
/// </summary>
public sealed class Order
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.New] = [OrderStatus.Accepted, OrderStatus.Cancelled],
        [OrderStatus.Accepted] = [OrderStatus.Completed, OrderStatus.Cancelled],
        [OrderStatus.Completed] = [],
        [OrderStatus.Cancelled] = [],
    };

    private readonly List<OrderLine> _lines = [];
    private readonly List<OrderStatusHistory> _statusHistory = [];

    private Order()
    {
    }

    /// <summary>
    /// Создаёт заказ в статусе <see cref="OrderStatus.New"/> без строк — строки добавляются
    /// отдельно через <see cref="AddLine"/>. Пишет первую запись истории статусов (<c>null → New</c>).
    /// </summary>
    /// <exception cref="ArgumentException">Номер пустой, ссылка оформления пустая или продавец не указан.</exception>
    public Order(string number, Guid checkoutReference, int sellerId, CustomerContact contact, DateTime consentAcceptedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(number))
        {
            throw new ArgumentException("Номер заказа не может быть пустым.", nameof(number));
        }

        if (checkoutReference == Guid.Empty)
        {
            throw new ArgumentException("Ссылка оформления не может быть пустой.", nameof(checkoutReference));
        }

        if (sellerId <= 0)
        {
            throw new ArgumentException("Заказ должен принадлежать существующему продавцу.", nameof(sellerId));
        }

        Number = number;
        CheckoutReference = checkoutReference;
        SellerId = sellerId;
        Contact = contact ?? throw new ArgumentNullException(nameof(contact));
        ConsentAcceptedAtUtc = consentAcceptedAtUtc;
        Status = OrderStatus.New;
        CreatedAtUtc = DateTime.UtcNow;

        _statusHistory.Add(new OrderStatusHistory(this, fromStatus: null, OrderStatus.New, changedByUserId: null));
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Номер заказа, вида «ЗК-1000» — из последовательности БД, уникален.</summary>
    public string Number { get; private set; } = string.Empty;

    /// <summary>Общая ссылка оформления — одна на все заказы, родившиеся из одной корзины.</summary>
    public Guid CheckoutReference { get; private set; }

    /// <summary>Идентификатор продавца-владельца заказа.</summary>
    public int SellerId { get; private set; }

    /// <summary>Контакты покупателя.</summary>
    public CustomerContact Contact { get; private set; } = null!;

    /// <summary>Текущий статус.</summary>
    public OrderStatus Status { get; private set; }

    /// <summary>Момент создания.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Момент согласия покупателя на обработку данных — заказа без согласия не существует.</summary>
    public DateTime ConsentAcceptedAtUtc { get; private set; }

    /// <summary>Привязанный клиент базы, либо <c>null</c>, пока привязка не выполнена или клиент удалён.</summary>
    public int? CustomerId { get; private set; }

    /// <summary>Сумма заказа в копейках — сумма <see cref="OrderLine.TotalKopecks"/> всех строк.</summary>
    public long TotalKopecks { get; private set; }

    /// <summary>Применённый промокод продавца, либо <c>null</c>; ссылка, снимок слова — <see cref="PromoCode"/>.</summary>
    public int? PromoCodeId { get; private set; }

    /// <summary>Слово применённого промокода на момент оформления; пусто, если кода не было.</summary>
    public string PromoCode { get; private set; } = string.Empty;

    /// <summary>Сколько копеек по всем строкам заказа дал именно промокод (а не акция).</summary>
    public long PromoDiscountKopecks { get; private set; }

    /// <summary>Строки заказа.</summary>
    public IReadOnlyCollection<OrderLine> Lines => _lines;

    /// <summary>
    /// Статусы, в которые можно перевести заказ из текущего — источник истины один
    /// (<see cref="AllowedTransitions"/>), чтобы экран кабинета не рисовал кнопку, которой
    /// <see cref="ChangeStatus"/> откажет.
    /// </summary>
    public IReadOnlyCollection<OrderStatus> AllowedNextStatuses => AllowedTransitions[Status];

    /// <summary>История смены статусов, от создания до текущего момента.</summary>
    public IReadOnlyCollection<OrderStatusHistory> StatusHistory => _statusHistory;

    /// <summary>Добавляет строку — снимок товара на момент оформления, не ссылку.</summary>
    /// <exception cref="ArgumentException">Название пустое, цена отрицательна или количество не положительно.</exception>
    public OrderLine AddLine(
        int? productId, int? productVariantId, string productName, string variantName, string sku,
        long unitPriceKopecks, int quantity, long? listPriceKopecks = null, long discountKopecks = 0)
    {
        // listPriceKopecks по умолчанию равен цене к оплате — источник без понятия об акциях
        // (импорт, тесты) получает снимок без скидки, как и раньше, одним параметром меньше.
        var line = new OrderLine(
            this, productId, productVariantId, productName, variantName, sku, unitPriceKopecks, quantity,
            listPriceKopecks ?? unitPriceKopecks, discountKopecks);
        _lines.Add(line);
        TotalKopecks = _lines.Sum(l => l.TotalKopecks);
        return line;
    }

    /// <summary>
    /// Меняет статус заказа и пишет строку истории. Из <see cref="OrderStatus.Completed"/>
    /// и <see cref="OrderStatus.Cancelled"/> переходов нет — заказ завершён окончательно.
    /// </summary>
    /// <param name="newStatus">Новый статус.</param>
    /// <param name="changedByUserId">
    /// Учётная запись, сменившая статус, либо <c>null</c>, если смену вызвал не человек.
    /// </param>
    /// <exception cref="InvalidOperationException">Переход из текущего статуса в новый не разрешён.</exception>
    public void ChangeStatus(OrderStatus newStatus, string? changedByUserId)
    {
        if (!AllowedTransitions[Status].Contains(newStatus))
        {
            throw new InvalidOperationException($"Переход из статуса «{Status}» в «{newStatus}» не разрешён.");
        }

        var previousStatus = Status;
        Status = newStatus;
        _statusHistory.Add(new OrderStatusHistory(this, previousStatus, newStatus, changedByUserId));
    }

    /// <summary>Привязывает заказ к клиентской записи — вызывается клиентской базой, не формой оформления.</summary>
    public void AttachCustomer(int customerId) => CustomerId = customerId;

    /// <summary>Записывает применённый промокод — снимок слова и суммы, которую он дал на этом заказе.</summary>
    /// <exception cref="ArgumentException">Слово пустое или сумма отрицательна.</exception>
    public void ApplyPromoCode(int promoCodeId, string code, long discountKopecks)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Слово промокода не может быть пустым.", nameof(code));
        }

        if (discountKopecks < 0)
        {
            throw new ArgumentException("Скидка промокода не может быть отрицательной.", nameof(discountKopecks));
        }

        PromoCodeId = promoCodeId;
        PromoCode = code;
        PromoDiscountKopecks = discountKopecks;
    }
}
