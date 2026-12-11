namespace Market.Domain.Tests;

public class ProductTests
{
    private static Seller CreateSeller() =>
        new(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

    private static Category CreateCategory() =>
        new(Slug.Create("podshipniki"), "Подшипники", 1);

    private static Product CreateProduct(long priceKopecks = 15000, int stockQuantity = 3) =>
        new(
            Slug.Create("bearing-608"),
            CreateSeller(),
            CreateCategory(),
            "Подшипник 608",
            "SKU-608",
            "Краткое описание",
            "<p>Полное описание</p>",
            priceKopecks,
            stockQuantity);

    [Fact]
    public void Constructor_ValidData_CreatesActiveProduct()
    {
        var product = CreateProduct();

        Assert.Equal("bearing-608", product.Slug.Value);
        Assert.True(product.IsActive);
        Assert.Empty(product.Variants);
        Assert.Empty(product.Images);
    }

    [Fact]
    public void Constructor_NegativePrice_Throws()
    {
        Assert.Throws<ArgumentException>(() => CreateProduct(priceKopecks: -1));
    }

    [Fact]
    public void Constructor_NegativeStock_Throws()
    {
        Assert.Throws<ArgumentException>(() => CreateProduct(stockQuantity: -1));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new Product(
            Slug.Create("bearing-608"),
            CreateSeller(),
            CreateCategory(),
            name,
            "SKU-608",
            "Краткое описание",
            "<p>Полное описание</p>",
            15000,
            3));
    }

    [Fact]
    public void AddVariant_ValidData_AddsToCollection()
    {
        var product = CreateProduct();

        var variant = product.AddVariant("608-2RS", "С защитными шайбами", 17000, 5);

        Assert.Contains(variant, product.Variants);
        Assert.Same(product, variant.Product);
    }

    [Fact]
    public void AddVariant_NegativePrice_Throws()
    {
        var product = CreateProduct();

        Assert.Throws<ArgumentException>(() => product.AddVariant("608-2RS", "С защитными шайбами", -1, 5));
    }

    [Fact]
    public void RemoveVariant_Existing_RemovesFromCollection()
    {
        var product = CreateProduct();
        var variant = product.AddVariant("608-2RS", "С защитными шайбами", 17000, 5);

        product.RemoveVariant(variant);

        Assert.Empty(product.Variants);
    }

    [Fact]
    public void RemoveVariant_FromAnotherProduct_Throws()
    {
        var product = CreateProduct();
        var otherProduct = CreateProduct();
        var foreignVariant = otherProduct.AddVariant("608-2RS", "С защитными шайбами", 17000, 5);

        Assert.Throws<InvalidOperationException>(() => product.RemoveVariant(foreignVariant));
    }

    [Fact]
    public void AddImage_ValidData_AddsToCollection()
    {
        var product = CreateProduct();

        var image = product.AddImage(0, "/i/bearing-608/1.webp", 800, 600);

        Assert.Contains(image, product.Images);
        Assert.Same(product, image.Product);
    }

    [Theory]
    [InlineData(0, -1)]
    [InlineData(-1, 600)]
    public void AddImage_NonPositiveDimensions_Throws(int width, int height)
    {
        var product = CreateProduct();

        Assert.Throws<ArgumentException>(() => product.AddImage(0, "/i/bearing-608/1.webp", width, height));
    }

    [Fact]
    public void RemoveImage_Existing_RemovesFromCollection()
    {
        var product = CreateProduct();
        var image = product.AddImage(0, "/i/bearing-608/1.webp", 800, 600);

        product.RemoveImage(image);

        Assert.Empty(product.Images);
    }

    [Fact]
    public void RemoveImage_FromAnotherProduct_Throws()
    {
        var product = CreateProduct();
        var otherProduct = CreateProduct();
        var foreignImage = otherProduct.AddImage(0, "/i/bearing-608/1.webp", 800, 600);

        Assert.Throws<InvalidOperationException>(() => product.RemoveImage(foreignImage));
    }

