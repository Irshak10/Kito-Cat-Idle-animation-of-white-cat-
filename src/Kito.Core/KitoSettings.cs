namespace Kito.Core;

public enum KitoSize
{
    Small,
    Medium,
    Large,
}

public sealed record ReminderSettings(bool IsOn, int Minutes);

/// <summary>Everything the user can choose.</summary>
public sealed record KitoSettings
{
    public bool AlwaysOnTop { get; init; } = true;

    public KitoSize Size { get; init; } = KitoSize.Medium;

    public bool HideDuringFullScreen { get; init; } = true;

    /// <summary>Kito never has a night when start and end are the same.</summary>
    public TimeOnly NightStart { get; init; } = new(23, 0);

    public TimeOnly NightEnd { get; init; } = new(7, 0);

    public ReminderSettings BreakReminder { get; init; } = new(false, 60);

    public ReminderSettings WaterReminder { get; init; } = new(false, 90);

    public bool IsNight(DateTimeOffset now)
    {
        var time = TimeOnly.FromTimeSpan(now.TimeOfDay);
        return NightStart != NightEnd && time.IsBetween(NightStart, NightEnd);
    }
}
