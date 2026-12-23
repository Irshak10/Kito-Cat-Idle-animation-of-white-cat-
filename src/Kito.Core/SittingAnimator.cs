namespace Kito.Core;

/// <summary>
/// Brings a sitting Kito to life. Breathing, tail, eyes and ears each follow their own irregular rhythm,
/// so their combination does not visibly repeat.
/// </summary>
internal sealed class SittingAnimator
{
    public const int TailFrames = 7;

    private const int TicksPerSecond = Behaviour.TicksPerSecond;
    private const int TailSwayTicks = 44;
    private const int BreathTicks = 32;

    private static readonly HeadFrame[] Blink = [HeadFrame.HalfClosed, HeadFrame.Closed, HeadFrame.HalfClosed];
    private static readonly HeadFrame[] Twitch = [HeadFrame.EarTwitch, HeadFrame.Open, HeadFrame.EarTwitch];

    private readonly Random _random;
    private readonly Queue<HeadFrame> _headFrames = new();
    private int _breath;
    private int _tail;
    private int _untilBlink;
    private int _untilGlance;
    private int _untilTwitch;

    public SittingAnimator(Random random)
    {
        _random = random;
        _untilBlink = NextBlink();
        _untilGlance = NextGlance();
        _untilTwitch = NextTwitch();
    }

    public Pose Advance()
    {
        _breath = (_breath + 1) % BreathTicks;
        return new Pose
        {
            Tail = SwayTail(),
            Body = _breath is >= 4 and < 16 ? BodyFrame.BreathingIn : BodyFrame.Resting,
            Head = MoveHead(),
            HeadDrop = _breath is >= 2 and < 18 ? 0 : 1,
        };
    }

    private int SwayTail()
    {
        // Negative values are a pause with the tail at rest between two sways.
        if (++_tail > TailSwayTicks)
        {
            _tail = -_random.Next(0, 3 * TicksPerSecond);
        }

        var angle = 2 * Math.PI * Math.Max(0, _tail) / TailSwayTicks;
        return Pose.RestingTail + (int)Math.Round(Pose.RestingTail * Math.Sin(angle));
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
}
