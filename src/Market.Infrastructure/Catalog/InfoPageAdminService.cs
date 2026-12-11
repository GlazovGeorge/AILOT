using Market.Application;
using Market.Domain;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="IInfoPageAdminService"/>
internal sealed class InfoPageAdminService(MarketDbContext db, ICatalogCacheInvalidator cacheInvalidator)
    : IInfoPageAdminService
{
    public async Task<IReadOnlyList<InfoPageAdminItem>> ListAsync(CancellationToken cancellationToken) =>
        await db.InfoPages.AsNoTracking()
            .OrderBy(p => p.Title)
            .Select(p => new InfoPageAdminItem(
                p.Id, p.Slug.Value, p.Title, p.Content, p.IsActive, p.UpdatedAtUtc, EF.Property<uint>(p, "xmin"),
                p.Seo.Title, p.Seo.H1, p.Seo.Description))
            .ToListAsync(cancellationToken);

    public async Task<InfoPageAdminItem?> GetAsync(int id, CancellationToken cancellationToken) =>
        await db.InfoPages.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new InfoPageAdminItem(
                p.Id, p.Slug.Value, p.Title, p.Content, p.IsActive, p.UpdatedAtUtc, EF.Property<uint>(p, "xmin"),
                p.Seo.Title, p.Seo.H1, p.Seo.Description))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<InfoPageOperationResult> UpdateSeoAsync(int id, SeoInput seo, uint rowVersion, CancellationToken cancellationToken)
    {
        var page = await db.InfoPages.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (page is null)
        {
            return InfoPageOperationResult.Failure("Страница не найдена.");
        }

        db.Entry(page).Property<uint>("xmin").OriginalValue = rowVersion;

        try
        {
            page.SetSeo(SeoFields.Parse(seo.Title, seo.H1, seo.Description));
        }
        catch (ArgumentException ex)
        {
            return InfoPageOperationResult.Failure(ex.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(page).State = EntityState.Detached;
            return InfoPageOperationResult.ConflictResult();
        }

        await cacheInvalidator.InvalidatePageAsync(page.Slug.Value, cancellationToken);
        return InfoPageOperationResult.Success();
    }

    public async Task<InfoPageOperationResult> CreateAsync(
        string title, string slug, string contentHtml, bool isActive, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return InfoPageOperationResult.Failure("Заголовок страницы не может быть пустым.");
        }

        var slugValue = string.IsNullOrWhiteSpace(slug) ? SellerSlugGenerator.Slugify(title) : slug.Trim();
        if (slugValue.Length == 0)
        {
            return InfoPageOperationResult.Failure("Не удалось выработать адрес из заголовка — укажите его вручную.");
        }

        if (!TryCreateSlug(slugValue, out var parsedSlug, out var slugError))
        {
            return InfoPageOperationResult.Failure(slugError!);
        }

        if (await db.InfoPages.AsNoTracking().AnyAsync(p => p.Slug == parsedSlug, cancellationToken))
        {
            return InfoPageOperationResult.Failure($"Адрес «{parsedSlug.Value}» уже занят другой страницей.");
        }

        InfoPage page;
        try
        {
            page = new InfoPage(parsedSlug, title, HtmlSanitizer.Sanitize(contentHtml));
        }
        catch (ArgumentException ex)
        {
            return InfoPageOperationResult.Failure(ex.Message);
        }

        if (!isActive)
        {
            page.Deactivate();
        }

        db.InfoPages.Add(page);
        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidatePageAsync(page.Slug.Value, cancellationToken);
        return InfoPageOperationResult.CreatedResult(page.Id);
    }

    public async Task<InfoPageOperationResult> UpdateAsync(
        int id, string title, string slug, string contentHtml, bool isActive, uint rowVersion,
        CancellationToken cancellationToken)
    {
        var page = await db.InfoPages.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (page is null)
        {
            return InfoPageOperationResult.Failure("Страница не найдена.");
        }

        // Значение xmin, снятое при открытии формы, становится «ожидаемым исходным» —
        // SaveChanges допишет его в WHERE и провалится, если строку успели изменить.
        db.Entry(page).Property<uint>("xmin").OriginalValue = rowVersion;

        // Сбрасываем адрес, под которым страница реально закэширована сейчас — не новый,
        // у которого пока нет кэша.
        var cachedSlug = page.Slug.Value;

        var trimmedSlug = string.IsNullOrWhiteSpace(slug) ? string.Empty : slug.Trim();
        if (trimmedSlug.Length > 0 && trimmedSlug != page.Slug.Value)
        {
            if (!TryCreateSlug(trimmedSlug, out var newSlug, out var slugError))
            {
                return InfoPageOperationResult.Failure(slugError!);
            }

            if (await db.InfoPages.AsNoTracking().AnyAsync(p => p.Id != id && p.Slug == newSlug, cancellationToken))
            {
                return InfoPageOperationResult.Failure($"Адрес «{newSlug.Value}» уже занят другой страницей.");
            }

            page.ChangeSlug(newSlug);
        }

        try
        {
            page.UpdateContent(title, HtmlSanitizer.Sanitize(contentHtml));
        }
        catch (ArgumentException ex)
        {
            return InfoPageOperationResult.Failure(ex.Message);
        }

        if (isActive)
        {
            page.Activate();
        }
        else
        {
            page.Deactivate();
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(page).State = EntityState.Detached;
            return InfoPageOperationResult.ConflictResult();
        }

        await cacheInvalidator.InvalidatePageAsync(cachedSlug, cancellationToken);
        if (page.Slug.Value != cachedSlug)
        {
            await cacheInvalidator.InvalidatePageAsync(page.Slug.Value, cancellationToken);
        }

        return InfoPageOperationResult.Success();
    }

    private static bool TryCreateSlug(string value, out Slug slug, out string? error)
    {
        try
        {
            slug = Slug.Create(value);
            error = null;
            return true;
        }
        catch (ArgumentException ex)
        {
            slug = null!;
            error = ex.Message;
            return false;
        }
    }
}
