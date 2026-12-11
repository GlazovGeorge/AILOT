namespace Market.Domain.Tests;

public class DictionaryTests
{
    [Fact]
    public void Constructor_ValidData_CreatesEmptyDictionary()
    {
        var dictionary = new Dictionary("characteristics", "Характеристики");

        Assert.Equal("characteristics", dictionary.Key);
        Assert.Equal("Характеристики", dictionary.Name);
        Assert.Empty(dictionary.Values);
    }

    [Theory]
    [InlineData("", "Название")]
    [InlineData(" ", "Название")]
    public void Constructor_EmptyKey_Throws(string key, string name)
    {
        Assert.Throws<ArgumentException>(() => new Dictionary(key, name));
    }

    [Theory]
    [InlineData("key", "")]
    [InlineData("key", " ")]
    public void Constructor_EmptyName_Throws(string key, string name)
    {
        Assert.Throws<ArgumentException>(() => new Dictionary(key, name));
    }

    [Fact]
    public void AddValue_ValidData_AppendsWithNextOrder()
    {
        var dictionary = new Dictionary("characteristics", "Характеристики");

        var first = dictionary.AddValue("Цвет");
        var second = dictionary.AddValue("Материал");

        Assert.Equal(0, first.Order);
        Assert.Equal(1, second.Order);
        Assert.True(first.IsActive);
        Assert.Contains(first, dictionary.Values);
        Assert.Contains(second, dictionary.Values);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void AddValue_EmptyValue_Throws(string value)
    {
        var dictionary = new Dictionary("characteristics", "Характеристики");

        Assert.Throws<ArgumentException>(() => dictionary.AddValue(value));
    }

    [Fact]
    public void MoveValueUp_SecondValue_SwapsOrderWithFirst()
    {
        var dictionary = new Dictionary("characteristics", "Характеристики");
        var first = dictionary.AddValue("Цвет");
        var second = dictionary.AddValue("Материал");

        dictionary.MoveValueUp(second);

        Assert.Equal(0, second.Order);
        Assert.Equal(1, first.Order);
    }

    [Fact]
    public void MoveValueUp_FirstValue_Throws()
    {
        var dictionary = new Dictionary("characteristics", "Характеристики");
        var first = dictionary.AddValue("Цвет");
        dictionary.AddValue("Материал");

        Assert.Throws<InvalidOperationException>(() => dictionary.MoveValueUp(first));
    }

    [Fact]
    public void MoveValueDown_LastValue_Throws()
    {
        var dictionary = new Dictionary("characteristics", "Характеристики");
        dictionary.AddValue("Цвет");
        var second = dictionary.AddValue("Материал");

        Assert.Throws<InvalidOperationException>(() => dictionary.MoveValueDown(second));
    }

    [Fact]
    public void Rename_ValidValue_UpdatesValue()
    {
        var dictionary = new Dictionary("characteristics", "Характеристики");
        var value = dictionary.AddValue("Цвет");

        value.Rename("Оттенок");

        Assert.Equal("Оттенок", value.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Rename_EmptyValue_Throws(string newValue)
    {
        var dictionary = new Dictionary("characteristics", "Характеристики");
        var value = dictionary.AddValue("Цвет");

        Assert.Throws<ArgumentException>(() => value.Rename(newValue));
    }

    [Fact]
    public void Activate_Deactivate_ToggleIsActive()
    {
        var dictionary = new Dictionary("characteristics", "Характеристики");
        var value = dictionary.AddValue("Цвет");

        value.Deactivate();
        Assert.False(value.IsActive);

        value.Activate();
        Assert.True(value.IsActive);
    }
}
