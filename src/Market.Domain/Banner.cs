namespace Market.Domain;

/// <summary>
/// Баннер на главной странице — заводит и ведёт владелец площадки. Показывается, только пока
/// включён видимостью и попадает в срок показа (оба конца интервала необязательны).
/// </summary>
public sealed class Banner
{
    private Banner()
    {
    }

    /// <exception cref="ArgumentException">
    /// Заголовок или alt-текст пустые, либо начало показа позже конца.
    /// </exception>
    public Banner(
        string title, string subtitle, string imagePath, string alt, string linkUrl, bool isExternal,
        DateTime? showFromUtc, DateTime? showToUtc, int order)
    {
        Validate(title, alt, showFromUtc, showToUtc);

        Title = title;
        Subtitle = subtitle;
        ImagePath = imagePath;
        Alt = alt;
        LinkUrl = linkUrl;
        IsExternal = isExternal;
        ShowFromUtc = showFromUtc;
        ShowToUtc = showToUtc;
        Order = order;
        IsVisible = true;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Заголовок баннера.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Подзаголовок — необязательный.</summary>
    public string Subtitle { get; private set; } = string.Empty;

    /// <summary>Путь к изображению (та же конвенция, что фотографии товара).</summary>
    public string ImagePath { get; private set; } = string.Empty;

    /// <summary>Alt-текст изображения — обязателен (доступность).</summary>
    public string Alt { get; private set; } = string.Empty;

    /// <summary>
    /// Ссылка баннера — пусто, если баннер без ссылки; иначе внешний адрес (только http/https)
    /// или внутренний путь площадки, собранный из выбранной категории/продавца/страницы —
    /// свободный ввод пути консоль не допускает.
    /// </summary>
    public string LinkUrl { get; private set; } = string.Empty;

    /// <summary>Ссылка ведёт за пределы площадки.</summary>
    public bool IsExternal { get; private set; }

    /// <summary>Начало показа — <c>null</c> означает «без ограничения снизу».</summary>
    public DateTime? ShowFromUtc { get; private set; }

    /// <summary>Конец показа — <c>null</c> означает «без ограничения сверху».</summary>
    public DateTime? ShowToUtc { get; private set; }

    /// <summary>Включён ли баннер владельцем — независимо от срока показа.</summary>
    public bool IsVisible { get; private set; }

    /// <summary>Порядок показа среди баннеров.</summary>
    public int Order { get; private set; }

    /// <exception cref="ArgumentException">
    /// Заголовок или alt-текст пустые, либо начало показа позже конца.
    /// </exception>
    public void UpdateDetails(
        string title, string subtitle, string alt, string linkUrl, bool isExternal,
        DateTime? showFromUtc, DateTime? showToUtc)
    {
        Validate(title, alt, showFromUtc, showToUtc);

        Title = title;
        Subtitle = subtitle;
        Alt = alt;
        LinkUrl = linkUrl;
        IsExternal = isExternal;
        ShowFromUtc = showFromUtc;
        ShowToUtc = showToUtc;
    }

    /// <exception cref="ArgumentException">Путь пустой.</exception>
    public void SetImage(string imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
        {
            throw new ArgumentException("Путь к изображению не может быть пустым.", nameof(imagePath));
        }

        ImagePath = imagePath;
    }

    /// <summary>Включает баннер.</summary>
    public void Activate() => IsVisible = true;

    /// <summary>Выключает баннер — вне зависимости от срока показа.</summary>
    public void Deactivate() => IsVisible = false;

    /// <summary>
    /// Задаёт порядок показа — используется консолью при перестановке с соседним баннером
    /// (плоский список без владеющего агрегата, перестановка решается на уровне сервиса).
    /// </summary>
    public void SetOrder(int order) => Order = order;

    /// <summary>Показан ли баннер прямо сейчас — видимость и срок разом.</summary>
    public bool IsActiveNow(DateTime nowUtc) =>
        IsVisible && (ShowFromUtc is null || ShowFromUtc <= nowUtc) && (ShowToUtc is null || ShowToUtc >= nowUtc);

    private static void Validate(string title, string alt, DateTime? showFromUtc, DateTime? showToUtc)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Заголовок баннера не может быть пустым.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(alt))
        {
            throw new ArgumentException("Alt-текст баннера обязателен.", nameof(alt));
        }

        if (showFromUtc is not null && showToUtc is not null && showFromUtc > showToUtc)
        {
            throw new ArgumentException("Начало показа не может быть позже конца.", nameof(showFromUtc));
        }
    }
}
