using System.Text.Json;

namespace Kito.Core;

/// <summary>What Kito remembers between runs.</summary>
public sealed record SavedData
{
    private const int LongestReminderMinutes = 24 * 60;

    public KitoSettings Settings { get; init; } = new();

    public double Fullness { get; init; } = 1;

    public double Happiness { get; init; } = 1;

    /// <summary>The middle of her picture, which does not depend on her size, or null before the first run.</summary>
    public Position? Position { get; init; }

    /// <summary>Reads the file. A missing, damaged or partly invalid file gives defaults instead.</summary>
    public static SavedData Load(string path)
    {
        try
        {
            return Repair(JsonSerializer.Deserialize<SavedData>(File.ReadAllText(path)));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return new SavedData();
        }
    }

    /// <summary>Writes a new file first and then swaps it in, so a crash cannot leave a half-written file.</summary>
    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".new";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this));
        File.Move(temporary, path, overwrite: true);
    }

    private static SavedData Repair(SavedData? data)
    {
        // The file can be edited by hand, so nulls and impossible values are possible despite the types.
        var defaults = new KitoSettings();
        var settings = data?.Settings ?? defaults;
        return (data ?? new SavedData()) with
        {
            Settings = settings with
            {
                Size = Enum.IsDefined(settings.Size) ? settings.Size : defaults.Size,
                BreakReminder = Repair(settings.BreakReminder, defaults.BreakReminder),
                WaterReminder = Repair(settings.WaterReminder, defaults.WaterReminder),
            },
        };
    }

    private static ReminderSettings Repair(ReminderSettings? reminder, ReminderSettings fallback) =>
        reminder is { Minutes: >= 1 and <= LongestReminderMinutes } ? reminder : fallback;
}
