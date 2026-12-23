using System.Diagnostics;

namespace Kito.Performance;

public sealed record Measurement(string Scenario, double CpuPercent, double MemoryMegabytes, TimeSpan StartToVisible);

/// <summary>
/// Measures every scenario once, all at the same time: CPU time and memory are counted per process,
/// so the copies do not disturb each other's figures.
/// </summary>
public sealed class ScenarioMeasurements : IAsyncLifetime
{
    private static readonly TimeSpan WarmUp = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan SampleInterval = TimeSpan.FromSeconds(1);

    public IReadOnlyDictionary<string, Measurement> Results { get; private set; } = new Dictionary<string, Measurement>();

    public async Task InitializeAsync()
    {
        var running = new List<(string Scenario, KitoProcess Kito)>();
        try
        {
            // Started one after another, so each start time is measured without competition.
            foreach (var scenario in Budget.CpuPercent.Keys)
            {
                running.Add((scenario, await KitoProcess.StartAsync(scenario)));
            }

            await Task.Delay(WarmUp);
            var results = await Task.WhenAll(running.Select(item => MeasureAsync(item.Scenario, item.Kito)));
            Results = results.ToDictionary(result => result.Scenario);
        }
        finally
        {
            running.ForEach(item => item.Kito.Dispose());
        }
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<Measurement> MeasureAsync(string scenario, KitoProcess kito)
    {
        var clock = Stopwatch.StartNew();
        var cpuBefore = kito.CpuTime;
        var peakMemory = 0.0;
        while (clock.Elapsed < Duration)
        {
            peakMemory = Math.Max(peakMemory, kito.MemoryMegabytes);
            await Task.Delay(SampleInterval);
        }

        var cpuPercent = (kito.CpuTime - cpuBefore) / clock.Elapsed / Environment.ProcessorCount * 100;
        return new Measurement(scenario, cpuPercent, peakMemory, kito.StartToVisible);
    }
}
