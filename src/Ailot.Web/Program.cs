using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Ailot.Application;
using Ailot.Infrastructure;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.ConsoleAdmin;
using Ailot.Infrastructure.DemoData;
using Ailot.Infrastructure.Identity;
using Ailot.Infrastructure.Persistence;
using Ailot.Infrastructure.Problems;
using Ailot.Infrastructure.Telegram;
using Ailot.Web.Cart;
using Ailot.Web.Caching;
using Ailot.Web.Catalog;
using Ailot.Web.Options;
using Ailot.Web.Questions;
using Ailot.Web.Reviews;
using Ailot.Web.Search;
using Ailot.Web.Telegram;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Настройки из таблицы Settings перекрывают appsettings/env для тех же ключей (Site:*,
// Checkout:ConsentText, Email:* и т. д.) — источник добавляется здесь, до AddInfrastructure
// и до Configure<TOptions>, чтобы первое же связывание options уже увидело значения из БД.
// Строка подключения читается из уже собранной на этот момент конфигурации (appsettings/
// user-secrets/env); её отсутствие — не старт со Settings-провайдером, а не отказ приложения:
// то же самое «недоступность БД не роняет старт», только на уровень раньше.
var settingsConnectionString = builder.Configuration.GetConnectionString("Ailot");
if (!string.IsNullOrWhiteSpace(settingsConnectionString))
{
    var settingsConfigurationProvider = new SettingsConfigurationProvider(settingsConnectionString);
    ((IConfigurationBuilder)builder.Configuration).Add(new SettingsConfigurationSource(settingsConfigurationProvider));
    builder.Services.AddSingleton(settingsConfigurationProvider);
}

// Add services to the container.
builder.Services.AddRazorPages(options =>
{
    // Кабинет: вход обязателен для всего, а /cabinet сам разводит по роли. Страницы разработчика
    // остаются за ActiveSeller, страницы заказчика — только роль Buyer (каждая ещё и defence in depth
    // атрибутом на модели страницы).
    options.Conventions.AuthorizeFolder("/Cabinet");
    options.Conventions.AuthorizeFolder("/Cabinet/Customer", "BuyerCabinet");
    foreach (var folder in new[]
             {
                 "Products", "Orders", "Pilots", "Cases", "Diagnostics", "MicroTasks", "Mentor",
                 "Reviews", "Questions", "Promotions", "PromoCodes", "Profile",
             })
    {
        options.Conventions.AuthorizeFolder($"/Cabinet/{folder}", "ActiveSeller");
    }

    // Права по ключу — не эта конвенция (складывалась бы с ней через «И», см. XML-doc
    // ConsolePermissionPageFilter); папка требует только вход, право проверяет фильтр.
    options.Conventions.AuthorizeFolder("/Console");
    options.Conventions.AuthorizePage("/Account/ChangePassword");
    options.Conventions.AuthorizePage("/Account/Pending");
})
    .AddMvcOptions(options => options.Filters.Add<Ailot.Web.ConsoleShell.ConsolePermissionPageFilter>());
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.Configure<SiteOptions>(builder.Configuration.GetSection("Site"));
builder.Services.Configure<MediaOptions>(builder.Configuration.GetSection("Media"));
builder.Services.Configure<StorefrontOptions>(builder.Configuration.GetSection("Storefront"));
builder.Services.Configure<CacheOptions>(builder.Configuration.GetSection("Cache"));
builder.Services.Configure<DesignOptions>(builder.Configuration.GetSection("Design"));
// Демо-данные площадки: пароль общий и никогда не коммитится, включение — настройка стенда.
builder.Services.Configure<DemoOptions>(builder.Configuration.GetSection("Demo"));

// Ключи защиты данных (cookie входа, antiforgery, токены Identity) обязаны переживать релиз:
// имя приложения фиксировано, каталог ключей — настройка, а не путь рядом с релизом. Без каталога
// фреймворк берёт профиль службы, который на узле меняется вместе с выкладкой и перезапуском.
var dataProtection = builder.Services.AddDataProtection().SetApplicationName("AILOT");
var dataProtectionKeysDirectory = builder.Configuration["DataProtection:KeysDirectory"];
if (!string.IsNullOrWhiteSpace(dataProtectionKeysDirectory))
{
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysDirectory));
}

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
    .AddEntityFrameworkStores<AilotDbContext>()
    .AddDefaultTokenProviders();
