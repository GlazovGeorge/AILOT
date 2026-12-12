using System.Security.Cryptography;
using System.Text;
using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ailot.Infrastructure.DemoData;

/// <summary>
/// Seeds the demo content that makes the storefront, both cabinets and the console look alive:
/// extra solutions for the demo developers, orders across every status, reviews and questions,
/// banners, collections, promotions, promo codes, sellers in moderation states, and the escrow and
/// payment rows of the demo buyers. Idempotent by natural keys; dates are relative to
/// <see cref="DateTime.UtcNow"/>; no existing row is overwritten.
/// </summary>
public static class DemoContentSeeder
{
    /// <summary>Runs the content seed.</summary>
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DemoContentSeeder));
        var now = DateTime.UtcNow;

        if (!await db.Categories.AnyAsync(cancellationToken))
        {
            logger.LogWarning("Демо-контент не засеян: в базе нет категорий каталога.");
            return;
        }

        var categories = await LoadBySlugAsync(db.Categories, cancellationToken);
        var sellers = await LoadBySlugAsync(db.Sellers, cancellationToken);
        var products = await SeedExtraProductsAsync(db, categories, sellers, now, logger, cancellationToken);
        await SeedExtraSellersAsync(db, now, logger, cancellationToken);
        await SeedPromotionsAsync(db, sellers, products, now, logger, cancellationToken);
        var promotionsByProduct = await LoadPromotionsByProductAsync(db, cancellationToken);
        await SeedPromoCodesAsync(db, sellers, now, logger, cancellationToken);
        await SeedBannersAsync(db, now, logger, cancellationToken);
        await SeedCollectionsAsync(db, products, now, logger, cancellationToken);

        var customers = new Dictionary<string, Customer>(StringComparer.OrdinalIgnoreCase);
        foreach (var buyer in DemoSeedData.Buyers)
        {
            customers[buyer.Email] = await DemoSeedData.EnsureBuyerCustomerAsync(db, buyer, now, cancellationToken);
        }

        await SeedOrdersAsync(db, products, promotionsByProduct, customers, sellers, now, logger, cancellationToken);
        await SeedReviewsAsync(db, products, customers, now, logger, cancellationToken);
        await SeedQuestionsAsync(db, products, customers, now, logger, cancellationToken);
        await SeedEscrowsAsync(db, configuration, customers, now, logger, cancellationToken);

        // Заказчик пилота/эскроу — настоящая связь, не совпадение текста. Сначала добираем строки,
        // созданные другими сеялками до появления клиентской базы (их видно по точному имени), затем
        // пилотов через их эскроу, затем — иллюстративные пилоты демо-покупателей: у пилота нет
        // снимка имени заказчика, и без этой привязки кабинет заказчика показывал бы пусто.
        await CustomerLinks.LinkEscrowsByNameAsync(db, cancellationToken);
        await CustomerLinks.LinkPilotsByEscrowAsync(db, cancellationToken);
        await SeedPilotCustomersAsync(db, customers, logger, cancellationToken);

        logger.LogInformation(
            "Демо-контент: товаров {Products}, заказов {Orders}, отзывов {Reviews}, вопросов {Questions}, баннеров {Banners}, подборок {Collections}, акций {Promotions}, промокодов {PromoCodes}, эскроу {Escrows}.",
            await db.Products.CountAsync(cancellationToken),
            await db.Orders.CountAsync(cancellationToken),
            await db.Reviews.CountAsync(cancellationToken),
            await db.ProductQuestions.CountAsync(cancellationToken),
            await db.Banners.CountAsync(cancellationToken),
            await db.Collections.CountAsync(cancellationToken),
            await db.Promotions.CountAsync(cancellationToken),
            await db.PromoCodes.CountAsync(cancellationToken),
            await db.Escrows.CountAsync(cancellationToken));
    }

    private static async Task<Dictionary<string, T>> LoadBySlugAsync<T>(
        DbSet<T> set, CancellationToken cancellationToken)
        where T : class
    {
        var rows = await set.ToListAsync(cancellationToken);
        return rows.ToDictionary(
            row => row switch
            {
                Category category => category.Slug.Value,
                Seller seller => seller.Slug.Value,
                _ => throw new InvalidOperationException($"Нет ключа slug для {typeof(T).Name}."),
            },
            StringComparer.OrdinalIgnoreCase);
    }

    private static async Task<Dictionary<string, Product>> SeedExtraProductsAsync(
        AilotDbContext db,
        IReadOnlyDictionary<string, Category> categories,
        IReadOnlyDictionary<string, Seller> sellers,
        DateTime now,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var products = (await db.Products.ToListAsync(cancellationToken))
            .ToDictionary(p => p.Slug.Value, StringComparer.OrdinalIgnoreCase);
        var created = 0;

        foreach (var seed in ExtraProducts)
        {
            if (products.ContainsKey(seed.Slug))
            {
                continue;
            }

            if (!sellers.TryGetValue(seed.SellerSlug, out var seller))
            {
                logger.LogWarning(
                    "Решение «{Name}» не засеяно: продавец {SellerSlug} не найден (демо-аккаунты не заводились?).",
                    seed.Name, seed.SellerSlug);
                continue;
            }

            if (!categories.TryGetValue(seed.CategorySlug, out var category))
            {
                logger.LogWarning("Решение «{Name}» не засеяно: категория {CategorySlug} не найдена.", seed.Name, seed.CategorySlug);
                continue;
            }

            var product = new Product(
                Slug.Create(seed.Slug), seller, category, seed.Name, seed.Sku, seed.ShortDescription,
                $"<p>{seed.ShortDescription}. Пилот в песочнице с подтверждением результата.</p>",
                seed.PriceKopecks, stockQuantity: 5);
            product.SetManufacturer(seed.Manufacturer);
            product.SetRegistryAttributes(seed.Industry, seed.Stack, seed.Maturity, seed.Limitations);
            product.AddImage(0, $"products/{seed.ImageSlug}.webp", 800, 800);
            if (seed.MadeToOrder)
            {
                product.SetAvailability(AvailabilityMode.MadeToOrder, seed.LeadTimeDays ?? 14);
            }

            if (seed.CertifiedDaysAgo is int certifiedDaysAgo)
            {
                product.Certify(now.AddDays(-certifiedDaysAgo));
            }

            if (seed.VerifiedByOwner)
            {
                product.VerifyByOwner();
            }

            db.Products.Add(product);
            products[seed.Slug] = product;
            created++;
        }

        if (created > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return products;
    }

    private static async Task SeedExtraSellersAsync(
        AilotDbContext db, DateTime now, ILogger logger, CancellationToken cancellationToken)
    {
        foreach (var seed in ExtraSellers)
        {
            var slug = Slug.Create(seed.Slug);
            if (await db.Sellers.AnyAsync(s => s.Slug == slug, cancellationToken))
            {
                continue;
            }

            var seller = seed.State switch
            {
                // Заявка и отклонение существуют только как результат саморегистрации, поэтому
                // продавец заводится через Register: идентификатор демо-заявителя — такой же
                // технический идентификатор, как demo-executor у демо-пилотов, без реального входа.
                SellerState.Pending => Seller.Register(slug, seed.Name, seed.Description, seed.DemoUserId),
                SellerState.Rejected => RejectedSeller(slug, seed),
                _ => new Seller(
                    slug, seed.Name, seed.Description,
                    "Оплата по подтверждённому результату, эскроу.", "Внедрение на объекте заказчика."),
            };

            if (seed.State == SellerState.Blocked)
            {
                seller.Block();
            }

            db.Sellers.Add(seller);
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Демо-продавец «{Name}» в состоянии {State} засеян.", seed.Name, seed.State);
        }
    }

    private static Seller RejectedSeller(Slug slug, ExtraSellerSeed seed)
    {
        var seller = Seller.Register(slug, seed.Name, seed.Description, seed.DemoUserId);
        seller.Reject();
        return seller;
    }

    private static async Task SeedPromotionsAsync(
        AilotDbContext db,
        IReadOnlyDictionary<string, Seller> sellers,
        IReadOnlyDictionary<string, Product> products,
        DateTime now,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        foreach (var seed in PromotionSeeds)
        {
            if (!sellers.TryGetValue(seed.SellerSlug, out var seller))
            {
                logger.LogWarning("Акция «{Name}» не засеяна: продавец {SellerSlug} не найден.", seed.Name, seed.SellerSlug);
                continue;
            }

            if (await db.Promotions.AnyAsync(
                    p => p.SellerId == seller.Id && p.Name == seed.Name, cancellationToken))
            {
                continue;
            }

            var promotion = new Promotion(
                seller.Id, seed.Name, now.AddDays(-seed.FromDaysAgo), now.AddDays(seed.ToDaysAhead),
                seed.DiscountType, seed.Value);
            foreach (var productSlug in seed.ProductSlugs)
            {
                if (products.TryGetValue(productSlug, out var product) && product.SellerId == seller.Id)
                {
                    promotion.AddProduct(product);
                }
            }

            db.Promotions.Add(promotion);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task<Dictionary<int, Promotion>> LoadPromotionsByProductAsync(
        AilotDbContext db, CancellationToken cancellationToken)
    {
        var promotions = await db.Promotions
            .Include(p => p.Products)
            .ThenInclude(pp => pp.Product)
            .ToListAsync(cancellationToken);

        var byProduct = new Dictionary<int, Promotion>();
        foreach (var promotion in promotions)
        {
            foreach (var item in promotion.Products)
            {
                if (item.Product is not null)
                {
                    byProduct[item.Product.Id] = promotion;
                }
            }
        }

        return byProduct;
    }

    private static async Task SeedPromoCodesAsync(
        AilotDbContext db,
        IReadOnlyDictionary<string, Seller> sellers,
        DateTime now,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        foreach (var seed in PromoCodeSeeds)
        {
            if (!sellers.TryGetValue(seed.SellerSlug, out var seller))
            {
                logger.LogWarning("Промокод «{Code}» не засеян: продавец {SellerSlug} не найден.", seed.Code, seed.SellerSlug);
                continue;
            }

            var code = PromoCode.Normalize(seed.Code);
            if (await db.PromoCodes.AnyAsync(
                    c => c.SellerId == seller.Id && c.Code == code, cancellationToken))
            {
                continue;
            }

            db.PromoCodes.Add(new PromoCode(
                seller.Id, code, now.AddDays(-seed.FromDaysAgo), now.AddDays(seed.ToDaysAhead),
                seed.DiscountType, seed.Value, seed.MaxUses, seed.Comment));
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SeedBannersAsync(
        AilotDbContext db, DateTime now, ILogger logger, CancellationToken cancellationToken)
    {
        foreach (var seed in BannerSeeds)
        {
            if (await db.Banners.AnyAsync(b => b.Title == seed.Title, cancellationToken))
            {
                continue;
            }

            var banner = new Banner(
                seed.Title, seed.Subtitle, $"products/{seed.ImageSlug}.webp", seed.Alt, seed.LinkUrl,
                false, now.AddDays(-seed.ShowFromDaysAgo), null, seed.Order);
            db.Banners.Add(banner);
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Демо-баннер «{Title}» засеян.", seed.Title);
        }
    }

    private static async Task SeedCollectionsAsync(
        AilotDbContext db,
        IReadOnlyDictionary<string, Product> products,
        DateTime now,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        foreach (var seed in CollectionSeeds)
        {
            if (await db.Collections.AnyAsync(c => c.Name == seed.Name, cancellationToken))
            {
                continue;
            }

            var collection = new Collection(seed.Name, seed.Order);
            foreach (var productSlug in seed.ProductSlugs)
            {
                if (products.TryGetValue(productSlug, out var product))
                {
                    collection.AddProduct(product);
                }
            }

            db.Collections.Add(collection);
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Демо-подборка «{Name}» засеяна ({Count} товаров).", seed.Name, seed.ProductSlugs.Length);
        }
    }

    private static async Task SeedOrdersAsync(
        AilotDbContext db,
        IReadOnlyDictionary<string, Product> products,
        IReadOnlyDictionary<int, Promotion> promotionsByProduct,
        IReadOnlyDictionary<string, Customer> customers,
        IReadOnlyDictionary<string, Seller> sellers,
        DateTime now,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var created = 0;

        foreach (var seed in OrderSeeds)
        {
            if (!sellers.TryGetValue(seed.SellerSlug, out var seller))
            {
                logger.LogWarning("Заказ #{Index} не засеян: продавец {SellerSlug} не найден.", seed.Index, seed.SellerSlug);
                continue;
            }

            var lines = new List<(Product Product, int Quantity)>();
            var missing = false;
            foreach (var (productSlug, quantity) in seed.Lines)
            {
                if (!products.TryGetValue(productSlug, out var product) || product.SellerId != seller.Id)
                {
                    missing = true;
                    break;
                }

                lines.Add((product, quantity));
            }

            if (missing)
            {
                logger.LogWarning("Заказ #{Index} не засеян: в каталоге нет позиции продавца.", seed.Index);
                continue;
            }

            if (!customers.TryGetValue(seed.BuyerEmail, out var customer))
            {
                logger.LogWarning("Заказ #{Index} не засеян: клиент {Email} не найден.", seed.Index, seed.BuyerEmail);
                continue;
            }

            var reference = DeterministicGuid($"ailot-demo-order-{seed.Index}");
            if (await db.Orders.AnyAsync(o => o.CheckoutReference == reference, cancellationToken))
            {
                continue;
            }

            var buyer = DemoSeedData.Buyers.First(b =>
                string.Equals(b.Email, seed.BuyerEmail, StringComparison.OrdinalIgnoreCase));
            var createdAtUtc = now.AddDays(-seed.CreatedDaysAgo).AddHours(-3);
            var order = new Order(
                await NextOrderNumberAsync(db, cancellationToken), reference, seller.Id,
                new CustomerContact(buyer.Name, buyer.Phone, buyer.Email, seed.ContactComment),
                createdAtUtc.AddMinutes(-15));

            foreach (var (product, quantity) in lines)
            {
                var listPrice = product.PriceKopecks;
                var discount = promotionsByProduct.TryGetValue(product.Id, out var promotion)
                    && promotion.IsActiveAt(createdAtUtc)
                        ? promotion.CalculateDiscount(listPrice)
                        : 0;
                order.AddLine(
                    product.Id, null, product.Name, string.Empty, product.Sku,
                    listPrice - discount, quantity, listPrice, discount);
            }

            order.AttachCustomer(customer.Id);
            db.Orders.Add(order);

            var entry = db.Entry(order);
            entry.Property(o => o.CreatedAtUtc).CurrentValue = createdAtUtc;
            var origin = order.StatusHistory.First();
            db.Entry(origin).Property(h => h.CreatedAtUtc).CurrentValue = createdAtUtc;

            foreach (var (status, dayOffset) in seed.Transitions)
            {
                order.ChangeStatus(status, seller.UserId);
                var history = order.StatusHistory.Last();
                db.Entry(history).Property(h => h.CreatedAtUtc).CurrentValue = createdAtUtc.AddDays(dayOffset);
            }

            await db.SaveChangesAsync(cancellationToken);
            created++;
        }

        if (created > 0)
        {
            logger.LogInformation("Демо-заказы: засеяно {Created}.", created);
        }
    }

    private static async Task<string> NextOrderNumberAsync(AilotDbContext db, CancellationToken cancellationToken)
    {
        var value = await db.Database
            .SqlQueryRaw<long>("SELECT nextval('order_number_seq') AS \"Value\"")
            .SingleAsync(cancellationToken);
        return $"ЗК-{value}";
    }

    private static async Task SeedReviewsAsync(
        AilotDbContext db,
        IReadOnlyDictionary<string, Product> products,
        IReadOnlyDictionary<string, Customer> customers,
        DateTime now,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        foreach (var seed in ReviewSeeds)
        {
            if (!products.TryGetValue(seed.ProductSlug, out var product)
                || !customers.TryGetValue(seed.BuyerEmail, out var customer))
            {
                logger.LogWarning("Отзыв на «{ProductSlug}» не засеян: нет товара или клиента.", seed.ProductSlug);
                continue;
            }

            if (await db.Reviews.AnyAsync(
                    r => r.ProductId == product.Id && r.CustomerId == customer.Id, cancellationToken))
            {
                continue;
            }

            var review = new Review(product.Id, customer.Id, customer.Name, seed.Text);
            if (seed.Status == ReviewStatus.Published)
            {
                review.Publish(ModeratorUserName);
            }
            else if (seed.Status == ReviewStatus.Hidden)
            {
                review.Hide(ModeratorUserName);
            }

            db.Reviews.Add(review);
            var entry = db.Entry(review);
            var createdAtUtc = now.AddDays(-seed.DaysAgo);
            entry.Property(r => r.CreatedAtUtc).CurrentValue = createdAtUtc;
            if (seed.Status != ReviewStatus.Pending)
            {
                entry.Property(r => r.ModeratedAtUtc).CurrentValue = createdAtUtc.AddHours(8);
            }

            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SeedQuestionsAsync(
        AilotDbContext db,
        IReadOnlyDictionary<string, Product> products,
        IReadOnlyDictionary<string, Customer> customers,
        DateTime now,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        foreach (var seed in QuestionSeeds)
        {
            if (!products.TryGetValue(seed.ProductSlug, out var product))
            {
                logger.LogWarning("Вопрос о «{ProductSlug}» не засеян: товар не найден.", seed.ProductSlug);
                continue;
            }

            if (await db.ProductQuestions.AnyAsync(
                    q => q.ProductId == product.Id && q.Text == seed.Text, cancellationToken))
            {
                continue;
            }

            int? customerId = null;
            var authorName = seed.GuestName;
            if (seed.BuyerEmail is not null)
            {
                if (!customers.TryGetValue(seed.BuyerEmail, out var customer))
                {
                    continue;
                }

                customerId = customer.Id;
                authorName = customer.Name;
            }

            var question = new ProductQuestion(
                product.Id, customerId, authorName, seed.GuestEmail, seed.Text);
            db.ProductQuestions.Add(question);
            var entry = db.Entry(question);
            var createdAtUtc = now.AddDays(-seed.DaysAgo);
            entry.Property(q => q.CreatedAtUtc).CurrentValue = createdAtUtc;

            if (seed.Answer is not null)
            {
                question.SetAnswer(seed.Answer);
                entry.Property(q => q.AnsweredAtUtc).CurrentValue = createdAtUtc.AddDays(seed.AnswerAfterDays);
            }

            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SeedEscrowsAsync(
        AilotDbContext db,
        IConfiguration configuration,
        IReadOnlyDictionary<string, Customer> customers,
        DateTime now,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var plan = EscrowMilestoneSettings.Read(configuration);
        var commissionPercent = configuration.GetValue("Platform:CommissionPercent", 3);
        var receiptPrefix = configuration.GetValue("Platform:Payments:ReceiptPrefix", "AILOT");

        foreach (var seed in EscrowSeeds)
        {
            if (await db.Escrows.AnyAsync(
                    e => e.ClientName == seed.ClientName && e.AmountKopecks == seed.AmountKopecks, cancellationToken))
            {
                continue;
            }

            var createdAtUtc = now.AddDays(-seed.CreatedDaysAgo);
            var paidAtUtc = createdAtUtc.AddDays(1);
            var escrow = new Escrow(null, seed.ClientName, seed.AmountKopecks, createdAtUtc);
            // Заказчик эскроу — та же демо-клиентская запись, что и у покупателя: связь ставится
            // сразу при создании, снимок ClientName остаётся текстом регистра.
            var buyer = DemoSeedData.Buyers.FirstOrDefault(b =>
                string.Equals(b.Name, seed.ClientName, StringComparison.Ordinal));
            if (buyer is not null && customers.TryGetValue(buyer.Email, out var escrowCustomer))
            {
                escrow.AttachCustomer(escrowCustomer);
            }

            escrow.Hold(paidAtUtc, seed.Method);
            if (seed.IsPaid)
            {
                var commission = seed.AmountKopecks * commissionPercent / 100;
                escrow.Pay(commission, createdAtUtc.AddDays(seed.PaidAfterDays));
            }

            db.Escrows.Add(escrow);

            if (!seed.IsPaid)
            {
                var milestones = escrow.PlanMilestones(plan);
                db.EscrowMilestones.AddRange(milestones);
                if (seed.UnlockFirstMilestone)
                {
                    escrow.UnlockNextMilestone(createdAtUtc.AddDays(3));
                }
            }

            await db.SaveChangesAsync(cancellationToken);

            if (seed.ReceiptSequence is int sequence)
            {
                var registeredAtUtc = paidAtUtc;
                var number = PaymentReceiptNumbering.Format(receiptPrefix, registeredAtUtc.Year, sequence);
                if (!await db.PaymentReceipts.AnyAsync(r => r.Number == number, cancellationToken))
                {
                    db.PaymentReceipts.Add(new PaymentReceipt(
                        escrow.Id, escrow.PilotId, escrow.AmountKopecks, seed.Method, number,
                        DemoFiscalData.For(sequence), registeredAtUtc));
                    await db.SaveChangesAsync(cancellationToken);
                }
            }

            logger.LogInformation("Демо-эскроу для «{ClientName}» засеян.", seed.ClientName);
        }
    }

    /// <summary>
    /// Иллюстративные заказчики демо-пилотов: у пилота нет снимка имени клиента, поэтому связь
    /// задаётся здесь по фиксированной паре «название пилота — покупатель». Идемпотентно: уже
    /// связанный пилот не трогается.
    /// </summary>
    private static async Task SeedPilotCustomersAsync(
        AilotDbContext db,
        IReadOnlyDictionary<string, Customer> customers,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        foreach (var (title, buyerEmail) in PilotCustomerSeeds)
        {
            if (!customers.TryGetValue(buyerEmail, out var customer))
            {
                continue;
            }

            var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Title == title, cancellationToken);
            if (pilot is null)
            {
                logger.LogWarning("Демо-пилот «{Title}» не найден: заказчик к нему не привязан.", title);
                continue;
            }

            if (pilot.CustomerId is null)
            {
                pilot.AttachCustomer(customer);
                await db.SaveChangesAsync(cancellationToken);
            }

            // Эскроу заказчика, ещё не привязанный к пилоту, связываем с этим же пилотом:
            // иначе кабинет показывает две несвязанные строки — «пилот» и «оплата» — и
            // сделка выглядит разорванной. Связь возможна только для денег, которые ещё
            // не двигались (None/Held); оплаченный эскроу остаётся как есть, это честно.
            var escrow = await db.Escrows
                .Where(e => e.CustomerId == customer.Id && e.PilotId == null
                    && (e.Status == EscrowStatus.None || e.Status == EscrowStatus.Held))
                .OrderBy(e => e.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);
            if (escrow is not null)
            {
                escrow.LinkPilot(pilot.Id);
                await db.SaveChangesAsync(cancellationToken);
            }
        }
    }

    private static Guid DeterministicGuid(string seed)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(seed));
        return new Guid(hash.AsSpan(0, 16));
    }

    private sealed record ExtraProductSeed(
        string Slug, string SellerSlug, string CategorySlug, string Name, string Sku, string ShortDescription,
        long PriceKopecks, string Manufacturer, string ImageSlug,
        string Industry = "", string Stack = "", string Maturity = "", string Limitations = "",
        bool MadeToOrder = false, int? LeadTimeDays = null, int? CertifiedDaysAgo = null,
        bool VerifiedByOwner = false);

    private sealed record ExtraSellerSeed(
        string Slug, string Name, string Description, SellerState State, string DemoUserId);

    private sealed record PromotionSeed(
        string SellerSlug, string Name, DiscountType DiscountType, long Value,
        int FromDaysAgo, int ToDaysAhead, string[] ProductSlugs);

    private sealed record PromoCodeSeed(
        string SellerSlug, string Code, DiscountType DiscountType, long Value,
        int FromDaysAgo, int ToDaysAhead, int MaxUses, string Comment);

    private sealed record BannerSeed(
        string Title, string Subtitle, string ImageSlug, string Alt, string LinkUrl,
        int ShowFromDaysAgo, int Order);

    private sealed record CollectionSeed(string Name, int Order, string[] ProductSlugs);

    private sealed record OrderSeed(
        int Index, string SellerSlug, string BuyerEmail, int CreatedDaysAgo, string ContactComment,
        (string ProductSlug, int Quantity)[] Lines, (OrderStatus Status, int DayOffset)[] Transitions);

    private sealed record ReviewSeed(
        string ProductSlug, string BuyerEmail, ReviewStatus Status, int DaysAgo, string Text);

    private sealed record QuestionSeed(
        string ProductSlug, string? BuyerEmail, string GuestName, string GuestEmail,
        int DaysAgo, string Text, string? Answer, int AnswerAfterDays);

    private sealed record EscrowSeed(
        string ClientName, long AmountKopecks, int CreatedDaysAgo, bool IsPaid, bool UnlockFirstMilestone,
        PaymentMethod Method, int PaidAfterDays, int? ReceiptSequence);

    private const string ModeratorUserName = "Сотрудник модерации";

    private static readonly ExtraProductSeed[] ExtraProducts =
    [
        new("aurora-segments", "aurora-data", "analitika", "Aurora Segments", "AUR-401",
            "Сегментация клиентов по поведению", 6_900_000, "Aurora Data", "optima",
            Industry: "Ритейл и e-commerce", Stack: "Python, ClickHouse",
            Maturity: "Продукт", Limitations: "Нужна выгрузка событий минимум за 30 дней.",
            CertifiedDaysAgo: 60, VerifiedByOwner: true),
        new("aurora-recommend", "aurora-data", "analitika", "Aurora Recommend", "AUR-402",
            "Персональные рекомендации товаров", 8_200_000, "Aurora Data", "insightboard",
            Industry: "Ритейл и e-commerce", Stack: "Python, PostgreSQL, Redis",
            Maturity: "Пилот", Limitations: "Качество зависит от истории просмотров.",
            CertifiedDaysAgo: 45),
        new("aurora-churn", "aurora-data", "analitika", "Aurora Churn", "AUR-403",
            "Прогноз оттока покупателей", 7_400_000, "Aurora Data", "forecastai",
            Industry: "Финансы, Ритейл", Stack: "Python, ML",
            Maturity: "Пилот", Limitations: "Нужны данные о повторных покупках.",
            MadeToOrder: true, LeadTimeDays: 14),
        new("aurora-datalens", "aurora-data", "razrabotka", "Aurora DataLens", "AUR-404",
            "Отчёты по данным маркетплейса", 5_800_000, "Aurora Data", "docparser",
            Industry: "Ритейл и e-commerce", Stack: "Python, BI",
            Maturity: "Продукт", Limitations: "Источники подключаются по списку."),
        new("aurora-clean", "aurora-data", "razrabotka", "Aurora Clean", "AUR-405",
            "Очистка и разметка данных", 5_100_000, "Aurora Data", "docparser",
            Industry: "Ритейл, Производство", Stack: "Python, Pandas",
            Maturity: "Пилот", Limitations: "Требуется описание справочников клиента."),
        new("smartops-desk", "smartops", "avtomatizatsiya", "SmartOps Desk", "SMO-501",
            "Заявки и тикеты в одном окне", 6_300_000, "SmartOps", "estimator",
            Industry: "Услуги, Логистика", Stack: "C#, PostgreSQL",
            Maturity: "Продукт", Limitations: "Телефония подключается отдельным модулем.",
            CertifiedDaysAgo: 30, VerifiedByOwner: true),
        new("smartops-docs", "smartops", "avtomatizatsiya", "SmartOps Docs", "SMO-502",
            "Автоподготовка документов по шаблону", 5_700_000, "SmartOps", "estimator",
            Industry: "Производство, Услуги", Stack: "C#, DOCX",
            Maturity: "Продукт", Limitations: "Для нестандартных шаблонов нужна настройка."),
        new("smartops-support", "smartops", "avtomatizatsiya", "SmartOps Support", "SMO-503",
            "Ассистент поддержки первой линии", 7_100_000, "SmartOps", "chatbotpro",
            Industry: "Услуги, Маркетинг", Stack: "C#, LLM",
            Maturity: "Пилот", Limitations: "Сложные обращения передаются оператору."),
        new("smartops-warehouse", "smartops", "analitika", "SmartOps Warehouse", "SMO-504",
            "Приёмка и отгрузка без бумаги", 6_800_000, "SmartOps", "metricwatch",
            Industry: "Логистика, Производство", Stack: "C#, Barcode",
            Maturity: "Пилот", Limitations: "Нужно оборудование сканирования.",
            MadeToOrder: true, LeadTimeDays: 21),
        new("smartops-sla", "smartops", "analitika", "SmartOps SLA", "SMO-505",
            "Контроль сроков и эскалаций", 5_400_000, "SmartOps", "kpipulse",
            Industry: "Услуги, Логистика", Stack: "C#, BI",
            Maturity: "Продукт", Limitations: "Нужны согласованные SLA по процессам."),
        new("nf-studio", "neuroflow", "razrabotka", "NeuroFlow Studio", "NFL-107",
            "Сборка сценариев без кода", 5_900_000, "NeuroFlow Labs", "chatbotpro",
            Industry: "Торговля, Услуги", Stack: "Node.js, LLM",
            Maturity: "Продукт", Limitations: "Кастомные интеграции — через API."),
        new("dcr-pipeline", "datacraft", "razrabotka", "DataCraft Pipeline", "DCR-208",
            "Пайплайны данных и ETL", 6_200_000, "DataCraft Research", "docparser",
            Industry: "Финансы, Производство", Stack: "Python, Airflow",
            Maturity: "Продукт", Limitations: "Требуется доступ к источникам данных."),
    ];

    private static readonly ExtraSellerSeed[] ExtraSellers =
    [
        new("lastochka", "Ласточка", "Сервис заботы о клиентах для небольших интернет-магазинов.",
            SellerState.Pending, "demo-seller-lastochka"),
        new("kvant-logistik", "Квант-Логистик", "Маршрутизация и контроль доставки для региональных перевозчиков.",
            SellerState.Blocked, "demo-seller-kvant"),
        new("piksel-soft", "Пиксель-Софт", "Разработка чат-ботов под заказ.",
            SellerState.Rejected, "demo-seller-piksel"),
    ];

    private static readonly PromotionSeed[] PromotionSeeds =
    [
        new("glazov-ai", "Осенний старт", DiscountType.Percent, 12, 20, 30,
            ["estimator", "ilira", "assistant"]),
        new("neuroflow", "Первый пилот NeuroFlow", DiscountType.Percent, 10, 15, 40,
            ["leadqualifier", "chatbotpro", "emailpilot"]),
        new("aurora-data", "Данные к сезону", DiscountType.Percent, 15, 10, 25,
            ["aurora-segments", "aurora-recommend"]),
    ];

    private static readonly PromoCodeSeed[] PromoCodeSeeds =
    [
        new("glazov-ai", "START12", DiscountType.Percent, 12, 10, 50, 100,
            "Демо-код для проверки оформления."),
        new("neuroflow", "PILOT10", DiscountType.Percent, 10, 5, 35, 50,
            "Скидка на первый пилот."),
        new("smartops", "SMO5000", DiscountType.Amount, 500_000, 7, 60, 0,
            "Фиксированная скидка 5 000 ₽ без лимита."),
    ];

    private static readonly BannerSeed[] BannerSeeds =
    [
        new("Старт пилота за три недели", "Подтверждённый KPI вместо обещаний: эскроу и замер результата.",
            "leadqualifier", "Пилот ИИ-решения за три недели", "/catalog", 12, 0),
        new("Проверенные решения с подтверждённым KPI", "Каждый кейс — с протоколом замера и отзывами заказчиков.",
            "insightboard", "Каталог решений с подтверждённым KPI", "/sellers", 20, 1),
        new("Исполнителям: кабинет и заявки в одном месте", "Загружайте решения и отвечайте на вопросы покупателей.",
            "chatbotpro", "Кабинет исполнителя AILOT", string.Empty, 5, 2),
    ];

    private static readonly CollectionSeed[] CollectionSeeds =
    [
        new("Быстрый старт с ИИ", 0,
            ["estimator", "chatbotpro", "insightboard", "hireassist", "leadqualifier", "smartops-desk"]),
        new("Аналитика для руководителя", 1,
            ["optima", "pipelineai", "forecastai", "kpipulse", "skillmap", "aurora-segments"]),
    ];

    private static readonly OrderSeed[] OrderSeeds =
    [
        new(1, "glazov-ai", "buyer1@ailot.demo", 1, "Позвонить за час до согласования сметы.",
            new[] { ("estimator", 1), ("ilira", 2) }, []),
        new(2, "neuroflow", "buyer2@ailot.demo", 2, string.Empty,
            new[] { ("leadqualifier", 1) }, []),
        new(3, "datacraft", "buyer5@ailot.demo", 3, "Нужен доступ к демо-стенду на неделю.",
            new[] { ("insightboard", 1), ("reportgen", 1) }, []),
        new(4, "talentlab", "buyer3@ailot.demo", 4, string.Empty,
            new[] { ("hireassist", 1) }, []),
        new(5, "glazov-ai", "buyer4@ailot.demo", 8, "Согласовать запуск после согласования бюджета.",
            new[] { ("eos", 1), ("optima", 1) }, new[] { (OrderStatus.Accepted, 1) }),
        new(6, "smartops", "buyer6@ailot.demo", 10, string.Empty,
            new[] { ("smartops-desk", 2) }, new[] { (OrderStatus.Accepted, 1) }),
        new(7, "aurora-data", "buyer7@ailot.demo", 12, "Пилот на данных за прошлый квартал.",
            new[] { ("aurora-segments", 1) }, new[] { (OrderStatus.Accepted, 2) }),
        new(8, "neuroflow", "buyer2@ailot.demo", 13, string.Empty,
            new[] { ("chatbotpro", 1), ("emailpilot", 1) }, new[] { (OrderStatus.Accepted, 1) }),
        new(9, "glazov-ai", "buyer3@ailot.demo", 75, "Внедрение на двух площадках.",
            new[] { ("estimator", 1), ("assistant", 1) },
            new[] { (OrderStatus.Accepted, 1), (OrderStatus.Completed, 4) }),
        new(10, "datacraft", "buyer4@ailot.demo", 68, string.Empty,
            new[] { ("forecastai", 1) },
            new[] { (OrderStatus.Accepted, 2), (OrderStatus.Completed, 6) }),
        new(11, "talentlab", "buyer1@ailot.demo", 60, "Доступ для двух рекрутеров.",
            new[] { ("interviewai", 1), ("learnpath", 2) },
            new[] { (OrderStatus.Accepted, 1), (OrderStatus.Completed, 7) }),
        new(12, "neuroflow", "buyer5@ailot.demo", 52, string.Empty,
            new[] { ("pipelineai", 1), ("voicebot", 1) },
            new[] { (OrderStatus.Accepted, 1), (OrderStatus.Completed, 5) }),
        new(13, "smartops", "buyer2@ailot.demo", 44, "Шаблоны документов пришлём отдельно.",
            new[] { ("smartops-docs", 1), ("smartops-support", 1) },
            new[] { (OrderStatus.Accepted, 2), (OrderStatus.Completed, 8) }),
        new(14, "aurora-data", "buyer6@ailot.demo", 37, string.Empty,
            new[] { ("aurora-recommend", 1) },
            new[] { (OrderStatus.Accepted, 1), (OrderStatus.Completed, 6) }),
        new(15, "glazov-ai", "buyer7@ailot.demo", 29, "Проверить отчёт по KPI на созвоне.",
            new[] { ("profotbor", 1), ("chatanalyzer", 2) },
            new[] { (OrderStatus.Accepted, 1), (OrderStatus.Completed, 3) }),
        new(16, "datacraft", "buyer8@ailot.demo", 22, string.Empty,
            new[] { ("metricwatch", 1) }, new[] { (OrderStatus.Cancelled, 2) }),
        new(17, "neuroflow", "buyer6@ailot.demo", 18, "Отмена по внутренним причинам заказчика.",
            new[] { ("socialpilot", 1) },
            new[] { (OrderStatus.Accepted, 1), (OrderStatus.Cancelled, 4) }),
        new(18, "glazov-ai", "buyer8@ailot.demo", 6, string.Empty,
            new[] { ("merilo", 1), ("ilira", 1) }, new[] { (OrderStatus.Cancelled, 3) }),
    ];

    private static readonly ReviewSeed[] ReviewSeeds =
    [
        new("estimator", "buyer1@ailot.demo", ReviewStatus.Published, 55,
            "Смета на ремонт сократилась с трёх часов до сорока минут: проверка позиций встроена, ошибок по материалам больше нет."),
        new("ilira", "buyer3@ailot.demo", ReviewStatus.Published, 48,
            "Обучение внутри платформы: короткие блоки теории и практика на реальных задачах, без отрыва от работы."),
        new("eos", "buyer4@ailot.demo", ReviewStatus.Published, 40,
            "Собрали контур из нескольких решений в одном месте, интеграции заработали с первого прогона."),
        new("leadqualifier", "buyer2@ailot.demo", ReviewStatus.Published, 35,
            "Квалификация лидов стала предсказуемой: менеджеры получают только тёплые заявки."),
        new("insightboard", "buyer3@ailot.demo", ReviewStatus.Published, 28,
            "Дашборд показателей собрали за неделю, выгрузки совпадают с учётными данными."),
        new("forecastai", "buyer2@ailot.demo", ReviewStatus.Published, 20,
            "Прогноз спроса помог сократить закупку на 12 процентов без потери полки."),
        new("smartops-desk", "buyer7@ailot.demo", ReviewStatus.Published, 12,
            "Заявки перестали теряться: всё в одном окне, есть сроки и ответственные."),
        new("smartops-docs", "buyer6@ailot.demo", ReviewStatus.Published, 8,
            "Документы по шаблону собираются за минуту, бухгалтерия довольна."),
        new("optima", "buyer5@ailot.demo", ReviewStatus.Pending, 6,
            "Помогли найти узкие места в обработке заказов, но интеграцию с 1С ждали дольше, чем обещали."),
        new("chatbotpro", "buyer6@ailot.demo", ReviewStatus.Pending, 4,
            "Бот отвечает на типовые вопросы, но по сложным темам пока просит оператора."),
        new("hireassist", "buyer1@ailot.demo", ReviewStatus.Pending, 2,
            "Отбор кандидатов ускорился, хотелось бы больше настроек под наши вакансии."),
        new("interviewai", "buyer5@ailot.demo", ReviewStatus.Hidden, 33,
            "Отличный сервис, рекомендую всем! Подробности по ссылке в описании профиля."),
        new("aurora-segments", "buyer8@ailot.demo", ReviewStatus.Hidden, 16,
            "Купите наш курс по ИИ со скидкой — пишите в личные сообщения."),
    ];

    private static readonly QuestionSeed[] QuestionSeeds =
    [
        new("estimator", "buyer1@ailot.demo", string.Empty, string.Empty, 50,
            "Можно ли загрузить свои расценки из Excel?",
            "Да, импорт расценок в XLSX поддержан в настройке, формат описан в инструкции.", 1),
        new("optima", null, "Марина", "marina.k@example.com", 42,
            "Работает ли решение с Wildberries?",
            null, 0),
        new("chatbotpro", "buyer2@ailot.demo", string.Empty, string.Empty, 30,
            "Подключается ли бот к Telegram и WhatsApp?",
            "Telegram и WhatsApp подключаются в кабинете за две минуты, истории обращений сохраняются.", 1),
        new("insightboard", "buyer5@ailot.demo", string.Empty, string.Empty, 25,
            "Сколько стоит подключение дополнительных источников данных?",
            null, 0),
        new("hireassist", "buyer3@ailot.demo", string.Empty, string.Empty, 21,
            "Можно ли ограничить доступ рекрутеров к резюме?",
            "Да, доступ настраивается по ролям: рекрутер видит только свои вакансии.", 2),
        new("smartops-docs", "buyer6@ailot.demo", string.Empty, string.Empty, 11,
            "Какие форматы документов поддерживаются?",
            null, 0),
        new("aurora-recommend", null, "Игорь П.", "igor.p@example.com", 7,
            "Есть ли демо-стенд с тестовыми данными?",
            "Демо-стенд с синтетической выборкой предоставляем на две недели по заявке.", 1),
    ];

    private static readonly EscrowSeed[] EscrowSeeds =
    [
        new("ООО «ТехноСклад»", 96_000_00, 28, false, true, PaymentMethod.Invoice, 0, 2),
        new("ООО «Северный Ветер»", 150_000_00, 70, true, false, PaymentMethod.Sbp, 10, 3),
        new("ООО «Гранит-Строй»", 120_000_00, 15, false, false, PaymentMethod.Card, 0, null),
    ];

    /// <summary>Пилоты демо-данных и их заказчики: имя пилота — фиксированный заголовок сеялки.</summary>
    private static readonly (string PilotTitle, string BuyerEmail)[] PilotCustomerSeeds =
    [
        ("ИИ-ассистент входящих обращений", "buyer2@ailot.demo"),
        ("Авторазбор заявок в CRM", "buyer3@ailot.demo"),
        ("Чат-бот первичного отбора", "buyer4@ailot.demo"),
    ];
}
