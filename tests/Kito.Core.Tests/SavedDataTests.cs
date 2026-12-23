namespace Kito.Core.Tests;

public sealed class SavedDataTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "Kito.Tests." + Guid.NewGuid());

    private string FilePath => Path.Combine(_folder, "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void EverythingSurvivesARestart()
    {
        var data = new SavedData
        {
            Settings = new KitoSettings
            {
                AlwaysOnTop = false,
                Size = KitoSize.Large,
                HideDuringFullScreen = false,
                NightStart = new TimeOnly(22, 30),
                NightEnd = new TimeOnly(6, 0),
                BreakReminder = new ReminderSettings(true, 45),
                WaterReminder = new ReminderSettings(true, 120),
            },
            Fullness = 0.4,
            Happiness = 0.6,
            Position = new Position(-300, 900),
        };

        data.Save(FilePath);

        Assert.Equal(data, SavedData.Load(FilePath));
    }

    [Fact]
    public void SavingAgainReplacesTheFile()
    {
        new SavedData { Fullness = 0.2 }.Save(FilePath);
        new SavedData { Fullness = 0.9 }.Save(FilePath);

        Assert.Equal(0.9, SavedData.Load(FilePath).Fullness);
        Assert.Single(Directory.GetFiles(_folder));
    }

    [Fact]
    public void MissingFileGivesDefaults() => Assert.Equal(new SavedData(), SavedData.Load(FilePath));

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{\"Settings\": null}")]
    [InlineData("{\"Settings\": {\"Size\": 99, \"BreakReminder\": null, \"WaterReminder\": {\"IsOn\": true, \"Minutes\": 0}}}")]
    [InlineData("{\"Fullness\": \"lots\"}")]
    public void DamagedFileGivesDefaults(string content)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, content);

        Assert.Equal(new SavedData(), SavedData.Load(FilePath));
    }

    [Theory]
    [InlineData(KitoSize.Small, 1, 40)]
    [InlineData(KitoSize.Medium, 1, 80)]
    [InlineData(KitoSize.Large, 1, 120)]
    [InlineData(KitoSize.Medium, 1.5, 80)]
    [InlineData(KitoSize.Medium, 1.25, 96)]
    [InlineData(KitoSize.Small, 1.25, 32)]
    [InlineData(KitoSize.Large, 1.75, 114.2857)]
    public void SizeUsesWholeScreenPixels(KitoSize size, double scale, double expected)
    {
        var window = SpriteScale.GetWindowSize(size, scale);

        Assert.Equal(expected, window, 3);
        Assert.Equal(0, window * scale / SpriteScale.GridSize % 1, 6);
    }
}
