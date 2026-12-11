namespace Market.Domain.Tests;

public class SeoFieldsTests
{
    [Fact]
    public void Parse_Nulls_ReturnsEmpty()
    {
        Assert.Equal(SeoFields.Empty, SeoFields.Parse(null, null, null));
    }

    // Поля уходят в <head> и заголовок как текст — теги вырезаются, а не экранируются.
    [Fact]
    public void Parse_Html_StripsTagsAndCollapsesWhitespace()
    {
        var seo = SeoFields.Parse("  Купить <b>подшипник</b>   608  ", "<script>x</script>H1", "Текст <br/> описания");

        Assert.Equal("Купить подшипник 608", seo.Title);
        Assert.Equal("x H1", seo.H1);
        Assert.Equal("Текст описания", seo.Description);
    }

    [Fact]
    public void Parse_TitleOverLimit_Throws()
    {
        var title = new string('а', SeoFields.MaxTitleLength + 1);

        var ex = Assert.Throws<ArgumentException>(() => SeoFields.Parse(title, null, null));
        Assert.Contains("Title", ex.Message);
    }

    [Fact]
    public void Parse_DescriptionAtLimit_Accepted()
    {
        var description = new string('б', SeoFields.MaxDescriptionLength);

        Assert.Equal(description, SeoFields.Parse(null, null, description).Description);
    }

    // Длина считается после вырезания тегов: разметка не должна ни помогать, ни мешать пределу.
    [Fact]
    public void Parse_TagsDoNotCountTowardsLimit()
    {
        var h1 = "<b>" + new string('в', SeoFields.MaxH1Length) + "</b>";

        Assert.Equal(SeoFields.MaxH1Length, SeoFields.Parse(null, h1, null).H1.Length);
    }
}
