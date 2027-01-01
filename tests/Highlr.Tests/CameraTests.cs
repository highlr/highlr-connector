using Xunit;

namespace Highlr.Tests;

/// <summary>The player's camera: which one may be on a stream, and when it is.</summary>
public sealed class CameraTests : IDisposable
{
    private static readonly Camera Webcam = new("Webcam", "Webcam:{a}"), Another = new("Another", "Another:{b}");
    private readonly Filming filming = new();
    private readonly Scratch scratch = new();

    /// <summary>What OBS opens it with; null while it's off.</summary>
    private int? Size => (int?)filming.In(PageSays.Setup with { Sources = [.. PageSays.Setup.Sources, PageSays.Camera] }).Camera?.Settings["res_type"];

    public void Dispose() => scratch.Dispose();

    [Fact]
    public void ThePlayerSaysYesToACameraOnce()
    {
        var home = scratch.At("home");
        var allowed = new Allowed(home);
        Assert.Equal([Webcam, Another], allowed.Among([Webcam, Another]));
        allowed.Add(Webcam);
        Assert.Equal([Webcam with { Allowed = true }, Another], allowed.Among([Webcam, Another]));
        Kept.Save(home, new() { [Another.Id] = Another.Name }); // no page can say it for them
        Assert.Equal([Webcam.Id], new Allowed(home).Ids);
        Assert.Equal([Another, Webcam with { Allowed = true, There = false }], new Allowed(home).Among([Another])); // pulled out: it's still the one they picked
        scratch.Write("home/cameras.json", "{ half a fi");
        Assert.Empty(new Allowed(home).Ids);
    }

    [Fact]
    public void ItIsOnWhileItMayBe()
    {
        Assert.Null(Size);
        Look(0, blind: false);
        Assert.Equal(1, Size);
        Look(1, blind: false, there: false);
        Assert.Null(Size);
        Assert.Equal(PageSays.Setup.Sources.Length, filming.In(PageSays.Setup).Sources.Length); // the rest goes on
    }

    [Fact]
    public void OneWithoutAPictureIsOpenedAgainEveryOtherTimeAsItLikes()
    {
        foreach (var (second, blind, size) in new[] { (0, true, 1), (7, true, 1), (8, true, 0), (15, true, 0), (16, true, 1), (24, true, 0), (25, false, 0), (90, false, 0) })
        {
            Look(second, blind);
            Assert.Equal((second, size), (second, Size));
        }

        Look(91, blind: true); // another program has it now
        Look(98, blind: true);
        Assert.Equal(0, Size);
        Look(98, blind: true, there: false); // pulled out, and in again: that takes its time too
        Look(100, blind: true);
        Look(107, blind: true);
        Assert.Equal(0, Size);
        Look(108, blind: true);
        Assert.Equal(1, Size);
    }

    /// <summary>Whatever there is here: each has a name, and an id of its own that OBS takes apart at the colon.</summary>
    [Fact]
    public void TheCamerasOfThisPcAreListed()
    {
        var all = Hardware.Cameras();
        Assert.All(all, camera => Assert.Equal((true, 2), (camera.Name.Length > 0, camera.Id.Split(':').Length)));
        Assert.Equal(all.Count, all.DistinctBy(camera => camera.Id).Count());
    }

    private void Look(double second, bool blind, bool there = true) => filming.Look(there, blind, TimeSpan.FromSeconds(second));
}