builder.Services.AddScoped<IAuthorizationHandler, ActiveSellerAuthorizationHandler>();

// Блокировка сотрудника обязана оборвать доступ на следующем запросе, не по истечении cookie
// (карточка «Команда и права») — проверка security stamp по умолчанию раз в 30 минут этого не
// даёт; ноль — проверка на каждом запросе. Заметная лишняя нагрузка только при большом числе
// параллельных запросов одной сессии — здесь не тот масштаб.
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);

// Ссылка подтверждения почты живёт ограниченный срок — карточка регистрации явно требует этого,
// а не полагается на суточное значение Identity по умолчанию без объяснения.
builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
    options.TokenLifespan = TimeSpan.FromHours(24));

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    // Без входа — на страницу входа (обычная навигация); под чужой ролью — честный 403,
    // а не редирект со скрытой страницей отказа.
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(IdentityRoles.Owner, policy => policy.RequireRole(IdentityRoles.Owner));
    options.AddPolicy("ActiveSeller", policy => policy.Requirements.Add(new ActiveSellerRequirement()));
    // Кабинет заказчика: отдельная политика, чтобы конвенции /Cabinet/Customer не зависели от входа
    // по роли Seller (у заказчика её нет по определению).
    options.AddPolicy("BuyerCabinet", policy => policy.RequireRole(IdentityRoles.Buyer));
});

var cacheOptions = builder.Configuration.GetSection("Cache").Get<CacheOptions>() ?? new CacheOptions();
builder.Services.AddOutputCache(options =>
{
    var ttl = TimeSpan.FromMinutes(cacheOptions.PublicTtlMinutes);

    options.AddPolicy("Home", policy => policy.Expire(ttl).Tag("home"));
    // Параметры панели фильтров — часть ключа кэша: разные срезы — разные страницы.
    string[] listQuery = ["pageNumber", "seller", "min", "max", "avail", "sort", "manufacturer"];
    options.AddPolicy("Catalog", policy => policy.Expire(ttl).SetVaryByQuery(listQuery).Tag("catalog"));
    // Характеристики (p[id]=значение) — ключ адреса динамический, SetVaryByQuery берёт только
    // заранее известные имена, поэтому отдельный VaryByValue на нормализованную строку выбора.
    options.AddPolicy("Category", policy => policy.Expire(ttl).SetVaryByRouteValue("slug").SetVaryByQuery(listQuery)
        .VaryByValue(context => new KeyValuePair<string, string>("p", CatalogFilterInput.CacheKey(context.Request.Query)))
        .Tag("category"));
    options.AddPolicy("Product", policy => policy.Expire(ttl).SetVaryByRouteValue("slug").Tag("product"));
    options.AddPolicy("Sellers", policy => policy.Expire(ttl).Tag("seller"));
    options.AddPolicy("Manufacturers", policy => policy.Expire(ttl).Tag("catalog"));
    options.AddPolicy("Seller", policy => policy.Expire(ttl).SetVaryByRouteValue("slug").SetVaryByQuery(listQuery).Tag("seller"));
    options.AddPolicy("InfoPage", policy => policy.Expire(ttl).SetVaryByRouteValue("slug").Tag("page"));
    options.AddPolicy("Sitemap", policy => policy.Expire(ttl).Tag("sitemap"));
    // Подсказки поиска — свой короткий срок, не общий PublicTtlMinutes: список должен догонять
    // новые товары быстрее, чем страницы витрины.
    options.AddPolicy("SearchSuggest", policy => policy.Expire(TimeSpan.FromMinutes(1)).SetVaryByQuery("q").Tag("catalog"));
});
builder.Services.AddScoped<ICatalogCacheInvalidator, OutputCacheCatalogInvalidator>();
builder.Services.AddScoped<Ailot.Web.Analyst.AnalystReportStore>();

