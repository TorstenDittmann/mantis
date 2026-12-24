using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 14, by City, with Flight. Up the ramp of the tower into the evening, over the pass once more, and Danforth looks back.</summary>
internal sealed class LastLook() : Chapter(14, "last", "The Last Look", "The city, the pass, the camp. 26 January 1931")
{
    public override string Page => "Danforth has never told me what it was that he saw. It was not of the cubes and caves, he says, but a single glimpse of what lay back of those other mountains which the Old Ones shunned and feared.";
    public override Air Air => new() { SunHeight = 6, SunWay = 280, Wind = new(9, 4), Gusts = .5f, Drift = .3f, Cloud = .2f, Cold = -36 };
    public override string[] Packs => ["deep", "c08"];

    private static readonly Vector3 Rim = new(0, 0, 0), Plane = new(-20, 6, 420), Gap = new(0, 900, 5200);
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    public override Beat[] Beats { get; } = [new("rim", new(0, 0, 0), 3.14f, Out, "last.out"), new("engine", Plane + new Vector3(4, 0, -6), 0, Engine, "last.engine"), new("flight", Plane + new Vector3(4, 0, -4), 3.14f, Flight, "last.flown"), new("letter", new(0, 0, 0), 0, Letter, "last.told")];
    public override Place[] Places() => [new Rough((world, level) =>
    {
        level.Land((x, z) => 6 * Smooth(60, 380, z) + 3200 * Smooth(1400, 5400, z) * Smooth(300, 1900, MathF.Abs(x)) + 850 * Smooth(1200, 5200, z), new(0, 2400), 5200, 16); for (int i = 0; i < 90; i++) { float x = (i * 7919 % 100 - 50) * 9, z = 100 - i * 311 % 90 * 9; if (MathF.Abs(x) < 16 && z > -30) continue; var at = level.On(x, z); level.Stub(at - new Vector3(10, 3, 10), at + new Vector3(10, 6 + i * 13 % 29, 10), Stuff.Stone, i); }
        var p = level.On(Plane.X, Plane.Z); level.Stub(p + new Vector3(-1.4f, 0, -7), p + new Vector3(1.4f, 3, 7), Stuff.Metal);
    })];
    public override void Set(World world) => world.Bring(new Person("danforth", world.Level.On(world.Beat.Feet.X + 2, world.Beat.Feet.Z + 1))).Follow(() => world.Hero.Feet, 2.4f);
    private static IEnumerable<Func<bool>> Out(World w) { w.Play("city", .5f); w.Speak(Lines14.Out, Lines14.West); var plane = w.Level.On(Plane.X + 4, Plane.Z - 6); w.Aim("Back to the plane", plane); yield return w.Near(plane, 4); }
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
    private static IEnumerable<Func<bool>> Letter(World w) { w.Be(new Look(_ => new(0, 900, 0)), cut: true); w.Play("departure", .6f); w.Speak(Lines14.Warning, Lines14.End); yield return w.Hush(); yield return w.After(2); }
}
