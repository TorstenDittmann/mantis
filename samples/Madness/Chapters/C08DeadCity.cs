using Mantis.Rendering;
using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 8, by City. Past the star-shaped rampart, down half a mile of ice faster than anybody wanted, over the roofs with something behind, down a rope into the alleys, and in through an archway.</summary>
internal sealed class DeadCity() : Chapter(8, "city", "The Dead City", "Beyond the mountains, 20,000 feet up. 26 January 1931")
{
    public override Air Air => new() { SunHeight = 23, SunWay = 20, Wind = new(5, 3), Gusts = .4f, Drift = .2f, Cloud = .05f, Cold = -32 };

    // The plane stands near the origin. The rampart is 95 metres on, and then the ice falls 60 metres in 410 to where the roofs begin. North of the lip
    // the alleys lie 14 metres below the ice. City(x, v, y) counts metres behind the lip and metres over the ice sheet.
    private const float Sheet = -60, Lip = -576, Floor = -14;
    private static Vector3 City(float x, float v, float y = Floor) => new(x, Sheet + y, Lip - v);
    public static readonly Vector3 Rampart = new(30, 0, -95), Brink = new(30, 0, -150);
    private static readonly Vector3 Roofs = City(36, -2.2f, 0), Rope = City(40, 80, .9f), Foot = City(40, 81.2f), Square = City(40, 128), Pillar = City(40, 146), Arch = City(50, 163);
    /// <summary>What stands out of the slope: X, Z and radius.</summary>
    private static readonly Vector3[] Fangs = [new(24, -214, 1.6f), new(39, -232, 1.3f), new(30, -262, 2.2f), new(18, -284, 1.5f), new(43, -290, 1.8f), new(33, -330, 1.4f), new(24, -348, 2.4f), new(40, -366, 2), new(31, -396, 1.7f), new(19, -404, 1.4f), new(45, -420, 1.6f), new(27, -442, 2.3f), new(38, -456, 1.5f), new(32, -490, 1.3f), new(21, -506, 1.8f), new(42, -512, 2)];

    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static float Bump(float z, float at, float wide) { float t = MathF.Abs(z - at) / wide; return t >= 1 ? 0 : (1 - t * t) * (1 - t * t); }
    private static bool Inside(float x, float v, float x0, float x1, float v0, float v1) => x > x0 && x < x1 && v > v0 && v < v1;
    private static float Height(float x, float z)
    {
        float v = Lip - z, t = Math.Clamp((-147 - z) / 408, 0, 1), height = Sheet * (.45f * Smooth(-147, -555, z) + .55f * (1 - (1 - t) * (1 - t))), side = MathF.Max(0, MathF.Abs(x - 30) - 13); height += MathF.Min(14, .035f * side * side) * Smooth(-165, -200, z) * Smooth(-560, -520, z) + 1.5f * Bump(z, -310, 9) + 1.9f * Bump(z, -428, 10) + .5f * (Range.Noise(x / 9, z / 9) - .5f) * Smooth(0, 30, -z) * Smooth(-570, -540, z);
        if (Inside(x, v, -70, 130, 0, 230)) height = Sheet + Floor; if (Inside(x, v, 36.5f, 43.5f, 97, 110)) height = Sheet + Floor - 9; return height;
    }

    // Where the wind has swept the ice. On the banks the snow lies in one piece: at their foot, and high up on the side away from the wind.
    private static bool Bare(float x, float z)
    {
        float up = MathF.Abs(x - 30) - 13; if (up < 0) return Range.Noise(x / 8 + 3, z / 19) + .35f * Range.Noise(x / 2.3f, z / 4) > .46f;
        float broad = Range.Noise(x / 34 + 3, z / 52) * .75f + Range.Noise(x / 9, z / 13) * .25f; return broad - .30f * Smooth(6, 0, up) + (x > 30 ? .10f : -.10f) * Smooth(3, 14, up) > .45f;
    }

    public override string[] Packs => ["c08", "land", Matter.Pack("slate"), Matter.Pack("sandstone"), Matter.Pack("glacier"), Matter.Pack("clearice")];
    public override Beat[] Beats { get; } =
    [
        new("landing", new(Ski.X + 3, 0, Ski.Y + 6), 0, Landing, "city.rampart"),
        new("down", new(30, 0, -100), 0, Down, "city.down"),
        new("roofs", Roofs, 0, Over, "city.roofs"),
        new("alleys", Foot, 0, Alleys, "city.rope"),
        new("square", City(40, 118), 0, Fight, "city.fought"),
        new("arch", City(40, 150), 0, Archway, "city.in"),
    ];