var rateLimitOptions = builder.Configuration.GetSection("RateLimit").Get<RateLimitOptions>() ?? new RateLimitOptions();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(
            "Слишком много запросов. Подождите немного и попробуйте снова.", cancellationToken);
    };

    static string ClientKey(HttpContext httpContext) =>
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    options.AddPolicy("dynamic", httpContext => RateLimitPartition.GetTokenBucketLimiter(
        ClientKey(httpContext),
        _ => new TokenBucketRateLimiterOptions
        {
            TokenLimit = rateLimitOptions.BurstLimit,
            TokensPerPeriod = rateLimitOptions.PermitLimit,
            ReplenishmentPeriod = TimeSpan.FromSeconds(1),
            QueueLimit = 0,
            AutoReplenishment = true,
        }));

    // Предел одновременных обращений к /advice — не здесь: он ближе к дорогому ресурсу,
    // в AdviceService (внешний вызов), не на уровне HTTP-лимитера.
    options.AddPolicy("advice", httpContext => RateLimitPartition.GetTokenBucketLimiter(
        ClientKey(httpContext),
        _ => new TokenBucketRateLimiterOptions
        {
            TokenLimit = rateLimitOptions.AdviceBurstLimit,
            TokensPerPeriod = rateLimitOptions.AdvicePermitLimit,
            ReplenishmentPeriod = TimeSpan.FromSeconds(rateLimitOptions.AdviceWindowSeconds),
            QueueLimit = 0,
            AutoReplenishment = true,
        }));

    // Регистрация продавца — заметно жёстче обычной динамики: форма не должна становиться
    // конвейером для ботов, даже с honeypot.
    options.AddPolicy("registration", httpContext => RateLimitPartition.GetTokenBucketLimiter(
        ClientKey(httpContext),
        _ => new TokenBucketRateLimiterOptions
        {
            TokenLimit = rateLimitOptions.RegistrationBurstLimit,
            TokensPerPeriod = rateLimitOptions.RegistrationPermitLimit,
            ReplenishmentPeriod = TimeSpan.FromSeconds(rateLimitOptions.RegistrationWindowSeconds),
            QueueLimit = 0,
            AutoReplenishment = true,
        }));

    // Оформление заказа — та же логика, что регистрация: форма не должна становиться
    // конвейером для ботов, даже с honeypot.
    options.AddPolicy("order", httpContext => RateLimitPartition.GetTokenBucketLimiter(
        ClientKey(httpContext),
        _ => new TokenBucketRateLimiterOptions
        {
            TokenLimit = rateLimitOptions.OrderBurstLimit,
            TokensPerPeriod = rateLimitOptions.OrderPermitLimit,
            ReplenishmentPeriod = TimeSpan.FromSeconds(rateLimitOptions.OrderWindowSeconds),
            QueueLimit = 0,
            AutoReplenishment = true,
        }));

    // Вебхук бота — свой лимит, не общая динамика (см. RateLimitOptions.TelegramWebhookPermitLimit).
    options.AddPolicy("telegramWebhook", httpContext => RateLimitPartition.GetTokenBucketLimiter(
        ClientKey(httpContext),
        _ => new TokenBucketRateLimiterOptions
        {
            TokenLimit = rateLimitOptions.TelegramWebhookBurstLimit,
            TokensPerPeriod = rateLimitOptions.TelegramWebhookPermitLimit,
            ReplenishmentPeriod = TimeSpan.FromSeconds(rateLimitOptions.TelegramWebhookWindowSeconds),
            QueueLimit = 0,
            AutoReplenishment = true,
        }));
});

var app = builder.Build();

// За nginx схема и адрес клиента приходят заголовками X-Forwarded-*; без этого canonical,
// sitemap и robots строились с http://, а лимитер считал всех посетителей одним адресом.
// Доверяем только петле: nginx на том же узле, чужой X-Forwarded-Proto с улицы не пройдёт.
var forwardedHeaders = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
};
forwardedHeaders.KnownProxies.Add(IPAddress.Loopback);
forwardedHeaders.KnownProxies.Add(IPAddress.IPv6Loopback);
app.UseForwardedHeaders(forwardedHeaders);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Вебхук бота отвечает голым статусом (404 на неверный секрет) — не HTML-страницей витрины;
// без исключения эта страница перехватила бы 404 и подставила бы на его место повторное
// исполнение GET-страницы «/not-found», которое само не проходит биндинг POST JSON-тела.
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/telegram/webhook"),
    branch => branch.UseStatusCodePagesWithReExecute("/not-found"));

