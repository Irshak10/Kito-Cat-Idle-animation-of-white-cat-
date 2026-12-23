namespace Kito.Core.Tests;

public class BehaviourTests
{
    private readonly World _world = new();

    [Fact]
    public void SitsIdleWhenNothingHappens()
    {
        Assert.All(_world.Run(5), step => Assert.Equal(KitoState.Idle, step.State));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void WalksRollsAndGroomsNowAndThenByHerself(int seed)
    {
        var states = new World(seed).Run(180).Select(step => step.State).ToHashSet();

        Assert.Equal([KitoState.Idle, KitoState.Groom, KitoState.Roll, KitoState.Walk], states.Order());
    }

    [Fact]
    public void WalkMovesHerInTheDirectionSheFaces()
    {
        var step = _world.RunUntil(KitoState.Walk);

        Assert.Equal(Clip.Walk, step.Pose.Whole!.Value.Clip);
        Assert.Equal(step.Pose.Whole.Value.FacesLeft ? -Behaviour.WalkSpeed : Behaviour.WalkSpeed, step.MoveX);
    }

    [Fact]
    public void TurnsAroundAtScreenEdges()
    {
        _world.RunUntil(KitoState.Walk);

        _world.AtLeftEdge = true;
        Assert.True(_world.Tick().MoveX > 0);

        _world.AtLeftEdge = false;
        _world.AtRightEdge = true;
        Assert.True(_world.Tick().MoveX < 0);
    }

    [Theory]
    [InlineData(-150, 0, HeadFrame.LookLeft)]
    [InlineData(150, 0, HeadFrame.LookRight)]
    [InlineData(0, -150, HeadFrame.LookUp)]
    [InlineData(-100, -100, HeadFrame.LookUpLeft)]
    [InlineData(100, -100, HeadFrame.LookUpRight)]
    public void WatchesCursorThatMovesNearHer(double x, double y, HeadFrame expected)
    {
        var step = _world.ApproachSlowly(x, y);

        Assert.Equal(KitoState.Curious, step.State);
        Assert.Equal(expected, step.Pose.Head);
    }

    [Fact]
    public void LosesInterestWhenCursorStops()
    {
        Assert.Equal(KitoState.Curious, _world.ApproachSlowly(150, 0).State);

        Assert.Equal(KitoState.Idle, _world.Run(4)[^1].State);
    }

    [Fact]
    public void LosesInterestWhenCursorLeaves()
    {
        Assert.Equal(KitoState.Curious, _world.ApproachSlowly(240, 0).State);

        _world.Cursor = _world.Cursor with { X = _world.Cursor.X + 80 };
        Assert.Equal(KitoState.Idle, _world.Tick().State);
    }

    [Fact]
    public void CrouchesThenChasesFastCursorUntilCaught()
    {
        Assert.Equal(KitoState.Chase, _world.SwipePast(200).State);

        var steps = _world.Run(3);
        var chase = steps.TakeWhile(step => step.State == KitoState.Chase).ToList();
        Assert.Equal(Clip.Crouch, chase[0].Pose.Whole!.Value.Clip);
        Assert.Equal(0, chase[0].MoveX);
        Assert.Contains(chase, step => step.Pose.Whole!.Value.Clip == Clip.Run && step.MoveX > 0);
        Assert.InRange(Math.Abs(_world.Cursor.X - _world.Kito.X), 0, 30);
        Assert.NotEqual(KitoState.Chase, steps[^1].State);
    }

    [Fact]
    public void ChasesOnlyOccasionally()
    {
        _world.SwipePast(200);
        _world.Run(6);

        Assert.NotEqual(KitoState.Chase, _world.SwipePast(200).State);

        _world.Cursor = World.FarAway;
        _world.Run(90);
        Assert.Equal(KitoState.Chase, _world.SwipePast(200).State);
    }

    [Fact]
    public void ChaseStopsAtScreenEdge()
    {
        _world.SwipePast(200);
        _world.AtRightEdge = true;

        Assert.All(_world.Run(3), step => Assert.Equal(0, step.MoveX));
    }

    [Fact]
    public void TapsPawsAfterTypingForAFewSeconds()
    {
        _world.KeyEvents = 1;
        Assert.DoesNotContain(_world.Run(2.5), step => step.State == KitoState.Typing);

        _world.Run(1);
        var bodies = _world.Run(1).Select(step => step.Pose.Body).ToHashSet();
        Assert.Equal([BodyFrame.LeftPawUp, BodyFrame.RightPawUp], bodies.Order());

        _world.KeyEvents = 0;
        Assert.NotEqual(KitoState.Typing, _world.Run(1.5)[^1].State);
    }

    [Fact]
    public void SingleKeyPressesAreNotTyping()
    {
        for (var i = 0; i < 20; i++)
        {
            _world.KeyEvents = 2;
            Assert.NotEqual(KitoState.Typing, _world.Tick().State);
            _world.KeyEvents = 0;
            Assert.DoesNotContain(_world.Run(1.5), step => step.State == KitoState.Typing);
        }
    }

    [Fact]
    public void FallsAsleepAfterTwentyMinutesWithoutInput()
    {
        _world.SinceInput = TimeSpan.FromMinutes(19.9);
        Assert.NotEqual(KitoState.Sleep, _world.Tick().State);

        _world.SinceInput = TimeSpan.FromMinutes(20);
        var steps = _world.Run(5);
        Assert.All(steps, step => Assert.Equal(KitoState.Sleep, step.State));
        Assert.Contains(steps, step => step.Pose.Head == HeadFrame.Yawn);
        Assert.Equal(Clip.Sleep, steps[^1].Pose.Whole!.Value.Clip);
    }

    [Fact]
    public void GreetsUserWhoReturnsAfterTwentyMinutes()
    {
        _world.SinceInput = TimeSpan.FromMinutes(25);
        _world.Tick();
        _world.Run(5);
        _world.SinceInput = TimeSpan.Zero;

        var steps = _world.Run(10).TakeWhile(step => step.State == KitoState.WelcomeBack).ToList();

        Assert.Equal(Clip.Stretch, steps[0].Pose.Whole!.Value.Clip);
        Assert.Equal(HeadFrame.Happy, steps[^1].Pose.Head);
    }

    [Fact]
    public void GreetsUserAfterComputerItselfSlept()
    {
        _world.Now += TimeSpan.FromHours(2);

        Assert.Equal(KitoState.WelcomeBack, _world.Tick().State);
    }

    [Fact]
    public void DoesNotGreetAfterShortBreak()
    {
        _world.SinceInput = TimeSpan.Zero;
        _world.Tick();
        _world.Now += TimeSpan.FromMinutes(19);

        Assert.NotEqual(KitoState.WelcomeBack, _world.Tick().State);
    }

    [Theory]
    [InlineData("22:58:00", false)]
    [InlineData("23:00:00", true)]
    [InlineData("06:50:00", true)]
    [InlineData("07:00:00", false)]
    public void SleepsAtNight(string time, bool sleeps)
    {
        var world = new World(start: World.Midnight + TimeSpan.Parse(time) - TimeSpan.FromMinutes(1.5));
        world.Run(100);

        Assert.Equal(sleeps, world.Tick().State == KitoState.Sleep);
    }

    [Fact]
    public void AtNightWakesWhenPettedAndSleepsAgainAfterOneMinute()
    {
        var world = new World(start: World.Midnight);
        world.RunUntil(KitoState.Sleep, 61);

        Assert.Equal(KitoState.Petted, world.Tick(petted: true).State);
        Assert.DoesNotContain(world.Run(59), step => step.State == KitoState.Sleep);
        world.RunUntil(KitoState.Sleep, 2);
    }

    [Fact]
    public void IsHappyWhenPettedThenCalmsDown()
    {
        var step = _world.Tick(petted: true);

        Assert.Equal(KitoState.Petted, step.State);
        Assert.Equal(HeadFrame.Happy, step.Pose.Head);
        Assert.NotNull(step.Pose.Hearts);
        Assert.NotEqual(step.Pose.HeadDrop, _world.Tick().Pose.HeadDrop);
        Assert.Equal(KitoState.Idle, _world.Run(3)[^1].State);
    }

    [Fact]
    public void DanglesWhileHeldAndFallingThenLands()
    {
        _world.IsHeld = true;
        Assert.Equal(HeadFrame.Surprised, _world.Tick().Pose.Head);

        _world.IsHeld = false;
        _world.IsFalling = true;
        Assert.Equal(HeadFrame.Surprised, _world.Tick().Pose.Head);

        _world.IsFalling = false;
        var landing = _world.Tick();
        Assert.Equal(KitoState.Dragged, landing.State);
        Assert.True(landing.Pose.HeadDrop > 0);
        Assert.Equal(KitoState.Idle, _world.Run(1)[^1].State);
    }

    [Fact]
    public void InterruptedWalkIsNotResumed()
    {
        _world.RunUntil(KitoState.Walk);
        _world.Tick(petted: true);

        Assert.Equal(KitoState.Idle, _world.Run(3)[^1].State);
    }

    [Fact]
    public void HigherPriorityWinsWhenAllTriggersApply()
    {
        // Each trigger is added while all lower ones still apply.
        _world.RunUntil(KitoState.Walk);

        Assert.Equal(KitoState.Curious, _world.ApproachSlowly(150, -100).State);

        Assert.Equal(KitoState.Chase, _world.SwipePast(200).State);

        var world = new World { KeyEvents = 1 };
        world.RunUntil(KitoState.Typing, 5);
        Assert.Equal(KitoState.Typing, world.SwipePast(200).State);

        world = new World(needs: new Needs(fullness: 0.1)) { KeyEvents = 1 };
        Assert.Equal(KitoState.Hungry, world.Run(5)[^1].State);

        world.SinceInput = TimeSpan.FromMinutes(21);
        Assert.Equal(KitoState.Sleep, world.Tick().State);

        world.SinceInput = TimeSpan.Zero;
        Assert.Equal(KitoState.WelcomeBack, world.Tick().State);

        world.Behaviour.Settings = new KitoSettings { WaterReminder = new ReminderSettings(true, 1) };
        world.Tick();
        world.Now += TimeSpan.FromMinutes(1);
        Assert.Equal(KitoState.Reminder, world.Tick().State);

        world.Behaviour.Play();
        Assert.Equal(KitoState.Play, world.Tick().State);
        world.Behaviour.Feed();
        Assert.Equal(KitoState.Eat, world.Tick().State);

        Assert.Equal(KitoState.Petted, world.Tick(petted: true).State);

        world.IsHeld = true;
        Assert.Equal(KitoState.Dragged, world.Tick(petted: true).State);
    }

    [Fact]
    public void GreetingComesBeforeNightSleep()
    {
        var world = new World(start: World.Midnight);
        world.RunUntil(KitoState.Sleep, 61);
        world.SinceInput = TimeSpan.FromMinutes(30);
        world.Tick();
        world.Run(1);
        world.SinceInput = TimeSpan.Zero;

        Assert.Equal(KitoState.WelcomeBack, world.Tick().State);
        world.RunUntil(KitoState.Sleep, 10);
    }

    [Fact]
    public void CanBeKeptInOneState()
    {
        var behaviour = new Behaviour(new Random(1), onlyState: KitoState.Walk);
        var surroundings = new Surroundings { Now = World.Midnight, WasPetted = true, KeyEvents = 1 };

        Assert.All(Enumerable.Range(0, 100), _ => Assert.Equal(KitoState.Walk, behaviour.Advance(surroundings).State));
    }
}
