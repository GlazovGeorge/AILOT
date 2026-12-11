namespace Ailot.Web.Options;

/// <summary>
/// Где на диске лежат готовые фотографии товаров. В разработке — та же папка, куда их кладёт
/// импорт; на сервере путь задаётся переменной окружения, а сами файлы отдаёт nginx напрямую —
/// код об этом не знает, маршрут одинаковый в обоих случаях.
/// </summary>
public sealed class MediaOptions
{
    /// <summary>Каталог изображений — вне репозитория, тот же, что использует Ailot.Import.</summary>
    public string ImagesRoot { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AILOT", "images");
}