app.UseHttpsRedirection();

// Страницы входа, кабинета и консоли браузер и прокси не кешируют: в HTML лежит antiforgery-токен,
// а в кабинете — личные данные. Закешированная старая форма входа после релиза давала 400 на
// отправке (токен не расшифровывается новым ключом), а офлайн-кеш мог показать чужую сессию.
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    if (path.StartsWithSegments("/Account", StringComparison.OrdinalIgnoreCase)
        || path.StartsWithSegments("/Console", StringComparison.OrdinalIgnoreCase)
        || path.StartsWithSegments("/Cabinet", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        context.Response.Headers.Pragma = "no-cache";
        context.Response.Headers.Expires = "0";
    }

    await next();
});

// Captures the traffic source of the first touch: utm_source and utm_campaign are kept in cookies
// for the funnel screens and are never used as an identity.
app.Use(async (context, next) =>
{
    foreach (var key in new[] { "utm_source", "utm_campaign" })
    {
        if (context.Request.Query.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
        {
            context.Response.Cookies.Append($"ailot_{key}", value.ToString(), new CookieOptions
            {
                MaxAge = TimeSpan.FromDays(90),
                SameSite = SameSiteMode.Lax,
                HttpOnly = false,
            });
        }
    }

    await next();
});

// Public analysis scenario: a per-IP limit on its POSTs so one visitor cannot flood the engine.
var analysisHits = new System.Collections.Concurrent.ConcurrentDictionary<string, (DateTime Window, int Count)>();
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/Test"),
    branch => branch.Use(async (context, next) =>
    {
        if (HttpMethods.IsPost(context.Request.Method))
        {
            var key = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var now = DateTime.UtcNow;
            var entry = analysisHits.AddOrUpdate(
                key,
                _ => (now, 1),
                (_, old) => now - old.Window > TimeSpan.FromMinutes(1) ? (now, 1) : (old.Window, old.Count + 1));
            if (entry.Count > 10)
            {
                context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                return;
            }
        }

        await next();
    }));

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

var imagesRoot = app.Services.GetRequiredService<IOptions<MediaOptions>>().Value.ImagesRoot;
Directory.CreateDirectory(imagesRoot);
var imageContentTypes = new FileExtensionContentTypeProvider();
imageContentTypes.Mappings[".webp"] = "image/webp";
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(imagesRoot),
    RequestPath = "/i",
    ContentTypeProvider = imageContentTypes,
});

app.UseRateLimiter();

// Регистр/хвостовой слэш публичной страницы не в канонической форме — 301 до кэша, иначе дубль
// адреса попадёт в кэш под собственным ключом (docs/SEO.md).
app.Use(async (context, next) =>
{
    if (HttpMethods.IsGet(context.Request.Method)
        && Ailot.Web.Routing.CanonicalUrl.TryNormalize(context.Request.Path, out var canonical))
    {
        context.Response.Redirect(canonical + context.Request.QueryString, permanent: true);
        return;
    }

    await next(context);
});

// Реферальная ссылка ?ref=код — учёт перехода, отметка посетителя и переход на адрес без параметра
// до кэша: параметр не становится ключом выходного кэша и не размножает адреса (Routing/ReferralLink).
app.Use(async (context, next) =>
{
    if (await Ailot.Web.Routing.ReferralLink.TryHandleAsync(
            context, context.RequestServices.GetRequiredService<IReferralTracker>()))
    {
        return;
    }

    await next(context);
});

app.UseOutputCache();

app.MapRazorPages()
   .WithStaticAssets();

app.MapPost("/cart/lines", async (
    List<CartLineRequestBody>? body, ICartPricingService pricing, CancellationToken ct) =>
{
    var requests = (body ?? [])
        .Select(line => new CartLineRequest(line.ProductId, line.VariantId, line.Quantity))
        .ToList();
    var summary = await pricing.CalculateAsync(requests, ct);
    return Results.Ok(CartSummaryResponse.From(summary));
})
.RequireRateLimiting("dynamic");