    // Each house has stones of its own: as small as a chest or as large as a cart, pale, or black and still as smooth as on the first day.
    private static readonly Cyclopean.Cut Small = new(.62f, .75f) { Tone = new(.92f, .90f, .90f) }, Large = new(1.75f) { Tone = new(.86f, .90f, .96f) }, Pale = new(1.2f, .5f) { Tone = new(1.16f, 1.12f, 1.04f) }, Black = new(2.1f, .12f, true);
    private static readonly Vector2 Ski = new(16, -24); private readonly Rift _rift = new(new(37, -134), new(27, -74), 8); private readonly Loose _loose = new(); private readonly Cyclopean _walls = new() { Way = [City(36, -3, 1.5f), City(36, 80, 2.4f), City(40, 82, -12.5f), City(40, 125, -12.5f), City(30, 146, -12.5f), City(50, 146, -12.5f), City(50, 176, -12.5f)] }; private Watcher? _watcher; private (Being Body, Vector3 Door)? _still; private readonly int[] _stood = new int[15];
    private static readonly string Safe = "010" + "110" + "100" + "110" + "010";
    /// <summary>Where the stones come down, beside the way over the white ice.</summary>
    private static readonly Vector2[] Falling = [new(42.6f, 100.5f), new(41.2f, 103.5f), new(37.3f, 109.5f)];
    public override Place[] Places()
    {
        // The panes over the drowned street: white ice holds, clear ice does not.
        for (int row = 0; row < 5; row++) for (int c = 0; c < 3; c++) _loose.Add($"pane-{row * 3 + c}", City(36 + c * 2.7f, 96 + row * 3, Floor - .3f), City(38.65f + c * 2.7f, 98.95f + row * 3), Stuff.Ice, Safe[row * 3 + c] == '1' ? 2 : 1);
        for (int i = 0; i < 3; i++) _loose.Add($"roof-{i}", City(Falling[i].X - 1, Falling[i].Y - .8f, 3), City(Falling[i].X + 1, Falling[i].Y + .8f, 4.4f));
        _loose.Add("late", City(38.4f, 93, 3), City(40.2f, 91.4f, 4.3f)); for (int i = 0; i < 5; i++) _loose.Add($"bridge-{i}", City(20 + i * 8, 147.3f, -8.4f), City(28 + i * 8, 144.7f, -7.5f)); for (int i = 0; i < 3; i++) _loose.Add($"bridge-pillar-{i}", City(39.2f, 146.8f, Floor + i * 1.85f), City(40.8f, 145.2f, Floor + 1.85f + i * 1.85f));
        return [_walls, new Parked(Ski), _rift, new Rough((world, level) => Lay(level)), _loose, new Megalopolis(Range.Landing, new(-130, -1000, 150, 60)), new Mountains(Range.Landing, new(-560, -980, 600, 180), sink: 140), new Menagerie("oldone")];
    }

    /// <summary>The star-shaped rampart at the landing place. Its gaps lie to the north and to the south.</summary>
    public static void Star(Level level, Cyclopean walls, Vector3 at, Func<float, float, Vector3>? on = null)
    {
        for (int i = 0; i < 10; i++) if (i is not (0 or 4)) { float a = i * .628f, b = a + .628f; Vector3 P(float t, int k) { float r = k % 2 == 0 ? 45 : 20; return at + new Vector3(r * Exact.SinCos(t).Sin, 0, -r * Exact.SinCos(t).Cos); } var (p, q) = (P(a, i), P(b, i + 1)); walls.Wall(level, on ?? level.On, new(p.X, p.Z), new(q.X, q.Z), 3.3f, 1.5f, i + 3); }
    }

