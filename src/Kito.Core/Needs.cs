namespace Kito.Core;

/// <summary>How full and how happy Kito is, from 0 to 1. Both fall slowly and only while she is on screen.</summary>
public sealed class Needs(double fullness = 1, double happiness = 1)
{
    public const double HungryBelow = 0.25;

    private const double TicksPerHour = 3600.0 * Behaviour.TicksPerSecond;
    private const double HoursUntilEmpty = 6;
    private const double HoursUntilBored = 8;

    public double Fullness { get; private set; } = Math.Clamp(fullness, 0, 1);

    public double Happiness { get; private set; } = Math.Clamp(happiness, 0, 1);

    public bool IsHungry => Fullness < HungryBelow;

    public void Feed() => Fullness = 1;

    public void Play() => Happiness = 1;

    internal void Advance()
    {
        Fullness = Math.Max(0, Fullness - (1 / (HoursUntilEmpty * TicksPerHour)));
        Happiness = Math.Max(0, Happiness - (1 / (HoursUntilBored * TicksPerHour)));
    }
}
