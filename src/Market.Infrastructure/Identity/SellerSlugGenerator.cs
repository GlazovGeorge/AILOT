using System.Text;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Identity;

/// <summary>
/// Превращает название продавца (обычно кириллицей) в уникальный <see cref="Slug"/>: практическая
/// транслитерация, затем всё, кроме латиницы/цифр, — в дефис. Занятое значение получает числовой
/// суффикс — регистрация не должна падать из-за однофамильцев.
/// </summary>
internal static class SellerSlugGenerator
{
    private static readonly Dictionary<char, string> Transliteration = new()
    {
        ['а'] = "a", ['б'] = "b", ['в'] = "v", ['г'] = "g", ['д'] = "d", ['е'] = "e", ['ё'] = "e",
        ['ж'] = "zh", ['з'] = "z", ['и'] = "i", ['й'] = "y", ['к'] = "k", ['л'] = "l", ['м'] = "m",
        ['н'] = "n", ['о'] = "o", ['п'] = "p", ['р'] = "r", ['с'] = "s", ['т'] = "t", ['у'] = "u",
        ['ф'] = "f", ['х'] = "h", ['ц'] = "c", ['ч'] = "ch", ['ш'] = "sh", ['щ'] = "sch", ['ъ'] = "",
        ['ы'] = "y", ['ь'] = "", ['э'] = "e", ['ю'] = "yu", ['я'] = "ya",
    };

    public static async Task<Slug> GenerateUniqueAsync(MarketDbContext db, string sellerName, CancellationToken cancellationToken)
    {
        var baseValue = Slugify(sellerName);
        if (baseValue.Length == 0)
        {
            baseValue = "seller";
        }

        var candidate = baseValue;
        var suffix = 1;
        while (await db.Sellers.AsNoTracking().AnyAsync(s => s.Slug == Slug.Create(candidate), cancellationToken))
        {
            suffix++;
            candidate = $"{baseValue}-{suffix}";
        }

        return Slug.Create(candidate);
    }

    internal static string Slugify(string text)
    {
        var builder = new StringBuilder(text.Length);
        var previousWasDash = false;

        foreach (var ch in text.ToLowerInvariant())
        {
            var mapped = Transliteration.TryGetValue(ch, out var latin)
                ? latin
                : char.IsAsciiLetterOrDigit(ch) || ch is '_' or '-' ? ch.ToString() : "-";

            foreach (var mappedChar in mapped)
            {
                if (mappedChar == '-')
                {
                    if (!previousWasDash && builder.Length > 0)
                    {
                        builder.Append('-');
                        previousWasDash = true;
                    }
                }
                else
                {
                    builder.Append(mappedChar);
                    previousWasDash = false;
                }
            }
        }

        return builder.ToString().Trim('-');
    }
}
