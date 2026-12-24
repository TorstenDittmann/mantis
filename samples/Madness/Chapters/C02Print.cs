using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 2, by Ice. Drill, blast and drive dogs through pressure ridges, until Lake finds a print in slate that is older than any foot.</summary>
internal sealed class Print() : Chapter(2, "print", "The Print", "The southern base, 86° 7′ South. December 1930")
{
    public override string Page => "Pabodie's drill was light, portable, and quick. It opened rock that no one had ever seen, and in the slate of the fourth boring Lake found a queer triangular striated marking about a foot in greatest diameter.";
    public override Air Air => new() { SunHeight = 24, SunWay = 20, Wind = new(5, 1), Drift = .25f, Cold = -22 };

    private static readonly Vector3 Drill = new(0, 0, -14), Plunger = new(9, 0, 10), Crack = new(30, 0, -520), Pit = new(60, 0, -900);
    private static float Height(float x, float z) => 1.2f * MathF.Sin(x * .05f) * MathF.Cos(z * .04f) + (z < -120 && z > -860 ? 3.2f * MathF.Pow(MathF.Abs(MathF.Sin(z * .06f + x * .02f)), 6) * Math.Clamp(MathF.Abs(x - 30 * MathF.Sin(z * .01f)) / 14, 0, 1) : 0);

    public override Beat[] Beats { get; } =
    [
        new("drill", new(0, 0, 4), 0, Drilling, "print.blast"),
        new("ridges", new(12, 0, -60), 0, Ridges, "print.ridges"),
        new("dogs", Crack + new Vector3(0, 0, 12), 0, Dogs, "print.dogs"),
        new("slab", Pit + new Vector3(-6, 0, 24), 0, Slab, "print.found"),
    ];
    public override Place[] Places() => [new Rough((world, level) =>
    {
        level.Land(Height, new(20, -450), 640, 2); foreach (var (x, z) in (ReadOnlySpan<(float, float)>)[(-3, -18), (4, -17), (0, -21), (55, -905), (63, -908), (58, -912)]) { var at = level.On(x, z); level.Stub(at - new Vector3(2, 1, 1.5f), at + new Vector3(2, 1.4f, 1.5f), Stuff.Rock, x); }
        level.Stub(level.On(9, 10) - new Vector3(.2f, .5f, .2f), level.On(9, 10) + new Vector3(.2f, .5f, .2f), Stuff.Wood); level.Stub(level.On(-12, 6) - new Vector3(3, .5f, 2), level.On(-12, 6) + new Vector3(3, 2.4f, 2), Stuff.Cloth);
    })];
    public override void Set(World world)
    {
        world.Bring(new Person("pabodie", world.Level.On(2, -9))); world.Bring(new Person("lake", world.Level.On(57, -896), 2)); world.Bring(new Person("atwood", world.Level.On(-6, 2))); for (int i = 0; i < 7; i++) world.Bring(new Dog($"dog-{i}", world.Level.On(12 + i % 2, -64 - i)));
    }
    private static IEnumerable<Func<bool>> Drilling(World w)
    {
        var drill = w.Level.Floor(Drill with { Y = 5 }); w.Aim("Help Pabodie with the drill", drill); yield return w.Near(drill, 2.4f); w.Speak(Lines02.Drill); w.Be(new Job("Drill", drill, 12, "drill")); yield return w.Walking();
        w.Level.Add(new("charge", drill + new Vector3(0, .3f, 0), "Lower the dynamite") { Hold = 1.5f, Grip = "take" }); w.Aim("Lower the dynamite into the hole", handle: "charge"); yield return w.Done("charge");
        w.Level.Add(new("plunger", w.Level.Floor(Plunger with { Y = 5 }), "Push the plunger") { Hold = .4f, Grip = "pull" }); w.Aim("Get back to the plunger", handle: "plunger"); yield return w.Done("plunger"); w.Say("blast", drill, Vector3.UnitY, 3); w.Speak(Lines02.Blast); yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> Ridges(World w) { var crack = w.Level.On(Crack.X, Crack.Z); w.Be(new Sledge(crack, 7)); w.Aim("Take the dogs to Lake, through the ridges", crack); yield return w.Walking(); }
    private static IEnumerable<Func<bool>> Dogs(World w)
    {
        w.Say("crack", w.Level.On(Crack.X, Crack.Z), Vector3.UnitY, 2); w.Speak(Lines02.Crevasse); w.Play("danger", .8f); var trace = w.Level.On(Crack.X + 2, Crack.Z - 3); w.Aim("Hold the sledge", trace); yield return w.Near(trace, 2.2f); w.Be(new Job("Pull", trace, 7, "haul")); yield return w.Walking(); w.Speak(Lines02.Lost); yield return w.Hush();
        var pit = w.Level.On(Pit.X - 6, Pit.Z + 24); w.Be(new Sledge(pit, 7)); w.Aim("Drive on to Lake", pit); yield return w.Walking();
    }
    private static IEnumerable<Func<bool>> Slab(World w)
    {
        var slab = w.Level.On(Pit.X - 3, Pit.Z) + new Vector3(0, .7f, 0); w.Level.Stub(slab - new Vector3(.5f, .7f, .3f), slab + new Vector3(.5f, 0, .3f), Stuff.Rock); w.Level.Add(new("slab", slab, "Brush the slate clean") { Hold = 3, Grip = "wipe" }); w.Aim("Find Lake at his boring", handle: "slab"); yield return w.Done("slab");
        w.Play("wrong", .5f); w.Speak(Lines02.Print, Lines02.West, Lines02.Doubt); w.Rest(); yield return w.Hush();
    }
}
