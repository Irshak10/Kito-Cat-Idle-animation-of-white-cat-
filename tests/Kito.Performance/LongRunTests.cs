using Xunit.Abstractions;

namespace Kito.Performance;

public class LongRunTests(ITestOutputHelper output)
{
    private static readonly TimeSpan WarmUp = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Duration = TimeSpan.FromHours(1);

    [LongRunFact]
    public async Task MemoryDoesNotGrow()
    {
        using var kito = await KitoProcess.StartAsync("roll");
        await kito.KeepRunningAsync(WarmUp);
        var before = await AverageMemoryAsync(kito);
        await kito.KeepRunningAsync(Duration);
        var after = await AverageMemoryAsync(kito);

        output.WriteLine(FormattableString.Invariant($"Memory: {before:F1} MB at the start, {after:F1} MB after one hour"));
        Assert.True(after - before <= Budget.MemoryGrowthMegabytes, $"Memory grew by {after - before:F1} MB.");
    }

    // One reading depends on when memory was last cleaned up, so average over 30 seconds.
    private static async Task<double> AverageMemoryAsync(KitoProcess kito)
    {
        var samples = new List<double>();
        for (var i = 0; i < 30; i++)
        {
            samples.Add(kito.MemoryMegabytes);
            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        return samples.Average();
    }
}

/// <summary>Takes over an hour, so it runs only when the environment variable KITO_LONG_RUN is 1.</summary>
public sealed class LongRunFactAttribute : FactAttribute
{
    public LongRunFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("KITO_LONG_RUN") != "1")
        {
            Skip = "Set KITO_LONG_RUN=1 to run the one-hour memory test.";
        }
    }
}
