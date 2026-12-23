namespace Kito.Core.Tests;

public class AnimationTests
{
    [Fact]
    public void SittingUsesEveryTailPositionAndMovesTheTailSmoothly()
    {
        var animator = new SittingAnimator(new Random(1));
        var tails = Enumerable.Range(0, 1200).Select(_ => animator.Advance().Tail!.Value).ToList();

        Assert.Equal(Enumerable.Range(0, SittingAnimator.TailFrames), tails.Distinct().Order());
        Assert.All(tails.Zip(tails.Skip(1)), pair => Assert.InRange(Math.Abs(pair.Second - pair.First), 0, 1));
    }

    [Fact]
    public void SittingBlinksTwitchesAndGlances()
    {
        var animator = new SittingAnimator(new Random(1));
        var heads = Enumerable.Range(0, 3000).Select(_ => animator.Advance().Head).Distinct().Order();

        Assert.Equal(
            [HeadFrame.Open, HeadFrame.HalfClosed, HeadFrame.Closed, HeadFrame.EarTwitch, HeadFrame.LookLeft, HeadFrame.LookRight],
            heads);
    }

    [Fact]
    public void RollShowsEveryFrameWithoutSkipping()
    {
        var frames = Play(KitoState.Roll, PoseAnimator.RollTicks)
            .Where(pose => pose.Whole is not null)
            .Select(pose => pose.Whole!.Value.Frame)
            .ToList();

        Assert.Equal(Enumerable.Range(0, PoseAnimator.RollFrames), frames.Distinct().Order());
        Assert.All(frames.Zip(frames.Skip(1)), pair => Assert.InRange(Math.Abs(pair.Second - pair.First), 0, 1));
    }

    [Fact]
    public void GroomingMovesThePawSmoothlyWhileTheTailKeepsMoving()
    {
        var poses = Play(KitoState.Groom, PoseAnimator.GroomTicks);
        var paws = poses.Select(pose => pose.WashingPaw!.Value).ToList();

        Assert.Equal(Enumerable.Range(0, PoseAnimator.PawFrames), paws.Distinct().Order());
        Assert.All(paws.Zip(paws.Skip(1)), pair => Assert.InRange(Math.Abs(pair.Second - pair.First), 0, 1));
        Assert.True(poses.Select(pose => pose.Tail).Distinct().Count() > 1);
    }

    [Theory]
    [InlineData(KitoState.Walk, Clip.Walk, PoseAnimator.WalkFrames)]
    [InlineData(KitoState.Chase, Clip.Run, PoseAnimator.RunFrames)]
    [InlineData(KitoState.Sleep, Clip.Sleep, PoseAnimator.SleepFrames)]
    public void LoopsShowEveryFrame(KitoState state, Clip clip, int count)
    {
        var frames = Play(state, 200)
            .Where(pose => pose.Whole?.Clip == clip)
            .Select(pose => pose.Whole!.Value.Frame)
            .Distinct()
            .Order();

        Assert.Equal(Enumerable.Range(0, count), frames);
    }

    private static List<Pose> Play(KitoState state, int ticks)
    {
        var animator = new PoseAnimator(new Random(1));
        var surroundings = new Surroundings { Now = World.Noon };
        return Enumerable.Range(0, ticks).Select(tick => animator.Next(new Scene(state, tick, false, surroundings))).ToList();
    }
}
