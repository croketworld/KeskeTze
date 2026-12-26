namespace KeskeTze.Window.Tests;

public class WindowPlaceTests
{
    private static readonly Rectangle Large = new(0, 0, 1920, 1040);
    private static readonly Rectangle Small = new(0, 0, 1024, 720);
    private static readonly Rectangle OnTheLeft = new(-1366, 0, 1366, 728);

    [Fact]
    public void AWindowThatFitsStaysWhereItIs()
    {
        var wanted = new Rectangle(100, 50, 1440, 900);

        Assert.Equal(wanted, WindowPlace.Fit(wanted, Large));
    }

    [Fact]
    public void AWindowThatIsTooBigFillsTheFreePart()
    {
        Assert.Equal(Small, WindowPlace.Fit(new Rectangle(-208, -66, 1440, 900), Small));
        Assert.Equal(OnTheLeft, WindowPlace.Fit(new Rectangle(-1400, -20, 1440, 900), OnTheLeft));
    }

    [Fact]
    public void AWindowPartlyOutsideOnlyMoves() =>
        Assert.Equal(new Rectangle(24, 20, 1000, 700), WindowPlace.Fit(new Rectangle(60, 40, 1000, 700), Small));
}