    private void Lay(Level level)
    {
        level.Land(Height, new(20, -400), 660, 2, (x, z) => z is < -150 and > Lip && Bare(x, z) ? Stuff.Ice : Stuff.Snow); Planes.Lay(level, level.On(Ski.X, Ski.Y), 0, PlaneLook.Light);
        // Five points, three hundred feet from tip to tip, with walls five feet thick and eleven feet high. One gap to the south, one to the north.
        Star(level, _walls, Rampart);
        // A row of great columns stood along the slope. The ice has broken them off.
        foreach (var f in Fangs) _walls.Stump(level, level.On(f.X, f.Y), f.Z * .8f, 1.6f + f.Z * 3.4f * Masonry.Hash((int)f.X, 5, 88) + f.Z * .8f, f.X);
        void Block(float x0, float x1, float v0, float v1, float top, Stuff stuff = Stuff.Stone, float low = Floor - 2, Cyclopean.Cut? cut = null) 
        {
            if (stuff is Stuff.Stone or Stuff.Rock) _walls.Add(level, City(x0, v1, low), City(x1, v0, top), Sheet + Floor, top > 2 && x0 != 49.05f, cut); else level.Stub(City(x0, v1, low), City(x1, v0, top), stuff);
        }
        void Bridge(float x0, float x1, float v0, float v1, float top, float from, float to) => _walls.Lintel(level, City(x0, v1, top - .85f), City(x1, v0, top), City(0, to).Z, City(0, from).Z);
        // The roofs that lead over the first alleys, and what bridges the gaps.
        Block(28, 44, 5, 22, 0); Bridge(35.2f, 36.8f, -1, 6, .1f, .4f, 5); Block(25, 43, 24.5f, 38.5f, .3f); Bridge(33.5f, 34.6f, 21, 25.5f, .25f, 22, 24.5f); Block(29, 47, 40, 56, .9f); Bridge(35.4f, 36.7f, 37.5f, 41, .6f, 38.5f, 40); Block(31, 49, 64, 80, .9f);
        // Finials like bound sheaves, as tall as something that stands.
        foreach (var (x, v, y) in ((float, float, float)[])[(29, 20.5f, 0), (43, 7, 0), (26.5f, 26, .3f), (41.5f, 37, .3f), (30.5f, 54, .9f), (45.5f, 42, .9f), (45.5f, 54, .9f), (32.5f, 66, .9f), (47.5f, 78, .9f), (13, 14, 3), (58, 30, 5), (11, 48, 2.5f)]) _walls.Sheaf(level, City(x, v, y));
        foreach (var f in Stones) _walls.Sheaf(level, level.On(f.X, f.Y));
        // Higher houses to both sides, the alley between two of them, the square and the wall with the archway.
        for (int k = 0; k < 4; k++) { Block(2, 22, 4 + k * 20, 20 + k * 20, k switch { 0 => 3, 1 => 6, 2 => 15, _ => 11 }, cut: k switch { 0 => Large, 2 => Small, _ => null }); Block(52, 72, 3 + k * 20, 20 + k * 20, k switch { 0 => 5, 1 => 12, 2 => 9, _ => 13 }, cut: k switch { 1 => Small, 2 => Pale, 3 => Large, _ => null }); Block(-24, -3, 6 + k * 21, 22 + k * 21, 12 + k * 31 % 23); Block(78, 98, 4 + k * 22, 22 + k * 22, 9 + k * 41 % 29); }
        // From the rope down the walls are a hundred to a hundred and fifty feet high, and what is left of the sky is a strip with bridges across it.
        Block(14, 36, 84, 124, 29, cut: Small); Block(44, 66, 84, 124, 23, cut: Large); foreach (var (v, wide, y) in ((float, float, float)[])[(93.1f, 1.5f, 4.1f), (99.5f, 2.2f, 17), (104.4f, 1.6f, 4.2f), (113, 2.6f, 11), (120, 1.6f, 18)]) _walls.Lintel(level, City(36, v + wide, y - 1.1f), City(44, v, y), 36, 44, east: true);
        // Around the square stand a star with five points, a drum of black polished stone, and a cone that carries five needles.
        Block(0, 20, 126, 166, 3); Block(60, 82, 126, 166, 5, cut: Black); Block(20, 49.05f, 164, 190, 17, cut: Pale); Block(50.95f, 80, 164, 190, 17, cut: Pale); Block(49.05f, 50.95f, 164, 190, 17, low: Floor + 3.05f, cut: Pale);
        void On(float x, float v, float y, float high, Vector2[] plan, float top, Cyclopean.Cut? cut = null, bool ruin = false) => _walls.Tower(level, City(x, v, y), high, plan, top, cut, ruin);
        On(10, 146, -6, 43, Cyclopean.Round(5, 12, .55f, MathF.PI / 2), .8f, Large, true); On(10, 146, 28, 21, Cyclopean.Round(10, 4.5f), .8f, Small, true);
        On(71, 146, -4, 39, Cyclopean.Round(16, 10.5f), .86f, Black); On(71, 146, 34.8f, 9, Cyclopean.Round(16, 7), .9f, Black); On(71, 146, 43.7f, 16, Cyclopean.Round(16, 4.4f), .55f, Black, true);
        On(49, 177, 8, 55, Cyclopean.Round(9, 12.5f, .88f), .6f, Large); On(49, 177, 62.8f, 34, Cyclopean.Round(5, 2.3f), .12f, Small); for (int k = 0; k < 5; k++) { var (sin, cos) = Exact.SinCos(k * MathF.Tau / 5); On(49 + 4.9f * sin, 177 + 4.9f * cos, 62.8f, k switch { 1 => 9, 3 => 15, _ => 24 }, Cyclopean.Round(5, 1.9f), k is 1 or 3 ? .6f : .12f, Small, k is 1 or 3); }
        // On the houses beside the roofs: a cone, and a cube with a star on it.
        On(62, 33, 3, 34, Cyclopean.Round(8, 7, .86f), .55f, null, true); On(12, 53, 6, 17, Cyclopean.Round(4, 7, 1, MathF.PI / 4), 1, Large); On(12, 53, 22.9f, 2.2f, Cyclopean.Round(5, 6.5f, .5f), .95f, Small); On(12, 73, 2, 36, Cyclopean.Round(14, 7), .8f, Large, true);
        Block(-10, 14, 86, 122, 17); Block(66, 90, 88, 122, 19);
        _walls.Slope(level, City(23, 127), City(23, 143.6f, -7.5f), 3.6f); Block(20, 26, 143.4f, 149, -7.5f, Stuff.Rock, -8.5f); Heap(level);
        Block(31, 33.5f, 133, 135.5f, Floor + 1.3f, Stuff.Rock); Block(51, 54, 136, 138, Floor + 1.1f, Stuff.Rock); Block(46, 48, 153, 155, Floor + 1.4f, Stuff.Rock);
        level.Zones.Add(new("alley", City(14, 125, -16), City(66, 80, 3), "alley") { Shelter = .8f }); level.Zones.Add(new("square", City(20, 164, -16), City(60, 125, 4), "alley") { Shelter = .5f }); level.Zones.Add(new("arch", City(49, 190, -16), City(51, 164, -10), "tunnel") { Shelter = 1 });
    }

