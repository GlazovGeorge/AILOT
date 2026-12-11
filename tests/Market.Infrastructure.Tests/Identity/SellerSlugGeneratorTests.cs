using Market.Infrastructure.Identity;

namespace Market.Infrastructure.Tests.Identity;

public class SellerSlugGeneratorTests
{
    [Theory]
    [InlineData("Гагаринг", "gagaring")]
    [InlineData("ООО Ромашка", "ooo-romashka")]
    [InlineData("Электро-Сервис №1", "elektro-servis-1")]
    [InlineData("  Пробелы   по краям  ", "probely-po-krayam")]
    [InlineData("Already-Latin_123", "already-latin_123")]
    public void Slugify_TransliteratesAndCleansUp(string name, string expected)
    {
        Assert.Equal(expected, SellerSlugGenerator.Slugify(name));
    }

    [Theory]
    [InlineData("!!!")]
    [InlineData("")]
    [InlineData("   ")]
    public void Slugify_NothingUsable_ReturnsEmpty(string name)
    {
        Assert.Equal(string.Empty, SellerSlugGenerator.Slugify(name));
    }
}
