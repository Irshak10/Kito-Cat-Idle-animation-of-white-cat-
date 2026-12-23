namespace Kito.Core;

/// <summary>
/// Brings a sitting Kito to life. Breathing, tail, eyes and ears each follow their own irregular rhythm,
/// so their combination does not visibly repeat. Now and then she rolls on the sand.
/// </summary>
public sealed class IdleAnimator
{
    public const int TicksPerSecond = 10;
    public const int TailFrames = 7;
    public const int RollFrames = 9;

    private const int TailCenter = TailFrames / 2;
    private const int TailSwayTicks = 44;
    private const int BreathTicks = 32;

    private static readonly HeadFrame[] Blink = [HeadFrame.HalfClosed, HeadFrame.Closed, HeadFrame.HalfClosed];
    private static readonly HeadFrame[] Twitch = [HeadFrame.EarTwitch, HeadFrame.Open, HeadFrame.EarTwitch];
    private static readonly Pose[] RollSequence = CreateRollSequence();

    private readonly Random _random;
    private readonly Queue<HeadFrame> _headFrames = new();
    private int _breath;
    private int _tail;
    private int _untilBlink;
    private int _untilGlance;
    private int _untilTwitch;
    private int _untilRoll;
    private int _rollStep = -1;

    public IdleAnimator(Random random)
    {
        _random = random;
        _untilBlink = NextBlink();
        _untilGlance = NextGlance();
        _untilTwitch = NextTwitch();
        _untilRoll = NextRoll();
    }

    public bool IsRolling => _rollStep >= 0;

    /// <summary>Moves on by one tick and returns the new pose.</summary>
    public Pose Advance()
    {
        if (IsRolling)
        {
            var pose = RollSequence[_rollStep++];
            if (_rollStep == RollSequence.Length)
            {
                StopRolling();
            }

            return pose;
        }

        if (--_untilRoll <= 0)
        {
            StartRolling();
        }

        var (body, headDrop) = Breathe();
        return new Pose(SwayTail(), body, MoveHead(), headDrop);
    }

    public void StartRolling()
    {
        _headFrames.Clear();
        _rollStep = 0;
    }

    public void StopRolling()
    {
        _rollStep = -1;
        _untilRoll = NextRoll();
    }

    private (int Body, int HeadDrop) Breathe()
    {
        _breath = (_breath + 1) % BreathTicks;
        var chestIsFull = _breath is >= 4 and < 16;
        var headIsUp = _breath is >= 2 and < 18;
        return (chestIsFull ? 1 : 0, headIsUp ? 0 : 1);
    }

    private int SwayTail()
    {
        // Negative values are a pause with the tail at rest between two sways.
        if (++_tail > TailSwayTicks)
        {
            _tail = -_random.Next(0, 3 * TicksPerSecond);
        }

        var angle = 2 * Math.PI * Math.Max(0, _tail) / TailSwayTicks;
        return TailCenter + (int)Math.Round(TailCenter * Math.Sin(angle));
    }

    private HeadFrame MoveHead()
    {
        _untilBlink--;
        _untilGlance--;
        _untilTwitch--;

        if (_headFrames.Count == 0)
        {
            if (_untilBlink <= 0)
            {
                Enqueue(Blink);
                _untilBlink = NextBlink();
            }
            else if (_untilTwitch <= 0)
            {
                Enqueue(Twitch);
                _untilTwitch = NextTwitch();
            }
            else if (_untilGlance <= 0)
            {
                var direction = _random.Next(2) == 0 ? HeadFrame.LookLeft : HeadFrame.LookRight;
                Enqueue(Enumerable.Repeat(direction, _random.Next(8, 20)));
                _untilGlance = NextGlance();
            }
        }

        return _headFrames.TryDequeue(out var frame) ? frame : HeadFrame.Open;
    }

    private void Enqueue(IEnumerable<HeadFrame> frames)
    {
        foreach (var frame in frames)
        {
            _headFrames.Enqueue(frame);
        }
    }

    private int NextBlink() => _random.Next(2 * TicksPerSecond, 6 * TicksPerSecond);

    private int NextGlance() => _random.Next(5 * TicksPerSecond, 12 * TicksPerSecond);

    private int NextTwitch() => _random.Next(6 * TicksPerSecond, 15 * TicksPerSecond);

    private int NextRoll() => _random.Next(30 * TicksPerSecond, 60 * TicksPerSecond);

    private static Pose[] CreateRollSequence()
    {
        const int sideToSideRolls = 3;
        const int restOnSideTicks = 3;

        Pose[] lieDown =
        [
            new(TailCenter, 0, HeadFrame.HalfClosed, 2),
            new(TailCenter, 0, HeadFrame.Closed, 4),
        ];

        var there = Enumerable.Range(0, RollFrames).ToArray();
        var oneRoll = Enumerable.Repeat(0, restOnSideTicks)
            .Concat(there)
            .Concat(Enumerable.Repeat(RollFrames - 1, restOnSideTicks))
            .Concat(there.Reverse())
            .ToArray();
        var rolling = Enumerable.Repeat(oneRoll, sideToSideRolls)
            .SelectMany(frames => frames)
            .Select(frame => new Pose(TailCenter, 0, HeadFrame.Closed, 0, frame));

        return [.. lieDown, .. rolling, .. lieDown.Reverse()];
    }
}
