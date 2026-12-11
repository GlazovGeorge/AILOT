using ImageMagick;
using Market.Infrastructure.Catalog;

namespace Market.Infrastructure.Tests.Catalog;

/// <summary>Перекраска синего в зелёный — правило проверяется числами оттенков, не глазами.</summary>
public class HueRecolorTests
{
    [Theory]
    [InlineData(240, 120, 135)]   // чистый синий → зелёный
    [InlineData(200, 95, 115)]    // голубой → жёлто-зелёный
    [InlineData(0, 0, 0)]         // красный не трогаем
    [InlineData(120, 120, 120)]   // зелёный остаётся зелёным
    [InlineData(300, 300, 300)]   // пурпурный вне диапазона
    public void ShiftHue_MapsBlueRangeToGreen_LeavesOthers(double hue, double minExpected, double maxExpected)
    {
        var shifted = HueRecolor.ShiftHue(hue);

        Assert.InRange(shifted, minExpected, maxExpected);
    }

    [Fact]
    public void BlueToGreen_BluePixelBecomesGreen_GrayAndRedUnchanged()
    {
        using var source = new MagickImage(MagickColors.White, 3, 1);
        using (var pixels = source.GetPixels())
        {
            pixels.SetPixel(0, 0, [30, 80, 220]);    // синий
            pixels.SetPixel(1, 0, [128, 128, 128]);  // серый
            pixels.SetPixel(2, 0, [220, 40, 40]);    // красный
        }

        source.Format = MagickFormat.Png;
        var recolored = HueRecolor.BlueToGreen(source.ToByteArray());

        using var result = new MagickImage(recolored);
        using var resultPixels = result.GetPixels();
        var blue = resultPixels.GetPixel(0, 0).ToColor()!;
        var gray = resultPixels.GetPixel(1, 0).ToColor()!;
        var red = resultPixels.GetPixel(2, 0).ToColor()!;

        Assert.True(blue.G > blue.B && blue.G > blue.R, $"ожидался зелёный, получено {blue}");
        Assert.Equal((128, 128, 128), ((int)gray.R, (int)gray.G, (int)gray.B));
        Assert.Equal((220, 40, 40), ((int)red.R, (int)red.G, (int)red.B));
    }

    [Fact]
    public void BlueToGreen_NotAnImage_ReturnsOriginal()
    {
        var garbage = new byte[] { 1, 2, 3, 4 };

        var result = HueRecolor.BlueToGreen(garbage);

        Assert.Same(garbage, result);
    }
}