// Состояние входа для шапки витрины: страницы витрины лежат в выходном кеше, поэтому кнопка
// «Выйти» не может рисоваться сервером — скрипт спрашивает короткий некэшируемый ответ.
app.MapGet("/account/state", (HttpContext httpContext) =>
        Results.Ok(new { authenticated = httpContext.User.Identity?.IsAuthenticated == true }))
    .RequireRateLimiting("dynamic");

// Подсказки строки поиска шапки (задача 103) — без ПДн покупателя, только название и адрес.
// Короче двух символов — пустой ответ, не 400: поле шапки шлёт запрос на каждый ввод, ошибка
// на короткий текст была бы шумом в консоли браузера без пользы.
app.MapGet("/search/suggest", async (string? q, ISearchSuggestQueries suggestQueries, CancellationToken ct) =>
{
    var query = q?.Trim();
    if (string.IsNullOrEmpty(query) || query.Length < 2)
    {
        return Results.Ok(SearchSuggestResponse.Empty);
    }

    if (query.Length > 200)
    {
        query = query[..200];
    }

    var suggestions = await suggestQueries.SuggestAsync(query, ct);
    return Results.Ok(SearchSuggestResponse.From(suggestions));
})
.RequireRateLimiting("dynamic")
.CacheOutput("SearchSuggest");

// Состояние формы отзыва — своя роль на каждый запрос, страница товара такого не знает (кэш по
// адресу, не по посетителю). Ответ 200 всегда: гость и «не покупатель» получают одинаковое
// «форму не показывать», без разницы, которую мог бы использовать сторонний код для перебора ролей.
app.MapGet("/reviews/state", async (int productId, HttpContext httpContext, IReviewService reviews, CancellationToken ct) =>
{
    if (httpContext.User.Identity?.IsAuthenticated != true || !httpContext.User.IsInRole(IdentityRoles.Buyer))
    {
        return Results.Ok(new ReviewStateResponse(false, false));
    }

    var userId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
    var alreadyReviewed = await reviews.HasReviewedAsync(userId, productId, ct);
    return Results.Ok(new ReviewStateResponse(!alreadyReviewed, alreadyReviewed));
})
.RequireRateLimiting("dynamic");

app.MapPost("/reviews", async (ReviewSubmitRequestBody body, HttpContext httpContext, IReviewService reviews, CancellationToken ct) =>
{
    if (httpContext.User.Identity?.IsAuthenticated != true || !httpContext.User.IsInRole(IdentityRoles.Buyer))
    {
        // Явный статус без Forbid() — Forbid() идёт через события cookie-аутентификации,
        // рассчитанные на HTML-страницы, а не на fetch с этой формы.
        return Results.Json(new ReviewSubmitResponse(false, "Войдите как покупатель, чтобы оставить отзыв."), statusCode: StatusCodes.Status403Forbidden);
    }

    if (!string.IsNullOrEmpty(body.Website))
    {
        // Ловушка-honeypot заполнена — молчаливый отказ с тем же ответом, что успех.
        return Results.Ok(new ReviewSubmitResponse(true, null));
    }

    var userId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
    var result = await reviews.SubmitAsync(userId, body.ProductId, body.Text ?? string.Empty, ct);
    return Results.Ok(new ReviewSubmitResponse(result.Outcome == ReviewSubmissionOutcome.Success, result.Errors.FirstOrDefault()));
})
.RequireRateLimiting("dynamic");

// Вопрос о товаре (задача 110) — без модерации и без входа: гость указывает имя и почту,
// вошедший покупатель — по учётной записи (поля формы для него сервер игнорирует).
app.MapPost("/questions", async (QuestionAskRequestBody body, HttpContext httpContext, IProductQuestionService questions, CancellationToken ct) =>
{
    if (!string.IsNullOrEmpty(body.Website))
    {
        // Ловушка-honeypot заполнена — молчаливый отказ с тем же ответом, что успех.
        return Results.Ok(new QuestionAskResponse(true, null));
    }

    var userId = httpContext.User.Identity?.IsAuthenticated == true && httpContext.User.IsInRole(IdentityRoles.Buyer)
        ? httpContext.User.FindFirst(ClaimTypes.NameIdentifier)!.Value
        : null;

    var result = await questions.AskAsync(userId, body.ProductId, body.Name, body.Email, body.Text ?? string.Empty, ct);
    return Results.Ok(new QuestionAskResponse(result.Outcome == ProductQuestionOutcome.Success, result.Errors.FirstOrDefault()));
})
.RequireRateLimiting("dynamic");

