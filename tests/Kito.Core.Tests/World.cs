namespace Kito.Core.Tests;

/// <summary>A small simulated desktop: change its properties, then let time pass.</summary>
internal sealed class World
{
    public static readonly DateTimeOffset Noon = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset Midnight = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
    public static readonly Position FarAway = new(5000, 100);

    private readonly Behaviour _behaviour;

    public World(int seed = 1, DateTimeOffset? start = null, Needs? needs = null)
    {
        _behaviour = new Behaviour(new Random(seed), needs);
        Now = start ?? Noon;
        Tick();
    }

    public Behaviour Behaviour => _behaviour;

    public DateTimeOffset Now { get; set; }

    public TimeSpan SinceInput { get; set; }

    public Position Kito { get; set; } = new(1000, 1000);

    public Position Cursor { get; set; } = FarAway;

    public int KeyEvents { get; set; }

    public bool IsHeld { get; set; }

    public bool IsFalling { get; set; }

    public bool AtLeftEdge { get; set; }

    public bool AtRightEdge { get; set; }

    public Step Tick(bool petted = false)
    {
        Now += TimeSpan.FromSeconds(1.0 / Behaviour.TicksPerSecond);
        var step = _behaviour.Advance(new Surroundings
        {
            Now = Now,
            SinceInput = SinceInput,
            Kito = Kito,
            Cursor = Cursor,
            KeyEvents = KeyEvents,
            IsHeld = IsHeld,
            IsFalling = IsFalling,
            WasPetted = petted,
            AtLeftEdge = AtLeftEdge,
            AtRightEdge = AtRightEdge,
        });
        Kito = Kito with { X = Kito.X + step.MoveX };
        return step;
    }

    public List<Step> Run(double seconds) =>
        Enumerable.Range(0, (int)Math.Round(seconds * Behaviour.TicksPerSecond)).Select(_ => Tick()).ToList();

    public Step RunUntil(KitoState state, double withinSeconds = 120)
    {
        for (var i = 0; i < withinSeconds * Behaviour.TicksPerSecond; i++)
        {
            var step = Tick();
            if (step.State == state)
            {
                return step;
            }
        }

        throw new InvalidOperationException($"Kito never reached {state}.");
    }

    /// <summary>Moves the cursor slowly from outside Kito's attention to a point relative to her.</summary>
    public Step ApproachSlowly(double x, double y)
    {
        const int steps = 20;
        var step = default(Step);
        for (var i = steps; i >= 0; i--)
        {
            var scale = 1 + (3.0 * i / steps);
            Cursor = new Position(Kito.X + (x * scale), Kito.Y + (y * scale));
            step = Tick();
        }

        return step;
    }

    /// <summary>Moves the cursor quickly past Kito, ending the given distance to her side.</summary>
    public Step SwipePast(double distance)
    {
        Cursor = new Position(Kito.X - distance, Kito.Y);
        Tick();
        Cursor = new Position(Kito.X + distance, Kito.Y);
        return Tick();
    }
}
