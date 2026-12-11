namespace Market.Import;

/// <summary>Настройки прогона импорта. Раздел конфигурации <c>Import</c>.</summary>
internal sealed class ImportOptions
{
    /// <summary>Корень сайта-источника.</summary>
    public string SourceBaseUrl { get; set; } = "https://gagaring.ru";

    /// <summary>
    /// Каталог кэша сырых ответов источника — вне репозитория (по умолчанию профиль пользователя,
    /// не рабочее дерево git).
    /// </summary>
    public string CacheDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GlazovMarket2", "import-cache");

    /// <summary>Каталог, куда складываются готовые WebP-фотографии — тоже вне репозитория.</summary>
    public string ImageOutputDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GlazovMarket2", "images");

    /// <summary>Вежливая задержка между сетевыми запросами к источнику (кэш-хиты не ждут).</summary>
    public int RequestDelayMilliseconds { get; set; } = 200;

    /// <summary>
    /// Путь к манифесту ограниченного прогона (<see cref="ImportManifest"/>) — вне репозитория.
    /// Пусто — импорт всего каталога источника.
    /// </summary>
    public string? ManifestPath { get; set; }
}
