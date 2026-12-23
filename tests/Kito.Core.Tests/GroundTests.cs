namespace Kito.Core.Tests;

public class GroundTests
{
    private static readonly ScreenArea Area = new(0, 0, 1920, 1032);

    [Theory]
    [InlineData(500, 500)]
    [InlineData(-300, 0)]
    [InlineData(5000, 1760)]
    public void StandsOnBottomEdgeInsideTheSides(double left, double expectedLeft)
    {
        Assert.Equal((expectedLeft, 872), Ground.Place(left, 160, 160, Area));
    }

    [Fact]
    public void WorksOnMonitorLeftOfThePrimary()
    {
        var area = new ScreenArea(-1280, 200, 0, 1000);

        Assert.Equal((-160, 840), Ground.Place(50, 160, 160, area));
    }

    [Fact]
    public void UsesLeftEdgeWhenAreaIsNarrowerThanKito()
    {
        var area = new ScreenArea(10, 0, 100, 500);

        Assert.Equal((10, 340), Ground.Place(50, 160, 160, area));
    }
}