    // What came down from the crests lies in the corners of the square.
    private void Heap(Level level)
    {
        foreach (var (x, v, wide, n) in ((float, float, float, int)[])[(26, 158, 5, 13), (56.5f, 157.5f, 4, 9), (56.5f, 129.5f, 4, 9), (25, 129.5f, 3, 6)]) for (int i = 0; i < n; i++)
        {
            float H(int k) => Masonry.Hash((int)(x * 3) + i, (int)v, 3300 + k); float a = H(0) * 6.28f, r = MathF.Sqrt(H(1)) * wide * .5f, half = .35f + .75f * H(2) * H(2), up = MathF.Max(0, 1.5f - r * .8f) * H(3); var at = City(x + r * MathF.Sin(a), v + r * MathF.Cos(a), Floor + up); _walls.Add(level, at - new Vector3(half * 1.3f, .6f, half), at + new Vector3(half * 1.3f, half * 1.1f, half), -1000, false);
        }
    }

    // Three of these fit in the bag, and what stays behind is not there when it is needed.
    private static readonly (string Id, string Text, Action<World> Give)[] Load =
    [
        ("rifle", "Take the seal rifle, ten rounds", w => w.Arms.Give(Weapon.Rifle, 10)), ("rounds", "Take twelve more revolver rounds", w => w.Arms.Give(Weapon.Revolver, 12)), ("flares", "Take six flares", w => w.Arms.Give(Weapon.Flare, 6)),
        ("dynamite", "Take three sticks of dynamite", w => w.Arms.Give(Weapon.Dynamite, 3)), ("furs", "Take the second set of furs", _ => { }),
    ];
    public override void Set(World world)
    {
        (_third, _spare, _wiped, _still) = (null, null, false, null);         world.Arms.Give(Weapon.Revolver, 18); world.Arms.Give(Weapon.Axe, 0); foreach (var item in Load) if (world.Facts.Contains("city.took." + item.Id)) item.Give(world); world.Needs.Paper = 40;
        world.Bring(new Person("danforth", world.Level.Floor(world.Beat.Feet + new Vector3(1.4f, 1, .4f)))).Follow(() => world.Hero.Feet, 2.6f);
    }

