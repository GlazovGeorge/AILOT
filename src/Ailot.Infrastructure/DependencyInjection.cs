using Ailot.Application;
using Ailot.Infrastructure.Ai;
using Ailot.Infrastructure.Advice;
using Ailot.Infrastructure.Analysis;
using Ailot.Infrastructure.Problems;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.ConsoleAdmin;
using Ailot.Infrastructure.Customers;
using Ailot.Infrastructure.Email;
using Ailot.Infrastructure.Identity;
using Ailot.Infrastructure.Identification;
using Ailot.Infrastructure.Jobs;
using Ailot.Infrastructure.Orders;
using Ailot.Infrastructure.Persistence;
using Ailot.Infrastructure.Preview;
using Ailot.Infrastructure.Queries;
using Ailot.Infrastructure.Research;
using Ailot.Infrastructure.Search;
using Ailot.Infrastructure.Telegram;
using Ailot.Infrastructure.Voice;
using Ailot.Infrastructure.Web;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure;

/// <summary>Регистрация служб инфраструктуры в контейнере DI.</summary>
public static class DependencyInjection
{
    /// <summary>Добавляет <see cref="AilotDbContext"/>, настроенный на PostgreSQL, и запросы витрины.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AilotDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("Ailot")
                ?? throw new InvalidOperationException(
                    "Не задана строка подключения ConnectionStrings:Ailot (user-secrets в разработке, переменная окружения на сервере).");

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
        services.AddScoped<IProductConsoleAdminService, ProductConsoleAdminService>();
        services.AddScoped<IInfoPageAdminService, InfoPageAdminService>();
        services.AddScoped<IInfoPageQueries, InfoPageQueries>();
        services.AddScoped<IPilotQueries, PilotQueries>();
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

        services.AddScoped<ICompanyAnalysisExpiry, CompanyAnalysisExpiry>();

        services.AddOptions<PageCollectorOptions>()
            .Bind(configuration.GetSection("PageCollector"))
            .Validate(o => o.MaxPageBytes > 0, "PageCollector:MaxPageBytes must be positive.")
            .Validate(o => o.TimeoutSeconds > 0, "PageCollector:TimeoutSeconds must be positive.")
            .Validate(o => o.MaxRedirects >= 0, "PageCollector:MaxRedirects cannot be negative.")
            .Validate(
                o => System.Net.Http.Headers.ProductInfoHeaderValue.TryParse(o.UserAgent, out _),
                "PageCollector:UserAgent must be a valid HTTP user agent.")
            .Validate(o => o.AllowedContentTypes.Length > 0, "PageCollector:AllowedContentTypes must not be empty.")
            .Validate(o => o.RobotsCacheMinutes > 0, "PageCollector:RobotsCacheMinutes must be positive.")
            .Validate(o => o.RobotsCacheMaxEntries > 0, "PageCollector:RobotsCacheMaxEntries must be positive.")
            .ValidateOnStart();

        services.AddSingleton<IHostAddressResolver, DnsHostAddressResolver>();
        services.AddSingleton<RobotsPolicyCache>();
        services.AddHttpClient<IPageCollector, HttpPageCollector>(client =>
            {
                // The collector owns a linked cancellation token per fetch; an explicit infinite client
                // timeout keeps the default 100 s from silently capping the configured time budget.
                client.Timeout = Timeout.InfiniteTimeSpan;
            })
            // Redirects must reach the collector's own loop: the default handler would follow them and
            // skip the address, robots and redirect-limit checks for the whole chain.
            .ConfigurePrimaryHttpMessageHandler(PageCollectorHttpHandler.Create);

