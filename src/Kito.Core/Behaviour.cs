namespace Kito.Core;

/// <summary>The result of one tick.</summary>
/// <param name="MoveX">How far Kito moves to the right (negative: left) during this tick, at medium size.</param>
/// <param name="Bubble">What she says, or null for nothing.</param>
public readonly record struct Step(KitoState State, Pose Pose, double MoveX, Bubble? Bubble);

/// <summary>
/// Decides what Kito does. Call <see cref="Advance"/> once per tick. Each tick the highest-ranking state
/// whose trigger applies is chosen; an activity that is interrupted is dropped, not resumed.
/// </summary>
public sealed class Behaviour
{
    public const int TicksPerSecond = 10;

    /// <summary>Two sprite pixels per tick, matching the feet in the walking frames.</summary>
    public const double WalkSpeed = 4;
    public const double RunSpeed = 18;

    public static readonly TimeSpan AwayTime = TimeSpan.FromMinutes(20);

    private static readonly TimeSpan NightAwakeTime = TimeSpan.FromMinutes(1);

    private const int PettedTicks = 25;
    private const int LandingTicks = 3;
    private const int LongestChaseTicks = 5 * TicksPerSecond;
    private const double CaughtDistance = 24;
    private const int BegTicks = 15 * TicksPerSecond;
    private const int BetweenBegsTicks = 5 * 60 * TicksPerSecond;
    private const int LongestReminderTicks = 30 * TicksPerSecond;

    private readonly Random _random;
    private readonly KitoState? _onlyState;
    private readonly PoseAnimator _animator;
    private readonly TypingDetector _typing = new();
    private readonly CursorWatcher _cursor = new();
    private readonly Reminders _reminders = new();

    private DateTimeOffset? _lastInput;
    private DateTimeOffset? _lastInteraction;
    private int _landing;
    private int _petted;
    private int _welcome;
    private int _chase;
    private int _eat;
    private int _play;
    private int _beg;
    private int _untilBeg;
    private int _reminderShown;
    private int _walk;
    private int _roll;
    private int _groom;
    private int _untilChaseAllowed;
    private int _untilWalk;
    private int _untilRoll;
    private int _untilGroom;
    private bool _facesLeft;
    private int _ticksInState;

    /// <param name="onlyState">Keeps Kito in one state, for the performance tests.</param>
    public Behaviour(Random random, Needs? needs = null, KitoState? onlyState = null)
    {
        Needs = needs ?? new Needs();
        _random = random;
        _onlyState = onlyState;
        _animator = new PoseAnimator(random);
        _untilWalk = NextWalk();
        _untilRoll = NextRoll();
        _untilGroom = NextGroom();
    }

    public KitoState State { get; private set; }

    public Needs Needs { get; }

    public KitoSettings Settings { get; set; } = new();

    public void Feed()
    {
        Needs.Feed();
        _eat = PoseAnimator.EatTicks;
        _play = 0;
        _beg = 0;
    }

    public void Play()
    {
        Needs.Play();
        _play = PoseAnimator.PlayTicks;
        _eat = 0;
    }

    public Step Advance(Surroundings surroundings)
    {
        NoticeUser(surroundings);
        _cursor.Advance(surroundings.Cursor, surroundings.Kito);
        _typing.Advance(surroundings.KeyEvents);
        PlanActivities(surroundings);

        var next = _onlyState ?? Decide(surroundings);
        if (next == State)
        {
            _ticksInState++;
        }
        else
        {
            Enter(next);
        }

        var moveX = Move(surroundings);
        var pose = _animator.Next(new Scene(State, _ticksInState, _facesLeft, surroundings));
        return new Step(State, pose, moveX, GetBubble());
    }

    private static void CountDown(ref int ticks) => ticks = Math.Max(0, ticks - 1);

    private Bubble? GetBubble() => State switch
    {
        KitoState.Hungry => Bubble.Hungry,
        KitoState.Reminder => _reminders.Due,
        _ => null,
    };

    private void NoticeUser(Surroundings surroundings)
    {
        CountDown(ref _petted);
        CountDown(ref _landing);
        CountDown(ref _welcome);
        CountDown(ref _eat);
        CountDown(ref _play);
        Needs.Advance();

        // Comparing input times also works when the computer itself slept in between.
        var input = surroundings.Now - surroundings.SinceInput;
        var absence = input - _lastInput ?? TimeSpan.Zero;
        if (absence >= AwayTime)
        {
            _welcome = PoseAnimator.WelcomeTicks;
        }

        Remind(surroundings, absence);

        _lastInput = input;
        _lastInteraction ??= surroundings.Now;

        if (surroundings.WasPetted)
        {
            _petted = PettedTicks;
        }

        if (surroundings.IsHeld || surroundings.IsFalling)
        {
            _landing = LandingTicks;
        }

        if (surroundings.IsHeld || surroundings.WasPetted || _eat > 0 || _play > 0)
        {
            _lastInteraction = surroundings.Now;
        }
    }