    // The track of somebody who walks beside the player, only where the player does not look, and the standing stone that is none.
    private sealed class Third(Vector3 at) { public Vector3 At = at; public int Steps; }
    private Third? _third; private OldOne? _spare; private bool _wiped;
    private static readonly Vector2[] Stones = [new(24.4f, -109), new(35.4f, -117), new(24, -125), new(36, -139)]; private static readonly Vector2 Spare = new(24.6f, -135);
    public override void Tick(World world)
    {
        if (_third is { } third) { var way = world.Hero.Feet - third.At; way.Y = 0; float far = Exact.Length(way); if (far > .62f) { way = Exact.Scale(way, 1 / far); third.At = world.Hero.Feet; int n = third.Steps++; var side = new Vector3(-way.Z, 0, way.X); world.Say("print", world.Hero.Feet - Exact.Scale(way, 3.4f) + Exact.Scale(side, 1.7f + (n % 2) * .5f), way, 1, "nobody", "star"); } }
        // Nobody sees it go.
        if (_wiped && _spare is { } it2) { var to = it2.Feet - world.Hero.Feet; to.Y = 0; if (Vector3.Dot(world.Hero.Forward, to) < .45f * Exact.Length(to)) { world.Beings.Remove(it2); for (int i = 0; i < 12; i++) world.Say("print", it2.Feet + new Vector3(.3f * i + (i % 2) * .5f, 0, -1 - i * .9f), new(.3f, 0, -1), 1, "nobody", "star"); _spare = null; _wiped = false; } }
        _watcher?.Tick(world); var feet = world.Hero.Feet; if (_still is { } it && feet.Z < it.Door.Z - 3.5f && world.Hero.Forward.Z < 0) { world.Beings.Remove(it.Body); world.Say("scrape", it.Door, Vector3.UnitX, .7f, "watcher", "ice"); _still = null; } float v = Lip - feet.Z, y = feet.Y - Sheet; if (world.Role is Walk && v is > 95 and < 112 && y < Floor - 3 || world.Role is Walk && v is > .5f and < 80 && y < -6) { world.Lose("fell"); return; }
        if (world.Role is not Walk || v is < 96 or > 111 || MathF.Abs(y - Floor) > .4f) return; int row = (int)((v - 96) / 3), c = Math.Clamp((int)((feet.X - 36) / 2.7f), 0, 2), at = row * 3 + c; if (row > 4 || Safe[at] == '1' || !_loose.Holds($"pane-{at}")) return;
        int stood = ++_stood[at]; if (stood is 6 or 26 or 44) world.Say("crack", feet, Vector3.UnitY, stood / 40f, "pane", "ice"); if (stood > 58) _loose.Drop(world, $"pane-{at}");
    }

    private static IEnumerable<Func<bool>> Landing(World w)
    {
        w.Play("city", .7f); w.Speak(Lines08.Landed); int took = Load.Count(i => w.Facts.Contains("city.took." + i.Id)); var spots = new Vector3[] { new(3, .7f, 2.6f), new(3.7f, .7f, 2.8f), new(4.4f, .7f, 3.1f), new(4.9f, .7f, 3.8f), new(2.3f, .7f, 2.8f) }.Select(p => p + new Vector3(Ski.X, 0, Ski.Y)).ToArray();
        for (int i = 0; i < Load.Length; i++) { var item = Load[i]; w.Level.Add(new("take." + item.Id, w.Level.On(spots[i].X, spots[i].Z) + new Vector3(0, spots[i].Y, 0), item.Text, x => { x.Know("city.took." + item.Id); item.Give(x); took++; }) { Grip = "take", When = _ => took < 3 }); }
        while (took < 3) { int before = took; string next = Load.First(i => !w.Facts.Contains("city.took." + i.Id)).Id; w.Aim($"Three things fit in the bag. {(took == 0 ? "" : took == 1 ? "Two more. " : "One more. ")}", handle: "take." + next); yield return () => took > before; }
        // A print in the snow, on the way that nobody has gone.
        var print = w.Level.On(33, -49); w.Level.Add(new("print", print + new Vector3(0, .15f, 0), "Kneel down to the mark in the snow") { Hold = 1, Grip = "wipe" }); w.Aim("Go to the star-shaped rampart", handle: "print"); yield return w.Done("print"); w.Speak(Lines08.Print);
        var inside = w.Level.On(Rampart.X, Rampart.Z); var me = (DeadCity)w.Chapter;
        // They leave two tracks. Whoever turns round finds a third one beside them, and it ends a few steps behind.
        me._third = new(w.Hero.Feet); w.Aim("Look at the star-shaped rampart", inside, way: [w.Level.On(37, -72)]); yield return w.Near(w.Level.On(37, -72), 4); w.Find<Person>("danforth")!.Stop(); w.Aim("Look back at your tracks", w.Level.On(34, -48)); yield return () => w.Hero.Forward.Z > .75f; me._third = null; w.Rest(); w.Say("hush", w.Hero.Feet, Vector3.UnitY, 4); w.Play("dread", .4f); yield return w.After(3.2f); w.Find<Person>("danforth")!.Follow(() => w.Hero.Feet, 2.6f);
        w.Aim("Look at the star-shaped rampart", inside); yield return w.Near(inside, 16); w.Speak(Lines08.Rampart); yield return w.Near(inside, 5); yield return w.Hush();
        // Inside the star every step comes back from the walls. One comes back too much.
        w.Speak(Lines08.Steps); int still = 0; w.Rest(); yield return () => (still = w.Hero.Speed < .2f ? still + 1 : 0) > 50; var behind = w.Hero.Feet - Exact.Scale(w.Hero.Forward, 9); for (int i = 0; i < 3; i++) { w.Say("step", behind, Vector3.UnitY, .9f - i * .1f, "nobody", "snow"); yield return w.After(.55f); } yield return w.Hush();
        // Nothing here has carried a man before. The crust tears open between the two of them, and what lies below it is a long way down.
        me._rift.Run(); w.Play("danger", .6f); w.Say("gasp", w.Find<Person>("danforth")!.Head, default, 1, "danforth"); yield return w.After(2.6f); w.Play("city", .5f);
    }