        services.AddOptions<AiOptions>()
            .Bind(configuration.GetSection("Ai"))
            .Validate(o => o.TimeoutSeconds > 0, "Ai:TimeoutSeconds must be positive.")
            .Validate(o => o.MaxInputChars > 0, "Ai:MaxInputChars must be positive.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.Model), "Ai:Model must be set.")
            .Validate(
                o => string.IsNullOrWhiteSpace(o.Address) ||
                     (Uri.TryCreate(o.Address, UriKind.Absolute, out var address) &&
                      (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps)),
                "Ai:Address must be an absolute http or https URL.")
            .ValidateOnStart();

        if (string.IsNullOrWhiteSpace(configuration["Ai:Token"]) ||
            string.IsNullOrWhiteSpace(configuration.GetSection("Ai").Get<AiOptions>()?.Address))
        {
            services.AddScoped<IAiChatClient, NotConfiguredAiChatClient>();
        }
        else
        {
            services.AddHttpClient<IAiChatClient, OpenAiCompatibleChatClient>(client =>
            {
                // The client owns a linked cancellation token per call; an explicit infinite timeout
                // keeps the default 100 s from silently capping Ai:TimeoutSeconds.
                client.Timeout = Timeout.InfiniteTimeSpan;
            });
        }

        var searchProvider = (configuration["Search:Provider"] ?? "brave").Trim().ToLowerInvariant();

        services.AddOptions<SearchOptions>()
            .Bind(configuration.GetSection("Search"))
            .Validate(o => o.MaxResults > 0, "Search:MaxResults must be positive.")
            .Validate(o => o.TimeoutSeconds > 0, "Search:TimeoutSeconds must be positive.")
            .Validate(
                o => string.Equals(o.Provider, "brave", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(o.Provider, "bing", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(o.Provider, "onecont", StringComparison.OrdinalIgnoreCase),
                "Search:Provider must be brave, bing or onecont.")
            .Validate(
                o => !string.Equals(o.Provider, "brave", StringComparison.OrdinalIgnoreCase) ||
                     (Uri.TryCreate(o.Endpoint, UriKind.Absolute, out var endpoint) &&
                      (endpoint.Scheme == Uri.UriSchemeHttp || endpoint.Scheme == Uri.UriSchemeHttps)),
                "Search:Endpoint must be an absolute http or https URL.")
            .Validate(
                o => !string.Equals(o.Provider, "bing", StringComparison.OrdinalIgnoreCase) ||
                     (Uri.TryCreate(o.BingEndpoint, UriKind.Absolute, out var bingEndpoint) &&
                      (bingEndpoint.Scheme == Uri.UriSchemeHttp || bingEndpoint.Scheme == Uri.UriSchemeHttps)),
                "Search:BingEndpoint must be an absolute http or https URL.")
            .Validate(
                o => !string.Equals(o.Provider, "onecont", StringComparison.OrdinalIgnoreCase) ||
                     (Uri.TryCreate(o.OneContEndpoint, UriKind.Absolute, out var oneContEndpoint) &&
                      (oneContEndpoint.Scheme == Uri.UriSchemeHttp || oneContEndpoint.Scheme == Uri.UriSchemeHttps)),
                "Search:OneContEndpoint must be an absolute http or https URL.")
            .ValidateOnStart();

        if (searchProvider == "onecont")
        {
            // Registry-backed company search for the first stage: no key, only an open HTML page.
            services.AddHttpClient<IWebSearch, OneContWebSearch>(client =>
            {
                client.Timeout = Timeout.InfiniteTimeSpan;
            });
        }
        else if (searchProvider == "bing")
        {
            // Keyless provider for the first stage: no secret to configure, the HTML endpoint is a setting.
            services.AddHttpClient<IWebSearch, BingWebSearch>(client =>
            {
                client.Timeout = Timeout.InfiniteTimeSpan;
            });
        }
        else if (string.IsNullOrWhiteSpace(configuration["Search:ApiKey"]))
        {
            services.AddScoped<IWebSearch, NotConfiguredWebSearch>();
        }
        else
        {
            services.AddHttpClient<IWebSearch, BraveWebSearch>(client =>
            {
                // The client owns a linked cancellation token per call; an explicit infinite timeout
                // keeps the default 100 s from silently capping Search:TimeoutSeconds.
                client.Timeout = Timeout.InfiniteTimeSpan;
            });
        }

        services.AddOptions<IdentificationOptions>()
            .Bind(configuration.GetSection("Analysis"))
            .Validate(
                o => o.IdentificationTimeoutSeconds > 0,
                "Analysis:IdentificationTimeoutSeconds must be positive.")
            .Validate(
                o => o.IdentificationMaxPages > 0,
                "Analysis:IdentificationMaxPages must be positive.")
            .Validate(
                o => o.IdentificationMaxSearchResults > 0,
                "Analysis:IdentificationMaxSearchResults must be positive.")
            .ValidateOnStart();
        services.AddScoped<ICompanyIdentifier, CompanyIdentifier>();
        services.AddScoped<ICompanyResearcher, CompanyResearcherService>();

        services.AddScoped<IProblemCatalogQueries, ProblemCatalogQueries>();
        services.AddScoped<IProblemClassifier, ProblemClassifier>();
        services.AddScoped<IProductProblemQueries, ProductProblemQueries>();
        services.AddScoped<IProductProblemsService, ProductProblemsService>();
        services.AddScoped<IProductRequirementQueries, ProductRequirementQueries>();
        services.AddScoped<IProductRequirementsService, ProductRequirementsService>();
        services.AddScoped<ISolutionMatchingService, SolutionMatchingService>();

        services.AddOptions<AnalysisOptions>()
            .Bind(configuration.GetSection("Analysis"))
            .Validate(o => o.RetentionDays > 0, "Analysis:RetentionDays must be positive.")
            .Validate(o => o.MaxSources > 0, "Analysis:MaxSources must be positive.")
            .ValidateOnStart();
        services.AddScoped<ICompanyAnalysisService, CompanyAnalysisService>();
        services.AddScoped<IJobHandler, CompanyAnalysisJobHandler>();

        services.AddOptions<PreviewOptions>()
            .Bind(configuration.GetSection("Preview"))
            .Validate(
                o => string.IsNullOrWhiteSpace(o.Template) ||
                     (o.Template.Contains("{url}", StringComparison.Ordinal) &&
                      Uri.TryCreate(
                          o.Template.Replace("{url}", "https://example.com", StringComparison.Ordinal),
                          UriKind.Absolute,
                          out var templateUri) &&
                      (templateUri.Scheme == Uri.UriSchemeHttp || templateUri.Scheme == Uri.UriSchemeHttps)),
                "Preview:Template must be an absolute http or https URL containing {url}.")
            .ValidateOnStart();
        services.AddScoped<ISitePreview, TemplatePreview>();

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
        // регистрируется в Ailot.Web/Program.cs, единственном месте, где он доступен.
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