    private void Remind(Surroundings surroundings, TimeSpan absence)
    {
        _reminders.Advance(surroundings.Now, surroundings.SinceInput, absence, Settings);
        if (State == KitoState.Reminder && (surroundings.WasPetted || ++_reminderShown >= LongestReminderTicks))
        {
            _reminders.Dismiss();
        }

        if (_reminders.Due is null)
        {
            _reminderShown = 0;
        }
    }

    /// <summary>Starts and times the activities Kito chooses herself.</summary>
    private void PlanActivities(Surroundings surroundings)
    {
        CountDown(ref _chase);
        CountDown(ref _walk);
        CountDown(ref _roll);
        CountDown(ref _groom);
        CountDown(ref _untilChaseAllowed);
        CountDown(ref _beg);
        CountDown(ref _untilBeg);

        // She only begs now and then, so that a hungry Kito still lives her normal life in between.
        if (Needs.IsHungry && _untilBeg == 0 && State < KitoState.Hungry)
        {
            _beg = BegTicks;
            _untilBeg = BetweenBegsTicks;
        }

        if (State < KitoState.Chase && _cursor.PassedFast && _untilChaseAllowed == 0)
        {
            _chase = LongestChaseTicks;
            _untilChaseAllowed = _random.Next(30 * TicksPerSecond, 90 * TicksPerSecond);
        }

        if (State != KitoState.Idle)
        {
            return;
        }

        if (--_untilRoll <= 0)
        {
            _roll = PoseAnimator.RollTicks;
            _untilRoll = NextRoll();
        }
        else if (--_untilGroom <= 0)
        {
            _groom = PoseAnimator.GroomTicks;
            _untilGroom = NextGroom();
        }
        else if (--_untilWalk <= 0)
        {
            _walk = _random.Next(3 * TicksPerSecond, 9 * TicksPerSecond);
            _untilWalk = NextWalk();
            _facesLeft = surroundings.AtRightEdge || (!surroundings.AtLeftEdge && _random.Next(2) == 0);
        }
    }

    private KitoState Decide(Surroundings surroundings)
    {
        if (surroundings.IsHeld || surroundings.IsFalling || _landing > 0)
        {
            return KitoState.Dragged;
        }

        if (_petted > 0)
        {
            return KitoState.Petted;
        }

        if (_eat > 0)
        {
            return KitoState.Eat;
        }

        if (_play > 0)
        {
            return KitoState.Play;
        }

        if (_reminders.Due is not null)
        {
            return KitoState.Reminder;
        }

        if (_welcome > 0)
        {
            return KitoState.WelcomeBack;
        }

        if (surroundings.SinceInput >= AwayTime
            || (Settings.IsNight(surroundings.Now) && surroundings.Now - _lastInteraction >= NightAwakeTime))
        {
            return KitoState.Sleep;
        }

        if (_beg > 0)
        {
            return KitoState.Hungry;
        }

        if (_typing.IsTyping)
        {
            return KitoState.Typing;
        }

        if (_chase > 0)
        {
            return KitoState.Chase;
        }

        if (_cursor.IsInteresting)
        {
            return KitoState.Curious;
        }

        if (_walk > 0)
        {
            return KitoState.Walk;
        }

        if (_roll > 0)
        {
            return KitoState.Roll;
        }

        return _groom > 0 ? KitoState.Groom : KitoState.Idle;
    }

    private void Enter(KitoState next)
    {
        // Anything ranked below the new state has been interrupted. A reminder is not dropped: it waits.
        if (next > KitoState.Eat)
        {
            _eat = 0;
            _play = 0;
        }

        if (next > KitoState.Hungry)
        {
            _beg = 0;
        }

        if (next > KitoState.Chase)
        {
            _chase = 0;
        }

        if (next > KitoState.Walk)
        {
            _walk = 0;
        }

        if (next > KitoState.Roll)
        {
            _roll = 0;
        }

        if (next > KitoState.Groom)
        {
            _groom = 0;
        }

        State = next;
        _ticksInState = 0;
    }

    private double Move(Surroundings surroundings)
    {
        if (State == KitoState.Walk)
        {
            if (_facesLeft ? surroundings.AtLeftEdge : surroundings.AtRightEdge)
            {
                _facesLeft = !_facesLeft;
            }

            return _facesLeft ? -WalkSpeed : WalkSpeed;
        }

        if (State != KitoState.Chase)
        {
            return 0;
        }

        if (surroundings.Cursor is not { } cursor)
        {
            _chase = 0;
            return 0;
        }

        var distance = cursor.X - surroundings.Kito.X;
        _facesLeft = distance < 0;
        if (_ticksInState < PoseAnimator.CrouchTicks)
        {
            return 0;
        }

        if (Math.Abs(distance) <= CaughtDistance || (_facesLeft ? surroundings.AtLeftEdge : surroundings.AtRightEdge))
        {
            _chase = 0;
            return 0;
        }

        return Math.Clamp(distance, -RunSpeed, RunSpeed);
    }

    private int NextWalk() => _random.Next(8 * TicksPerSecond, 20 * TicksPerSecond);

    private int NextGroom() => _random.Next(20 * TicksPerSecond, 45 * TicksPerSecond);

    private int NextRoll() => _random.Next(30 * TicksPerSecond, 60 * TicksPerSecond);
}
