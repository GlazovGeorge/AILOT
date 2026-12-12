namespace Ailot.Domain.Tests;

public class RegistryRecordTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    private static RegistryRecord Create(
        RegistrySubjectKind kind = RegistrySubjectKind.Executor,
        string name = "ООО «Сигма»",
        string reason = "Срыв сроков пилотов",
        int months = 6) =>
        new(kind, name, reason, months, NowUtc);

    [Fact]
    public void Constructor_ActiveRecordWithRemovalDate()
    {
        var record = Create();

        Assert.NotEqual(Guid.Empty, record.Id);
        Assert.Equal(RegistryRecordStatus.Active, record.Status);
        Assert.Equal(NowUtc.AddMonths(6), record.RemovalEligibleAtUtc);
        Assert.Null(record.Response);
        Assert.False(record.CanBeRemoved(NowUtc));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(61)]
    public void Constructor_BadRemovalTerm_Throws(int months)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(months: months));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_EmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => Create(name: name));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_EmptyReason_Throws(string reason)
    {
        Assert.Throws<ArgumentException>(() => Create(reason: reason));
    }

    [Fact]
    public void Respond_PublishesAnswer()
    {
        var record = Create();

        record.Respond("Претензия необоснованна", NowUtc.AddDays(1));

        Assert.Equal("Претензия необоснованна", record.Response);
        Assert.Equal(NowUtc.AddDays(1), record.RespondedAtUtc);
    }

    [Fact]
    public void Respond_Twice_Throws()
    {
        var record = Create();
        record.Respond("Первый ответ", NowUtc);

        Assert.Throws<InvalidOperationException>(() => record.Respond("Второй ответ", NowUtc));
    }

    [Fact]
    public void Respond_RemovedRecord_Throws()
    {
        var record = Create();
        record.Remove("Снята", NowUtc);

        Assert.Throws<InvalidOperationException>(() => record.Respond("Ответ", NowUtc));
    }

    [Fact]
    public void Remove_AfterTerm_SetsRemovedState()
    {
        var record = Create();

        Assert.False(record.CanBeRemoved(NowUtc.AddMonths(5)));
        Assert.True(record.CanBeRemoved(NowUtc.AddMonths(6)));

        record.Remove("Нарушения исправлены", NowUtc.AddMonths(6));

        Assert.Equal(RegistryRecordStatus.Removed, record.Status);
        Assert.Equal("Нарушения исправлены", record.RemovalReason);
        Assert.Equal(NowUtc.AddMonths(6), record.RemovedAtUtc);
    }

    [Fact]
    public void Remove_Twice_Throws()
    {
        var record = Create();
        record.Remove("Снята", NowUtc);

        Assert.Throws<InvalidOperationException>(() => record.Remove("Ещё раз", NowUtc));
    }

    [Fact]
    public void SubjectLabel_Labels()
    {
        Assert.Equal("исполнитель", RegistryRecord.SubjectLabel(RegistrySubjectKind.Executor));
        Assert.Equal("заказчик", RegistryRecord.SubjectLabel(RegistrySubjectKind.Customer));
        Assert.Equal("пользователь", RegistryRecord.SubjectLabel(RegistrySubjectKind.User));
    }
}
