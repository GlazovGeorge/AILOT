namespace Market.Domain;

/// <summary>Категория каталога.</summary>
public sealed class Category
{
    private Category()
    {
    }

    /// <summary>Создаёт категорию.</summary>
    /// <exception cref="ArgumentException">Название пустое или порядок показа отрицателен.</exception>
    public Category(Slug slug, string name, int displayOrder)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название категории не может быть пустым.", nameof(name));
        }

        if (displayOrder < 0)
        {
            throw new ArgumentException("Порядок показа не может быть отрицательным.", nameof(displayOrder));
        }

        Slug = slug ?? throw new ArgumentNullException(nameof(slug));
        Name = name;
        DisplayOrder = displayOrder;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>URL-адрес страницы категории.</summary>
    public Slug Slug { get; private set; } = null!;

    /// <summary>Название категории.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Порядок показа среди других категорий (меньше — выше).</summary>
    public int DisplayOrder { get; private set; }

    /// <summary>Видна ли категория в навигации витрины. Товары деактивированной категории
    /// по-прежнему открываются по прямому адресу — правило живёт в выборках каталога, не здесь.</summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>Идентификатор родительской категории дерева. <c>null</c> — категория верхнего уровня.</summary>
    public int? ParentId { get; private set; }

    /// <summary>Родительская категория.</summary>
    public Category? Parent { get; private set; }

    /// <summary>Ручные SEO-поля страницы категории; пустые — действуют формулы витрины.</summary>
    public SeoFields Seo { get; private set; } = SeoFields.Empty;

    /// <summary>Заменяет SEO-поля целиком.</summary>
    public void SetSeo(SeoFields seo) => Seo = seo ?? throw new ArgumentNullException(nameof(seo));

    /// <summary>Обновляет название и порядок показа категории.</summary>
    /// <exception cref="ArgumentException">Название пустое или порядок показа отрицателен.</exception>
    public void UpdateDetails(string name, int displayOrder)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название категории не может быть пустым.", nameof(name));
        }

        if (displayOrder < 0)
        {
            throw new ArgumentException("Порядок показа не может быть отрицательным.", nameof(displayOrder));
        }

        Name = name;
        DisplayOrder = displayOrder;
    }

    /// <summary>Меняет адрес категории. Отдельно от <see cref="UpdateDetails"/> — смена адреса
    /// ломает существующие ссылки на категорию, вызывающая сторона должна предупредить об этом.</summary>
    public void ChangeSlug(Slug slug) => Slug = slug ?? throw new ArgumentNullException(nameof(slug));

    /// <summary>Скрывает категорию из навигации витрины. Её товары остаются доступны по прямому адресу.</summary>
    public void Deactivate() => IsActive = false;

    /// <summary>Возвращает категорию в навигацию витрины.</summary>
    public void Activate() => IsActive = true;

    /// <summary>
    /// Меняет порядок показа отдельно от <see cref="UpdateDetails"/> — перестановка соседей
    /// местами («вверх»/«вниз» среди категорий с тем же родителем) не должна требовать
    /// name-валидацию, которую несёт <see cref="UpdateDetails"/>.
    /// </summary>
    /// <exception cref="ArgumentException">Порядок показа отрицателен.</exception>
    public void SetDisplayOrder(int displayOrder)
    {
        if (displayOrder < 0)
        {
            throw new ArgumentException("Порядок показа не может быть отрицательным.", nameof(displayOrder));
        }

        DisplayOrder = displayOrder;
    }

    /// <summary>
    /// Задаёт родителя в дереве категорий. <c>null</c> убирает категорию на верхний уровень.
    /// Проверяет только прямой цикл (категория сама себе родителем) — цепочка через предков
    /// проверяется на уровне сервиса, где виден весь путь.
    /// </summary>
    /// <exception cref="InvalidOperationException">Категория указана родителем самой себе.</exception>
    public void SetParent(Category? parent)
    {
        if (parent is not null && (ReferenceEquals(parent, this) || (parent.Id != 0 && parent.Id == Id)))
        {
            throw new InvalidOperationException("Категория не может быть родителем самой себя.");
        }

        Parent = parent;
        ParentId = parent?.Id;
    }
}