    private static IEnumerable<Func<bool>> Down(World w)
    {
        w.Play("city", .5f); var brink = w.Level.On(Brink.X, Brink.Z); var me = (DeadCity)w.Chapter;
        // Standing stones line the way to the edge, like bound sheaves. There is one more of them than there will be.
        var spare = new OldOne("stone", w.Level.On(Spare.X, Spare.Y)); spare.Put(spare.Feet, MathF.PI * .8f); w.Bring(spare.Act("frozen")); me._spare = spare; var stone = w.Level.On(Stones[1].X, Stones[1].Y) + new Vector3(-.4f, 1.3f, 0);
        w.Level.Add(new("stone", stone, "Wipe the snow off the standing stone") { Hold = 1.4f, Grip = "wipe" }); w.Aim("Look at the standing stones", handle: "stone"); yield return w.Done("stone"); me._wiped = true;
        w.Aim("Look down at the city", brink); w.Speak(Lines08.Walk); yield return w.Near(brink, 1.5f);
        // The crust breaks, and the ice below it is as smooth as glass.
        var friend = w.Find<Person>("danforth")!; friend.Stop(); w.Say("crack", brink, Vector3.UnitY, 1, "crust", "ice"); w.Aim("Stop before the edge"); w.Play("danger", .8f); w.Be(new Slide(Height, Fangs, -535, Lip + .4f)); float along = brink.Z, fast = 3; float line = 34;
        yield return () =>
        {
            // He is ahead on the same rope, and he has no axe.
            if (w.Role is not Slide) return true; fast += ((along > w.Hero.Feet.Z - 11 ? 5 : 0) + Math.Clamp((-w.Hero.Feet.Z + 14 + along) * .8f, -4, 9) - .1f * fast) * World.Dt; along = MathF.Max(Lip - .6f, along - MathF.Max(2, fast) * World.Dt); float clear = 34; foreach (var f in Fangs) if (MathF.Abs(along - 8 - f.Y) < 10 && MathF.Abs(clear - f.X) < f.Z + 2) clear = f.X + (clear > f.X ? 1 : -1) * (f.Z + 2); line += (clear - line) * .05f; friend.Put(new(line, Height(line, MathF.Max(Lip + .1f, along)), along), 0); return false;
        };
        w.Say("scream", friend.Head, default, 1, "danforth"); w.Play("danger", 1); var edge = new Vector3(w.Hero.Feet.X, Sheet + .1f, Lip); w.Be(new Rescue("danforth", edge, City(36, -4, 0))); w.Aim("Pull Danforth up"); yield return w.Walking(); friend.Follow(() => w.Hero.Feet, 2.2f); w.Rest(); yield return w.Hush();
    }

    private static IEnumerable<Func<bool>> Over(World w)
    {
        var me = (DeadCity)w.Chapter; w.Play("dread", .5f); var body = (OldOne)w.Bring(new OldOne("watcher", w.Level.Floor(City(-5, 30, 24), 1, 14))); body.Act("stand"); var watcher = me._watcher = new(w, body, City(-5, 30, 20)); w.Speak(Lines08.Roof);
        w.Aim("Cross the roofs. One of you must look back", City(36, 50, .9f), way: [City(36, 3, .1f), City(35, 18, 0), City(34, 23.2f, .25f), City(35.5f, 34, .3f), City(36, 39.2f, .6f)]); yield return w.After(3); watcher.Awake = true; yield return w.Near(City(36, 50, .9f), 6);
        // The stone that would bridge the alley has to be pushed, and pushing takes both eyes away.
        watcher.Gusts = true; w.Level.Add(new("slab", City(38, 54.6f, 1.6f), "Push the slab over the alley", x => { x.Say("impact", City(38, 60, 1), Vector3.UnitY, 3, "slab", "stone"); x.Level.Stub(City(37.3f, 65, .4f), City(38.7f, 55, .95f)); }) { Hold = 5, Grip = "push" }); w.Aim("Push the slab over the alley", handle: "slab"); yield return w.Done("slab");
        w.Aim("Fix the rope at the far edge", handle: null, at: City(40, 78, .9f), way: [City(38, 57, .9f), City(38, 65.5f, .9f)]); yield return w.Near(City(40, 78, .9f), 5); w.Level.Add(new("rope", Rope + new Vector3(0, .8f, .6f), "Fix the rope") { Hold = 1.6f, Grip = "turn" }); w.Aim("Fix the rope", handle: "rope"); yield return w.Done("rope");
        // Danforth goes first. Nobody else looks now.
        watcher.Alone = true; var friend = w.Find<Person>("danforth")!; friend.Stop(); w.Aim("Look back until Danforth is down", body.Feet); for (int i = 0; i < 240; i++) { friend.Put(Exact.Lerp(Rope + new Vector3(0, 0, -.6f), Foot + new Vector3(2, 0, -1), i / 240f), 0); yield return () => true; if (i % 40 == 0) w.Say("rope", Rope, -Vector3.UnitY, .5f, "danforth", "runs"); yield return w.After(.016f); }
        w.Level.Add(new("down", Rope + new Vector3(0, .5f, .5f), "Go down the rope") { Grip = "take" }); w.Aim("Go down the rope", handle: "down"); yield return w.Done("down"); watcher.Awake = false; w.Beings.Remove(body); me._watcher = null; w.Blow(w.Chapter.Air, 3);
        w.Rest(); w.Say("piping", Rope + new Vector3(0, 2, 2), Vector3.UnitY, 1, "watcher"); w.Be(new Descend(Rope, Foot, new(0, 0, -1), 7.5f)); yield return w.Walking(); w.Speak(Lines08.Piping);
    }

