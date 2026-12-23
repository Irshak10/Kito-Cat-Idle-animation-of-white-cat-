namespace Kito.Core;

/// <summary>Head frames, in the order they appear in Head.txt.</summary>
public enum HeadFrame
{
    Open,
    HalfClosed,
    Closed,
    EarTwitch,
    LookLeft,
    LookRight,
    LookUp,
    LookUpLeft,
    LookUpRight,
    LookDown,
    Happy,
    Surprised,
    Yawn,
    Licking,
    Meowing,
}

/// <summary>Body frames, in the order they appear in Body.txt.</summary>
public enum BodyFrame
{
    Resting,
    BreathingIn,
    LeftPawUp,
    RightPawUp,
    HangingLeft,
    Hanging,
    HangingRight,
    WithoutLeftPaw,
}

/// <summary>Things in front of her, in the order they appear in Props.txt. The rolling yarn follows as <see cref="Yarn"/> and later frames.</summary>
public enum PropFrame
{
    EmptyBowl,
    FullBowl,
    HalfFullBowl,
    NearlyEmptyBowl,
    Yarn,
}

/// <summary>Animations that show the whole cat. Each has a sprite file with the same name.</summary>
public enum Clip
{
    Roll,
    Walk,
    Run,
    Crouch,
    Stretch,
    Sleep,
}

/// <summary>One frame of a whole-cat animation. The frames are drawn facing right.</summary>
public readonly record struct ClipFrame(Clip Clip, int Frame, bool FacesLeft = false);

/// <summary>
/// What Kito looks like at one moment. When <see cref="Whole"/> has a value, it replaces the separate tail, body and head.
/// </summary>
public readonly record struct Pose
{
    /// <summary>The tail's position when it is not moving.</summary>
    public const int RestingTail = 3;

    public Pose()
    {
    }

    /// <summary>Tail frame, or null when the body frame already includes the tail.</summary>
    public int? Tail { get; init; } = RestingTail;

    public BodyFrame Body { get; init; }

    public HeadFrame Head { get; init; }

    /// <summary>How far the head is moved right (negative: left), in sprite pixels.</summary>
    public int HeadShift { get; init; }

    /// <summary>How far the head is lowered, in sprite pixels.</summary>
    public int HeadDrop { get; init; }

    /// <summary>Frame of the paw she washes with, drawn in front of her head, or null for none.</summary>
    public int? WashingPaw { get; init; }

    /// <summary>Frame of the rising hearts, or null for none.</summary>
    public int? Hearts { get; init; }

    /// <summary>The bowl or yarn in front of her, or null for none.</summary>
    public PropFrame? Prop { get; init; }

    public ClipFrame? Whole { get; init; }
}