// Секрет — часть пути, не заголовок и не query: несовпадение отвечает тем же 404, что и любой
// другой не заведённый маршрут, не 401/403, которые подтвердили бы постороннему, что путь угадан
// верно. Тело обновления в лог не попадает нигде на этом пути. Настоящий 404 без HTML-обёртки —
// см. UseWhen выше по пайплайну, исключающий этот путь из UseStatusCodePagesWithReExecute.
app.MapPost("/telegram/webhook/{secret}", async (
    string secret, TelegramUpdate? update, IOptions<TelegramOptions> telegramOptions,
    ISellerTelegramLinkService linkService, ITelegramNotifier telegramNotifier, CancellationToken ct) =>
{
    var configuredSecret = telegramOptions.Value.WebhookSecret;
    if (string.IsNullOrEmpty(configuredSecret) || !string.Equals(secret, configuredSecret, StringComparison.Ordinal))
    {
        return Results.NotFound();
    }

    const string startPrefix = "/start ";
    var text = update?.Message?.Text;
    if (text is not null && text.StartsWith(startPrefix, StringComparison.Ordinal))
    {
        var code = text[startPrefix.Length..].Trim();
        if (code.Length > 0)
        {
            var chatId = update!.Message!.Chat.Id;
            var linked = await linkService.ConfirmLinkAsync(code, chatId, ct);
            if (linked)
            {
                await telegramNotifier.SendAsync(chatId, "Telegram привязан к вашему кабинету продавца.", ct);
            }
        }
    }

    return Results.Ok();
})
.RequireRateLimiting("telegramWebhook");

app.MapGet("/robots.txt", (HttpContext httpContext) =>
{
    var baseUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}";
    var body = "User-agent: *\n"
        + "Disallow: /cart\n"
        + "Disallow: /checkout\n"
        + "Disallow: /account\n"
        + "Disallow: /cabinet\n"
        + "Disallow: /console\n"
        + "Disallow: /advice\n"
        + "Disallow: /search\n"
        + "\n"
        + $"Sitemap: {baseUrl}/sitemap.xml\n";
    return Results.Text(body, "text/plain");
});

app.MapGet("/sitemap.xml", async (
    HttpContext httpContext, ICatalogQueries catalogQueries, ISellerQueries sellerQueries,
    IInfoPageQueries infoPageQueries, CancellationToken ct) =>
{
    var baseUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}";
    var xml = await Ailot.Web.Routing.SitemapBuilder.BuildAsync(
        baseUrl, catalogQueries, sellerQueries, infoPageQueries, ct);
    return Results.Text(xml, "application/xml");
})
.CacheOutput("Sitemap");

app.MapGet("/health", async (AilotDbContext db, CancellationToken ct) =>
{
    var version = typeof(Program).Assembly.GetName().Version?.ToString() ?? "неизвестна";

    if (!await db.Database.CanConnectAsync(ct))
    {
        return Results.Ok(new { version, database = "недоступна" });
    }

    var sellers = await db.Sellers.CountAsync(ct);
    var categories = await db.Categories.CountAsync(ct);
    var products = await db.Products.CountAsync(ct);
    var variants = await db.ProductVariants.CountAsync(ct);
    var images = await db.ProductImages.CountAsync(ct);
    return Results.Ok(new { version, database = "подключена", sellers, categories, products, variants, images });
});

