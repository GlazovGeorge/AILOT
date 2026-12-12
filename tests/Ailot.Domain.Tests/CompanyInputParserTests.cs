namespace Ailot.Domain.Tests;

public class CompanyInputParserTests
{
    [Theory]
    [InlineData("romashka.ru", CompanyInputKind.Site)]
    [InlineData("https://romashka.ru/about", CompanyInputKind.Site)]
    [InlineData("  AILOT.RU  ", CompanyInputKind.Site)]
    [InlineData("ООО «Ромашка»", CompanyInputKind.Name)]
    [InlineData("Ромашка", CompanyInputKind.Name)]
    [InlineData("2312000000", CompanyInputKind.Inn)]
    [InlineData("231 200 0000", CompanyInputKind.Inn)]
    [InlineData("231-200-0000", CompanyInputKind.Inn)]
    [InlineData("123456789012", CompanyInputKind.Inn)]
    [InlineData("123456789", CompanyInputKind.Name)]
    [InlineData("2312000a00", CompanyInputKind.Name)]
    public void Parse_RecognizesInputKind(string raw, CompanyInputKind expected)
    {
        var input = CompanyInputParser.Parse(raw);

        Assert.Equal(expected, input.Kind);
    }

    [Theory]
    [InlineData("  romashka.ru  ", "romashka.ru")]
    [InlineData("ООО «Ромашка»", "ООО «Ромашка»")]
    [InlineData("231 200 0000", "2312000000")]
    [InlineData("231-200-0000", "2312000000")]
    public void Parse_ReturnsTrimmedOrNormalizedText(string raw, string expected)
    {
        var input = CompanyInputParser.Parse(raw);

        Assert.Equal(expected, input.Text);
    }

    [Fact]
    public void Parse_MaxLengthInput_IsAccepted()
    {
        var raw = new string('a', CompanyInputParser.MaxInputLength);

        var input = CompanyInputParser.Parse(raw);

        Assert.Equal(CompanyInputKind.Name, input.Kind);
        Assert.Equal(raw, input.Text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_EmptyInput_Throws(string? raw)
    {
        Assert.Throws<ArgumentException>(() => CompanyInputParser.Parse(raw));
    }

    [Fact]
    public void Parse_TooLongInput_Throws()
    {
        var raw = new string('a', CompanyInputParser.MaxInputLength + 1);

        Assert.Throws<ArgumentException>(() => CompanyInputParser.Parse(raw));
    }

    [Theory]
    [InlineData(".")]
    [InlineData("..")]
    public void Parse_DotsOnly_IsName(string raw)
    {
        var input = CompanyInputParser.Parse(raw);

        Assert.Equal(CompanyInputKind.Name, input.Kind);
    }
}
