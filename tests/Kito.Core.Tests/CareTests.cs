namespace Kito.Core.Tests;

public class CareTests
{
    private static readonly ReminderSettings EveryHour = new(true, 60);

    [Fact]
    public void NeedsFallSlowlyOverHours()
    {
        var needs = new Needs();
        var world = new World(needs: needs);
        world.Run(3600);

        Assert.Equal(5.0 / 6, needs.Fullness, 3);
        Assert.Equal(7.0 / 8, needs.Happiness, 3);
    }

    [Fact]
    public void NeedsNeverFallBelowZero()
    {
        var needs = new Needs(0, 0);
        new World(needs: needs).Run(10);

        Assert.Equal(0, needs.Fullness);
        Assert.Equal(0, needs.Happiness);
    }

    [Fact]
    public void FeedingAndPlayingRestoreNeeds()
    {
        var world = new World(needs: new Needs(0.1, 0.1));

        world.Behaviour.Feed();
        world.Behaviour.Play();

        Assert.Equal(1, world.Behaviour.Needs.Fullness);
        Assert.Equal(1, world.Behaviour.Needs.Happiness);
    }

    [Fact]
    public void HungryKitoBegsNowAndThenAndLivesNormallyInBetween()
    {
        var world = new World(needs: new Needs(fullness: 0.2));
        var steps = world.Run(600);

        var begging = steps.Where(step => step.State == KitoState.Hungry).ToList();
        Assert.All(begging, step => Assert.Equal(Bubble.Hungry, step.Bubble));
        Assert.InRange(begging.Count / (double)Behaviour.TicksPerSecond, 25, 35);
        Assert.Contains(steps, step => step.State == KitoState.Walk);
    }

    [Fact]
    public void FeedingEndsBegging()
    {
        var world = new World(needs: new Needs(fullness: 0.2));
        world.RunUntil(KitoState.Hungry, 1);

        world.Behaviour.Feed();
        var steps = world.Run(600);

        Assert.Equal(KitoState.Eat, steps[0].State);
        Assert.DoesNotContain(steps, step => step.State == KitoState.Hungry);
    }

    [Fact]
    public void EatsUntilTheBowlIsEmptyThenStops()
    {
        var world = new World();
        world.Behaviour.Feed();
        var steps = world.Run(10);

        var bowls = steps.TakeWhile(step => step.State == KitoState.Eat).Select(step => step.Pose.Prop!.Value).Distinct();
        Assert.Equal([PropFrame.FullBowl, PropFrame.HalfFullBowl, PropFrame.NearlyEmptyBowl, PropFrame.EmptyBowl], bowls);
        Assert.NotEqual(KitoState.Eat, steps[^1].State);
    }

    [Fact]
    public void YarnRollsSmoothlyFromEndToEnd()
    {
        var world = new World();
        world.Behaviour.Play();
        var yarn = world.Run(9).TakeWhile(step => step.State == KitoState.Play).Select(step => step.Pose.Prop!.Value - PropFrame.Yarn).ToList();

        Assert.Equal(Enumerable.Range(0, PoseAnimator.YarnFrames), yarn.Distinct().Order());
        Assert.All(yarn.Zip(yarn.Skip(1)), pair => Assert.InRange(Math.Abs(pair.Second - pair.First), 0, 1));
    }

    [Fact]
    public void FeedingAtNightWakesHer()
    {
        var world = new World(start: World.Midnight);
        world.RunUntil(KitoState.Sleep, 61);
        world.Behaviour.Feed();

        Assert.DoesNotContain(world.Run(50), step => step.State == KitoState.Sleep);
    }

    [Fact]
    public void RemindersAreOffByDefault()
    {
        var world = new World();
        world.Now += TimeSpan.FromHours(3);

        Assert.Null(world.Tick().Bubble);
        Assert.DoesNotContain(world.Run(60), step => step.State == KitoState.Reminder);
    }

    [Theory]
    [InlineData(Bubble.Break)]
    [InlineData(Bubble.Water)]
    public void ReminderAppearsWhenDueAndRepeats(Bubble kind)
    {
        var world = Remind(kind);

        for (var i = 0; i < 3; i++)
        {
            Assert.Null(PassTime(world, 59).Bubble);
            Assert.Equal(kind, PassTime(world, 1).Bubble);
            world.Tick(petted: true);
        }
    }

