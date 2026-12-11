using System.Net;
using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Market.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Market.Infrastructure.Reviews;

/// <inheritdoc cref="IProductQuestionService"/>
internal sealed class ProductQuestionService(
    MarketDbContext db, ICatalogCacheInvalidator cacheInvalidator, IEmailSender emailSender,
    IAuditLog auditLog, ILogger<ProductQuestionService> logger)
    : IProductQuestionService
{
    public async Task<IReadOnlyList<ProductQuestionItem>> GetForProductAsync(
        int productId, CancellationToken cancellationToken) =>
        await db.ProductQuestions.AsNoTracking()
            .Where(q => q.ProductId == productId)
            .OrderByDescending(q => q.CreatedAtUtc)
            .Select(q => new ProductQuestionItem(q.Id, q.AuthorName, q.Text, q.CreatedAtUtc, q.Answer, q.AnsweredAtUtc))
            .ToListAsync(cancellationToken);

    public async Task<ProductQuestionOperationResult> AskAsync(
        string? userId, int productId, string? guestName, string? guestEmail, string text,
        CancellationToken cancellationToken)
    {
        var product = await db.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
        {
            return ProductQuestionOperationResult.NotFound();
        }

        int? customerId = null;
        string authorName;
        string authorEmail = string.Empty;
        if (userId is not null)
        {
            var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);
            if (customer is null)
            {
                return ProductQuestionOperationResult.Failure("Клиентская запись не найдена.");
            }

            customerId = customer.Id;
            authorName = customer.Name;
        }
        else
        {
            authorName = guestName ?? string.Empty;
            authorEmail = guestEmail ?? string.Empty;
        }

        ProductQuestion question;
        try
        {
            question = new ProductQuestion(productId, customerId, authorName, authorEmail, text);
        }
        catch (ArgumentException ex)
        {
            return ProductQuestionOperationResult.Failure(ex.Message);
        }

        db.ProductQuestions.Add(question);
        await db.SaveChangesAsync(cancellationToken);

        // Вопрос виден сразу — сброс кэша тут же, не при отдельном шаге модерации, которого нет.
        await cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [product.Category.Slug.Value], product.Seller.Slug.Value, cancellationToken);
        await NotifySellerAsync(product, question, cancellationToken);

        return ProductQuestionOperationResult.Success();
    }

    public async Task<Paged<ProductQuestionSellerItem>> ListForSellerAsync(
        string sellerUserId, int page, CancellationToken cancellationToken)
    {
        var sellerId = await db.Sellers.AsNoTracking()
            .Where(s => s.UserId == sellerUserId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (sellerId is null)
        {
            return new Paged<ProductQuestionSellerItem>([], 1, 1);
        }

        // Неотвеченные первыми (AnsweredAtUtc IS NULL раньше любой даты), внутри группы — новые сверху.
        var query = db.ProductQuestions.AsNoTracking()
            .Where(q => db.Products.Any(p => p.Id == q.ProductId && p.SellerId == sellerId))
            .OrderBy(q => q.AnsweredAtUtc.HasValue)
            .ThenByDescending(q => q.CreatedAtUtc);

        var paged = await Paging.ToPagedAsync(query, page, cancellationToken);
        var productIds = paged.Items.Select(q => q.ProductId).Distinct().ToList();
        var productNames = await db.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        var items = paged.Items
            .Select(q => new ProductQuestionSellerItem(
                q.Id, q.ProductId, productNames.GetValueOrDefault(q.ProductId, "Товар удалён"), q.AuthorName,
                q.Text, q.CreatedAtUtc, q.Answer, q.AnsweredAtUtc))
            .ToList();

        return new Paged<ProductQuestionSellerItem>(items, paged.Page, paged.TotalPages);
    }

    public async Task<ProductQuestionOperationResult> AnswerAsync(
        string sellerUserId, int questionId, string answer, CancellationToken cancellationToken)
    {
        var sellerId = await db.Sellers.AsNoTracking()
            .Where(s => s.UserId == sellerUserId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (sellerId is null)
        {
            return ProductQuestionOperationResult.NotFound();
        }

        var question = await db.ProductQuestions.FirstOrDefaultAsync(
            q => q.Id == questionId && db.Products.Any(p => p.Id == q.ProductId && p.SellerId == sellerId),
            cancellationToken);
        if (question is null)
        {
            return ProductQuestionOperationResult.NotFound();
        }

        try
        {
            question.SetAnswer(answer);
        }
        catch (ArgumentException ex)
        {
            return ProductQuestionOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await InvalidateProductCacheAsync(question.ProductId, cancellationToken);
        return ProductQuestionOperationResult.Success();
    }

    public async Task<Paged<ProductQuestionConsoleItem>> ListForConsoleAsync(int page, CancellationToken cancellationToken)
    {
        var query = db.ProductQuestions.AsNoTracking().OrderByDescending(q => q.CreatedAtUtc);
        var paged = await Paging.ToPagedAsync(query, page, cancellationToken);

        var productIds = paged.Items.Select(q => q.ProductId).Distinct().ToList();
        var products = await db.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .Select(p => new { p.Id, p.Name, SellerName = p.Seller.Name })
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var items = paged.Items
            .Select(q => new ProductQuestionConsoleItem(
                q.Id, q.ProductId,
                products.TryGetValue(q.ProductId, out var product) ? product.Name : "Товар удалён",
                products.TryGetValue(q.ProductId, out var p2) ? p2.SellerName : "—",
                q.AuthorName, q.Text, q.CreatedAtUtc, q.Answer, q.AnsweredAtUtc))
            .ToList();

        return new Paged<ProductQuestionConsoleItem>(items, paged.Page, paged.TotalPages);
    }

    public async Task<ProductQuestionOperationResult> DeleteAsync(
        int questionId, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var question = await db.ProductQuestions.FirstOrDefaultAsync(q => q.Id == questionId, cancellationToken);
        if (question is null)
        {
            return ProductQuestionOperationResult.NotFound();
        }

        var productId = question.ProductId;
        db.ProductQuestions.Remove(question);
        await db.SaveChangesAsync(cancellationToken);
        await InvalidateProductCacheAsync(productId, cancellationToken);
        // Без текста вопроса в записи — только идентификатор, тем же приёмом, что модерация отзыва.
        await auditLog.WriteAsync(
            new AuditRecord(actingUserId, actingUserName, "ProductQuestionDelete", "ProductQuestion", questionId.ToString(), $"Вопрос #{questionId} удалён"),
            cancellationToken);
        return ProductQuestionOperationResult.Success();
    }

    private async Task InvalidateProductCacheAsync(int productId, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
        {
            return;
        }

        await cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [product.Category.Slug.Value], product.Seller.Slug.Value, cancellationToken);
    }

    private async Task NotifySellerAsync(Product product, ProductQuestion question, CancellationToken cancellationToken)
    {
        var sellerEmail = await db.Users.AsNoTracking()
            .Where(u => u.Id == product.Seller.UserId)
            .Select(u => u.Email)
            .FirstOrDefaultAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(sellerEmail))
        {
            logger.LogWarning("Письмо продавцу о вопросе не отправлено: у товара {ProductId} нет адреса учётной записи продавца.", product.Id);
            return;
        }

        var body = $"Новый вопрос о товаре «{WebUtility.HtmlEncode(product.Name)}»:<br><br>"
            + $"{WebUtility.HtmlEncode(question.Text)}<br><br>"
            + "Ответить можно в кабинете: /cabinet/questions";
        var sent = await emailSender.SendAsync(sellerEmail!, $"Новый вопрос о товаре «{product.Name}»", body, cancellationToken);
        if (!sent)
        {
            logger.LogWarning("Не удалось отправить письмо продавцу о вопросе #{QuestionId}.", question.Id);
        }
    }
}
