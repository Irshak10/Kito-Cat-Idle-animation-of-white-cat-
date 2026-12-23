namespace Kito.Core;

/// <summary>Works out where Kito stands: on the bottom edge of the area, fully inside its sides.</summary>
public static class Ground
{
    public static (double Left, double Top) Place(double left, double width, double height, ScreenArea area)
    {
        var maxLeft = Math.Max(area.Left, area.Right - width);
        return (Math.Clamp(left, area.Left, maxLeft), area.Bottom - height);
    }
}