    private static IEnumerable<Func<bool>> Alleys(World w)
    {
        var me = (DeadCity)w.Chapter; w.Play("city", .3f); w.Speak(Lines08.Below);
        // First they see where they are: at the bottom of a cleft a hundred and thirty feet deep. Something goes over one of the bridges up there.
        w.Rest(); w.Aim("Look up", City(40, 91, 4)); int up = 0; yield return () => w.Hero.Forward.Y > .42f || ++up > 420; w.Say("scrape", City(40, 113, 11), Vector3.UnitX, 1, "watcher", "stone"); w.Say("sift", City(40, 111.6f, 10), -Vector3.UnitY, 1, "bridge", "snow"); yield return w.After(1.8f);
        w.Aim("Cross the ice. The white ice holds", City(40, 116), way: [City(40, 92), City(40, 97.5f), City(39.2f, 100.5f), City(37.4f, 103.5f), City(37.6f, 106.5f), City(40, 109.5f), City(40, 112)]);
        // Something stands in one of the doors. Whoever has gone past it and looks back finds the door empty.
        var door = me._walls.Door(City(36, 90)); var still = new OldOne("door", door + new Vector3(-1.25f, 0, 0)); still.Put(still.Feet, MathF.PI / 2); w.Bring(still.Act("frozen")); me._still = (still, door);
        // Somebody went in there, on five toes, and did not come out.
        yield return w.After(.1f); for (int i = 0; i < 27; i++) { float t = i / 26f; var at = Exact.Lerp(City(41, 116), door + new Vector3(.6f, 0, 0), t); at.X += 3 * t * (1 - t); w.Say("print", at + new Vector3(i % 2 * .5f - .25f, 0, 0), new(-t * t, 0, 1), 1, "nobody", "star"); }
        // It is above them, and it lets stones fall.
        for (int i = 0; i < 3; i++) { float from = 97 + i * 3.6f; yield return () => Lip - w.Hero.Feet.Z > from || Lip - w.Hero.Feet.Z > 112; var at = City(Falling[i].X, Falling[i].Y); w.Say("scrape", at + new Vector3(0, 18, 0), -Vector3.UnitY, 1, "watcher", "stone"); yield return w.After(.5f); me._loose.Drop(w, $"roof-{i}", new(0, -2, 0)); yield return w.After(1.6f); int hit = (int)((Falling[i].Y - 96) / 3) * 3 + (int)((Falling[i].X - 36) / 2.7f); if (me._loose.Drop(w, $"pane-{hit}")) w.Say("smash", at, Vector3.UnitY, 1, "pane", "ice"); }
        // The wind stops as if somebody held their breath. Then one more stone comes down, where the player was a moment ago.
        yield return w.Near(City(40, 115), 3); w.Say("hush", w.Hero.Feet, Vector3.UnitY, 5); w.Rest(); yield return w.After(3); me._loose.Drop(w, "late", new(0, -2, 0)); yield return w.After(1.5f); yield return w.Hush();
    }