    [Fact]
    public void MoveImageUp_SecondImage_SwapsDisplayOrderWithFirst()
    {
        var product = CreateProduct();
        var first = product.AddImage(0, "/i/bearing-608/1.webp", 800, 600);
        var second = product.AddImage(1, "/i/bearing-608/2.webp", 800, 600);

        product.MoveImageUp(second);

        Assert.Equal(1, first.DisplayOrder);
        Assert.Equal(0, second.DisplayOrder);
    }

    [Fact]
    public void MoveImageUp_FirstImage_Throws()
    {
        var product = CreateProduct();
        var first = product.AddImage(0, "/i/bearing-608/1.webp", 800, 600);
        product.AddImage(1, "/i/bearing-608/2.webp", 800, 600);

        Assert.Throws<InvalidOperationException>(() => product.MoveImageUp(first));
    }

    [Fact]
    public void MoveImageDown_LastImage_Throws()
    {
        var product = CreateProduct();
        product.AddImage(0, "/i/bearing-608/1.webp", 800, 600);
        var second = product.AddImage(1, "/i/bearing-608/2.webp", 800, 600);

        Assert.Throws<InvalidOperationException>(() => product.MoveImageDown(second));
    }

    [Fact]
    public void UpdateDetails_ValidData_UpdatesFieldsButNotSlugOrSeller()
    {
        var product = CreateProduct();
        var newCategory = new Category(Slug.Create("giroskopy"), "Гироскопы", 2);
        var originalSlug = product.Slug;
        var originalSeller = product.Seller;

        product.UpdateDetails(newCategory, "Подшипник 608 ZZ", "SKU-608ZZ", "Новое краткое", "<p>Новое</p>", 16000, 7);

        Assert.Same(newCategory, product.Category);
        Assert.Equal("Подшипник 608 ZZ", product.Name);
        Assert.Equal(16000, product.PriceKopecks);
        Assert.Equal(7, product.StockQuantity);
        Assert.Same(originalSlug, product.Slug);
        Assert.Same(originalSeller, product.Seller);
    }

    [Fact]
    public void UpdateDetails_NegativePrice_Throws()
    {
        var product = CreateProduct();

        Assert.Throws<ArgumentException>(() => product.UpdateDetails(
            CreateCategory(), "Название", "SKU", "Кратко", "<p>Полно</p>", -1, 3));
    }

    [Fact]
    public void ChangeSlug_ValidSlug_UpdatesSlugOnly()
    {
        var product = CreateProduct();
        var originalName = product.Name;

        product.ChangeSlug(Slug.Create("bearing-608-zz"));

        Assert.Equal("bearing-608-zz", product.Slug.Value);
        Assert.Equal(originalName, product.Name);
    }

    [Fact]
    public void Deactivate_ThenActivate_TogglesIsActive()
    {
        var product = CreateProduct();

        product.Deactivate();
        Assert.False(product.IsActive);

        product.Activate();
        Assert.True(product.IsActive);
    }

    [Fact]
    public void UpsertVariant_NewCode_AddsVariant()
    {
        var product = CreateProduct();

        var variant = product.UpsertVariant("608-2RS", "С защитными шайбами", 17000, 5);

        Assert.Single(product.Variants);
        Assert.Same(variant, product.Variants.Single());
    }

    [Fact]
    public void UpsertVariant_ExistingCode_UpdatesInPlaceWithoutDuplicating()
    {
        var product = CreateProduct();
        product.UpsertVariant("608-2RS", "С защитными шайбами", 17000, 5);

        var updated = product.UpsertVariant("608-2RS", "С защитными шайбами (обновлено)", 18000, 2);

        Assert.Single(product.Variants);
        Assert.Equal("С защитными шайбами (обновлено)", updated.Name);
        Assert.Equal(18000, updated.PriceKopecks);
        Assert.Equal(2, updated.StockQuantity);
    }

    [Fact]
    public void UpsertImage_NewDisplayOrder_AddsImage()
    {
        var product = CreateProduct();

        var image = product.UpsertImage(0, "/i/bearing-608/1.webp", 800, 600);

        Assert.Single(product.Images);
        Assert.Same(image, product.Images.Single());
    }

