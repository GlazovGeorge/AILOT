using System.Text;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Industry digest: the subscription with the unsubscribe in the cabinet and the issue composed from the
/// new solutions, the confirmed cases and the guides of the industry.
/// </summary>
public sealed class DigestModel(AilotDbContext db) : PageModel
{
    /// <summary>Subscribers of the digest.</summary>
    public IReadOnlyList<DigestSubscriber> Subscribers { get; private set; } = [];

    /// <summary>Issues of the digest.</summary>
    public IReadOnlyList<DigestIssue> Issues { get; private set; } = [];

    /// <summary>Industries available for the digest.</summary>
    public IReadOnlyList<string> Industries { get; private set; } = [];

    /// <summary>Email of a new subscriber.</summary>
    [BindProperty]
    public string SubEmail { get; set; } = string.Empty;

    /// <summary>Industry of a new subscriber.</summary>
    [BindProperty]
    public string SubIndustry { get; set; } = string.Empty;

    /// <summary>Industry of a new issue.</summary>
    [BindProperty]
    public string IssueIndustry { get; set; } = string.Empty;

    /// <summary>Message of the screen.</summary>
    public string? Message { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Subscribes the reader to the industry digest.</summary>
    public async Task<IActionResult> OnPostSubscribeAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(SubIndustry))
        {
            SubIndustry = "Универсальные задачи";
        }

        try
        {
            var exists = await db.DigestSubscribers.AnyAsync(
                subscriber => subscriber.Email == SubEmail.Trim() && subscriber.Industry == SubIndustry.Trim(),
                cancellationToken);
            if (exists)
            {
                Error = "Этот адрес уже подписан на дайджест отрасли.";
            }
            else
            {
                db.DigestSubscribers.Add(new DigestSubscriber(SubEmail, SubIndustry, DateTime.UtcNow));
                await db.SaveChangesAsync(cancellationToken);
                Message = "Подписка оформлена: дайджест отрасли будет приходить на этот адрес (демо).";
            }
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    /// <summary>Unsubscribes the reader.</summary>
    public async Task<IActionResult> OnPostUnsubscribeAsync(Guid subscriberId, CancellationToken cancellationToken)
    {
        var subscriber = await db.DigestSubscribers.FirstOrDefaultAsync(item => item.Id == subscriberId, cancellationToken);
        if (subscriber is not null && subscriber.IsActive)
        {
            subscriber.Unsubscribe(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
            Message = "Отписка выполнена: адрес больше не получает дайджест.";
        }

        return RedirectToPage("/Test/Digest");
    }

    /// <summary>Restores the subscription of the reader.</summary>
    public async Task<IActionResult> OnPostResubscribeAsync(Guid subscriberId, CancellationToken cancellationToken)
    {
        var subscriber = await db.DigestSubscribers.FirstOrDefaultAsync(item => item.Id == subscriberId, cancellationToken);
        if (subscriber is not null && !subscriber.IsActive)
        {
            subscriber.Resubscribe(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Digest");
    }

    /// <summary>Composes the digest from the new solutions and cases of the industry.</summary>
    public async Task<IActionResult> OnPostComposeAsync(CancellationToken cancellationToken)
    {
        var industry = string.IsNullOrWhiteSpace(IssueIndustry) ? "все отрасли" : IssueIndustry.Trim();
        var productsQuery = db.Products.Where(product => product.IsActive);
        if (industry != "все отрасли")
        {
            productsQuery = productsQuery.Where(product => product.Industry == industry);
        }

        var products = await productsQuery
            .OrderByDescending(product => product.Id)
            .Take(3)
            .Select(product => product.Name)
            .ToListAsync(cancellationToken);
        var cases = await db.ConfirmedCases
            .OrderByDescending(item => item.CreatedAtUtc)
            .Take(2)
            .ToListAsync(cancellationToken);
        var guide = await db.Guides
            .OrderByDescending(item => item.CreatedAtUtc)
            .Select(item => item.Title)
            .FirstOrDefaultAsync(cancellationToken);
        var query = db.DigestSubscribers.Where(subscriber => subscriber.IsActive);
        if (industry != "все отрасли")
        {
            query = query.Where(subscriber => subscriber.Industry == industry);
        }

        var recipients = await query.CountAsync(cancellationToken);
        var builder = new StringBuilder();
        builder.AppendLine($"Новые решения ({industry}): {string.Join(", ", products)}.");
        if (cases.Count > 0)
        {
            builder.AppendLine($"Подтверждённые кейсы: {string.Join("; ", cases.Select(item => $"{item.Title} — {item.Result}"))}.");
        }

        if (!string.IsNullOrWhiteSpace(guide))
        {
            builder.AppendLine($"Гайд недели: {guide}.");
        }

        builder.Append("Подписаться или отписаться можно в кабинете заказчика.");
        var title = $"Дайджест: {industry}";
        db.DigestIssues.Add(new DigestIssue(title, industry, builder.ToString(), recipients, DateTime.UtcNow));
        await db.SaveChangesAsync(cancellationToken);
        Message = recipients == 0
            ? "Дайджест собран, но активных подписчиков нет."
            : $"Дайджест собран и отправлен {recipients} подписчикам (демо).";
        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Subscribers = await db.DigestSubscribers
            .OrderByDescending(subscriber => subscriber.IsActive)
            .ThenBy(subscriber => subscriber.Email)
            .ToListAsync(cancellationToken);
        Issues = await db.DigestIssues
            .OrderByDescending(issue => issue.CreatedAtUtc)
            .Take(10)
            .ToListAsync(cancellationToken);
        var productIndustries = await db.Products
            .Where(product => product.IsActive && product.Industry != string.Empty)
            .Select(product => product.Industry)
            .Distinct()
            .ToListAsync(cancellationToken);
        var subscriberIndustries = await db.DigestSubscribers
            .Select(subscriber => subscriber.Industry)
            .Distinct()
            .ToListAsync(cancellationToken);
        Industries = productIndustries
            .Concat(subscriberIndustries)
            .Distinct()
            .OrderBy(value => value)
            .ToList();
    }
}
