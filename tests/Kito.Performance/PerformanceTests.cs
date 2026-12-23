using Xunit.Abstractions;

namespace Kito.Performance;

public class PerformanceTests(ScenarioMeasurements measurements, ITestOutputHelper output) : IClassFixture<ScenarioMeasurements>
{
    [Fact]
    public void StaysWithinBudgets()
    {
        output.WriteLine($"{"Scenario",-10}{"CPU",10}{"Limit",8}{"Memory",11}{"Limit",9}{"Start",9}{"Limit",8}");
        foreach (var result in measurements.Results.Values)
        {
            output.WriteLine(FormattableString.Invariant(
                $"{result.Scenario,-10}{result.CpuPercent,9:F3}%{Budget.CpuPercent[result.Scenario],7}%{result.MemoryMegabytes,8:F0} MB{Budget.MemoryMegabytes,6} MB{result.StartToVisible.TotalSeconds,8:F2}s{Budget.StartToVisible.TotalSeconds,7}s"));
        }

        Assert.Equal(Budget.CpuPercent.Count, measurements.Results.Count);
        Assert.All(measurements.Results.Values, result =>
        {
            Assert.InRange(result.CpuPercent, 0, Budget.CpuPercent[result.Scenario]);
            Assert.InRange(result.MemoryMegabytes, 1, Budget.MemoryMegabytes);
            Assert.InRange(result.StartToVisible, TimeSpan.Zero, Budget.StartToVisible);
        });
    }
}