    private static IEnumerable<Func<bool>> Fight(World w)
    {
        var me = (DeadCity)w.Chapter; w.Play("dread", .8f); w.Aim("Cross the square", Arch, way: [City(40, 134), City(43, 141), City(45.5f, 150)]); yield return w.Near(Square, 5);
        // It has gone ahead of them over the roofs, and sits on the bridge of stone that one has to pass below. A little snow falls from there.
        Perch On(float x) => new(City(x, 146, -7.5f), City(x, 143.5f)); var above = On(44); var hunter = (OldOne)w.Bring(new OldOne("hunter", above.At, 3).Attack(6)); hunter.Fight.Ambush(above); hunter.Fight.Hunts = true; for (int x = 28; x <= 52; x += 8) w.Fray.Perches.Add(On(x)); w.Say("creak", above.At, -Vector3.UnitY, .8f, "hunter");
        yield return () => w.Hero.Flat(above.At) < 6 || hunter.Life < 6; w.Rest(); w.Play("fight", 1); w.Say("piping", hunter.Head, Vector3.UnitY, 2, "hunter");
        float strength = 3; int warned = 0, when = 0; bool half = false;
        yield return () =>
        {
            if (me._loose.Holds("bridge-pillar-1"))
            {
                foreach (var cue in w.Cues) { float far = Exact.Length(cue.At - (Pillar + new Vector3(0, 2.5f, 0))); if (cue.Name == "impact" && cue.Who == "hero" && far < 3.2f) strength -= MathF.Max(.4f, cue.Strength); else if (cue.Name == "blast" && far < 6) strength = 0; }
                // Wounded, it goes up, and the old stones have carried enough.
                if (!half && hunter.Life < 3.4f) { half = true; strength = MathF.Min(strength, .5f); when = w.Tick; w.Say("sift", Pillar + new Vector3(0, 6, 0), Vector3.UnitX, 1, "bridge", "snow"); w.Say("creak", Pillar + new Vector3(0, 5, 0), Vector3.UnitY, 1, "bridge", "stone"); } else if (half && w.Tick - when > 60 * 5) strength = 0;
                if (strength <= 0 && warned == 0) { warned = w.Tick; w.Say("crack", Pillar + new Vector3(0, 5, 0), Vector3.UnitY, 3, "bridge", "stone"); w.Speak(Lines08.Bridge); }
                if (warned > 0 && w.Tick - warned > 75) { me._loose.Drop(w, "bridge"); w.Fray.Perches.Clear(); w.Say("blast", Pillar + new Vector3(0, 3, 0), -Vector3.UnitY, 1.5f, "bridge", "stone"); }
            }
            return hunter.Dead;
        };
        w.Play("", 0); yield return w.After(2.5f); w.Speak(Lines08.Two); yield return w.Hush(); int still = 0; yield return () => (still = w.Hero.Speed < .2f ? still + 1 : 0) > 40 || Exact.Length(w.Hero.Feet - Arch) < 14 || w.Tick % 900 == 0;
        // It is dead. And there is a step again.
        for (int i = 0; i < 2; i++) { w.Say("step", City(40, 112), Vector3.UnitY, 1, "nobody", "ice"); yield return w.After(.6f); }
    }

    private static IEnumerable<Func<bool>> Archway(World w)
    {
        w.Play("wonder", .4f); w.Aim("Look for an open door", Arch); yield return w.Near(Arch, 15);
        // They stop. Somebody above the arch stops a little later.
        w.Rest(); w.Speak(Lines08.Quiet); int still = 0; yield return () => (still = w.Hero.Speed < .2f ? still + 1 : 0) > 40; w.Say("hush", w.Hero.Feet, Vector3.UnitY, 5); for (int i = 0; i < 4; i++) { w.Say("step", City(43 + i * 1.5f, 165, 9), Vector3.UnitY, 1 - i * .1f, "nobody", "stone"); yield return w.After(.7f); } yield return w.Hush(); w.Aim("Look for an open door", Arch); yield return w.Near(Arch, 5); w.Speak(Lines08.Arch); w.Level.Add(new("paper", Arch + new Vector3(-1.4f, 1.1f, 0), "Drop a piece of paper", x => x.Needs.Paper--) { Grip = "write" }); w.Aim("Drop a piece of paper", handle: "paper"); yield return w.Done("paper"); w.Aim("Go in", City(50, 174), way: [City(50, 161.8f)]); yield return w.Near(City(50, 174), 2); w.Rest();
    }
}

/// <summary>The plane that brought them, on its skis at the edge of the city. It is not there while somebody flies it.</summary>
internal sealed class Parked(Vector2 at) : Place
{
    public override void Lay(World world, Level level) { }
    public override IEnumerable<float> Load(World world) => Planes.Ready(PlaneLook.Light);
    public override void Draw(Scene scene, World world, in Sight sight) { if (world.Role is not Fly && Vector2.Distance(new(sight.Eye.X, sight.Eye.Z), at) < 400) Planes.Draw(scene, Planes.Standing(world.Level.On(at.X, at.Y), 0), PlaneLook.Light); }
}
