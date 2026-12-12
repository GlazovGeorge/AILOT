using Ailot.Infrastructure.Catalog;

namespace Ailot.Infrastructure.Tests.Catalog;

public class SyntheticDatasetsTests
{
    [Fact]
    public void ToCsv_HasHeaderAndRequestedRows()
    {
        var dataset = SyntheticDatasets.Find("support-tickets");

        Assert.NotNull(dataset);
        var csv = SyntheticDatasets.ToCsv(dataset!, 7);
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.TrimEnd('\r'))
            .ToArray();

        Assert.Equal(8, lines.Length);
        Assert.Equal("id;дата;канал;тема;время_ответа_мин;решено", lines[0]);
        Assert.StartsWith("T-0001;", lines[1]);
    }

    [Fact]
    public void ToCsv_IsDeterministic()
    {
        var dataset = SyntheticDatasets.Find("crm-leads")!;

        Assert.Equal(SyntheticDatasets.ToCsv(dataset, 5), SyntheticDatasets.ToCsv(dataset, 5));
    }

    [Fact]
    public void Find_UnknownCode_ReturnsNull()
    {
        Assert.Null(SyntheticDatasets.Find("unknown"));
        Assert.Null(SyntheticDatasets.Find(null));
    }
}
