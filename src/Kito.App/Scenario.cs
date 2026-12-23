namespace Kito.App;

/// <summary>A situation the performance tests hold Kito in, chosen with "--scenario name".</summary>
internal enum Scenario
{
    Idle,
    Hidden,
    Roll,
    Walk,
    Sleep,
    Play,
}
