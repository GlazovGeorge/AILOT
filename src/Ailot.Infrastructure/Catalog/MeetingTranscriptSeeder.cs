using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo meeting transcript with the extracted summary. Idempotent: any transcript stops it.
/// </summary>
public static class MeetingTranscriptSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.MeetingTranscripts.AnyAsync(cancellationToken))
        {
            return;
        }

        var transcript = new MeetingTranscript(
            "Звонок с заказчиком: ИИ-ассистент для поддержки",
            "Обсудили с заказчиком задачу поддержки клиентов. Решили запустить пилот на одной линии обращений. Договорились о KPI: время ответа не выше 30 минут. Нужно подготовить выгрузку обращений за последний месяц. Ответственный — Иван, срок до конца недели. Необходимо согласовать доступ к CRM и телефонии.",
            DateTime.UtcNow.AddDays(-3));
        var summary = MeetingSummarizer.Extract(transcript.Transcript);
        transcript.SetSummary(summary.Text);
        db.MeetingTranscripts.Add(transcript);
        await db.SaveChangesAsync(cancellationToken);
    }
}
