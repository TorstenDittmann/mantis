using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 5, by Ice, with Flight. No word from Lake. Dyer turns the dial all morning, and then flies seven hundred miles toward a city that hangs in the air.</summary>
internal sealed class Silence() : Chapter(5, "silence", "Silence", "The southern base, 86° 7' South. 25 January 1931")
{
    public override Air Air => new() { SunHeight = 11, SunWay = -80, Wind = new(7, 3), Drift = .4f, Cloud = .4f, Cold = -18 };
    public override string[] Packs => [.. ((string[])["c01", "c05", Matter.Pack("slate"), Matter.Pack("glacier"), .. CampLook.Packs, .. Cockpit.Packs]).Distinct()];

    public override Beat[] Beats { get; } = [new("wireless", new(0, 0, 3), 0, Wireless, "silence.none"), new("northwest", new(30, 0, 0), 0, Flights.Northwest, "silence.up"), new("gale", new(-150, 310, -1750), 0, Flights.Gale, "silence.gale"), new("mirage", new(-420, 940, -4450), 0, Flights.Hanging, "silence.flown")];
    public override Place[] Places() => [new Tempest(), new Mirage(), new Rough((_, level) => level.Land((x, z) => 2 * MathF.Sin(x * .011f) * MathF.Cos(z * .009f) + 900 * Math.Clamp((-z - 9000) / 9000, 0, 1) * (.5f + .5f * MathF.Sin(x * .0007f)), new(0, -9000), 15000, 32)), new Hut(), new Parked(Hut.Stand)];
    public override void Set(World world)
    {
        world.Bring(new Person("danforth", world.Level.On(1.35f, -1.1f) + new Vector3(0, .3f, 0), -.6f)); world.Bring(new Person("pabodie", world.Level.On(-1.7f, -.6f) + new Vector3(0, .3f, 0), .8f)); world.Bring(new Person("ropes", world.Level.On(25, 5))); world.Bring(new Person("mctighe", world.Level.On(26.8f, -4), 1.4f)); world.Bring(new Person("sherman", world.Level.On(27.6f, -1.4f), 2.2f).Act("fold"));
    }
    private static IEnumerable<Func<bool>> Wireless(World w)
    {
        var set = w.Level.On(0, 0) + Hut.Dial; w.Aim("Try to reach Lake", set); yield return w.Near(set, 1.2f);
        // First there is something, in the noise near the end of the dial. Then there is nothing on all of it.
        w.Speak(Lines05.Call); w.Be(new Tune(set, .81f, 2.5f, bare: false)); yield return w.Walking(); w.Speak(Lines05.Signal); w.Aim("Go on turning", set); yield return w.After(1); w.Be(new Tune(set, null, bare: false)); yield return w.Walking(); w.Speak(Lines05.Nothing, Lines05.Go); yield return w.Hush();
        var plane = w.Level.On(27.4f, 1); w.Find<Person>("danforth")?.Follow(() => w.Hero.Feet, 2.4f); w.Speak(Lines05.Poem); w.Aim("Go to the plane", plane, way: [w.Level.On(0, 8), w.Level.On(24, 8)]); yield return w.Near(plane, 3);
    }
}
