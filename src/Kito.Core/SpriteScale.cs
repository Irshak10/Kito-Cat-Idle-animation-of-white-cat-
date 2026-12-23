namespace Kito.Core;

/// <summary>Works out Kito's size on screen.</summary>
public static class SpriteScale
{
    public const int GridSize = 40;

    /// <summary>
    /// The window size in device-independent pixels. Every sprite pixel covers a whole number of screen pixels,
    /// so the picture stays sharp and even at any display scaling.
    /// </summary>
    public static double GetWindowSize(KitoSize size, double displayScale)
    {
        var wanted = ((int)size + 1) * displayScale;
        var screenPixels = Math.Max(1, Math.Round(wanted, MidpointRounding.AwayFromZero));
        return GridSize * screenPixels / displayScale;
    }
}
