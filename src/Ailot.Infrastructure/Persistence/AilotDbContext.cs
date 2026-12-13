using Ailot.Domain;
using Ailot.Infrastructure.ConsoleAdmin;
using Ailot.Infrastructure.Identity;
using Ailot.Infrastructure.Jobs;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Persistence;

/// <summary>Контекст базы данных ядра каталога и учётных записей (ASP.NET Core Identity).</summary>
public sealed class AilotDbContext(DbContextOptions<AilotDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    /// <summary>Продавцы.</summary>
    public DbSet<Seller> Sellers => Set<Seller>();

    /// <summary>Категории.</summary>
    public DbSet<Category> Categories => Set<Category>();

    /// <summary>Товары.</summary>
    public DbSet<Product> Products => Set<Product>();

    /// <summary>Области бизнес-проблем справочника.</summary>
    public DbSet<ProblemArea> ProblemAreas => Set<ProblemArea>();

    /// <summary>Канонические проблемы справочника.</summary>
    public DbSet<ProblemType> ProblemTypes => Set<ProblemType>();

    /// <summary>Связи «товар → проблема → показатели».</summary>
    public DbSet<SolutionProblem> SolutionProblems => Set<SolutionProblem>();

    /// <summary>Требования и рекомендации решений.</summary>
    public DbSet<SolutionRequirement> SolutionRequirements => Set<SolutionRequirement>();

    /// <summary>Отчёты ИИ-аналитика для покупателей.</summary>
    public DbSet<BuyerAnalystReport> BuyerAnalystReports => Set<BuyerAnalystReport>();

    /// <summary>Отчёты ассистента отдела.</summary>
    public DbSet<DepartmentReport> DepartmentReports => Set<DepartmentReport>();

    /// <summary>Варианты товаров.</summary>
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();

    /// <summary>Фотографии товаров.</summary>
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();

    /// <summary>Документы товаров (инструкция, паспорт, сертификат).</summary>
    public DbSet<ProductDocument> ProductDocuments => Set<ProductDocument>();

    /// <summary>Заказы.</summary>
    public DbSet<Order> Orders => Set<Order>();

    /// <summary>Строки заказов.</summary>
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    /// <summary>История смены статусов заказов.</summary>
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();

    /// <summary>Клиенты платформы.</summary>
    public DbSet<Customer> Customers => Set<Customer>();

    /// <summary>Юрлица клиентов.</summary>
    public DbSet<CustomerCompany> CustomerCompanies => Set<CustomerCompany>();

    /// <summary>Информационные страницы.</summary>
    public DbSet<InfoPage> InfoPages => Set<InfoPage>();

    /// <summary>Роли команды консоли.</summary>
    public DbSet<ConsoleRole> ConsoleRoles => Set<ConsoleRole>();

    /// <summary>Права, выданные ролям консоли.</summary>
    public DbSet<ConsoleRolePermission> ConsoleRolePermissions => Set<ConsoleRolePermission>();

    /// <summary>Назначения ролей консоли учётным записям.</summary>
    public DbSet<ConsoleRoleAssignment> ConsoleRoleAssignments => Set<ConsoleRoleAssignment>();

    /// <summary>Журнал действий консоли и кабинета.</summary>
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    /// <summary>Настройки платформы.</summary>
    public DbSet<Setting> Settings => Set<Setting>();

    /// <summary>Отзывы о товарах.</summary>
    public DbSet<Review> Reviews => Set<Review>();

    /// <summary>Вопросы покупателей о товаре и ответы продавца.</summary>
    public DbSet<ProductQuestion> ProductQuestions => Set<ProductQuestion>();

    /// <summary>Словари значений, которыми распоряжается владелец площадки.</summary>
    public DbSet<Dictionary> Dictionaries => Set<Dictionary>();

    /// <summary>Значения словарей.</summary>
    public DbSet<DictionaryValue> DictionaryValues => Set<DictionaryValue>();

    /// <summary>Параметры (характеристики) товаров.</summary>
    public DbSet<ProductParameter> ProductParameters => Set<ProductParameter>();

    /// <summary>Баннеры главной страницы.</summary>
    public DbSet<Banner> Banners => Set<Banner>();

    /// <summary>Подборки товаров.</summary>
    public DbSet<Collection> Collections => Set<Collection>();

    public DbSet<ReferralProgram> ReferralPrograms => Set<ReferralProgram>();

    public DbSet<ReferralVisit> ReferralVisits => Set<ReferralVisit>();

    /// <summary>Товары подборок.</summary>
    public DbSet<CollectionProduct> CollectionProducts => Set<CollectionProduct>();

    /// <summary>Акции продавцов.</summary>
    public DbSet<Promotion> Promotions => Set<Promotion>();

    /// <summary>Товары акций.</summary>
    public DbSet<PromotionProduct> PromotionProducts => Set<PromotionProduct>();

    /// <summary>Очередь фоновых операций.</summary>
    public DbSet<BackgroundJob> BackgroundJobs => Set<BackgroundJob>();

    /// <summary>SEO-поля служебных маршрутов витрины.</summary>
    public DbSet<SeoRoute> SeoRoutes => Set<SeoRoute>();

    /// <summary>Промокоды продавцов.</summary>
    public DbSet<PromoCode> PromoCodes => Set<PromoCode>();

    /// <summary>Публичные анализы компаний: кандидаты, подтверждение и результат разбора.</summary>
    public DbSet<CompanyAnalysis> CompanyAnalyses => Set<CompanyAnalysis>();

    /// <summary>Микропилоты исполнителей.</summary>
    public DbSet<Pilot> Pilots => Set<Pilot>();

    /// <summary>Подтверждённые кейсы исполнителей.</summary>
    public DbSet<ConfirmedCase> ConfirmedCases => Set<ConfirmedCase>();

    /// <summary>Черновики задач из отмеченных проблем разбора.</summary>
    public DbSet<TaskDraft> TaskDrafts => Set<TaskDraft>();

    /// <summary>Контакты, оставленные за результат лид-магнита.</summary>
    public DbSet<Lead> Leads => Set<Lead>();

    /// <summary>Микрозадачи начинающих с приёмкой наставника.</summary>
    public DbSet<MicroTask> MicroTasks => Set<MicroTask>();

    /// <summary>Эскроу: деньги пилота, удержанные платформой.</summary>
    public DbSet<Escrow> Escrows => Set<Escrow>();

    /// <summary>Milestones of escrows: separate parts of the held money.</summary>
    public DbSet<EscrowMilestone> EscrowMilestones => Set<EscrowMilestone>();

    /// <summary>Documents of pilot deals: invoices, acts, contracts and NDAs.</summary>
    public DbSet<PilotDocument> PilotDocuments => Set<PilotDocument>();

    /// <summary>Cash receipts of received pilot payments.</summary>
    public DbSet<PaymentReceipt> PaymentReceipts => Set<PaymentReceipt>();

    /// <summary>Partner installment plans of pilots.</summary>
    public DbSet<InstallmentPlan> InstallmentPlans => Set<InstallmentPlan>();

    /// <summary>Payments of installment plans.</summary>
    public DbSet<InstallmentPayment> InstallmentPayments => Set<InstallmentPayment>();

    /// <summary>Variants (groups) of A/B pilots.</summary>
    public DbSet<PilotVariant> PilotVariants => Set<PilotVariant>();

    /// <summary>Published post-pilot reports.</summary>
    public DbSet<PilotReport> PilotReports => Set<PilotReport>();

    /// <summary>Verification of executors: legal form, requisites and the account owner.</summary>
    public DbSet<ExecutorVerification> ExecutorVerifications => Set<ExecutorVerification>();

    /// <summary>Paid express audits of solutions.</summary>
    public DbSet<SolutionAudit> SolutionAudits => Set<SolutionAudit>();

    /// <summary>Guarantee fund of the platform.</summary>
    public DbSet<GuaranteeFund> GuaranteeFunds => Set<GuaranteeFund>();

    /// <summary>Operations of the guarantee fund.</summary>
    public DbSet<GuaranteeFundOperation> GuaranteeFundOperations => Set<GuaranteeFundOperation>();

    /// <summary>Pool of independent arbitrators.</summary>
    public DbSet<Arbitrator> Arbitrators => Set<Arbitrator>();

    /// <summary>Disputes assigned to arbitrators.</summary>
    public DbSet<DisputeArbitration> DisputeArbitrations => Set<DisputeArbitration>();

    /// <summary>Public registry of bad actors.</summary>
    public DbSet<RegistryRecord> RegistryRecords => Set<RegistryRecord>();

    /// <summary>Fraud signals of the platform.</summary>
    public DbSet<FraudSignal> FraudSignals => Set<FraudSignal>();

    /// <summary>Queue of the content moderation.</summary>
    public DbSet<ModerationItem> ModerationItems => Set<ModerationItem>();

    /// <summary>Reverse auctions of tasks.</summary>
    public DbSet<ReverseAuction> ReverseAuctions => Set<ReverseAuction>();

    /// <summary>Bids of the reverse auctions.</summary>
    public DbSet<AuctionBid> AuctionBids => Set<AuctionBid>();

    /// <summary>RFP requests of the customers.</summary>
    public DbSet<RfpRequest> RfpRequests => Set<RfpRequest>();

    /// <summary>Invitations of the RFP requests.</summary>
    public DbSet<RfpInvite> RfpInvites => Set<RfpInvite>();

    /// <summary>Commercial proposals of the RFP requests.</summary>
    public DbSet<RfpProposal> RfpProposals => Set<RfpProposal>();

    /// <summary>Candidates of the blind matching.</summary>
    public DbSet<BlindCandidate> BlindCandidates => Set<BlindCandidate>();

    /// <summary>Bookable slots of the executor calendars.</summary>
    public DbSet<DemoSlot> DemoSlots => Set<DemoSlot>();

    /// <summary>Assembled teams for the tasks.</summary>
    public DbSet<TeamAssembly> TeamAssemblies => Set<TeamAssembly>();

    /// <summary>Members of the assembled teams.</summary>
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();

    /// <summary>Library of compliance requirements.</summary>
    public DbSet<ComplianceRequirement> ComplianceRequirements => Set<ComplianceRequirement>();

    /// <summary>Compliance status of the solutions.</summary>
    public DbSet<ProductCompliance> ProductCompliances => Set<ProductCompliance>();

    /// <summary>Regional operators of the platform.</summary>
    public DbSet<RegionalOperator> RegionalOperators => Set<RegionalOperator>();

    /// <summary>Deals of the operator funnels.</summary>
    public DbSet<OperatorDeal> OperatorDeals => Set<OperatorDeal>();

    /// <summary>Pro subscriptions of the executors.</summary>
    public DbSet<ProSubscription> ProSubscriptions => Set<ProSubscription>();

    /// <summary>Meeting transcripts with the summaries.</summary>
    public DbSet<MeetingTranscript> MeetingTranscripts => Set<MeetingTranscript>();

    /// <summary>Micro-courses of the learning library.</summary>
    public DbSet<LearningCourse> LearningCourses => Set<LearningCourse>();

    /// <summary>Enrollments of the learners in the courses.</summary>
    public DbSet<CourseEnrollment> CourseEnrollments => Set<CourseEnrollment>();

    /// <summary>Trainer tasks of the sandbox.</summary>
    public DbSet<SandboxTask> SandboxTasks => Set<SandboxTask>();

    /// <summary>Attempts of the learners in the sandbox tasks.</summary>
    public DbSet<SandboxAttempt> SandboxAttempts => Set<SandboxAttempt>();

    /// <summary>Library of guides and templates.</summary>
    public DbSet<GuideItem> Guides => Set<GuideItem>();

    /// <summary>Webinars and demo days of the platform.</summary>
    public DbSet<Webinar> Webinars => Set<Webinar>();

    /// <summary>Registrations for the webinars.</summary>
    public DbSet<WebinarRegistration> WebinarRegistrations => Set<WebinarRegistration>();

    /// <summary>Mentors of the marketplace.</summary>
    public DbSet<Mentor> Mentors => Set<Mentor>();

    /// <summary>Bookings of the mentor consultations.</summary>
    public DbSet<MentorBooking> MentorBookings => Set<MentorBooking>();

    /// <summary>Questions of the industry forum.</summary>
    public DbSet<ForumQuestion> ForumQuestions => Set<ForumQuestion>();

    /// <summary>Answers of the forum questions.</summary>
    public DbSet<ForumAnswer> ForumAnswers => Set<ForumAnswer>();

    /// <summary>Integration partners with the rating and the responsibility zone.</summary>
    public DbSet<Integrator> Integrators => Set<Integrator>();

    /// <summary>Links of the integrators to the solution cards.</summary>
    public DbSet<IntegratorProduct> IntegratorProducts => Set<IntegratorProduct>();

    /// <summary>Partner consultants with the referral codes.</summary>
    public DbSet<PartnerConsultant> PartnerConsultants => Set<PartnerConsultant>();

    /// <summary>Visits by the partner referral links.</summary>
    public DbSet<PartnerClick> PartnerClicks => Set<PartnerClick>();

    /// <summary>Deals brought by the partners.</summary>
    public DbSet<PartnerDeal> PartnerDeals => Set<PartnerDeal>();

    /// <summary>Visits of the landing pages with the UTM parameters.</summary>
    public DbSet<AttributionVisit> AttributionVisits => Set<AttributionVisit>();

    /// <summary>Deals attributed to the visits.</summary>
    public DbSet<AttributionDeal> AttributionDeals => Set<AttributionDeal>();

    /// <summary>A/B experiments of the landings and the messages.</summary>
    public DbSet<AbExperiment> AbExperiments => Set<AbExperiment>();

    /// <summary>Events of the A/B experiments.</summary>
    public DbSet<AbEvent> AbEvents => Set<AbEvent>();

    /// <summary>Subscribers of the industry digest.</summary>
    public DbSet<DigestSubscriber> DigestSubscribers => Set<DigestSubscriber>();

    /// <summary>Issues of the industry digest.</summary>
    public DbSet<DigestIssue> DigestIssues => Set<DigestIssue>();

    /// <summary>Chat threads of the deals.</summary>
    public DbSet<ChatThread> ChatThreads => Set<ChatThread>();

    /// <summary>Messages of the chat threads.</summary>
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    /// <summary>Requests of the operator inbox.</summary>
    public DbSet<InboxItem> InboxItems => Set<InboxItem>();

    /// <summary>Replies of the operator inbox.</summary>
    public DbSet<InboxReply> InboxReplies => Set<InboxReply>();

    /// <summary>Video meetings of the deals.</summary>
    public DbSet<VideoMeeting> VideoMeetings => Set<VideoMeeting>();

    /// <summary>Subscribers of the Telegram bot.</summary>
    public DbSet<BotSubscriber> BotSubscribers => Set<BotSubscriber>();

    /// <summary>Messages of the bot dialog.</summary>
    public DbSet<BotMessage> BotMessages => Set<BotMessage>();

    /// <summary>API clients of the executors.</summary>
    public DbSet<ApiClient> ApiClients => Set<ApiClient>();

    /// <summary>Webhook subscriptions of the API clients.</summary>
    public DbSet<WebhookSubscription> WebhookSubscriptions => Set<WebhookSubscription>();

    /// <summary>Deliveries of the webhook events.</summary>
    public DbSet<WebhookDelivery> WebhookDeliveries => Set<WebhookDelivery>();

    /// <summary>CRM connections of the platform.</summary>
    public DbSet<CrmConnection> CrmConnections => Set<CrmConnection>();

    /// <summary>Synchronization logs of the CRM connections.</summary>
    public DbSet<CrmSyncLog> CrmSyncLogs => Set<CrmSyncLog>();

    /// <summary>Push subscriptions of the installed PWA.</summary>
    public DbSet<PwaPushSubscription> PwaPushSubscriptions => Set<PwaPushSubscription>();

    /// <summary>Push messages of the PWA.</summary>
    public DbSet<PwaPushMessage> PwaPushMessages => Set<PwaPushMessage>();

    /// <summary>Подписки исполнителей на новые задачи.</summary>
    public DbSet<Subscription> Subscriptions => Set<Subscription>();

    /// <inheritdoc/>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AilotDbContext).Assembly);

        // Номер заказа («ЗК-1000») форматируется из значения этой последовательности —
        // выдаётся внутри той же транзакции, что и сам заказ.
        modelBuilder.HasSequence<long>("order_number_seq").StartsAt(1000).IncrementsBy(1);
    }
}
