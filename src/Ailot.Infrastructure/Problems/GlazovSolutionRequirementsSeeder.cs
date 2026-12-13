using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Problems;

/// <summary>
/// Fills the demo solutions of the "Glazov AI" seller with example requirements and recommendations
/// (the CRM the customer must have, the call-center size the solution fits). Idempotent: any
/// existing row of the seller stops the seeding, the executor's own input is never overwritten.
/// </summary>
public static class GlazovSolutionRequirementsSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();

        var sellers = await db.Sellers.AsNoTracking().ToListAsync(cancellationToken);
        var glazov = sellers.FirstOrDefault(seller => seller.Slug.Value == "glazov-ai");
        if (glazov is null)
        {
            return;
        }

        var products = await db.Products
            .Where(product => product.SellerId == glazov.Id)
            .ToListAsync(cancellationToken);
        if (products.Count == 0 ||
            await db.SolutionRequirements.AnyAsync(
                row => products.Select(item => item.Id).Contains(row.ProductId), cancellationToken))
        {
            return;
        }

        var rows = new List<SolutionRequirement>();
        void Add(string slug, SolutionRequirementKind kind, string text)
        {
            var product = products.FirstOrDefault(item => item.Slug.Value == slug);
            if (product is not null)
            {
                rows.Add(new SolutionRequirement(product, kind, text, rows.Count));
            }
        }

        Add("estimator", SolutionRequirementKind.Requirement,
            "Нужна утверждённая методика расчёта смет в организации.");
        Add("estimator", SolutionRequirementKind.Recommendation,
            "Рекомендовано для подрядных организаций от 20 смет в месяц.");

        Add("optima", SolutionRequirementKind.Requirement,
            "Нужна CRM Битрикс24 или amoCRM для интеграции заявок.");
        Add("optima", SolutionRequirementKind.Recommendation,
            "Рекомендовано для отделов продаж от 5 менеджеров.");

        Add("assistant", SolutionRequirementKind.Requirement,
            "Нужна CRM Битрикс24.");
        Add("assistant", SolutionRequirementKind.Recommendation,
            "Рекомендовано для колл-центров более 10 операторов.");

        Add("eos", SolutionRequirementKind.Requirement,
            "Нужен доступ к учётным системам по API.");
        Add("eos", SolutionRequirementKind.Recommendation,
            "Рекомендовано для компаний от 100 сотрудников.");

        Add("chatanalyzer", SolutionRequirementKind.Requirement,
            "Нужны логи переписок из мессенджеров или CRM.");
        Add("chatanalyzer", SolutionRequirementKind.Recommendation,
            "Рекомендовано для команд поддержки от 10 операторов.");

        Add("profotbor", SolutionRequirementKind.Recommendation,
            "Рекомендовано для найма от 20 вакансий в год.");

        Add("ilira", SolutionRequirementKind.Recommendation,
            "Рекомендовано для компаний с онбордингом от 10 новичков в год.");

        Add("merilo", SolutionRequirementKind.Requirement,
            "Нужны выгрузки учётных систем для контроля показателей.");

        db.SolutionRequirements.AddRange(rows);
        await db.SaveChangesAsync(cancellationToken);
    }
}
