namespace Market.Domain.Tests;

public class SellerTests
{
    [Fact]
    public void Constructor_ValidData_CreatesActiveSellerWithoutAccount()
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

        Assert.Equal("gagaring", seller.Slug.Value);
        Assert.Equal(SellerState.Active, seller.State);
        Assert.Null(seller.UserId);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() =>
            new Seller(Slug.Create("gagaring"), name, "Описание", "Наличными", "Курьером"));
    }

    [Fact]
    public void UpdateProfile_ValidData_UpdatesAllFields()
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Старое", "Наличными", "Курьером");
        var originalSlug = seller.Slug;

        seller.UpdateProfile("Гагаринг-М", "Новое описание", "Картой", "Почтой");

        Assert.Equal("Гагаринг-М", seller.Name);
        Assert.Equal("Новое описание", seller.Description);
        Assert.Equal("Картой", seller.PaymentTerms);
        Assert.Equal("Почтой", seller.DeliveryTerms);
        Assert.Same(originalSlug, seller.Slug);
    }

    [Fact]
    public void UpdateProfile_EmptyName_Throws()
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

        Assert.Throws<ArgumentException>(() => seller.UpdateProfile(" ", "Описание", "Наличными", "Курьером"));
    }

    [Fact]
    public void Register_ValidData_CreatesPendingSellerWithAccountAndNoTerms()
    {
        var seller = Seller.Register(Slug.Create("novy-prodavec"), "Новый продавец", "Описание", "user-1");

        Assert.Equal(SellerState.Pending, seller.State);
        Assert.Equal("user-1", seller.UserId);
        Assert.Equal(string.Empty, seller.PaymentTerms);
        Assert.Equal(string.Empty, seller.DeliveryTerms);
    }

    [Fact]
    public void Register_EmptyUserId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            Seller.Register(Slug.Create("novy-prodavec"), "Новый продавец", "Описание", userId: ""));
    }

    [Fact]
    public void Register_EmptyName_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            Seller.Register(Slug.Create("novy-prodavec"), " ", "Описание", "user-1"));
    }

    [Fact]
    public void Register_SetsCreatedAtUtcToNow()
    {
        var before = DateTime.UtcNow;
        var seller = Seller.Register(Slug.Create("novy-prodavec"), "Новый продавец", "Описание", "user-1");
        var after = DateTime.UtcNow;

        Assert.InRange(seller.CreatedAtUtc, before, after);
    }

    [Fact]
    public void Approve_Pending_SetsActive()
    {
        var seller = Seller.Register(Slug.Create("novy-prodavec"), "Новый продавец", "Описание", "user-1");

        seller.Approve();

        Assert.Equal(SellerState.Active, seller.State);
    }

    [Fact]
    public void Approve_NotPending_Throws()
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

        Assert.Throws<InvalidOperationException>(() => seller.Approve());
    }

    [Fact]
    public void Reject_Pending_SetsRejected()
    {
        var seller = Seller.Register(Slug.Create("novy-prodavec"), "Новый продавец", "Описание", "user-1");

        seller.Reject();

        Assert.Equal(SellerState.Rejected, seller.State);
    }

    [Fact]
    public void Reject_NotPending_Throws()
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

        Assert.Throws<InvalidOperationException>(() => seller.Reject());
    }

    [Fact]
    public void Block_Active_SetsBlocked()
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

        seller.Block();

        Assert.Equal(SellerState.Blocked, seller.State);
    }

    [Fact]
    public void Block_NotActive_Throws()
    {
        var seller = Seller.Register(Slug.Create("novy-prodavec"), "Новый продавец", "Описание", "user-1");

        Assert.Throws<InvalidOperationException>(() => seller.Block());
    }

    [Fact]
    public void Unblock_Blocked_SetsActive()
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");
        seller.Block();

        seller.Unblock();

        Assert.Equal(SellerState.Active, seller.State);
    }

    [Fact]
    public void Unblock_NotBlocked_Throws()
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

        Assert.Throws<InvalidOperationException>(() => seller.Unblock());
    }

    [Fact]
    public void IssueTelegramLinkCode_ValidCode_SetsCodeAndExpiry()
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");
        var expiresAtUtc = DateTime.UtcNow.AddMinutes(15);

        seller.IssueTelegramLinkCode("abc123", expiresAtUtc);

        Assert.Equal("abc123", seller.TelegramLinkCode);
        Assert.Equal(expiresAtUtc, seller.TelegramLinkCodeExpiresAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void IssueTelegramLinkCode_EmptyCode_Throws(string code)
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

        Assert.Throws<ArgumentException>(() => seller.IssueTelegramLinkCode(code, DateTime.UtcNow.AddMinutes(15)));
    }

    [Fact]
    public void LinkTelegram_ValidChatId_SetsChatIdAndClearsCode()
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");
        seller.IssueTelegramLinkCode("abc123", DateTime.UtcNow.AddMinutes(15));

        seller.LinkTelegram(123456789);

        Assert.Equal(123456789, seller.TelegramChatId);
        Assert.Null(seller.TelegramLinkCode);
        Assert.Null(seller.TelegramLinkCodeExpiresAtUtc);
    }

    [Fact]
    public void LinkTelegram_NonPositiveChatId_Throws()
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

        Assert.Throws<ArgumentOutOfRangeException>(() => seller.LinkTelegram(0));
    }

    [Fact]
    public void UnlinkTelegram_Linked_ClearsChatIdAndAnyPendingCode()
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");
        seller.LinkTelegram(123456789);

        seller.UnlinkTelegram();

        Assert.Null(seller.TelegramChatId);
        Assert.Null(seller.TelegramLinkCode);
    }

    [Fact]
    public void AttachAccount_SellerWithoutAccount_LinksUser()
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

        seller.AttachAccount("user-1");

        Assert.Equal("user-1", seller.UserId);
        Assert.Equal(SellerState.Active, seller.State);
    }

    [Fact]
    public void AttachAccount_SellerAlreadyHasAccount_Throws()
    {
        var seller = Seller.Register(Slug.Create("gagaring"), "Гагаринг", "Описание", "user-1");

        Assert.Throws<InvalidOperationException>(() => seller.AttachAccount("user-2"));
        Assert.Equal("user-1", seller.UserId);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void AttachAccount_EmptyUserId_Throws(string userId)
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

        Assert.Throws<ArgumentException>(() => seller.AttachAccount(userId));
    }

    [Fact]
    public void Constructor_NewSeller_NoLogo()
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

        Assert.Null(seller.LogoPath);
    }

    [Fact]
    public void SetLogo_ThenRemoveLogo_RoundTrips()
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

        seller.SetLogo("s/gagaring.webp");
        Assert.Equal("s/gagaring.webp", seller.LogoPath);

        seller.RemoveLogo();
        Assert.Null(seller.LogoPath);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void SetLogo_EmptyPath_Throws(string path)
    {
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличными", "Курьером");

        Assert.Throws<ArgumentException>(() => seller.SetLogo(path));
    }
}
