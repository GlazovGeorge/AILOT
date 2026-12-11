using Market.Application;
using Market.Infrastructure.Advice;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Customers;
using Market.Infrastructure.Email;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Jobs;
using Market.Infrastructure.Orders;
using Market.Infrastructure.Persistence;
using Market.Infrastructure.Queries;
using Market.Infrastructure.Telegram;
using Market.Infrastructure.Voice;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Market.Infrastructure;

/// <summary>Регистрация служб инфраструктуры в контейнере DI.</summary>
public static class DependencyInjection
{
    /// <summary>Добавляет <see cref="MarketDbContext"/>, настроенный на PostgreSQL, и запросы витрины.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<MarketDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("Market")
                ?? throw new InvalidOperationException(
                    "Не задана строка подключения ConnectionStrings:Market (user-secrets в разработке, переменная окружения на сервере).");

            options.UseNpgsql(connectionString);
        });

        services.AddScoped<ICatalogQueries, CatalogQueries>();
        services.AddScoped<ISellerQueries, SellerQueries>();
        services.AddScoped<ISearchSuggestQueries, SearchSuggestQueries>();
        services.AddScoped<ICartPricingService, CartPricingService>();
        services.AddScoped<IOrderPlacement, OrderPlacementService>();
        services.AddScoped<IOrderQueries, OrderQueries>();
        services.AddScoped<IOrderNotificationService, OrderNotificationService>();
        services.AddScoped<ISellerOrderService, SellerOrderService>();
        services.AddScoped<ISellerDashboardQueries, SellerDashboardQueries>();
        services.AddScoped<IBuyerOrderService, BuyerOrderService>();
        services.AddScoped<IOrderConsoleService, OrderConsoleService>();
        services.AddScoped<IReviewService, Reviews.ReviewService>();
        services.AddScoped<IProductQuestionService, Reviews.ProductQuestionService>();
        services.Configure<OrderNotificationOptions>(configuration.GetSection("OrderNotifications"));
        services.AddScoped<ICategoryAdminService, CategoryAdminService>();
        services.AddScoped<ISellerAdminService, SellerAdminService>();
        services.AddScoped<ISellerProfileService, SellerProfileService>();
        services.AddScoped<IProductAdminService, ProductAdminService>();
        services.AddScoped<IProductConsoleService, ProductConsoleService>();
        services.AddScoped<IInfoPageAdminService, InfoPageAdminService>();
        services.AddScoped<IInfoPageQueries, InfoPageQueries>();
        services.AddScoped<IConsoleDashboardService, ConsoleDashboardService>();
        services.AddScoped<IProductImageAdminService, ProductImageAdminService>();
        services.AddScoped<IProductDocumentAdminService, ProductDocumentAdminService>();
        services.AddScoped<IProductVariantAdminService, ProductVariantAdminService>();
        services.AddScoped<IProductParameterAdminService, ProductParameterAdminService>();
        services.AddScoped<IDictionaryAdminService, DictionaryAdminService>();
        services.AddScoped<IBannerAdminService, BannerAdminService>();
        services.AddScoped<ICollectionAdminService, CollectionAdminService>();
        services.AddScoped<IReferralTracker, Referrals.ReferralService>();
        services.AddScoped<IReferralAdminService, Referrals.ReferralService>();
        services.AddScoped<IPromoQueries, PromoQueries>();
        services.AddScoped<IPromotionAdminService, PromotionAdminService>();
        services.AddScoped<ISeoRouteAdminService, SeoRouteService>();
        services.AddScoped<ISeoRouteQueries, SeoRouteService>();
        services.AddScoped<IPromoCodeAdminService, PromoCodeService>();
        services.AddScoped<IPromoCodeQueries, PromoCodeService>();

        services.Configure<JobFilesOptions>(configuration.GetSection("Jobs"));
        services.AddScoped<IBackgroundJobs, BackgroundJobsService>();
        services.AddScoped<IJobHandler, NoopJobHandler>();
        services.AddScoped<IJobHandler, SellerSummaryReportJobHandler>();
        services.AddScoped<IJobHandler, CompletedOrdersReportJobHandler>();
        services.AddHostedService<BackgroundJobWorker>();

        services.AddScoped<ICustomerDirectory, CustomerDirectoryService>();
        services.AddScoped<ICustomerConsoleService, CustomerConsoleService>();
        services.AddScoped<ICustomerCompanyAdminService, CustomerCompanyAdminService>();
        services.AddScoped<IBuyerAccountService, BuyerAccountService>();
        services.AddScoped<ICustomerJourneyQueries, CustomerJourneyQueries>();

        services.AddScoped<IConsoleAccess, ConsoleAccessService>();
        services.AddScoped<IConsoleRoleAdminService, ConsoleRoleAdminService>();
        services.AddScoped<IConsoleEmployeeAdminService, ConsoleEmployeeAdminService>();
        services.AddScoped<IAuditLog, AuditLogService>();
        services.AddScoped<IConsoleAuditQueries, ConsoleAuditQueries>();
        services.AddScoped<ISettingsStore, SettingsStore>();

        services.Configure<ImageProcessingOptions>(configuration.GetSection("Media"));
        services.AddSingleton<ImageProcessor>();
        services.AddSingleton<DocumentProcessor>();

        services.Configure<OwnerBootstrapOptions>(configuration.GetSection("OwnerBootstrap"));

        // AddIdentity само по себе требует полного веб-фреймворка (SignInManager, cookie-схема) —
        // регистрируется в Market.Web/Program.cs, единственном месте, где он доступен.
        services.AddScoped<ISellerRegistrationService, SellerRegistrationService>();
        services.AddScoped<IBuyerRegistrationService, BuyerRegistrationService>();

        services.Configure<EmailOptions>(configuration.GetSection("Email"));
        if (string.IsNullOrWhiteSpace(configuration["Email:Host"]))
        {
            services.AddScoped<IEmailSender, LoggingEmailSender>();
        }
        else
        {
            services.AddScoped<IEmailSender, SmtpEmailSender>();
        }

        services.Configure<AdviceOptions>(configuration.GetSection("Advice"));
        services.AddSingleton<AdviceConcurrencyGate>();

        if (string.IsNullOrWhiteSpace(configuration["Advice:Address"]))
        {
            services.AddScoped<IProductAdvisor, StubProductAdvisor>();
        }
        else
        {
            services.AddHttpClient<HttpProductAdvisor>(client =>
                client.BaseAddress = new Uri(configuration["Advice:Address"]!));
            services.AddScoped<IProductAdvisor, HttpProductAdvisor>();
        }

        services.AddScoped<IAdviceService, AdviceService>();

        if (!string.IsNullOrWhiteSpace(configuration["Voice:Address"]))
        {
            services.AddHttpClient<HttpSpeechTranscriber>(client =>
                client.BaseAddress = new Uri(configuration["Voice:Address"]!));
            services.AddScoped<ISpeechTranscriber, HttpSpeechTranscriber>();
        }

        services.Configure<TelegramOptions>(configuration.GetSection("Telegram"));
        services.AddScoped<ISellerTelegramLinkService, SellerTelegramLinkService>();
        var botToken = configuration["Telegram:BotToken"];
        if (string.IsNullOrWhiteSpace(botToken))
        {
            services.AddScoped<ITelegramNotifier, LoggingTelegramNotifier>();
            services.AddScoped<ITelegramWebhookAdmin, StubTelegramWebhookAdmin>();
        }
        else
        {
            var apiBaseAddress = new Uri($"https://api.telegram.org/bot{botToken}/");
            services.AddHttpClient<HttpTelegramNotifier>(client => client.BaseAddress = apiBaseAddress);
            services.AddScoped<ITelegramNotifier, HttpTelegramNotifier>();
            services.AddHttpClient<HttpTelegramWebhookAdmin>(client => client.BaseAddress = apiBaseAddress);
            services.AddScoped<ITelegramWebhookAdmin, HttpTelegramWebhookAdmin>();
        }

        return services;
    }
}
