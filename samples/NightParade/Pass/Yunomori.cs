using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Homes.Opening;
using static MantisProject.Homes.Things;

namespace MantisProject.Pass;

/// <summary>
/// The village of the bath keepers. Eleven houses live from one hot spring, and one reads from the black ground between the snow where people are warm.
/// X is east and Z is south, in metres from the middle of the village.
/// </summary>
internal static class Yunomori
{
    private static Place Place => Isle.Of("yunomori");
    internal static Vector3 On(float x, float z, float up = 0) => BathYard.On(x, z, up);
    private static float Dice(int k) => Maker.Dice(k, 990);

    // ---------------------------------------------------------------- the great bath

    private static readonly Vector3 Hall = new(-8, 0, -22);
    private const float Porch = 1.85f, Reach = 2.35f, Eave = 2.62f, Top = 3.72f, Half = 2.55f;
    /// <summary>What the steam that comes through the roof has left of the snow around the vent.</summary>
    private static float Warm(float x, float z) { float d = Sqrt(Pow(Max(0, Abs(x) - 1.3f), 2) + z * z * .7f); return Snow.Smooth(.75f, 2.1f, d + .30f * Maker.Wave(x * 1.6f, z * 1.6f, 991)); }

    private static readonly Lazy<Cottage> Bath = new(() => new(new(61, [Bars, Bars, Door, Door, Bars, Bars]) { Tall = true, Wall = Looks.Lime, Boards = Looks.Sootboard, Deep = 4, Opens = true, Sturdy = true, Snowy = true, Steep = .62f }, Place.At + Hall, 0, Front, Warm));
    private static void Front(Maker m, Maker fine)
    {
        float z = 3.6f, end = z + Reach; var wood = new Vector3(.72f, .64f, .56f);
        // A porch with a gable of its own, on two posts that everybody has touched.
        foreach (int s in (int[])[-1, 1])
        {
            m.Slab(Looks.Granite, new(s * Porch, .06f, end - .25f), new(.52f, .30f, .52f), .2f, null, 6); m.Timber(Looks.Pillar, new(s * Porch, .18f, end - .25f), new(s * Porch, Eave + .12f, end - .25f), .19f, .19f, Vector3.UnitX, null, .004f, default, .016f); m.Timber(Looks.Smoked, new(s * Porch, Eave + .10f, z - .1f), new(s * Porch, Eave + .10f, end + .15f), .17f, .20f, Vector3.UnitX, wood, .005f);
            for (float q = z + .1f; q <= end + .32f; q += .36f) m.Timber(Looks.Cedar, new(0, Top - .10f, q), new(s * (Half - .04f), Eave - .06f, q), .06f, .08f, Vector3.UnitZ, wood, .001f);
            m.Flat(Looks.Shingle, new(0, Top - .02f, z - .3f), new(0, 0, Reach + .75f), new(s * Half, Eave - Top, 0), Vector3.UnitY, null, 4, 8); m.Flat(Looks.Reed, new(0, Top - .05f, z - .3f), new(0, 0, Reach + .75f), new(s * Half, Eave - Top, 0), -Vector3.UnitY, new(2.2f, 2, 1.8f), 4, 4); m.Timber(Looks.Smoked, new(0, Top - .02f, end + .42f), new(s * (Half + .04f), Eave - .06f, end + .42f), .22f, .05f, new(s * (Top - Eave), Half, 0), wood * 1.1f, .003f);
            Snow.Icicles(fine, new(s * (Half - .02f), Eave - .04f, z + .9f), new(s * (Half - .02f), Eave - .04f, end + .40f), .55f, 70 + s, .09f);
        }
        m.Timber(Looks.Smoked, new(-Porch - .35f, Eave + .14f, end - .25f), new(Porch + .35f, Eave + .14f, end - .25f), .24f, .18f, Vector3.UnitY, wood, .006f); m.Timber(Looks.Smoked, new(0, Eave + .25f, end - .25f), new(0, Top - .12f, end - .25f), .16f, .13f, Vector3.UnitX, wood, .004f); m.Timber(Looks.Smoked, new(0, Top - .10f, z - .2f), new(0, Top - .10f, end + .40f), .15f, .17f, Vector3.UnitX, wood, .005f);
        // Behind the king post a board of lime, and before it the sign that means hot water everywhere.
        m.Sheet(Looks.Lime, (u, v) => { float x = (u * 2 - 1) * 1.75f, high = Max(.02f, (Top - Eave - .30f) * (1 - Abs(x) / 1.95f)); return new(x, Eave + .24f + v * high, end - .31f); }, 24, 6, Vector3.UnitZ, (u, v) => new(u * 3.5f, v), (_, v) => new(Vector3.One * (.85f - .15f * v), 1));
        // Three steps of stone, hollow where one treads, with the wooden shoes of those who are inside.
        m.Slab(Looks.Granite, new(0, .08f, z + .95f), new(3.3f, .34f, .85f), 0, null, 7, p => .12f * Exp(-p.X * p.X * 3)); m.Slab(Looks.Granite, new(.05f, .02f, z + 1.75f), new(3.7f, .24f, .70f), .01f, null, 7, p => .10f * Exp(-p.X * p.X * 3));
        for (int i = 0; i < 4; i++) foreach (int s in (int[])[-1, 1]) Put(fine, new(-1.15f + i * .42f + s * .055f, .245f, z + .88f + .05f * Dice(i + 5)), PI / 2 + .12f * (Dice(i * 3 + s) - .5f), Clog);
        Noren(fine, z); Vent(m);
        // Along the wall under the bars: tubs, a bench, brooms, and a shovel for the snow.
        Put(m, new(-3.1f, .04f, z + .62f), 0, q => Bench(q, 1.7f)); Put(m, new(-5.0f, .04f, z + .45f), .6f, q => Tub(q, .33f, .62f, false, .85f)); Put(m, new(3.0f, .04f, z + .38f), .2f, q => Jar(q, .70f)); Put(m, new(3.75f, .04f, z + .26f), .1f, Broom, -.10f); Put(m, new(4.35f, .02f, z + .30f), 0, Shovel, -.12f);
    }
    private static void Bench(Maker m, float l) { m.Timber(Looks.Floor, new(-l / 2, .41f, 0), new(l / 2, .41f, 0), .32f, .05f, Vector3.UnitZ, null, .003f); foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Floor, new(s * l * .38f, 0, 0), new(s * l * .38f, .39f, 0), .26f, .045f, Vector3.UnitZ, new(.8f, .75f, .7f), .002f); } m.Timber(Looks.Floor, new(-l * .38f, .20f, 0), new(l * .38f, .20f, 0), .06f, .03f, Vector3.UnitY, new(.8f, .75f, .7f), .002f); }
    /// <summary>A shoe of wood on two teeth, for snow and mud. It points along X.</summary>
    private static void Clog(Maker m) { m.Box(Looks.Hinoki, new(.225f, .020f, .090f), new Vector3(0, .062f, 0), new(.9f, .78f, .66f), .008f); foreach (float x in (float[])[-.055f, .050f]) m.Box(Looks.Hinoki, new(.022f, .055f, .092f), new Vector3(x, .028f, 0), new(.7f, .6f, .52f), .003f); foreach (int s in (int[])[-1, 1]) m.Cord(Looks.Dyed, .0048f, new Vector3(.070f, .072f, 0), new Vector3(.030f, .100f, s * .024f), new Vector3(-.030f, .072f, s * .040f)); }
    internal static void Shovel(Maker m) { m.Log(Looks.Hinoki, new(0, .30f, 0), new(0, 1.35f, 0), .017f, .016f, default, new(.85f, .75f, .65f), .03f, 8); m.Sheet(Looks.Hinoki, (u, v) => new((u - .5f) * (.34f - .06f * v), v * .40f, .03f * Pow(u * 2 - 1, 2) + .012f), 10, 10, Vector3.UnitZ, (u, v) => new(v * .4f, u * .3f)); m.Sheet(Looks.Hinoki, (u, v) => new((u - .5f) * (.34f - .06f * v), v * .40f, .03f * Pow(u * 2 - 1, 2) - .006f), 10, 10, -Vector3.UnitZ, (u, v) => new(v * .4f, u * .3f)); }

    private static readonly Vector2[] Bow = [new(.17f, .12f), new(.12f, .34f), new(.13f, .56f), new(.19f, .74f), new(.24f, .56f), new(.36f, .37f), new(.55f, .27f), new(.74f, .31f), new(.86f, .46f), new(.83f, .63f), new(.69f, .74f), new(.52f, .73f), new(.41f, .63f)], Stem = [new(.54f, .05f), new(.585f, .28f), new(.575f, .54f), new(.50f, .77f), new(.33f, .95f)];
    private static Vector2 Round(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));
    /// <summary>Whether a point of a square lies on the brush strokes of ゆ, hot water.</summary>
    internal static bool Yu(float x, float y)
    {
        static float Off(Vector2[] line, Vector2 p) { float best = 9; for (int i = 0; i + 1 < line.Length; i++) for (int k = 0; k < 6; k++) { Vector2 a = line[Math.Max(0, i - 1)], b = line[i], c = line[i + 1], d = line[Math.Min(line.Length - 1, i + 2)]; best = Min(best, Vector2.Distance(Round(a, b, c, d, k / 6f), p) - .012f * Sin((i + k / 6f) / line.Length * PI)); } return best; }
        var at = new Vector2(x, y); return x is > -.05f and < 1.05f && y is > -.05f and < 1.05f && (Off(Bow, at) < .046f || Off(Stem, at) < .050f);
    }
    /// <summary>The curtain in the door. Five panels, blue, and old at the lower edge where every head has pushed it aside.</summary>
    private static void Noren(Maker m, float z)
    {
        const float wide = 3.36f, drop = 1.02f, y = 2.24f; m.Bamboo(Looks.Bamboo, new(-1.78f, y, z + .22f), new(1.78f, y, z + .22f), .017f); const int panels = 5; float w = wide / panels;
        for (int p = 0; p < panels; p++)
        {
            int k = p; float lift = .05f * Dice(p + 20), blown = .10f * Dice(p + 30) + .03f; m.Sheet(Looks.Indigo, (u, v) => new(-wide / 2 + k * w + u * (w - .008f) + .010f * Sin(v * 3 + k), y + .020f - v * (drop - lift), z + .22f + blown * v * v + .020f * Sin(u * 7 + k * 2) * v), 60, 90, Vector3.UnitZ, (u, v) => new(u * w, v * drop), (u, v) =>
            {
                float x = (k + u) * w - wide / 2, fall = v * drop; return Yu(x / .78f + .5f, (fall - .13f) / .78f) ? new(3.6f, 2.5f, 1.25f, 1) : new(Vector3.One * .42f * (1.10f - .30f * v + .25f * Maker.Wave(x * 5, fall * 5, 992) * v), 1);
            });
        }
    }
    /// <summary>The small roof on the ridge through which the bath breathes.</summary>
    private static void Vent(Maker m)
    {
        float y = Bath.Value.Roof(0) - .10f; var wood = new Vector3(.62f, .56f, .50f); foreach (int x in (int[])[-1, 0, 1]) foreach (int z in (int[])[-1, 1]) m.Timber(Looks.Damp, new(x * 1.1f, y - .3f, z * .46f), new(x * 1.1f, y + .80f, z * .46f), .11f, .11f, null, wood, .004f);
        foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Damp, new(-1.35f, y + .80f, s * .46f), new(1.35f, y + .80f, s * .46f), .11f, .12f, Vector3.UnitZ, wood, .004f); for (int k = 0; k < 6; k++) m.Timber(Looks.Damp, new(-1.1f, y + .14f + k * .11f, s * .47f), new(1.1f, y + .14f + k * .11f, s * .47f), .12f, .014f, new(0, -.8f, s), wood * 1.1f, .001f); m.Flat(Looks.Shingle, new(-1.65f, y + 1.24f, 0), new(3.3f, 0, 0), new(0, -.46f, s * .98f), Vector3.UnitY, null, 6, 3); m.Flat(Looks.Reed, new(-1.65f, y + 1.21f, 0), new(3.3f, 0, 0), new(0, -.46f, s * .98f), -Vector3.UnitY, new(2, 1.8f, 1.6f), 6, 2); }
        m.Flat(Looks.Dark, new(-1.1f, y - .2f, 0), new(2.2f, 0, 0), new(0, 1, 0), Vector3.UnitZ); m.Flat(Looks.Dark, new(-1.1f, y - .2f, 0), new(2.2f, 0, 0), new(0, 1, 0), -Vector3.UnitZ);
    }

    /// <summary>The warm part of the roof around the vent, as a sheet a little above it.</summary>
    private static readonly Lazy<Mesh> Breath = new(() =>
    {
        const float step = .2f; var v = new List<Vertex>(); var ix = new List<uint>(); for (float x = -4; x < 4; x += step) for (float z = -3; z < 3; z += step) if (Warm(x + step / 2, z + step / 2) < .5f) { uint n = (uint)v.Count; foreach (var (a, b) in ((int, int)[])[(0, 0), (1, 0), (1, 1), (0, 1)]) v.Add(new(new(x + a * step, Bath.Value.Roof(z + b * step) + .35f, z + b * step), Vector3.UnitY, Vector4.One, default)); ix.AddRange([n, n + 2, n + 1, n, n + 3, n + 2]); }
        return new([.. v], [.. ix]);
    });

    // ---------------------------------------------------------------- the village

    private static readonly Lazy<Cottage[]> Village = new(() =>
    [
        House(62, [Bars, Door, Bars, Wall], 17, -23, 0), House(63, [Wall, Bars, Door], 29.5f, -27.5f, .25f, tall: false), House(64, [Bars, Door, Bars], 14.6f, -.2f, PI + Street.Turn), House(65, [Door, Bars, Bars, Wall], 23.6f, -4.6f, PI + Street.Turn), House(66, [Bars, Bars, Door], -27, 9, PI / 2),
        House(67, [Wall, Door, Bars, Bars], -30, 24, PI / 2 + .3f, tall: true), House(68, [Bars, Door, Bars], 32.4f, -8.9f, PI + .42f), House(69, [Bars, Door, Wall], -29, -9, PI / 2), House(70, [Bars, Bars, Door, Bars], 7, -35, .05f, tall: true), House(71, [Door, Bars, Bars], 2, 33, PI - .2f)
    ]);
    /// <summary>The two houses that one can enter: the bath, and the first one in the street.</summary>
    public static Cottage Hall_ => Bath.Value; public static Cottage Fishers => Village.Value[0];
    /// <summary>The house on the other side of the street, whose door is ice one morning. See Tale.Evening.</summary>
    internal static Cottage Icy => Village.Value[2];
    /// <summary>The houses along the street, for the thaw.</summary>
    internal static Cottage[] Houses => Village.Value;
    private static Cottage House(int seed, Opening[] front, float x, float z, float turn, bool tall = false) => new(new(seed, front) { Opens = seed == 62, Tall = tall, Deep = 3 + seed % 2, Wall = seed % 3 == 0 ? Looks.Lime : Looks.Clay, Boards = seed % 2 == 0 ? Looks.Sootboard : Looks.Damp, Sturdy = true, Snowy = true, Rear = true, Steep = .74f + .05f * (seed % 4) }, Place.At + new Vector3(x, 0, z), turn);

    /// <summary>What takes long to make here. See <see cref="Coming"/>.</summary>
    internal static IEnumerable<Action> Parts() { yield return () => _ = Bath.Value; yield return () => _ = Village.Value; yield return () => _ = Yard.Value; foreach (var part in Footbath.Parts()) yield return part; foreach (var part in Field.Parts()) yield return part; yield return Rooms.Ahead; foreach (var part in Cottage.Rows()) yield return part; foreach (var c in Village.Value.Prepend(Bath.Value)) foreach (var part in c.Parts()) yield return part; yield return () => { foreach (var thing in (House[])[Soup, Bathers.Paper, Lamp, Out, BathYard.Flame, BathYard.Eleventh, BathYard.Bar]) while (thing.Ahead()) { } }; }

    public static void Solids(Plan plan)
    {
        Footbath.Solids(plan);
        foreach (var c in Village.Value.Skip(1)) c.House.Solids(c.At, plan); Rooms.Solids(plan); var hall = Bath.Value.At; foreach (int s in (int[])[-1, 1]) hall.Solid(plan, s * Porch, 3.6f + Reach - .25f, .22f, .22f, -.2f, Eave); hall.Solid(plan, 0, 4.55f, 3.3f, .85f, -.2f, .25f); BathYard.Solids(plan); Street.Solids(plan); Field.Solids(plan);
    }

    // ---------------------------------------------------------------- drawing

    private static readonly Lazy<(Mesh[] Near, Mesh[] Fine, Mesh Snow, Mesh Floor, Mesh Street, Mesh Water, Mesh Thaw, Mesh Heavy, Mesh Casts, Mesh Close)> Yard = new(() =>
    {
        var clock = System.Diagnostics.Stopwatch.StartNew(); Maker m = new() { Spare = true }, fine = new() { Spare = true }; var snow = new Snow(); BathYard.Stones(m, fine, snow); BathYard.Rail(m, fine, snow); BathYard.Fence(m, snow); BathYard.Fireplace(m, fine, snow); Bathers.Logs(m); Bathers.Cane(m); BathYard.Prints(snow); Street.Make(m, fine, snow);
        // The porch and the vent carry snow as well.
        snow.At = Bath.Value.At.Place * Matrix4x4.CreateTranslation(-On(0, 0)); const float z = 3.6f; float under(float x, float _) => Top + .02f - Sqrt(x * x + .06f) * (Top - Eave) / Half; snow.Load(-Half - .10f, Half + .10f, z - .1f, z + Reach + .55f, under, .40f, 1010); float y = Bath.Value.Roof(0) + 1.16f; snow.Load(-1.72f, 1.72f, -1.02f, 1.02f, (_, q) => y - Sqrt(q * q + .02f) * .47f, .26f, 1020);
        // Shadows come from plain copies: boulders and snow, what stands (only this one stops the light of the lamps too), and small things.
        var large = m.Shapes(); var small = fine.Shapes(); var loads = snow.Done(); bool Big(Mesh l) => l.Indices.Length > 40_000; var heavy = Lean.Shadow([.. large.Where(Big), loads], .09f, .025f); var casts = Lean.Shadow(large.Where(l => !Big(l)), .16f, .02f); var close = Lean.Shadow(small, .30f, .01f);
        var made = (m.Less(.5f, BathYard.Wet).Done(casts: false), fine.Less(.6f).Done(casts: false), snow.Done(.36f), BathYard.Floor(), BathYard.Street(), BathYard.Water(), BathYard.Thaw(), heavy, casts, close);
        if (Show.Stage != null) Console.Error.WriteLine($"yard: stones {large.Sum(l => l.Indices.Length) / 3000}k, now {made.Item1.Sum(l => l.Indices.Length) / 3000}k; small {small.Sum(l => l.Indices.Length) / 3000}k, now {made.Item2.Sum(l => l.Indices.Length) / 3000}k; snow {loads.Indices.Length / 3000}k, now {made.Item3.Indices.Length / 3000}k; ground {made.Item4.Indices.Length / 3000}k, street {made.Item5.Indices.Length / 3000}k; shadows {heavy.Indices.Length / 3000}k, {casts.Indices.Length / 3000}k and {close.Indices.Length / 3000}k, in {clock.ElapsedMilliseconds} ms");
        return made;
    });
    private static readonly House Lamp = new("yunomori-lamp", (m, _, _) => { Dress.Lantern(m, default, .17f, Looks.Lit, .30f); }, 1), Out = new("yunomori-lamp-out", (m, _, _) => Dress.Lantern(m, default, .17f, Looks.Pane, .30f), 1);
    private static readonly PuffField Steam = new(760, new PuffStyle { Erosion = .55f, Translucency = .75f, Billows = 1.6f, Strokes = 1 });
    private static ParticleEmitter[]? _fire;

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        var middle = On(0, 0); float far = Vector3.Distance(canvas.Eye, middle); if (far > 620 || !Coming.Ready(far)) return; float hour = game.Hour, glow = Homestead.Glow(canvas); bool lit = (hour is > 15.8f or < 7.2f) && !ColdWater.Dark(game); string end = game.Fact("hunt.water");
        Bath.Value.Draw(canvas, lit, lit ? glow * 1.1f : glow); // On a dark day of snow three houses have lit their lamps at noon.
        bool dull = !lit && Skies.Air.Over(game, middle).Snow > .30f; for (int i = 0; i < Village.Value.Length; i++) { bool lamp = lit && Awake(i, hour, Folk.Relief.Fears(game)) && !(end == "bound" && i % 2 == 1) || dull && i is 0 or 1 or 8; var one = Village.Value[i]; one.Draw(canvas, lamp, lamp ? glow * 1.4f : glow); if (lamp && lit && far < 90) AtHome.Draw(canvas, one.House, one.At); } if (lit && far < 90) { AtHome.Draw(canvas, Bath.Value.House, Bath.Value.At); AtHome.Fall(canvas); Threshold(canvas); } if (far > 190) return; Field.Draw(canvas); if (far > 160) return;
        var here = Matrix4x4.CreateTranslation(middle); var (near, fine, snow, floor, street, water, thaw, heavy, casts, close) = Yard.Value; void Add(Mesh mesh, string id, RenderPass passes = RenderPass.Both, int maps = Batch.AllCascades) => canvas.Scene.Batches.Add(new(mesh, [new(here, Vector4.One)]) { StaticTransforms = true, Id = "yunomori-" + id, Passes = passes, ShadowCascades = maps, Layers = id[0] != 'y' || mesh.Indices.Length > 40_000 ? Shades.Fine : 1 });
        // The two near shadow maps end fifteen steps before the eye, so nothing of the yard reaches them from further than eighty.
        for (int i = 0; i < near.Length; i++) Add(near[i], "yard" + i, RenderPass.Color); bool within = Rooms.Within(canvas); if (far < 80) { Add(casts, "yard-casts", RenderPass.Shadow, within ? 0b0001 : 0b0011); Add(heavy, "heavy-casts", RenderPass.Shadow, within ? 0b0001 : 0b0011); } if (far < 60 && !within) for (int i = 0; i < fine.Length; i++) Add(fine[i], "fine" + i, RenderPass.Color); if (far < 60 && !within) Add(close, "close-casts", RenderPass.Shadow, 0b0001); Add(snow, "loads", RenderPass.Color); float ice = ColdWater.Iced(game); foreach (var (mesh, id) in ((Mesh, string)[])[(floor, "floor"), (street, "street"), (water, "water")]) canvas.Scene.Batches.Add(new(mesh, [new(here, new Vector4(1, 1, 1, 1 - ice))]) { StaticTransforms = ice == 0, Id = "yunomori-" + id, Passes = RenderPass.Color, Layers = Shades.Fine }); canvas.Scene.Batches.Add(new(thaw, [new(here, Vector4.One)]) { StaticTransforms = true, Id = Skies.Air.WarmGround, Passes = RenderPass.None }); canvas.Scene.Batches.Add(new(Breath.Value, [new(Bath.Value.At.Place, Vector4.One)]) { StaticTransforms = true, Id = Skies.Air.WarmGround, Passes = RenderPass.None });
        if (far < 70 && !within && end == "settled" && Tale.Evening.Towel(game) is { } left) BathYard.Eleventh.Draw(canvas, here * Matrix4x4.CreateTranslation(-BathYard.Steams(BathYard.Frozen)) * Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateRotationY(.4f) * Matrix4x4.CreateTranslation(left)); if (far < 70 && !within && end != "settled" && game.Fact("water.towel") == "") (end == "killed" ? BathYard.Dry : BathYard.Eleventh).Draw(canvas, here);
        if (end != "settled" && far < 90) BathYard.Bar.Draw(canvas, here); Lights(game, canvas, lit, glow, ColdWater.Iced(game) > .12f); if (!within) Steams(canvas, ColdWater.Still(game), end switch { "killed" => 1.5f, "bound" => .45f, _ => 1 - ColdWater.Iced(game) }, lit ? Math.Clamp(glow * 1.6f, .30f, 1) : 0); People(canvas, game); Rooms.Draw(canvas, game);
    }

    /// <summary>Whether there is light in a house of the village. They light their lamps one after the other and go to bed one after the other, and while somebody knocks at night they put them out early. In the one at the edge of the fields nobody lives any more, and the first in the street has its fire all night.</summary>
    private static bool Awake(int i, float hour, bool fears) { if (i == 0) return true; if (i == 7) return false; float own = Dice(i + 5310), late = Dice(i + 5330); return hour > 15.8f + .9f * own && hour < (fears ? 18.6f + 1.2f * late : 21.2f + 2.2f * late) || hour > 4.9f + .8f * own && hour < 7.2f; }
    /// <summary>The door of the fishers stands open for whoever comes in from the ice, and their fire lies on the step and on the road, with the posts and whoever stands in the door as shadows in it.</summary>
    private static void Threshold(Canvas canvas)
    {
        var h = Fishers; float x = (Array.IndexOf(h.House.Front, Door) + .5f) * Townhouse.Ken - h.House.X; var from = h.At.On(x + .25f, 1.75f, h.House.Z - .9f); float far = Vector3.Distance(canvas.Eye, from); if (far > 45) return; float t = canvas.Time;
        canvas.Lights.Add(LocalLight.Spot(from, new Vector3(1, .50f, .20f) * (4.5f * Math.Clamp((45 - far) / 8, 0, 1) * (1 + .07f * Sin(t * 8.3f) + .05f * Sin(t * 19.1f))), 11, Vector3.Normalize(h.At.On(-.25f, -.62f, 1) - h.At.On(0, 0, 0)), .30f, .85f, true) with { Falloff = 1.1f, Scatter = .25f, Specular = .2f });
    }
    /// <summary>Whether one stands here where the hands get warm: by the hot water, at the stove, or under a window in which a lamp burns.</summary>
    public static bool Warm(ProjectGame game, Vector3 at)
    {
        var p = at - On(0, 0); if (p.X * p.X + p.Z * p.Z > 70 * 70) return false;
        if (BathYard.FromPool(p.X, p.Z) < 1.4f || Vector2.Distance(new(p.X, p.Z), BathYard.Stove) < 3.2f || Abs(p.X - Hall.X) < 6.5f && p.Z < Hall.Z + 7 && p.Z > Hall.Z - 5) return true;
        bool lit = game.Hour is > 15.8f or < 7.2f, dull = Skies.Air.Over(game, On(0, 0)).Snow > .30f;
        for (int i = 0; i < Village.Value.Length; i++) if ((lit && Awake(i, game.Hour, false) || dull && i is 0 or 1 or 8) && Vector3.Distance(Village.Value[i].At.At with { Y = at.Y }, at) < 6.2f) return true;
        return false;
    }

    private static void Lights(ProjectGame game, Canvas canvas, bool lit, float glow, bool cold)
    {
        float t = canvas.Time, strong = Math.Clamp(glow * 1.6f, .30f, 1); var hall = Bath.Value.At;
        foreach (int s in (int[])[-1, 1])
        {
            var at = hall.On(s * 1.28f, 2.18f, 3.6f + Reach - .22f); float sway = .035f * Sin(t * 1.1f + s); (lit ? Lamp : Out).Draw(canvas, Matrix4x4.CreateTranslation(0, -.5f, 0) * Matrix4x4.CreateRotationZ(sway) * Matrix4x4.CreateTranslation(at + new Vector3(0, .5f, 0)), RenderPass.Color, true, s + 1, lit ? glow * .5f : 1);
            if (lit) canvas.Lights.Add(LocalLight.Point(at, new Vector3(1, .56f, .24f) * .21f * strong * (1 + .04f * Sin(t * 9 + s) + .03f * Sin(t * 21)), 11, s > 0) with { Scatter = s > 0 ? .30f : .04f, Falloff = 1.2f });
        }
        // One lamp hangs beside the towel that nobody takes down.
        var hook = BathYard.Hook; (lit ? Lamp : Out).Draw(canvas, Matrix4x4.CreateScale(.62f) * Matrix4x4.CreateRotationZ(.05f * Sin(t * 1.3f)) * Matrix4x4.CreateTranslation(hook - new Vector3(0, .34f, 0)), RenderPass.Color, light: lit ? glow * .45f : 1);
        if (lit) canvas.Lights.Add(LocalLight.Point(hook + new Vector3(-.05f, -.34f, .16f), new Vector3(1, .55f, .24f) * .46f * strong * (1 + .05f * Sin(t * 7.7f)), 11, false) with { Scatter = .1f, Falloff = 1.3f });
        // The lamps of the hall shine up through the vent into its steam.
        if (lit) canvas.Lights.Add(LocalLight.Point(hall.On(0, Bath.Value.Roof(0) + .55f, 1.0f), new Vector3(1, .58f, .28f) * .045f * strong, 5, false) with { Scatter = .05f, Falloff = .9f, Specular = 0 });
        // Light through the paper of the hall lies on the snow before it.
        if (lit) foreach (float x in (float[])[-3.6f, 3.6f]) canvas.Lights.Add(LocalLight.Point(hall.On(x, 1.5f, 4.3f), new Vector3(1, .60f, .28f) * .07f * strong, 7, false) with { Scatter = .1f, Falloff = 1.4f, Specular = .2f });
        if (lit) { BathYard.Flame.Draw(canvas, Matrix4x4.CreateTranslation(BathYard.Light), RenderPass.Color, light: glow * .5f); canvas.Lights.Add(LocalLight.Point(BathYard.Light + new Vector3(0, .15f, 0), new Vector3(1, .54f, .22f) * .16f * strong * (1 + .06f * Sin(t * 8.3f) + .04f * Sin(t * 19)), 9, false) with { Scatter = .35f, Falloff = 1.2f }); }
        if (cold) return; var fire = BathYard.Fire; // Whoever stands before the stove has eyes for the fire, and the night around it goes dark.
        if (canvas.Scene.HdrExposure is > 1 and var stops) canvas.Scene.HdrExposure = stops - (ColdWater.Hunts(game) ? .9f : 2.8f) * (1 - Easing.Smooth(Math.Clamp((Vector3.Distance(canvas.Eye, fire) - 1.6f) / 4.5f, 0, 1))) * Min(1, (stops - 1) / 2);
        canvas.Lights.Add(LocalLight.Point(fire + new Vector3(.02f * Sin(t * 7), .16f, .42f), new Vector3(1, .40f, .12f) * float.Lerp(.045f, .30f, Easing.Smooth(Math.Clamp((Vector3.Distance(canvas.Eye, fire) - 2) / 9, 0, 1))) * strong * (1 + .10f * Sin(t * 8.3f) + .08f * Sin(t * 21.7f)), 7, Vector3.Distance(canvas.Eye, fire) < 7) with { Scatter = .3f, Falloff = 1.4f });
        if (Vector3.Distance(canvas.Eye, fire) < 40) foreach (var one in _fire ??= [new(EffectLibrary.Flames(.13f), 3, fire, 0), new(EffectLibrary.Embers(.12f), 5, fire, 0)]) { one.Advance(canvas.Time); one.Draw(canvas.Scene); }
    }

    /// <summary>Everything that breathes in the cold. Where each puff is follows from the time alone.</summary>
    private static void Steams(Canvas canvas, float still, float much, float lamps)
    {
        if (much <= .01f) return;
        Steam.Clear(); float time = canvas.Time; var pale = new Vector3(.62f, .66f, .70f); int id = 0;
        // Steam before a lamp has the colour of the lamp.
        var hall = Bath.Value.At; Vector3[] shine = [BathYard.Hook - new Vector3(0, .34f, 0), BathYard.Light + new Vector3(0, .15f, 0), hall.On(-1.28f, 2.0f, 3.6f + Reach), hall.On(1.28f, 2.0f, 3.6f + Reach), Homes.Boiler.Mouth];
        Vector3 Tinted(Vector3 p) { float near = 0; if (lamps > 0) foreach (var one in shine) near += Exp(-Vector3.DistanceSquared(p, one) / 5.5f); return Vector3.Min(Vector3.Lerp(pale, new(1.25f, .74f, .38f), Min(.8f, near) * lamps), Vector3.One); } // The engine takes no colour above 1.
        void Rise(Vector3 from, float life, float high, float from_, float to, float cover, Vector3 blow, int own)
        {
            float clock = time / life + Dice(own * 7 + 1); int turn = (int)Floor(clock); float age = clock - turn, a = Dice(own * 31 + turn * 17), b = Dice(own * 37 + turn * 13); var p = from + new Vector3(0, high * (1 - Pow(1 - age, 1.6f)) * (1 - .94f * still), 0) + blow * (age * age * life * (1 - still)) + new Vector3(a - .5f, 0, b - .5f) * (.5f * from_ + age * to * .5f);
            float size = float.Lerp(from_, to, Pow(age, .7f)), seen = cover * much * (1 - .45f * still) * Easing.Smooth(age * 5) * Easing.Smooth((1 - age) * 1.7f) * Easing.Smooth((Vector3.Distance(p, canvas.Eye) - size * .5f) / 1.4f); id++; if (seen > .01f) Steam.Add(new Puff(p, size, Tinted(p), seen, a, 0, .25f + .75f * age, time - age * life, size * (1 + .5f * age)));
        }
        var wind = new Vector3(.16f, 0, .06f);
        for (int i = 0; i < 150; i++) { float a = Dice(i + 100) * Tau, r = Sqrt(Dice(i + 200)); Rise(On(BathYard.Pool.X + Cos(a) * r * 3.3f, BathYard.Pool.Y + Sin(a) * r * 2.4f, .25f), 6 + 4 * Dice(i + 300), 1.1f + 2.3f * Pow(Dice(i + 400), 2), .55f, 1.9f, .20f + .14f * Dice(i + 450), wind, i); }
        for (int i = 0; i < 130; i++) { var p = BathYard.Stream((i + .5f) / 130); if (Vector3.Distance(p, canvas.Eye) < 70) Rise(p, 3 + 2 * Dice(i + 500), .5f + .5f * Dice(i + 520), .22f, .80f, .11f, wind, i + 1200); }
        var vent = Bath.Value.At.On(0, Bath.Value.Roof(0) + .45f, 0); for (int i = 0; i < 44; i++) Rise(vent + new Vector3(2.0f * (Dice(i + 600) - .5f), 0, (i % 2 * 2 - 1) * .55f), 9 + 4 * Dice(i + 620), 5 + 3 * Dice(i + 640), .7f, 4.2f, .60f, wind * 2.2f, i + 1300);
        // The great barrel behind the bath: the column that one sees from the roads.
        var barrel = Homes.Boiler.Mouth; for (int i = 0; i < 48; i++) { float a = Dice(i + 740) * Tau; Rise(barrel + new Vector3(Cos(a) * 2.8f, .2f * Dice(i + 760), Sin(a) * 2.8f), 11 + 5 * Dice(i + 780), 10 + 8 * Dice(i + 800), 2.2f, 8.5f, .62f, wind * 3.4f, i + 1700); }
        for (int i = 0; i < BathYard.Towels * 5; i++) if (i % BathYard.Towels != BathYard.Frozen) Rise(BathYard.Steams(i % BathYard.Towels), 2.4f + 1.4f * Dice(i + 700), .75f, .15f, .45f, .28f, wind, i + 1400);
        if (Steam.Count > 0) Steam.Draw(canvas.Scene);
    }

    private static readonly House Soup = new("yunomori-soup", (m, _, _) => { m.Slab(Looks.Black, default, new(.25f, .012f, .18f), 0); Put(m, new(-.035f, .008f, 0), 0, q => { Bowl(q, Looks.Red, .062f, .060f); q.Turned(Looks.Clay, new(0, .046f, 0), [new(.054f, 0), new(0, .001f)], new(.75f, .55f, .30f), 20); }); }, 1);
    /// <summary>Who is met here, and how: first those in the yard and the pool in the evening, then those in the rooms.</summary>
    internal static readonly (string, Likeness.Kind, bool)[] Folk_ =
    [
        ("goro", Likeness.Kind.Out, false), ("tami", Likeness.Kind.Out, false), ("isaku", Likeness.Kind.Out, false), ("koyuki", Likeness.Kind.Out, false), ("yasu", Likeness.Kind.Out, false), ("tokuji", Likeness.Kind.Out, false), .. Bathers.Names.Select(n => (n, Likeness.Kind.Bathing, n == "toyo")),
        ("shino", Likeness.Kind.Within, true), ("isaku", Likeness.Kind.Within, true), ("tokuji", Likeness.Kind.Within, true), ("koyuki", Likeness.Kind.Within, true), ("koyuki", Likeness.Kind.Within, false), ("isaku", Likeness.Kind.Out, true)
    ];

    /// <summary>Koyuki stands before the towel of her mother, and Isaku watches her from the porch. His breath smokes in the cold. Hers does not.</summary>
    /// <summary>Where the old man stands in the yard.</summary>
    public static Vector3 Isaku => BathYard.Stand(-9.15f, -15.2f);
    public static Vector3 Koyuki => BathYard.Stand(-5.62f, -10.2f);
    /// <summary>When nobody comes any more who sang for her she stands at the street and asks whoever walks by whether they have seen somebody all in white.</summary>
    public static Vector3 Asks => BathYard.Stand(4.4f, -2.75f);
    /// <summary>Whether the old man and the child are in the yard.</summary>
    public static bool Outside(ProjectGame w) => w.Hour is > 15 and < 21.5f && !ColdWater.Night(w);
    private static void People(Canvas canvas, ProjectGame game)
    {
        Bathers.Draw(canvas, game); Footbath.Draw(canvas, game); Neighbours.Draw(canvas, game); if (!Outside(game) || Footbath.Koyuki(game)) return; var old = Isaku; var child = Koyuki; var (asks, since) = Neighbours.Says(game, "isaku"); var (tells, from) = Neighbours.Says(game, "koyuki"); var towel = BathYard.Steams(BathYard.Frozen); if (!Footbath.Isaku(game)) Folk.People.Draw(canvas, new("isaku", old, Vector3.Normalize(new Vector3(.6f, 0, .75f)), asks != null ? canvas.Eye : child + new Vector3(0, 1.0f, 0), Says: asks, Since: since)); bool asksAll = Footbath.Isaku(game); if (asksAll) child = Asks; Folk.People.Draw(canvas, new("koyuki", child, asksAll ? Vector3.Normalize(new Vector3(.95f, 0, .2f)) : Vector3.Normalize(new Vector3(.86f, 0, .5f)), tells != null || asksAll && Vector3.Distance(canvas.Eye, child) < 7 ? canvas.Eye : asksAll ? child + new Vector3(12, 1.2f, 2) : towel + new Vector3(0, .1f, .55f), Says: tells, Since: from, Holds: true));
        if (Folk.People.Has("koyuki") && canvas.Sees(child, 2, 60)) Soup.Draw(canvas, Matrix4x4.CreateTranslation(0, .006f, .05f) * Folk.People.Held("koyuki"), RenderPass.Color);
    }
}
