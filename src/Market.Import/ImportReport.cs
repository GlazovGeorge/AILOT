namespace Market.Import;

/// <summary>Итог одного прогона импорта — печатается целиком, ничего не пропускается молча.</summary>
internal sealed class ImportReport
{
    public int SourceSlugCount { get; set; }
    public int SellersCreated { get; set; }
    public int SellersUpdated { get; set; }
    public int CategoriesCreated { get; set; }
    public int CategoriesUpdated { get; set; }
    public int ProductsCreated { get; set; }
    public int ProductsUpdated { get; set; }
    public int ProductsDeactivated { get; set; }
    public int VariantsUpserted { get; set; }
    public int ImagesProcessed { get; set; }
    public int ImagesRecolored { get; set; }
    public int SellersLinked { get; set; }

    /// <summary>Правила манифеста, которые не удалось применить (нет учётной записи, нет категории).</summary>
    public List<string> ManifestWarnings { get; } = [];

    public List<(string Slug, string Reason)> SkippedProducts { get; } = [];
    public List<(string Slug, string Reason)> SkippedImages { get; } = [];

    public void Print()
    {
        Console.WriteLine();
        Console.WriteLine("=== Отчёт импорта ===");
        Console.WriteLine($"Адресов в sitemap источника: {SourceSlugCount}");
        Console.WriteLine($"Продавцы: {SellersCreated} новых, {SellersUpdated} обновлено");
        Console.WriteLine($"Категории: {CategoriesCreated} новых, {CategoriesUpdated} обновлено");
        Console.WriteLine($"Товары: {ProductsCreated} новых, {ProductsUpdated} обновлено, {ProductsDeactivated} помечено неактивными (пропали из источника)");
        Console.WriteLine($"Вариантов записано: {VariantsUpserted}");
        Console.WriteLine($"Фотографий обработано: {ImagesProcessed}, перекрашено: {ImagesRecolored}");
        Console.WriteLine($"Продавцов привязано к учётным записям: {SellersLinked}");

        if (ManifestWarnings.Count > 0)
        {
            Console.WriteLine($"Предупреждения манифеста: {ManifestWarnings.Count}");
            foreach (var warning in ManifestWarnings)
            {
                Console.WriteLine($"  - {warning}");
            }
        }

        if (SkippedProducts.Count > 0)
        {
            Console.WriteLine($"Пропущено товаров: {SkippedProducts.Count}");
            foreach (var (slug, reason) in SkippedProducts)
            {
                Console.WriteLine($"  - {slug}: {reason}");
            }
        }

        if (SkippedImages.Count > 0)
        {
            Console.WriteLine($"Пропущено фотографий: {SkippedImages.Count}");
            foreach (var (slug, reason) in SkippedImages)
            {
                Console.WriteLine($"  - {slug}: {reason}");
            }
        }
    }
}