    [Fact]
    public void UpsertImage_ExistingDisplayOrder_UpdatesInPlaceWithoutDuplicating()
    {
        var product = CreateProduct();
        product.UpsertImage(0, "/i/bearing-608/1.webp", 800, 600);

        var updated = product.UpsertImage(0, "/i/bearing-608/1-v2.webp", 1000, 750);

        Assert.Single(product.Images);
        Assert.Equal("/i/bearing-608/1-v2.webp", updated.FilePath);
        Assert.Equal(1000, updated.Width);
    }

    [Fact]
    public void AddDocument_ValidData_AddsToCollection()
    {
        var product = CreateProduct();

        var document = product.AddDocument("Инструкция", "/d/bearing-608/1.pdf", 1024);

        Assert.Contains(document, product.Documents);
        Assert.Same(product, document.Product);
        Assert.Equal(0, document.DisplayOrder);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void AddDocument_EmptyTitle_Throws(string title)
    {
        var product = CreateProduct();

        Assert.Throws<ArgumentException>(() => product.AddDocument(title, "/d/bearing-608/1.pdf", 1024));
    }

    [Fact]
    public void AddDocument_NonPositiveSize_Throws()
    {
        var product = CreateProduct();

        Assert.Throws<ArgumentException>(() => product.AddDocument("Инструкция", "/d/bearing-608/1.pdf", 0));
    }

    [Fact]
    public void RemoveDocument_Existing_RemovesFromCollection()
    {
        var product = CreateProduct();
        var document = product.AddDocument("Инструкция", "/d/bearing-608/1.pdf", 1024);

        product.RemoveDocument(document);

        Assert.Empty(product.Documents);
    }

    [Fact]
    public void RemoveDocument_FromAnotherProduct_Throws()
    {
        var product = CreateProduct();
        var otherProduct = CreateProduct();
        var foreignDocument = otherProduct.AddDocument("Инструкция", "/d/bearing-608/1.pdf", 1024);

        Assert.Throws<InvalidOperationException>(() => product.RemoveDocument(foreignDocument));
    }

    [Fact]
    public void MoveDocumentUp_SecondDocument_SwapsDisplayOrderWithFirst()
    {
        var product = CreateProduct();
        var first = product.AddDocument("Инструкция", "/d/bearing-608/1.pdf", 1024);
        var second = product.AddDocument("Паспорт", "/d/bearing-608/2.pdf", 2048);

        product.MoveDocumentUp(second);

        Assert.Equal(1, first.DisplayOrder);
        Assert.Equal(0, second.DisplayOrder);
    }

    [Fact]
    public void MoveDocumentUp_FirstDocument_Throws()
    {
        var product = CreateProduct();
        var first = product.AddDocument("Инструкция", "/d/bearing-608/1.pdf", 1024);
        product.AddDocument("Паспорт", "/d/bearing-608/2.pdf", 2048);

        Assert.Throws<InvalidOperationException>(() => product.MoveDocumentUp(first));
    }

    [Fact]
    public void MoveDocumentDown_LastDocument_Throws()
    {
        var product = CreateProduct();
        product.AddDocument("Инструкция", "/d/bearing-608/1.pdf", 1024);
        var second = product.AddDocument("Паспорт", "/d/bearing-608/2.pdf", 2048);

        Assert.Throws<InvalidOperationException>(() => product.MoveDocumentDown(second));
    }

    [Fact]
    public void Constructor_NewProduct_NotHiddenByOwner()
    {
        var product = CreateProduct();

        Assert.False(product.HiddenByOwner);
        Assert.Equal(string.Empty, product.HiddenReason);
    }

    [Fact]
    public void HideByOwner_ThenUnhideByOwner_RoundTrips()
    {
        var product = CreateProduct();

        product.HideByOwner("Не соответствует правилам площадки.");
        Assert.True(product.HiddenByOwner);
        Assert.Equal("Не соответствует правилам площадки.", product.HiddenReason);

        product.UnhideByOwner();
        Assert.False(product.HiddenByOwner);
        Assert.Equal(string.Empty, product.HiddenReason);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void HideByOwner_EmptyReason_Throws(string reason)
    {
        var product = CreateProduct();

        Assert.Throws<ArgumentException>(() => product.HideByOwner(reason));
    }

    // Id — EF-генерируемый (private setter), у не сохранённого значения всегда 0: для проверки
    // повтора характеристики (Product.AddParameter сравнивает по CharacteristicId) двум разным
    // значениям в тесте нужен разный Id, иначе оба «равны» друг другу нулём. В реальной работе
    // сервиса характеристики всегда уже сохранены (читаются из БД) — это только тестовый приём.
    private static DictionaryValue CreateCharacteristic(string value, int id = 0)
    {
        var characteristic = new Dictionary("characteristics", "Характеристики").AddValue(value);
        if (id != 0)
        {
            typeof(DictionaryValue).GetProperty(nameof(DictionaryValue.Id))!.SetValue(characteristic, id);
        }

        return characteristic;
    }

    [Fact]
    public void AddParameter_ValidData_AddsToCollection()
    {
        var product = CreateProduct();
        var color = CreateCharacteristic("Цвет");

        var parameter = product.AddParameter(color, "Красный");

        Assert.Contains(parameter, product.Parameters);
        Assert.Equal("Красный", parameter.Value);
        Assert.Same(color, parameter.Characteristic);
    }

    [Fact]
    public void AddParameter_SameCharacteristicTwice_Throws()
    {
        var product = CreateProduct();
        var color = CreateCharacteristic("Цвет");
        product.AddParameter(color, "Красный");

        Assert.Throws<InvalidOperationException>(() => product.AddParameter(color, "Синий"));
    }

    [Fact]
    public void AddParameter_EmptyValue_Throws()
    {
        var product = CreateProduct();
        var color = CreateCharacteristic("Цвет");

        Assert.Throws<ArgumentException>(() => product.AddParameter(color, " "));
    }

    [Fact]
    public void AddParameter_ValueTooLong_Throws()
    {
        var product = CreateProduct();
        var color = CreateCharacteristic("Цвет");

        Assert.Throws<ArgumentException>(() => product.AddParameter(color, new string('а', 201)));
    }

    [Fact]
    public void RemoveParameter_Existing_RemovesFromCollection()
    {
        var product = CreateProduct();
        var color = CreateCharacteristic("Цвет");
        var parameter = product.AddParameter(color, "Красный");

        product.RemoveParameter(parameter);

        Assert.Empty(product.Parameters);
    }

    [Fact]
    public void RemoveParameter_FromAnotherProduct_Throws()
    {
        var product = CreateProduct();
        var otherProduct = CreateProduct();
        var color = CreateCharacteristic("Цвет");
        var foreignParameter = otherProduct.AddParameter(color, "Красный");

        Assert.Throws<InvalidOperationException>(() => product.RemoveParameter(foreignParameter));
    }

    [Fact]
    public void UpdateParameterValue_ValidData_UpdatesValue()
    {
        var product = CreateProduct();
        var color = CreateCharacteristic("Цвет");
        var parameter = product.AddParameter(color, "Красный");

        product.UpdateParameterValue(parameter, "Синий");

        Assert.Equal("Синий", parameter.Value);
    }

    [Fact]
    public void MoveParameterUp_SecondParameter_SwapsOrderWithFirst()
    {
        var product = CreateProduct();
        var first = product.AddParameter(CreateCharacteristic("Цвет", 1), "Красный");
        var second = product.AddParameter(CreateCharacteristic("Материал", 2), "Сталь");

        product.MoveParameterUp(second);

        Assert.Equal(0, second.Order);
        Assert.Equal(1, first.Order);
    }

    [Fact]
    public void MoveParameterUp_FirstParameter_Throws()
    {
        var product = CreateProduct();
        var first = product.AddParameter(CreateCharacteristic("Цвет", 1), "Красный");
        product.AddParameter(CreateCharacteristic("Материал", 2), "Сталь");

        Assert.Throws<InvalidOperationException>(() => product.MoveParameterUp(first));
    }

    [Fact]
    public void MoveParameterDown_LastParameter_Throws()
    {
        var product = CreateProduct();
        product.AddParameter(CreateCharacteristic("Цвет", 1), "Красный");
        var second = product.AddParameter(CreateCharacteristic("Материал", 2), "Сталь");

        Assert.Throws<InvalidOperationException>(() => product.MoveParameterDown(second));
    }

    private static readonly DateTime NowUtc = new(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc);

    private static Promotion CreatePromotion(DateTime fromUtc, DateTime toUtc, DiscountType type, long value) =>
        new(sellerId: 1, "Акция", fromUtc, toUtc, type, value);

    [Fact]
    public void PriceAt_NoPromotions_ReturnsListPriceWithNoDiscount()
    {
        var product = CreateProduct(priceKopecks: 10000);

        var quote = product.PriceAt(NowUtc, []);

        Assert.Equal(10000, quote.ListPriceKopecks);
        Assert.Equal(0, quote.DiscountKopecks);
        Assert.False(quote.HasDiscount);
        Assert.Equal(10000, quote.EffectivePriceKopecks);
    }

    [Fact]
    public void PriceAt_ActivePercentPromotion_AppliesDiscount()
    {
        var product = CreateProduct(priceKopecks: 10000);
        var promotion = CreatePromotion(NowUtc.AddDays(-1), NowUtc.AddDays(1), DiscountType.Percent, 20);

        var quote = product.PriceAt(NowUtc, [promotion]);

        Assert.True(quote.HasDiscount);
        Assert.Equal(2000, quote.DiscountKopecks);
        Assert.Equal(8000, quote.EffectivePriceKopecks);
    }

    // Две пересекающиеся акции — действует наибольшая, не сумма.
    [Fact]
    public void PriceAt_TwoOverlappingPromotions_LargestDiscountWins()
    {
        var product = CreateProduct(priceKopecks: 10000);
        var smaller = CreatePromotion(NowUtc.AddDays(-1), NowUtc.AddDays(1), DiscountType.Percent, 10);
        var larger = CreatePromotion(NowUtc.AddDays(-2), NowUtc.AddDays(2), DiscountType.Amount, 5000);

        var quote = product.PriceAt(NowUtc, [smaller, larger]);

        Assert.Equal(5000, quote.DiscountKopecks);
        Assert.Equal(5000, quote.EffectivePriceKopecks);
    }

    // Промокод и акция на одну строку — действует наибольшая, не сумма; чужой код не действует.
    [Fact]
    public void PriceAt_PromoCodeLargerThanPromotion_PromoCodeWins()
    {
        var product = CreateProduct(priceKopecks: 10000);
        var promotion = CreatePromotion(NowUtc.AddDays(-1), NowUtc.AddDays(1), DiscountType.Percent, 10);
        var code = new PromoCode(product.SellerId, "CODE-30", NowUtc.AddDays(-1), NowUtc.AddDays(1), DiscountType.Percent, 30, 0, string.Empty);

        var quote = product.PriceAt(NowUtc, [promotion], code);

        Assert.Equal(3000, quote.DiscountKopecks);
    }

    [Fact]
    public void PriceAt_PromoCodeSmallerThanPromotion_PromotionWins()
    {
        var product = CreateProduct(priceKopecks: 10000);
        var promotion = CreatePromotion(NowUtc.AddDays(-1), NowUtc.AddDays(1), DiscountType.Percent, 30);
        var code = new PromoCode(product.SellerId, "CODE-10", NowUtc.AddDays(-1), NowUtc.AddDays(1), DiscountType.Percent, 10, 0, string.Empty);

        var quote = product.PriceAt(NowUtc, [promotion], code);

        Assert.Equal(3000, quote.DiscountKopecks);
    }

    [Fact]
    public void PriceAt_PromoCodeOfAnotherSeller_Ignored()
    {
        var product = CreateProduct(priceKopecks: 10000);
        var code = new PromoCode(product.SellerId + 1, "OTHER", NowUtc.AddDays(-1), NowUtc.AddDays(1), DiscountType.Percent, 50, 0, string.Empty);

        var quote = product.PriceAt(NowUtc, [], code);

        Assert.False(quote.HasDiscount);
    }

    [Fact]
    public void PriceAt_PromotionOutsidePeriod_NoDiscount()
    {
        var product = CreateProduct(priceKopecks: 10000);
        var expired = CreatePromotion(NowUtc.AddDays(-10), NowUtc.AddDays(-1), DiscountType.Percent, 50);
        var future = CreatePromotion(NowUtc.AddDays(1), NowUtc.AddDays(10), DiscountType.Percent, 50);

        var quote = product.PriceAt(NowUtc, [expired, future]);

        Assert.False(quote.HasDiscount);
        Assert.Equal(10000, quote.EffectivePriceKopecks);
    }

    [Fact]
    public void PriceAt_DeactivatedPromotion_NoDiscountEvenWithinPeriod()
    {
        var product = CreateProduct(priceKopecks: 10000);
        var promotion = CreatePromotion(NowUtc.AddDays(-1), NowUtc.AddDays(1), DiscountType.Percent, 50);
        promotion.Deactivate();

        var quote = product.PriceAt(NowUtc, [promotion]);

        Assert.False(quote.HasDiscount);
    }

    [Fact]
    public void SetAvailability_MadeToOrderWithLeadTime_StoresBoth()
    {
        var product = CreateProduct(stockQuantity: 0);

        product.SetAvailability(AvailabilityMode.MadeToOrder, 45);

        Assert.Equal(AvailabilityMode.MadeToOrder, product.Availability);
        Assert.Equal(45, product.LeadTimeDays);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(366)]
    public void SetAvailability_LeadTimeOutOfRange_Throws(int days)
    {
        var product = CreateProduct();

        Assert.Throws<ArgumentOutOfRangeException>(() => product.SetAvailability(AvailabilityMode.InStock, days));
    }

    [Theory]
    [InlineData(AvailabilityMode.InStock, 3, true)]
    [InlineData(AvailabilityMode.InStock, 0, false)]
    [InlineData(AvailabilityMode.MadeToOrder, 3, true)]
    [InlineData(AvailabilityMode.MadeToOrder, 0, true)]
    public void IsOrderable_DependsOnModeAndStock(AvailabilityMode mode, int stock, bool expected)
    {
        var product = CreateProduct(stockQuantity: stock);
        product.SetAvailability(mode, null);

        Assert.Equal(expected, product.IsOrderable);
    }

    [Fact]
    public void Constructor_NewProduct_ManufacturerEmptyAndNotVerified()
    {
        var product = CreateProduct();

        Assert.Equal(string.Empty, product.Manufacturer);
        Assert.False(product.VerifiedByOwner);
    }

    [Fact]
    public void SetManufacturer_TrimsValue()
    {
        var product = CreateProduct();

        product.SetManufacturer("  Гагаринг  ");

        Assert.Equal("Гагаринг", product.Manufacturer);
    }

    [Fact]
    public void SetManufacturer_Empty_ClearsValue()
    {
        var product = CreateProduct();
        product.SetManufacturer("Гагаринг");

        product.SetManufacturer("");

        Assert.Equal(string.Empty, product.Manufacturer);
    }

    [Fact]
    public void SetManufacturer_TooLong_Throws()
    {
        var product = CreateProduct();

        Assert.Throws<ArgumentException>(() => product.SetManufacturer(new string('а', Product.MaxManufacturerLength + 1)));
    }

    [Fact]
    public void VerifyByOwner_ThenUnverifyByOwner_RoundTrips()
    {
        var product = CreateProduct();

        product.VerifyByOwner();
        Assert.True(product.VerifiedByOwner);

        product.UnverifyByOwner();
        Assert.False(product.VerifiedByOwner);
    }

    [Fact]
    public void IsVariantOrderable_MadeToOrder_IgnoresVariantStock()
    {
        var product = CreateProduct(stockQuantity: 0);
        var variant = product.AddVariant("red", "Красный", 15000, 0);
        Assert.False(product.IsVariantOrderable(variant));

        product.SetAvailability(AvailabilityMode.MadeToOrder, 10);

        Assert.True(product.IsVariantOrderable(variant));
    }
}
