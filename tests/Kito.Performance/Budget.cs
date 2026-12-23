namespace Kito.Performance;

/// <summary>The performance budgets from AGENTS.md. Do not change them without the user's approval.</summary>
internal static class Budget
{
    public const double MemoryMegabytes = 150;
    public const double MemoryGrowthMegabytes = 10;
    public static readonly TimeSpan StartToVisible = TimeSpan.FromSeconds(3);

    /// <summary>Average CPU use, as a percentage of all cores together.</summary>
    public static readonly IReadOnlyDictionary<string, double> CpuPercent = new Dictionary<string, double>
    {
        ["hidden"] = 0.5,
        ["sleep"] = 0.5,
        ["idle"] = 1,
        ["roll"] = 3,
        ["walk"] = 3,
        ["play"] = 3,
    };
}