    [Fact]
    public void ReminderDisappearsAfterThirtySeconds()
    {
        var world = Remind(Bubble.Water);
        PassTime(world, 60);

        Assert.All(world.Run(29), step => Assert.Equal(Bubble.Water, step.Bubble));
        Assert.Null(world.Run(2)[^1].Bubble);
    }

    [Fact]
    public void ClickDismissesReminder()
    {
        var world = Remind(Bubble.Water);
        PassTime(world, 60);
        world.Tick(petted: true);

        Assert.DoesNotContain(world.Run(60), step => step.State == KitoState.Reminder);
    }

    [Fact]
    public void ReminderWaitsWhileSheIsHeld()
    {
        var world = Remind(Bubble.Water);
        world.IsHeld = true;
        Assert.Null(PassTime(world, 60).Bubble);

        world.IsHeld = false;
        Assert.Equal(Bubble.Water, world.Run(1)[^1].Bubble);
    }

    [Fact]
    public void BothRemindersAreShownOneAfterTheOther()
    {
        var world = new World();
        world.Behaviour.Settings = new KitoSettings { BreakReminder = EveryHour, WaterReminder = EveryHour };
        world.Tick();

        Assert.Equal(Bubble.Break, PassTime(world, 60).Bubble);
        world.Tick(petted: true);
        Assert.Equal(Bubble.Water, world.RunUntil(KitoState.Reminder, 5).Bubble);
    }

    [Fact]
    public void BeingAwayCountsAsBreak()
    {
        var world = Remind(Bubble.Break);
        PassTime(world, 55);
        world.SinceInput = TimeSpan.FromMinutes(6);
        Assert.Null(PassTime(world, 6).Bubble);
        world.SinceInput = TimeSpan.Zero;
        world.Tick();

        Assert.Null(PassTime(world, 59).Bubble);
        Assert.Equal(Bubble.Break, PassTime(world, 2).Bubble);
    }

    [Fact]
    public void WaterReminderWaitsUntilUserIsBack()
    {
        var world = Remind(Bubble.Water);
        world.SinceInput = TimeSpan.FromMinutes(6);
        Assert.Null(PassTime(world, 60).Bubble);

        world.SinceInput = TimeSpan.Zero;
        Assert.Equal(Bubble.Water, world.Tick().Bubble);
    }

    [Fact]
    public void RemindersWorkAtNight()
    {
        var world = Remind(Bubble.Water, World.Midnight);
        world.RunUntil(KitoState.Sleep, 61);

        Assert.Equal(Bubble.Water, PassTime(world, 60).Bubble);
    }

    [Theory]
    [InlineData("22:00", "06:00", "05:00", true)]
    [InlineData("22:00", "06:00", "06:30", false)]
    [InlineData("01:00", "05:00", "03:00", true)]
    [InlineData("01:00", "05:00", "23:30", false)]
    [InlineData("00:00", "00:00", "03:00", false)]
    public void NightHoursCanBeChanged(string start, string end, string time, bool isNight)
    {
        var settings = new KitoSettings { NightStart = TimeOnly.Parse(start), NightEnd = TimeOnly.Parse(end) };

        Assert.Equal(isNight, settings.IsNight(World.Midnight + TimeSpan.Parse(time)));
    }

    private static World Remind(Bubble kind, DateTimeOffset? start = null)
    {
        var world = new World(start: start);
        world.Behaviour.Settings = kind == Bubble.Break
            ? new KitoSettings { BreakReminder = EveryHour }
            : new KitoSettings { WaterReminder = EveryHour };
        world.Tick();
        return world;
    }

    /// <summary>Lets time pass in steps of a minute while the user keeps working, then returns the last tick.</summary>
    private static Step PassTime(World world, int minutes)
    {
        var step = default(Step);
        for (var i = 0; i < minutes; i++)
        {
            world.Now += TimeSpan.FromMinutes(1);
            step = world.Tick();
        }

        return step;
    }
}
