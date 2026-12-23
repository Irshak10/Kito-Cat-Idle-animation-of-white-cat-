using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Kito.App;

/// <summary>
/// Reads pixel art from Sprites/*.txt, where each character is one pixel:
/// . transparent, O outline, W fur, S fur shading, P pink, R nose and tongue, E eyes, L light part of the eyes,
/// D dark, H whiskers, N sand, M sand grain, A accent.
/// A blank line separates the frames of an animation.
/// </summary>
internal static class Sprite
{
    private const int BytesPerPixel = 4;

    public static BitmapSource[] Load(string name)
    {
        using var stream = Application.GetResourceStream(new Uri($"Sprites/{name}.txt", UriKind.Relative)).Stream;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n").Trim().Split("\n\n")
            .Select(frame => CreateBitmap(name, frame.Split('\n')))
            .ToArray();
    }

    private static BitmapSource CreateBitmap(string name, string[] rows)
    {
        var width = rows[0].Length;
        var pixels = new byte[width * rows.Length * BytesPerPixel];
        for (var y = 0; y < rows.Length; y++)
        {
            if (rows[y].Length != width)
            {
                throw new InvalidDataException($"Sprite '{name}': row {y + 1} is not {width} pixels wide.");
            }

            for (var x = 0; x < width; x++)
            {
                var color = GetColor(rows[y][x]);
                var index = ((y * width) + x) * BytesPerPixel;
                pixels[index] = color.B;
                pixels[index + 1] = color.G;
                pixels[index + 2] = color.R;
                pixels[index + 3] = color.A;
            }
        }

        var bitmap = BitmapSource.Create(width, rows.Length, 96, 96, PixelFormats.Bgra32, null, pixels, width * BytesPerPixel);
        bitmap.Freeze();
        return bitmap;
    }

    private static Color GetColor(char pixel) => pixel switch
    {
        '.' => Colors.Transparent,
        'O' => FromResource("Outline"),
        'W' => FromResource("Fur"),
        'S' => FromResource("FurShading"),
        'P' => FromResource("Pink"),
        'R' => FromResource("Nose"),
        'E' => FromResource("Eyes"),
        'L' => FromResource("EyesLight"),
        'H' => FromResource("Whiskers"),
        'D' => FromResource("Dark"),
        'N' => FromResource("Sand"),
        'M' => FromResource("SandGrain"),
        'A' => FromResource("Accent"),
        _ => throw new InvalidDataException($"Unknown sprite pixel '{pixel}'."),
    };

    private static Color FromResource(string key) => ((SolidColorBrush)Application.Current.FindResource(key)).Color;
}