using (var scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(scope.ServiceProvider);
    await ConsoleRoleSeeder.SeedAsync(scope.ServiceProvider);
    await DictionarySeeder.SeedAsync(scope.ServiceProvider);
    await ProblemCatalogSeeder.SeedAsync(scope.ServiceProvider);
    await InfoPageSeeder.SeedAsync(scope.ServiceProvider);
    await PilotSeeder.SeedAsync(scope.ServiceProvider);
    await CatalogDemoSeeder.SeedAsync(scope.ServiceProvider);
    await AdditionalCategorySeeder.SeedAsync(scope.ServiceProvider);
    await GlazovSolutionProblemsSeeder.SeedAsync(scope.ServiceProvider);
    await GlazovSolutionRequirementsSeeder.SeedAsync(scope.ServiceProvider);
    await DemoDiagnosticsSeeder.SeedAsync(scope.ServiceProvider);
    await MicroTaskSeeder.SeedAsync(scope.ServiceProvider);
    await EscrowSeeder.SeedAsync(scope.ServiceProvider);
    await PaymentReceiptSeeder.SeedAsync(scope.ServiceProvider);
    await InstallmentSeeder.SeedAsync(scope.ServiceProvider);
    await PilotVariantSeeder.SeedAsync(scope.ServiceProvider);
    await PilotReportSeeder.SeedAsync(scope.ServiceProvider);
    await ExecutorVerificationSeeder.SeedAsync(scope.ServiceProvider);
    await SolutionAuditSeeder.SeedAsync(scope.ServiceProvider);
    await GuaranteeFundSeeder.SeedAsync(scope.ServiceProvider);
    await ArbitratorSeeder.SeedAsync(scope.ServiceProvider);
    await RegistrySeeder.SeedAsync(scope.ServiceProvider);
    await FraudSeeder.SeedAsync(scope.ServiceProvider);
    await ModerationSeeder.SeedAsync(scope.ServiceProvider);
    await ProductRegistrySeeder.SeedAsync(scope.ServiceProvider);
    await AuctionSeeder.SeedAsync(scope.ServiceProvider);
    await RfpSeeder.SeedAsync(scope.ServiceProvider);
    await BlindMatchingSeeder.SeedAsync(scope.ServiceProvider);
    await DemoSlotSeeder.SeedAsync(scope.ServiceProvider);
    await TeamSeeder.SeedAsync(scope.ServiceProvider);
    await ComplianceSeeder.SeedAsync(scope.ServiceProvider);
    await OperatorSeeder.SeedAsync(scope.ServiceProvider);
    await ProSubscriptionSeeder.SeedAsync(scope.ServiceProvider);
    await MeetingTranscriptSeeder.SeedAsync(scope.ServiceProvider);
    await LearningSeeder.SeedAsync(scope.ServiceProvider);
    await CommunitySeeder.SeedAsync(scope.ServiceProvider);
    await MentorshipForumSeeder.SeedAsync(scope.ServiceProvider);
    await PartnersSeeder.SeedAsync(scope.ServiceProvider);
    await AnalyticsSeeder.SeedAsync(scope.ServiceProvider);
    await MarketingSeeder.SeedAsync(scope.ServiceProvider);
    await LandingDigestSeeder.SeedAsync(scope.ServiceProvider);
    await MessagingSeeder.SeedAsync(scope.ServiceProvider);
    await ChannelsSeeder.SeedAsync(scope.ServiceProvider);
    await IntegrationsSeeder.SeedAsync(scope.ServiceProvider);
    await MobileSeeder.SeedAsync(scope.ServiceProvider);
    await PilotDocumentSeeder.SeedAsync(scope.ServiceProvider);

    // Демо-данные площадки: сначала учётные записи, затем контент, который на них ссылается.
    // Оба сида идемпотентны; учётные записи пропускаются без заданного пароля.
    await DemoAccountsSeeder.SeedAsync(scope.ServiceProvider);
    await DemoContentSeeder.SeedAsync(scope.ServiceProvider);

    // Идемпотентно: после первого прогона непривязанных заказов не остаётся (индекс на
    // Orders.CustomerId делает повторную проверку на старте почти бесплатной), новый заказ
    // получает клиента сразу при оформлении — сюда попадает только исторический хвост.
    var customerDirectory = scope.ServiceProvider.GetRequiredService<ICustomerDirectory>();
    await customerDirectory.BackfillAsync(CancellationToken.None);

    // До запуска BackgroundJobWorker (стартует вместе с app.Run() ниже) — операция, застрявшая
    // в Running после неаккуратной остановки процесса, возвращается в Queued.
    await Ailot.Infrastructure.Jobs.BackgroundJobRecovery.RequeueStuckJobsAsync(scope.ServiceProvider, CancellationToken.None);
}

app.Run();
