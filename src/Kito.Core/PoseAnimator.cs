namespace Kito.Core;

/// <summary>What the animator needs to know to draw one tick.</summary>
internal readonly record struct Scene(KitoState State, int Tick, bool FacesLeft, Surroundings Surroundings);

/// <summary>Turns Kito's state into the picture to show.</summary>
internal sealed class PoseAnimator(Random random)
{
    public const int CrouchTicks = 6;

    public const int WalkFrames = 8;
    public const int RunFrames = 6;
    public const int RollFrames = 9;
    public const int SleepFrames = 8;
    public const int HeartFrames = 8;
    public const int PawFrames = 6;

    private const int TicksPerSleepFrame = 4;
    private const int TicksPerPawFrame = 2;
    private const int HighestPawAtMouth = 2;

    private static readonly Pose Sitting = new();
    private static readonly Pose[] LieDown = [Sitting with { Head = HeadFrame.HalfClosed, HeadDrop = 2 }, Sitting with { Head = HeadFrame.Closed, HeadDrop = 4 }];
    private static readonly Pose[] RollSequence = CreateRollSequence();
    private static readonly Pose[] FallAsleepSequence = CreateFallAsleepSequence();
    private static readonly int[] StretchSequence = [0, 1, 2, 2, 2, 2, 2, 2, 2, 2, 1, 0];
    private static readonly int[] PawSequence = [0, 1, 2, 1, 2, 1, 2, 1, 2, 3, 4, 5, 4, 3, 4, 5, 4, 3, 2, 1, 2, 1, 0];
    private static readonly BodyFrame[] Swing = [BodyFrame.Hanging, BodyFrame.HangingLeft, BodyFrame.HangingLeft, BodyFrame.Hanging, BodyFrame.HangingRight, BodyFrame.HangingRight];

    private readonly SittingAnimator _sitting = new(random);
    private bool _rightPaw;

    public static int RollTicks => RollSequence.Length;

    public static int GroomTicks => PawSequence.Length * TicksPerPawFrame;

    public static int WelcomeTicks => StretchSequence.Length + 30;

    public Pose Next(Scene scene) => scene.State switch
    {
        KitoState.Idle => _sitting.Advance(),
        KitoState.Groom => Wash(PawSequence[scene.Tick / TicksPerPawFrame % PawSequence.Length]),
        KitoState.Roll => RollSequence[scene.Tick % RollSequence.Length],
        KitoState.Walk => Show(Clip.Walk, scene.Tick % WalkFrames, scene.FacesLeft),
        KitoState.Curious => Watch(scene.Surroundings),
        KitoState.Chase => scene.Tick < CrouchTicks
            ? Show(Clip.Crouch, scene.Tick % 2, scene.FacesLeft)
            : Show(Clip.Run, (scene.Tick - CrouchTicks) % RunFrames, scene.FacesLeft),
        KitoState.Typing => Type(scene.Surroundings.KeyEvents),
        KitoState.Sleep => scene.Tick < FallAsleepSequence.Length
            ? FallAsleepSequence[scene.Tick]
            : Show(Clip.Sleep, (scene.Tick - FallAsleepSequence.Length) / TicksPerSleepFrame % SleepFrames),
        KitoState.WelcomeBack => scene.Tick < StretchSequence.Length
            ? Show(Clip.Stretch, StretchSequence[scene.Tick])
            : BeHappy(scene.Tick - StretchSequence.Length),
        KitoState.Petted => BeHappy(scene.Tick),
        KitoState.Dragged => scene.Surroundings.IsHeld || scene.Surroundings.IsFalling
            ? Sitting with { Tail = null, Head = HeadFrame.Surprised, Body = Swing[scene.Tick / 2 % Swing.Length] }
            : Sitting with { Head = HeadFrame.HalfClosed, HeadDrop = 3 },
        _ => throw new ArgumentOutOfRangeException(nameof(scene), scene.State, null),
    };

    private static Pose Show(Clip clip, int frame, bool facesLeft = false) =>
        Sitting with { Whole = new ClipFrame(clip, frame, facesLeft) };

    private static Pose[] CreateRollSequence()
    {
        const int sideToSideRolls = 3;
        const int restOnSideTicks = 3;

        var there = Enumerable.Range(0, RollFrames).ToArray();
        var oneRoll = Enumerable.Repeat(0, restOnSideTicks)
            .Concat(there)
            .Concat(Enumerable.Repeat(RollFrames - 1, restOnSideTicks))
            .Concat(there.Reverse())
            .ToArray();
        var rolling = Enumerable.Repeat(oneRoll, sideToSideRolls)
            .SelectMany(frames => frames)
            .Select(frame => Show(Clip.Roll, frame));

        return [.. LieDown, .. rolling, .. LieDown.Reverse()];
    }

    private static Pose[] CreateFallAsleepSequence()
    {
        var sleepy = Enumerable.Repeat(Sitting with { Head = HeadFrame.HalfClosed }, 6);
        var yawn = Enumerable.Repeat(Sitting with { Head = HeadFrame.Yawn }, 10);
        return [.. sleepy, .. yawn, .. sleepy, .. LieDown];
    }

    private static HeadFrame LookTowards(double x, double y)
    {
        const double sideways = 35;
        const double above = 60;

        var isAbove = y < -above;
        return x switch
        {
            < -sideways => isAbove ? HeadFrame.LookUpLeft : HeadFrame.LookLeft,
            > sideways => isAbove ? HeadFrame.LookUpRight : HeadFrame.LookRight,
            _ => isAbove ? HeadFrame.LookUp : HeadFrame.Open,
        };
    }

    private Pose Watch(Surroundings surroundings)
    {
        var pose = _sitting.Advance();
        if (surroundings.Cursor is not { } cursor)
        {
            return pose;
        }

        var look = LookTowards(cursor.X - surroundings.Kito.X, cursor.Y - surroundings.Kito.Y);
        var isBlinking = pose.Head is HeadFrame.HalfClosed or HeadFrame.Closed;
        return pose with
        {
            Head = isBlinking ? pose.Head : look,
            HeadShift = look switch
            {
                HeadFrame.LookLeft or HeadFrame.LookUpLeft => -1,
                HeadFrame.LookRight or HeadFrame.LookUpRight => 1,
                _ => 0,
            },
        };
    }

    private Pose Type(int keyEvents)
    {
        var pose = _sitting.Advance();
        var isBlinking = pose.Head is HeadFrame.HalfClosed or HeadFrame.Closed;
        pose = pose with { Head = isBlinking ? pose.Head : HeadFrame.LookDown };
        if (keyEvents == 0)
        {
            return pose with { Body = BodyFrame.Resting };
        }

        _rightPaw = !_rightPaw;
        return pose with { Body = _rightPaw ? BodyFrame.RightPawUp : BodyFrame.LeftPawUp };
    }

    /// <summary>Licks her paw, then wipes it over her cheek, eye and ear. Tail and breathing go on.</summary>
    private Pose Wash(int paw) => _sitting.Advance() with
    {
        Body = BodyFrame.WithoutLeftPaw,
        WashingPaw = paw,
        Head = paw == HighestPawAtMouth ? HeadFrame.Licking : HeadFrame.Closed,
        HeadShift = paw > HighestPawAtMouth ? -1 : 0,
        HeadDrop = 1,
    };

    private Pose BeHappy(int tick) => _sitting.Advance() with
    {
        Head = HeadFrame.Happy,
        Hearts = tick / 2 % HeartFrames,
    };
}
