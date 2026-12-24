using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 5, by Ice, with Flight. No word from Lake. Dyer turns the dial all morning, and then flies seven hundred miles toward a city that hangs in the air.</summary>
internal sealed class Silence() : Chapter(5, "silence", "Silence", "McMurdo Sound. 25 January 1931")
{
    public override string Page => "We had heard nothing from Lake's party. At three in the morning the wind was so strong that I could not sleep, and I tried to reach him. Nothing answered but the storm.";
    public override Air Air => new() { SunHeight = 11, SunWay = 30, Wind = new(7, 3), Drift = .4f, Cloud = .4f, Cold = -18 };
    public override string[] Packs => ["c01", "c05"];

    public override Beat[] Beats { get; } = [new("wireless", new(0, 0, 3), 0, Wireless, "silence.none"), new("northwest", new(30, 0, 0), 0, Northwest, "silence.flown")];
    public override Place[] Places() => [new Rough((world, level) =>
    {
        level.Land((x, z) => 2 * MathF.Sin(x * .011f) * MathF.Cos(z * .009f) + 900 * Math.Clamp((-z - 9000) / 9000, 0, 1) * (.5f + .5f * MathF.Sin(x * .0007f)), new(0, -9000), 15000, 32); var at = level.On(0, 0); level.Zones.Add(new("cabin", at + new Vector3(-3, -.5f, -3), at + new Vector3(3, 2.6f, 5), "tent") { Shelter = 1, Warmer = 18 });
        level.Room(at + new Vector3(-3, .3f, -3), at + new Vector3(3, 2.6f, 5), Stuff.Cloth, southDoor: 1.2f, doorHigh: 2, thick: .1f); level.Stub(at + new Vector3(-1, .3f, -2.8f), at + new Vector3(1, 1.1f, -2), Stuff.Wood); level.Stub(at + new Vector3(28, 0, -8), at + new Vector3(30, 2.8f, 4), Stuff.Metal);
    })];
    public override void Set(World world) { world.Bring(new Person("danforth", world.Level.On(1.6f, 1) + new Vector3(0, .3f, 0))); world.Bring(new Person("ropes", world.Level.On(26, 3))); }
    private static IEnumerable<Func<bool>> Wireless(World w)
    {
        var set = w.Level.On(0, -2.4f) + new Vector3(0, 1.3f, 0); w.Aim("Try to reach Lake", set); yield return w.Near(set, 2.4f); w.Speak(Lines05.Call); w.Be(new Job("Turn the dial", set, 14, "static")); yield return w.Walking(); w.Speak(Lines05.Nothing, Lines05.Go); yield return w.Hush();
        var plane = w.Level.On(27, -2); w.Aim("Go to the plane", plane, way: [w.Level.On(0, 8), w.Level.On(24, 8)]); yield return w.Near(plane, 3);
    }
    private static IEnumerable<Func<bool>> Northwest(World w)
    {
        w.Play("awe", .5f); w.Be(new Fly([w.Level.On(30, 0) + new Vector3(0, 2, 0), new(30, 60, -900), new(-400, 1400, -5000), new(-900, 2200, -11000), new(-300, 1900, -17000), new(0, 1500, -20000)], 150), cut: true); w.Blow(w.Air with { Wind = new(18, 8), Gusts = .9f, Cloud = .7f }, 30); w.Aim("Fly northwest", new(0, 1500, -20000)); w.Speak(Lines05.Flight, Lines05.Mirage, Lines05.Mirage2); yield return w.Walking();
    }
}
