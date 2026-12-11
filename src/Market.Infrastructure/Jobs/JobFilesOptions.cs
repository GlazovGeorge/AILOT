namespace Market.Infrastructure.Jobs;

/// <summary>
/// Где на диске лежат файлы результата фоновых операций — вне <c>wwwroot</c>, скачивание
/// только через проверенный правами маршрут, не статикой напрямую. Раздел конфигурации <c>Jobs</c>.
/// </summary>
public sealed class JobFilesOptions
{
    /// <summary>Каталог файлов результата.</summary>
    public string FilesRoot { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GlazovMarket2", "jobs");

    /// <summary>Срок хранения файла результата — по истечении воркер удаляет его при очередном опросе.</summary>
    public int RetentionDays { get; set; } = 7;
}
