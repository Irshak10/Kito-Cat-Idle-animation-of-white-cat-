namespace Kito.Core.Tests;

public class IdleAnimatorTests
{
    private const int TwoMinutes = 120 * IdleAnimator.TicksPerSecond;

    private static List<Pose> Play(int seed, int ticks = TwoMinutes)
    {
        var animator = new IdleAnimator(new Random(seed));
        return Enumerable.Range(0, ticks).Select(_ => animator.Advance()).ToList();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void UsesEveryFrameAndNoOthers(int seed)
    {
        var poses = Play(seed, 5 * TwoMinutes);

        Assert.Equal(Enumerable.Range(0, IdleAnimator.TailFrames), poses.Select(p => p.Tail).Distinct().Order());
        Assert.Equal([0, 1], poses.Select(p => p.Body).Distinct().Order());
        Assert.Equal(Enum.GetValues<HeadFrame>(), poses.Select(p => p.Head).Distinct().Order());
        Assert.Equal(
            Enumerable.Range(0, IdleAnimator.RollFrames),
            poses.Where(p => p.Roll is not null).Select(p => p.Roll!.Value).Distinct().Order());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TailAndRollMoveSmoothly(int seed)
    {
        foreach (var (before, after) in Play(seed).Pairwise())
        {
            if (before.Roll is { } from && after.Roll is { } to)
            {
                Assert.InRange(Math.Abs(to - from), 0, 1);
            }
            else if (before.Roll is null && after.Roll is null && before.HeadDrop < 2 && after.HeadDrop < 2)
            {
                Assert.InRange(Math.Abs(after.Tail - before.Tail), 0, 1);
            }
        }
    }

    [Fact]
    public void FirstRollStartsAfterThirtyToSixtySeconds()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var start = Play(seed).FindIndex(p => p.Roll is not null) / (double)IdleAnimator.TicksPerSecond;
            Assert.InRange(start, 30, 61);
        }
    }

    [Fact]
    public void StopRollingReturnsToSittingAtOnce()
    {
        var animator = new IdleAnimator(new Random(1));
        while (animator.Advance().Roll is null)
        {
        }

        animator.StopRolling();

        Assert.False(animator.IsRolling);
        Assert.Null(animator.Advance().Roll);
    }

    [Fact]
    public void SameSeedGivesSameAnimation()
    {
        Assert.Equal(Play(7), Play(7));
    }
}

file static class PoseExtensions
{
    public static IEnumerable<(Pose Before, Pose After)> Pairwise(this List<Pose> poses) => poses.Zip(poses.Skip(1));
}
