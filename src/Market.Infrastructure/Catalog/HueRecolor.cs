using ImageMagick;

namespace Market.Infrastructure.Catalog;

/// <summary>
/// Перекраска фотографии: синие и голубые оттенки переводятся в зелёную гамму, остальные цвета
/// и нейтральные (серые, белые, чёрные) пиксели не меняются. Нужна импорту каталога для
/// фирменных рендеров источника с голубым фоном и синими надписями; загрузка фото из кабинета
/// продавца её не использует — там фото остаётся таким, каким его прислал продавец.
/// </summary>
public static class HueRecolor
{
    /// <summary>Нижняя граница «синего» — с неё начинается плавный вход в перекраску.</summary>
    private const double BlueRampStart = 175;

    /// <summary>Оттенки от этой границы перекрашиваются полностью.</summary>
    private const double BlueFullStart = 190;

    /// <summary>До этой границы перекрашиваются полностью.</summary>
    private const double BlueFullEnd = 255;

    /// <summary>Верхняя граница «синего» — за ней перекраска сходит на нет (фиолетовый не трогаем).</summary>
    private const double BlueRampEnd = 270;

    /// <summary>Во что переходит нижняя граница синего диапазона (жёлто-зелёный).</summary>
    private const double GreenRangeStart = 95;

    /// <summary>Во что переходит верхняя граница синего диапазона (зелёный).</summary>
    private const double GreenRangeEnd = 140;

    /// <summary>Пиксели слабее этой насыщенности считаются нейтральными и не трогаются.</summary>
    private const double MinSaturation = 0.12;

    /// <summary>
    /// Возвращает перекрашенное изображение в PNG. Оригинал не распознан как цветное изображение —
    /// возвращается как есть.
    /// </summary>
    public static byte[] BlueToGreen(byte[] original)
    {
        try
        {
            using var image = new MagickImage(original);
            if (image.ChannelCount < 3)
            {
                return original;
            }

            image.ColorSpace = ColorSpace.sRGB;

            // Палитровое изображение хранит цвета в палитре, а пиксели — как индексы: правка
            // каналов RGB без снятия палитры при записи молча теряется. Полноцветный тип — до правки.
            image.ColorType = image.HasAlpha ? ColorType.TrueColorAlpha : ColorType.TrueColor;
            RecolorPixels(image);

            image.Format = MagickFormat.Png;
            return image.ToByteArray();
        }
        catch (MagickException)
        {
            return original;
        }
    }

    /// <summary>
    /// Новый оттенок для заданного (градусы, 0–360) — либо тот же, если оттенок не синий.
    /// Открыт для тестов: правило перекраски проверяется числами, не глазами.
    /// </summary>
    public static double ShiftHue(double hue)
    {
        var weight = BlueWeight(hue);
        if (weight <= 0)
        {
            return hue;
        }

        var position = Math.Clamp((hue - BlueFullStart) / (BlueFullEnd - BlueFullStart), 0, 1);
        var target = GreenRangeStart + position * (GreenRangeEnd - GreenRangeStart);
        return hue + (target - hue) * weight;
    }

    private static double BlueWeight(double hue)
    {
        if (hue < BlueRampStart || hue > BlueRampEnd)
        {
            return 0;
        }

        if (hue < BlueFullStart)
        {
            return (hue - BlueRampStart) / (BlueFullStart - BlueRampStart);
        }

        if (hue > BlueFullEnd)
        {
            return (BlueRampEnd - hue) / (BlueRampEnd - BlueFullEnd);
        }

        return 1;
    }

    private static void RecolorPixels(MagickImage image)
    {
        using var pixels = image.GetPixelsUnsafe();
        var channels = (int)image.ChannelCount;
        var red = pixels.GetChannelIndex(PixelChannel.Red) ?? 0;
        var green = pixels.GetChannelIndex(PixelChannel.Green) ?? 1;
        var blue = pixels.GetChannelIndex(PixelChannel.Blue) ?? 2;
        var width = (int)image.Width;
        var height = (int)image.Height;

        var area = pixels.GetArea(0, 0, (uint)width, (uint)height);
        if (area is null)
        {
            return;
        }

        for (var offset = 0; offset + channels <= area.Length; offset += channels)
        {
            var r = area[offset + red] / 255.0;
            var g = area[offset + green] / 255.0;
            var b = area[offset + blue] / 255.0;

            var (h, s, l) = ToHsl(r, g, b);
            if (s < MinSaturation)
            {
                continue;
            }

            var shifted = ShiftHue(h);
            if (Math.Abs(shifted - h) < 0.5)
            {
                continue;
            }

            var (nr, ng, nb) = FromHsl(shifted, s, l);
            area[offset + red] = ToByte(nr);
            area[offset + green] = ToByte(ng);
            area[offset + blue] = ToByte(nb);
        }

        pixels.SetArea(0, 0, (uint)width, (uint)height, area);
    }

    private static byte ToByte(double value) => (byte)Math.Clamp(Math.Round(value * 255), 0, 255);

    private static (double Hue, double Saturation, double Lightness) ToHsl(double r, double g, double b)
    {
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var delta = max - min;
        var lightness = (max + min) / 2;

        if (delta < 1e-6)
        {
            return (0, 0, lightness);
        }

        var saturation = delta / (1 - Math.Abs(2 * lightness - 1));
        double hue;
        if (max == r)
        {
            hue = 60 * (((g - b) / delta) % 6);
        }
        else if (max == g)
        {
            hue = 60 * ((b - r) / delta + 2);
        }
        else
        {
            hue = 60 * ((r - g) / delta + 4);
        }

        if (hue < 0)
        {
            hue += 360;
        }

        return (hue, saturation, lightness);
    }

    private static (double R, double G, double B) FromHsl(double hue, double saturation, double lightness)
    {
        var c = (1 - Math.Abs(2 * lightness - 1)) * saturation;
        var hh = (hue % 360 + 360) % 360 / 60;
        var x = c * (1 - Math.Abs(hh % 2 - 1));
        var m = lightness - c / 2;

        var (r, g, b) = (int)hh switch
        {
            0 => (c, x, 0.0),
            1 => (x, c, 0.0),
            2 => (0.0, c, x),
            3 => (0.0, x, c),
            4 => (x, 0.0, c),
            _ => (c, 0.0, x),
        };

        return (r + m, g + m, b + m);
    }
}
