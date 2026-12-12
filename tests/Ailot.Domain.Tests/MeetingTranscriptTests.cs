namespace Ailot.Domain.Tests;

public class MeetingTranscriptTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private const string DemoTranscript =
        "Обсудили задачу. Решили запустить пилот на одной линии. Договорились о KPI: время ответа не выше 30 минут. Нужно подготовить выгрузку обращений. Ответственный — Иван, срок до конца недели.";

    [Fact]
    public void Summarizer_ExtractsDecisionsAndSteps()
    {
        var summary = Ailot.Infrastructure.Catalog.MeetingSummarizer.Extract(DemoTranscript);

        Assert.True(summary.Decisions.Count >= 2);
        Assert.True(summary.Steps.Count >= 2);
        Assert.Contains("пилот", string.Join(' ', summary.Decisions), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("выгрузку", string.Join(' ', summary.Steps), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Решения:", summary.Text);
        Assert.Contains("Следующие шаги:", summary.Text);
    }

    [Fact]
    public void Summarizer_EmptyText_NoFindings()
    {
        var summary = Ailot.Infrastructure.Catalog.MeetingSummarizer.Extract(string.Empty);

        Assert.Empty(summary.Decisions);
        Assert.Empty(summary.Steps);
        Assert.Contains("не зафиксировано", summary.Text);
    }

    [Fact]
    public void Transcript_Constructor_StoresFields()
    {
        var transcript = new MeetingTranscript("Встреча", "Текст встречи", NowUtc);

        Assert.NotEqual(Guid.Empty, transcript.Id);
        Assert.Equal("Встреча", transcript.Title);
        Assert.Null(transcript.TaskDraftId);
        Assert.Empty(transcript.Summary);
    }

    [Fact]
    public void Transcript_EmptyTitle_Throws()
    {
        Assert.Throws<ArgumentException>(() => new MeetingTranscript(" ", "Текст", NowUtc));
    }

    [Fact]
    public void Transcript_SetSummary_Stores()
    {
        var transcript = new MeetingTranscript("Встреча", "Текст", NowUtc);

        transcript.SetSummary("Решения: запустить пилот.");

        Assert.Contains("запустить пилот", transcript.Summary);
    }

    [Fact]
    public void Transcript_LinkTask_StoresId()
    {
        var transcript = new MeetingTranscript("Встреча", "Текст", NowUtc);
        var draftId = Guid.NewGuid();

        transcript.LinkTask(draftId);

        Assert.Equal(draftId, transcript.TaskDraftId);
    }

    [Fact]
    public void Transcript_EmptyTaskDraft_Throws()
    {
        var transcript = new MeetingTranscript("Встреча", "Текст", NowUtc);

        Assert.Throws<ArgumentException>(() => transcript.LinkTask(Guid.Empty));
    }
}
