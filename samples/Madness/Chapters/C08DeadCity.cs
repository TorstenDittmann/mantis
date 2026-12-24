using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 8, by City. Down from the plane, past the star-shaped rampart, half a mile over the ice between the roofs, and in through an archway.</summary>
internal sealed class DeadCity() : Chapter(8, "city", "The Dead City", "Beyond the mountains, 20,000 feet up. 26 January 1931")
{
    public override string Page => "We landed at half past twelve on a smooth, hard snowfield. Before us the towers stood out of the ice as far as the eye could follow, and nothing had walked there since before there were men.";
    public override Air Air => new() { SunHeight = 17, SunWay = 20, Wind = new(5, 3), Gusts = .4f, Drift = .2f, Cloud = .05f, Cold = -32 };

    // The origin is where the plane stands. The rampart is 180 metres on, the first roofs 640 and 30 metres lower, the archway in an alley at 900.
    public static readonly Vector3 Rampart = new(40, 0, -180), Edge = new(0, -28, -640), Alley = new(46, -30, -780), Arch = new(44, -30, -905);
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static float Height(float x, float z) => -28 * Smooth(-230, -620, z) - 2 * Smooth(-660, -760, z) + 1.5f * MathF.Sin(x * .03f + 1) * MathF.Sin(z * .021f) * Smooth(0, 60, -z);

    public override Beat[] Beats { get; } =
    [
        new("landing", new(6, 0, 4), 0, Landing, "city.rampart"),
        new("down", new(20, 0, -215), 0, Down, "city.down"),
        new("alleys", Edge, 0, Alleys, "city.rope"),
        new("arch", Alley + new Vector3(0, 0, -30), 0, Archway, "city.in"),
    ];
    public override Place[] Places() => [new Rough((world, level) =>
    {
        level.Land(Height, new(0, -480), 640, 2); level.Stub(level.On(0, 0) + new Vector3(-1.4f, 0, -7), level.On(0, 0) + new Vector3(1.4f, 3, 7), Stuff.Metal);
        // Five points, three hundred feet from tip to tip, with walls five feet thick and eleven feet high.
        for (int i = 0; i < 10; i++) if (i is not (0 or 4)) { float a = i * .628f, b = a + .628f; Vector3 P(float t, int k) { float r = k % 2 == 0 ? 45 : 20; return Rampart + new Vector3(r * MathF.Sin(t), 0, -r * MathF.Cos(t)); } var (p, q) = (P(a, i), P(b, i + 1)); var m = level.On((p.X + q.X) / 2, (p.Z + q.Z) / 2); float half = (q - p).Length() / 2; level.Stub(m - new Vector3(half, 1, .75f), m + new Vector3(half, 3.3f, .75f), Stuff.Stone, MathF.Atan2(q.Z - p.Z, q.X - p.X)); }
        // Blocks and towers that rise out of the ice sheet, with alleys between them.
        for (int i = -5; i <= 6; i++) for (int k = 0; k < 9; k++) { float x = i * 34 + 10, z = -668 - k * 34; if (x is > 30 and < 62) continue; var at = level.On(x, z); float half = 12.5f, tall = 8 + (i * 37 + k * 91 & 31) * 1.3f; level.Stub(at - new Vector3(half, 6, half), at + new Vector3(half, tall, half), Stuff.Stone, (i + k) % 3 * .08f); }
        var e = level.On(Arch.X, Arch.Z - 8); level.Stub(e + new Vector3(-14, -2, -12), e + new Vector3(-.95f, 24, 6), Stuff.Stone); level.Stub(e + new Vector3(.95f, -2, -12), e + new Vector3(14, 24, 6), Stuff.Stone); level.Stub(e + new Vector3(-.95f, 3, -12), e + new Vector3(.95f, 24, 6), Stuff.Stone);
        var pile = level.On(Alley.X, Alley.Z); level.Stub(pile + new Vector3(-13, -1, -4), pile + new Vector3(13, 5.4f, 4), Stuff.Rock);
    })];
    public override void Set(World world) { world.Arms.Give(Weapon.Revolver, 30); world.Arms.Give(Weapon.Axe, 0); world.Arms.Give(Weapon.Flare, 4); world.Bring(new Person("danforth", world.Level.Floor(world.Beat.Feet + new Vector3(2, 2, 2)))).Follow(() => world.Hero.Feet, 2.6f); }
    private static IEnumerable<Func<bool>> Landing(World w)
    {
        w.Play("city", .7f); w.Needs.Paper = 40; w.Speak(Lines08.Landed); w.Level.Add(new("camera", w.Level.On(3, 2) + new Vector3(0, 1.2f, 0), "Take the camera, the rope and the torches") { Hold = .8f, Grip = "take" }); w.Aim("Pack what you can carry", handle: "camera"); yield return w.Done("camera");
        var inside = w.Level.On(Rampart.X, Rampart.Z); w.Aim("Look at the star-shaped rampart", inside, way: [w.Level.On(60, -125), w.Level.On(53, -153)]); yield return w.Near(inside, 14); w.Speak(Lines08.Rampart); yield return w.Hush();
    }
    private static IEnumerable<Func<bool>> Down(World w) { w.Play("city", .5f); var edge = w.Level.On(Edge.X + 46, Edge.Z); w.Speak(Lines08.Walk); w.Aim("Walk down to the city", edge, way: [w.Level.On(45, -206), w.Level.On(52, -222)]); yield return w.Near(edge, 8); w.Speak(Lines08.Print); yield return w.Hush(); }
    private static IEnumerable<Func<bool>> Alleys(World w)
    {
        var foot = w.Level.On(Alley.X, Alley.Z + 5.5f); w.Aim("Find a way between the towers", foot, way: [w.Level.On(46, -690)]); yield return w.Near(foot, 3);
        w.Level.Add(new("rope", foot + new Vector3(0, 1.8f, -1.2f), "Climb over the fallen wall", x => { x.Hero.Place(x, x.Level.On(Alley.X, Alley.Z - 9), 0); x.Find<Person>("danforth")?.Put(x.Level.On(Alley.X + 2, Alley.Z - 8), 0); }) { Hold = 2, Grip = "take" }); w.Aim("Climb over the fallen wall", handle: "rope"); yield return w.Done("rope"); w.Speak(Lines08.Piping); yield return w.Hush();
        // It has followed them over the roofs.
        w.Play("fight", 1); w.Bring(new OldOne("hunter", w.Level.On(Alley.X, Alley.Z - 60), 3).Attack(6)); yield return w.Won(); w.Play("city", .4f);
    }
    private static IEnumerable<Func<bool>> Archway(World w) { var arch = w.Level.On(Arch.X, Arch.Z); w.Play("wonder", .4f); w.Aim("Look for an open door", arch); yield return w.Near(arch, 3); w.Speak(Lines08.Arch); w.Aim("Go in", w.Level.On(Arch.X, Arch.Z - 12)); yield return w.Near(w.Level.On(Arch.X, Arch.Z - 12), 2); w.Rest(); }
}
