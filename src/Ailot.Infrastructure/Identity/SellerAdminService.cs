using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Identity;

/// <inheritdoc cref="ISellerAdminService"/>
internal sealed class SellerAdminService(
    AilotDbContext db, ICatalogCacheInvalidator cacheInvalidator, IAuditLog auditLog,
    UserManager<ApplicationUser> userManager)
    : ISellerAdminService
{
    public async Task<IReadOnlyList<SellerApplicationItem>> ListPendingAsync(CancellationToken cancellationToken) =>
        await (
            from seller in db.Sellers.AsNoTracking()
            join user in db.Users.AsNoTracking() on seller.UserId equals user.Id
            where seller.State == SellerState.Pending && user.EmailConfirmed
            orderby seller.CreatedAtUtc
            select new SellerApplicationItem(seller.Id, seller.Name, user.Email!, seller.Description, seller.CreatedAtUtc)
        ).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SellerApplicationItem>> ListApprovedAsync(CancellationToken cancellationToken) =>
        await (
            from seller in db.Sellers.AsNoTracking()
            where seller.State == SellerState.Active
            orderby seller.Name
            select new SellerApplicationItem(
                seller.Id, seller.Name,
                db.Users.Where(u => u.Id == seller.UserId).Select(u => u.Email!).FirstOrDefault() ?? string.Empty,
                seller.Description, seller.CreatedAtUtc)
        ).ToListAsync(cancellationToken);

    public Task<SellerDecisionResult> ApproveAsync(
        int sellerId, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        DecideAsync(
            sellerId, seller => seller.Approve(), cancellationToken,
            auditAction: "seller.approve", actingUserId, actingUserName);

    public Task<SellerDecisionResult> RejectAsync(
        int sellerId, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        DecideAsync(
            sellerId, seller => seller.Reject(), cancellationToken,
            auditAction: "seller.reject", actingUserId, actingUserName);

    public async Task<IReadOnlyList<SellerConsoleItem>> ListAllAsync(CancellationToken cancellationToken)
    {
        var sellers = await (
            from seller in db.Sellers.AsNoTracking()
            select new
            {
                seller.Id, seller.Name, seller.State, seller.CreatedAtUtc,
                Email = db.Users.Where(u => u.Id == seller.UserId).Select(u => u.Email!).FirstOrDefault() ?? string.Empty,
            })
            .ToListAsync(cancellationToken);

        var productCounts = await db.Products.AsNoTracking()
            .GroupBy(p => p.SellerId)
            .Select(g => new { SellerId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.SellerId, x => x.Count, cancellationToken);
        var orderCounts = await db.Orders.AsNoTracking()
            .GroupBy(o => o.SellerId)
            .Select(g => new { SellerId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.SellerId, x => x.Count, cancellationToken);

        return sellers
            .Select(s => new SellerConsoleItem(
                s.Id, s.Name, s.Email, s.State,
                productCounts.GetValueOrDefault(s.Id), orderCounts.GetValueOrDefault(s.Id), s.CreatedAtUtc))
            .ToList();
    }

    public async Task<SellerConsolePage> ListPageAsync(
        SellerConsoleFilter filter, string sort, string direction, int pageNumber, int pageSize,
        CancellationToken cancellationToken)
    {
        var query = db.Sellers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = "%" + EscapeLike(filter.Search.Trim()) + "%";
            // Почта живёт в учётной записи, название — на продавце: поиск по обоим полям сразу,
            // чтобы строка находилась и по имени человека, и по адресу входа.
            query = query.Where(s =>
                EF.Functions.ILike(s.Name, pattern, @"\")
                || db.Users.Any(u => u.Id == s.UserId && u.Email != null && EF.Functions.ILike(u.Email, pattern, @"\")));
        }

        if (filter.State is { } state)
        {
            query = query.Where(s => s.State == state);
        }

        if (filter.Verified is { } verified)
        {
            query = verified
                ? query.Where(s => s.VerifiedAtUtc != null)
                : query.Where(s => s.VerifiedAtUtc == null);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // Where→Join→OrderBy→Select→Skip→Take анонимными типами до материализующего Select —
        // иначе EF не транслирует сортировку поверх подсчёта решений и заявок (тот же приём,
        // что в ProductConsoleService/CustomerConsoleService).
        var joined =
            from s in query
            select new
            {
                Seller = s,
                ProductCount = db.Products.Count(p => p.SellerId == s.Id),
                OrderCount = db.Orders.Count(o => o.SellerId == s.Id),
            };

        var descending = direction == "desc";
        var ordered = sort switch
        {
            "state" => descending
                ? joined.OrderByDescending(x => x.Seller.State)
                : joined.OrderBy(x => x.Seller.State),
            "verified" => descending
                ? joined.OrderByDescending(x => x.Seller.VerifiedAtUtc != null)
                : joined.OrderBy(x => x.Seller.VerifiedAtUtc != null),
            "productCount" => descending
                ? joined.OrderByDescending(x => x.ProductCount)
                : joined.OrderBy(x => x.ProductCount),
            "orderCount" => descending
                ? joined.OrderByDescending(x => x.OrderCount)
                : joined.OrderBy(x => x.OrderCount),
            "createdAt" => descending
                ? joined.OrderByDescending(x => x.Seller.CreatedAtUtc)
                : joined.OrderBy(x => x.Seller.CreatedAtUtc),
            _ => descending
                ? joined.OrderByDescending(x => x.Seller.Name)
                : joined.OrderBy(x => x.Seller.Name),
        };

        var page = Math.Max(pageNumber, 1);
        var rows = await ordered
            .Select(x => new
            {
                x.Seller.Id,
                x.Seller.Name,
                x.Seller.State,
                x.Seller.VerifiedAtUtc,
                x.ProductCount,
                x.OrderCount,
                x.Seller.CreatedAtUtc,
                Email = db.Users.Where(u => u.Id == x.Seller.UserId).Select(u => u.Email!).FirstOrDefault() ?? string.Empty,
            })
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new SellerConsoleRow(
                r.Id, r.Name, r.Email, r.State, r.VerifiedAtUtc is not null,
                r.ProductCount, r.OrderCount, r.CreatedAtUtc))
            .ToList();

        return new SellerConsolePage(items, totalCount);
    }

    public async Task<SellerConsoleDetails?> GetDetailsAsync(int sellerId, CancellationToken cancellationToken)
    {
        var found = await (
            from seller in db.Sellers.AsNoTracking()
            where seller.Id == sellerId
            select new
            {
                seller.Id, seller.Slug, seller.Name, seller.Description, seller.PaymentTerms, seller.DeliveryTerms,
                seller.State, seller.CreatedAtUtc,
                Email = db.Users.Where(u => u.Id == seller.UserId).Select(u => u.Email!).FirstOrDefault() ?? string.Empty,
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (found is null)
        {
            return null;
        }

        var productCount = await db.Products.AsNoTracking().CountAsync(p => p.SellerId == sellerId, cancellationToken);
        var orderCount = await db.Orders.AsNoTracking().CountAsync(o => o.SellerId == sellerId, cancellationToken);
        return new SellerConsoleDetails(
            found.Id, found.Slug.Value, found.Name, found.Email, found.Description, found.PaymentTerms, found.DeliveryTerms,
            found.State, productCount, orderCount, found.CreatedAtUtc);
    }

    public async Task<SellerConsoleProfile?> GetProfileAsync(int sellerId, CancellationToken cancellationToken)
    {
        var found = await db.Sellers.AsNoTracking()
            .Where(s => s.Id == sellerId)
            .Select(s => new { Seller = s, RowVersion = EF.Property<uint>(s, "xmin") })
            .FirstOrDefaultAsync(cancellationToken);
        if (found is null)
        {
            return null;
        }

        var seller = found.Seller;
        var email = seller.UserId is null
            ? string.Empty
            : await db.Users.AsNoTracking()
                .Where(u => u.Id == seller.UserId)
                .Select(u => u.Email!)
                .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

        // Решения — первые 50 по названию: карточка показывает состав работы, а не весь каталог
        // исполнителя; полный список — по ссылке в раздел «Решения» с фильтром разработчика.
        var products = await (
            from p in db.Products.AsNoTracking()
            where p.SellerId == sellerId
            orderby p.Name
            select new SellerConsoleProductRow(
                p.Id, p.Name, p.Slug.Value, p.Category.Name, p.PriceKopecks,
                p.IsActive, p.HiddenByOwner, p.VerifiedByOwner))
            .Take(50)
            .ToListAsync(cancellationToken);

        var orders = await db.Orders.AsNoTracking()
            .Where(o => o.SellerId == sellerId)
            .OrderByDescending(o => o.CreatedAtUtc)
            .Take(20)
            .Select(o => new SellerConsoleOrderRow(o.Id, o.Number, o.CreatedAtUtc, o.TotalKopecks, o.Status))
            .ToListAsync(cancellationToken);

        var productCount = await db.Products.AsNoTracking().CountAsync(p => p.SellerId == sellerId, cancellationToken);
        var orderCount = await db.Orders.AsNoTracking().CountAsync(o => o.SellerId == sellerId, cancellationToken);
        var revenue = await db.Orders.AsNoTracking()
            .Where(o => o.SellerId == sellerId)
            .SumAsync(o => o.TotalKopecks, cancellationToken);
        var reviewCount = await db.Reviews.AsNoTracking()
            .CountAsync(r => db.Products.Any(p => p.Id == r.ProductId && p.SellerId == sellerId), cancellationToken);
        var questionCount = await db.ProductQuestions.AsNoTracking()
            .CountAsync(q => db.Products.Any(p => p.Id == q.ProductId && p.SellerId == sellerId), cancellationToken);

        return new SellerConsoleProfile(
            seller.Id, seller.Slug.Value, seller.Name, email, seller.Description, seller.Industries, seller.Stack,
            seller.PaymentTerms, seller.DeliveryTerms, seller.State, seller.VerifiedAtUtc is not null,
            seller.VerifiedAtUtc, seller.CreatedAtUtc, seller.UserId, found.RowVersion,
            productCount, orderCount, revenue, reviewCount, questionCount, products, orders);
    }

    public Task<SellerDecisionResult> BlockAsync(
        int sellerId, string reason, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return Task.FromResult(SellerDecisionResult.Failure("Причина блокировки обязательна."));
        }

        return DecideAsync(
            sellerId, seller => seller.Block(), cancellationToken,
            auditAction: "seller.block", actingUserId, actingUserName, reason);
    }

    public Task<SellerDecisionResult> UnblockAsync(
        int sellerId, string? reason, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        DecideAsync(
            sellerId, seller => seller.Unblock(), cancellationToken,
            auditAction: "seller.unblock", actingUserId, actingUserName, reason);

    public async Task<SellerVerificationResult> SetVerifiedAsync(
        int sellerId, bool verified, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var seller = await db.Sellers.FirstOrDefaultAsync(s => s.Id == sellerId, cancellationToken);
        if (seller is null)
        {
            return SellerVerificationResult.Failure("Разработчик не найден.");
        }

        // Повторное нажатие не ошибка и не повод писать строку в журнал — состояние уже такое.
        if ((seller.VerifiedAtUtc is not null) == verified)
        {
            return SellerVerificationResult.Success();
        }

        if (verified)
        {
            seller.Verify(DateTime.UtcNow);
        }
        else
        {
            seller.Unverify();
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(seller).State = EntityState.Detached;
            return SellerVerificationResult.Failure("Запись изменена или удалена, откройте её заново.");
        }

        await InvalidateSellerCacheAsync(seller, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, verified ? "SellerVerify" : "SellerUnverify", "Seller",
                seller.Id.ToString(),
                verified
                    ? $"Исполнитель «{seller.Name}» отмечен проверенным"
                    : $"Исполнитель «{seller.Name}»: отметка проверки снята"),
            cancellationToken);
        return SellerVerificationResult.Success();
    }

    public async Task<SellerConsoleOperationResult> CreateAsync(
        SellerCreateInput input, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var name = (input.Name ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            return SellerConsoleOperationResult.Failure("Название разработчика не может быть пустым.");
        }

        var email = (input.Email ?? string.Empty).Trim();
        if (email.Length == 0)
        {
            return SellerConsoleOperationResult.Failure("Почта обязательна — по ней разработчик входит в кабинет.");
        }

        if (string.IsNullOrWhiteSpace(input.Password))
        {
            return SellerConsoleOperationResult.Failure("Пароль обязателен — без него разработчик не войдёт в кабинет.");
        }

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return SellerConsoleOperationResult.Failure($"Учётная запись с почтой «{email}» уже существует.");
        }

        Slug slug;
        var requestedSlug = (input.Slug ?? string.Empty).Trim();
        if (requestedSlug.Length == 0)
        {
            slug = await SellerSlugGenerator.GenerateUniqueAsync(db, name, cancellationToken);
        }
        else
        {
            try
            {
                slug = Slug.Create(requestedSlug);
            }
            catch (ArgumentException ex)
            {
                return SellerConsoleOperationResult.Failure(ex.Message);
            }

            if (await db.Sellers.AsNoTracking().AnyAsync(s => s.Slug == slug, cancellationToken))
            {
                return SellerConsoleOperationResult.Failure($"Адрес «{slug.Value}» уже занят другим разработчиком.");
            }
        }

        // Учётная запись и профиль — одна операция: без одного из двух разработчик не войдёт
        // в кабинет, поэтому и создавать их надо вместе либо не создавать вовсе.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
        var created = await userManager.CreateAsync(user, input.Password);
        if (!created.Succeeded)
        {
            return SellerConsoleOperationResult.Failure(DescribeIdentityErrors(created.Errors));
        }

        var roleAssigned = await userManager.AddToRoleAsync(user, IdentityRoles.Seller);
        if (!roleAssigned.Succeeded)
        {
            return SellerConsoleOperationResult.Failure(DescribeIdentityErrors(roleAssigned.Errors));
        }

        Seller seller;
        try
        {
            seller = new Seller(slug, name, input.Description ?? string.Empty, input.PaymentTerms ?? string.Empty, input.DeliveryTerms ?? string.Empty);
            seller.AttachAccount(user.Id);
            seller.SetProfile(input.Industries, input.Stack);
        }
        catch (ArgumentException ex)
        {
            return SellerConsoleOperationResult.Failure(ex.Message);
        }

        db.Sellers.Add(seller);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await InvalidateSellerProfileAsync(seller.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "SellerCreate", "Seller", seller.Id.ToString(),
                $"Разработчик «{seller.Name}» создан, учётная запись {email}"),
            cancellationToken);
        return SellerConsoleOperationResult.SuccessResult(seller.Id);
    }

    public async Task<SellerConsoleOperationResult> UpdateAsync(
        int sellerId, SellerUpdateInput input, uint rowVersion, string actingUserId, string actingUserName,
        CancellationToken cancellationToken)
    {
        var seller = await db.Sellers.FirstOrDefaultAsync(s => s.Id == sellerId, cancellationToken);
        if (seller is null)
        {
            return SellerConsoleOperationResult.NotFound();
        }

        // Значение xmin, снятое при открытии формы, становится «ожидаемым исходным» —
        // SaveChanges допишет его в WHERE и провалится, если строку успели изменить.
        db.Entry(seller).Property<uint>("xmin").OriginalValue = rowVersion;

        try
        {
            seller.UpdateProfile(
                input.Name ?? string.Empty, input.Description ?? string.Empty,
                input.PaymentTerms ?? string.Empty, input.DeliveryTerms ?? string.Empty);
            seller.SetProfile(input.Industries, input.Stack);
        }
        catch (ArgumentException ex)
        {
            return SellerConsoleOperationResult.Failure(ex.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(seller).State = EntityState.Detached;
            return SellerConsoleOperationResult.ConflictResult();
        }

        await InvalidateSellerProfileAsync(seller.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "SellerUpdate", "Seller", seller.Id.ToString(),
                $"Разработчик «{seller.Name}»: профиль изменён"),
            cancellationToken);
        return SellerConsoleOperationResult.SuccessResult(seller.Id);
    }

    public async Task<SellerConsoleOperationResult> DeleteAsync(
        int sellerId, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var seller = await db.Sellers.FirstOrDefaultAsync(s => s.Id == sellerId, cancellationToken);
        if (seller is null)
        {
            return SellerConsoleOperationResult.NotFound();
        }

        // История площадки важнее чистоты справочника: решения и заявки разработчика — чужие
        // данные, их удаление молча стёрло бы заказы покупателей. Такой профиль блокируют.
        var productCount = await db.Products.AsNoTracking().CountAsync(p => p.SellerId == sellerId, cancellationToken);
        var orderCount = await db.Orders.AsNoTracking().CountAsync(o => o.SellerId == sellerId, cancellationToken);
        if (productCount > 0 || orderCount > 0)
        {
            return SellerConsoleOperationResult.Failure(
                $"Удалить нельзя: у разработчика есть решения ({productCount}) или заявки ({orderCount}). "
                + "Заблокируйте его — профиль скроется с витрины, история сохранится.");
        }

        var (deletedName, slugValue, userId) = (seller.Name, seller.Slug.Value, seller.UserId);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Sellers.Remove(seller);
        await db.SaveChangesAsync(cancellationToken);

        if (userId is not null)
        {
            var user = await userManager.FindByIdAsync(userId);
            if (user is not null)
            {
                // Роли и claims уходят каскадом Identity, отдельно чистить назначения не нужно.
                var deleted = await userManager.DeleteAsync(user);
                if (!deleted.Succeeded)
                {
                    return SellerConsoleOperationResult.Failure(
                        $"Профиль удалён, но учётную запись удалить не удалось: {DescribeIdentityErrors(deleted.Errors)}");
                }
            }
        }

        await transaction.CommitAsync(cancellationToken);

        await cacheInvalidator.InvalidateSellerStateAsync(slugValue, [], [], cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "SellerDelete", "Seller", sellerId.ToString(),
                $"Разработчик «{deletedName}» удалён вместе с учётной записью"),
            cancellationToken);
        return SellerConsoleOperationResult.SuccessResult(sellerId);
    }

    /// <summary>
    /// Понятные человеку сообщения Identity вместо английских кодов: значения требований к паролю
    /// берутся из настроек <see cref="UserManager{TUser}.Options"/>, а не из придуманных чисел.
    /// </summary>
    private string DescribeIdentityErrors(IEnumerable<IdentityError> errors)
    {
        var password = userManager.Options.Password;
        return string.Join(" ", errors.Select(error => error.Code switch
        {
            "PasswordTooShort" => $"Пароль короче {password.RequiredLength} знаков.",
            "PasswordRequiresDigit" => "В пароле нужна хотя бы одна цифра.",
            "PasswordRequiresLower" => "В пароле нужна хотя бы одна строчная латинская буква.",
            "PasswordRequiresUpper" => "В пароле нужна хотя бы одна заглавная латинская буква.",
            "PasswordRequiresNonAlphanumeric" => "В пароле нужен хотя бы один спецсимвол.",
            "PasswordRequiresUniqueChars" => $"В пароле нужно не меньше {password.RequiredUniqueChars} разных символов.",
            "DuplicateEmail" or "DuplicateUserName" => "Учётная запись с такой почтой уже существует.",
            "InvalidEmail" => "Почта указана в неверном формате.",
            _ => error.Description,
        }));
    }

    private Task InvalidateSellerProfileAsync(string sellerSlug, CancellationToken cancellationToken) =>
        cacheInvalidator.InvalidateSellerProfileAsync(sellerSlug, cancellationToken);

    private async Task<SellerDecisionResult> DecideAsync(
        int sellerId, Action<Seller> transition, CancellationToken cancellationToken,
        string? auditAction = null, string? actingUserId = null, string? actingUserName = null, string? reason = null)
    {
        var seller = await db.Sellers.FirstOrDefaultAsync(s => s.Id == sellerId, cancellationToken);
        if (seller is null)
        {
            return SellerDecisionResult.Failure("Заявка не найдена.");
        }

        try
        {
            transition(seller);
        }
        catch (InvalidOperationException ex)
        {
            return SellerDecisionResult.Failure(ex.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Действие без токена формы (одобрить/отклонить/блокировать/разблокировать) — соседняя
            // сессия успела изменить или удалить ту же строку продавца между открытием списка
            // и решением; список консоли перечитывается заново вызывающей страницей.
            db.Entry(seller).State = EntityState.Detached;
            return SellerDecisionResult.Failure("Запись изменена или удалена, откройте её заново.");
        }

        await InvalidateSellerCacheAsync(seller, cancellationToken);

        if (auditAction is not null)
        {
            var description = string.IsNullOrWhiteSpace(reason)
                ? $"Продавец «{seller.Name}»"
                : $"Продавец «{seller.Name}» — причина: {reason}";
            await auditLog.WriteAsync(
                new AuditRecord(actingUserId, actingUserName!, auditAction, "Seller", seller.Id.ToString(), description),
                cancellationToken);
        }

        var notifyEmail = seller.UserId is null
            ? null
            : await db.Users.Where(u => u.Id == seller.UserId).Select(u => u.Email).FirstOrDefaultAsync(cancellationToken);
        return SellerDecisionResult.Success(notifyEmail);
    }

    /// <summary>
    /// Сброс кэша публичных страниц после изменения состояния продавца. Пустой продавец (только
    /// что отклонённая заявка) даёт пустые списки — вызов безвреден, поэтому один путь на все
    /// переходы проще, чем разводить их по разным сбросам.
    /// </summary>
    private async Task InvalidateSellerCacheAsync(Seller seller, CancellationToken cancellationToken)
    {
        var productSlugs = await db.Products.AsNoTracking()
            .Where(p => p.SellerId == seller.Id).Select(p => p.Slug.Value).ToListAsync(cancellationToken);
        var categorySlugs = await db.Products.AsNoTracking()
            .Where(p => p.SellerId == seller.Id).Select(p => p.Category.Slug.Value).Distinct()
            .ToListAsync(cancellationToken);
        await cacheInvalidator.InvalidateSellerStateAsync(
            seller.Slug.Value, productSlugs, categorySlugs, cancellationToken);
    }

    // Тот же приём, что ProductConsoleService/CustomerConsoleService — отдельная копия, не общий
    // метод: у каждого запросного модуля свой потребитель, менять чужой не входит в задачу.
    private static string EscapeLike(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
