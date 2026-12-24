using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 14, by City, with Flight. Up the ramp of the tower into the evening, over the pass once more, and Danforth looks back.</summary>
internal sealed class LastLook() : Chapter(14, "last", "The Last Look", "The city, the pass, the camp. 26 January 1931")
{
    public override Air Air => new() { SunHeight = 6, SunWay = 280, Wind = new(9, 4), Gusts = .5f, Drift = .3f, Cloud = .2f, Cold = -36 };
    public override string[] Packs => ["deep", "c08"];

    private static readonly Vector3 Rim = new(0, 0, 0), Plane = new(-14, 5, 250), Gap = new(0, 900, 5200);
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    public override Beat[] Beats { get; } = [new("rim", new(0, 0, 0), 3.14f, Out, "last.out"), new("engine", Plane + new Vector3(4, 0, -6), 0, Engine, "last.engine"), new("flight", Plane + new Vector3(4, 0, -4), 3.14f, Flight, "last.flown"), new("letter", new(0, 0, 0), 0, Letter, "last.told")];
    public override Place[] Places() => [new Rough((world, level) =>
    {
        level.Land((x, z) => 5 * Smooth(40, 220, z) + 3200 * Smooth(1400, 5400, z) * Smooth(300, 1900, MathF.Abs(x)) + 850 * Smooth(1200, 5200, z), new(0, 2400), 5200, 16); for (int i = 0; i < 90; i++) { float x = (i * 7919 % 100 - 50) * 9, z = 60 - i * 311 % 90 * 9; if (MathF.Abs(x) < 22 && z > -30) continue; var at = level.On(x, z); level.Stub(at - new Vector3(10, 3, 10), at + new Vector3(10, 6 + i * 13 % 29, 10), Stuff.Stone, i); }
        var p = level.On(Plane.X, Plane.Z); level.Stub(p + new Vector3(-1.4f, 0, -7), p + new Vector3(1.4f, 3, 7), Stuff.Metal);
    })];
    public override void Set(World world) => world.Bring(new Person("danforth", world.Level.On(world.Beat.Feet.X + 2, world.Beat.Feet.Z + 1))).Follow(() => world.Hero.Feet, 2.4f);
    /// <summary>Where Danforth stops to look at the mountains, and the mist behind them that comes out of the ground.</summary>
    private static readonly Vector2[] Stops = [new(-3, 62), new(-12, 124), new(-6, 186)];
    private static IEnumerable<Func<bool>> Out(World w)
    {
        w.Play("city", .5f); w.Speak(Lines14.Out); w.Arms.Give(Weapon.Revolver, 12); w.Arms.Give(Weapon.Flare, 3); var friend = w.Find<Person>("danforth")!; var plane = w.Level.On(Plane.X + 4, Plane.Z - 6); float mist = -34; int stop = 0, born = 0; bool held = false; w.Blow(w.Air with { Mist = .15f }, 20);
        w.Aim("Back to the plane", plane); yield return () =>
        {
            // What was below comes up behind them. It is as fast as a man who walks.
            float back = MathF.Min(w.Hero.Feet.Z, friend.Feet.Z); mist = MathF.Max(mist + 2.15f * World.Dt, back - 46); if (w.Tick % 50 == 0) w.Say("mist", w.Level.On(friend.Feet.X, mist), Vector3.UnitZ, Math.Clamp(1.4f - (back - mist) / 40, .2f, 1.4f), "mist");
            if (back < mist) { w.Lose("mist"); return true; }
            if (!held && stop < Stops.Length && friend.Feet.Z > Stops[stop].Y)
            {
                held = true; int now = stop; friend.Stop().Face(() => new(-3000, 900, friend.Feet.Z)); w.Say("stops", friend.Head, default, 1, "danforth"); if (now == 0) w.Speak(Lines14.West);
                w.Level.Add(new($"drag-{now}", friend.Feet + new Vector3(0, 1.2f, 0), "Drag him on", x => { held = false; stop++; friend.Face(null).Follow(() => x.Hero.Feet, 1.4f, 4.4f); x.Say("tear", friend.Head, default, .6f, "danforth"); x.Aim("Back to the plane", plane); }) { Hold = .7f + now * .5f, Grip = "pull" }); w.Aim("Drag Danforth away from it", handle: $"drag-{now}");
                // Something small is always faster than the rest.
                if (now > 0) for (int i = 0; i < now + 1; i++) { var shed = w.Bring(new Shed($"stray-{born++}", w.Level.On(friend.Feet.X - 9 + i * 13, friend.Feet.Z - 24))); (shed.Foe, shed.Life, shed.Fierce) = (true, 1, (3.4f, .15f)); }
            }
            return !held && stop == Stops.Length && w.Hero.Flat(plane) < 4;
        };
        w.Rest();
    }
    // Danforth warms the engine, and what came up the ramp behind them has to be kept away for as long as that takes.
    private static IEnumerable<Func<bool>> Engine(World w)
    {
        w.Arms.Give(Weapon.Rifle, 25); w.Arms.Give(Weapon.Flare, 6); w.Arms.Give(Weapon.Dynamite, 4); w.Play("fight", 1); w.Speak(Lines14.Engine); w.Aim("Keep them away from the plane"); for (int i = 0; i < 8; i++) { var shed = w.Bring(new Shed($"shed-{i}", w.Level.On(-44 + i * 11 % 60, Plane.Z - 46))); (shed.Foe, shed.Life, shed.Fierce) = (true, 1, (4, .12f)); yield return w.After(2.5f); }
        yield return w.Won(); w.Rest(); yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> Flight(World w)
    {
        w.Play("danger", .8f); w.Speak(Lines14.Fly, Lines14.Scream); w.Aim("Bring the plane through the pass", Gap); w.Be(new Fly([w.Level.On(Plane.X, Plane.Z) + new Vector3(0, 2, 0), new(0, 120, 1100), new(0, 700, 3200), Gap, Gap + new Vector3(0, 40, 1200)], 90), cut: true); yield return w.Walking(); w.Rest(); yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> Letter(World w) { w.Be(new Look(_ => new(0, 900, 0)), cut: true); w.Play("departure", .6f); w.Speak(Lines14.Warning, Lines14.Sail, Lines14.Mother, Lines14.Danforth, Lines14.End); yield return w.Hush(); yield return w.After(2); }
}
