using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>Two round towers and the passage between them, with a portcullis that falls once and for good.</summary>
internal sealed class Gatehouse
{
    private const float TowerZ = 39.5f, Wide = 13.5f, Roof = 13.8f, Spring = GateTall - GateHalf, Raised = GateTall - .34f, Slot = .15f; private const int FallTicks = 44;
    private int _solid, _since = -1; private Mesh? _bars, _iron;
    private static readonly Vector3 Hearth = new(1.45f, 0, 33.6f);

    public void Solids(Level level)
    {
        level.Box(-Wide, -GateHalf, -8, GateTop, GateNorth, GateSouth); level.Box(GateHalf, Wide, -8, GateTop, GateNorth, GateSouth);
        level.Box(-GateHalf, GateHalf, GateTall, GateTop, GateNorth, GateSouth); level.Box(-GateHalf, GateHalf, -1, 0, GateNorth, GateSouth + .1f);
        // The towers bulge out of the front.
        foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 18; k++)
        {
            float x = -GateTowerRadius + (k + .5f) * .5f, front = TowerZ + Sqrt(Max(0, GateTowerRadius * GateTowerRadius - x * x)); if (front < GateSouth) continue; float at = s * GateTowerX + x; level.Box(at - .25f, at + .25f, -8, GateTop, GateSouth, front);
        }
        level.Box(Hearth.X - .3f, Hearth.X + .3f, 0, 1, Hearth.Z - .3f, Hearth.Z + .3f);
        _solid = level.Solids.Count; level.Solids.Add(Level.Nowhere); _since = -1;
    }

    public void Tick(World world)
    {
        if (world.Facts.Contains("portcullis-fell") && _since < 0)
        {
            // After a death the fact is known from the start, and the gate is simply down.
            _since = world.Tick <= 1 ? FallTicks + 60 : 0; if (_since == 0) world.Say("gate", new(0, 3, Portcullis), -Vector3.UnitY, .6f);
        }
        if (_since < 0) return;
        _since++; if (_since == FallTicks) world.Say("gate", new(0, 0, Portcullis), -Vector3.UnitY, 2.4f);
        if (_since >= FallTicks - 6 && world.Level.Solids[_solid].Center.Y < -500) world.Level.Solids[_solid] = PhysicsBox.FromBounds(new(-GateHalf, 0, Portcullis - .12f), new(GateHalf, GateTall, Portcullis + .12f));
    }

    // How high the grid hangs. It drops, strikes the sill and jumps once.
    private float Height(float blend)
    {
        if (_since < 0) return Raised; float t = (_since + blend) / FallTicks; if (t < 1) return Raised * (1 - Pow(t, 2.1f)); float after = (_since + blend - FallTicks) / 60; return after < .26f ? .11f * Sin(after / .26f * PI) : 0;
    }

    public void Draw(Scene scene, in Sight sight, float blend)
    {
        if (_bars == null) { Shape wood = new(), iron = new(); Grid(wood, iron); _bars = wood.Finish(StoneLook.Wood); _iron = iron.Finish(StoneLook.Iron); }
        if (Vector3.DistanceSquared(sight.Eye, new(0, 2, Portcullis)) < 120 * 120)
        {
            Instance[] at = [new(Matrix4x4.CreateTranslation(0, Height(blend), Portcullis), new(0, 1, 1, .15f))]; scene.Batches.Add(new(_bars, at)); scene.Batches.Add(new(_iron!, at));
        }
        sight.Fires.Add(new(Flame.Brazier, Hearth + new Vector3(0, Kit.BrazierFire, 0), .62f));
        foreach (int s in (int[])[-1, 1]) sight.Fires.Add(new(Flame.Torch, new Vector3(s * 3.45f, 2.75f, GateSouth) + Kit.TorchFire(Vector3.UnitZ)));
    }

    private static void Grid(Shape wood, Shape iron)
    {
        const float half = GateHalf + .10f, tall = GateTall + .1f; uint seed = 900;
        for (int k = 0; k < 9; k++) { float x = -half + .06f + k * (2 * half - .12f) / 8; Timber.Beam(wood, 0, new(x, .32f, 0), new(x, tall, 0), .115f, .10f, ++seed, Vector3.UnitZ, round: .25f); Point(iron, new(x, 0, 0), .115f); }
        for (int k = 0; k < 8; k++) { float y = .52f + k * .62f; Timber.Beam(wood, 0, new(-half, y, -.075f), new(half, y, -.075f), .06f, .115f, ++seed); Timber.Beam(iron, 0, new(-half, y, .056f), new(half, y, .056f), .012f, .07f, ++seed, round: .3f); for (int j = 0; j < 9; j++) Stud(iron, new(-half + .06f + j * (2 * half - .12f) / 8, y, .064f)); }
        static void Stud(Shape s, Vector3 at) { const int n = 7; int first = s.Vertices.Count, start = s.Indices.Count; uint top = s.Add(at + new Vector3(0, 0, .022f), Vector3.UnitZ, new Skin(1, .84f).Color); for (int k = 0; k < n; k++) { float a = k * Tau / n; s.Add(at + new Vector3(Cos(a), Sin(a), 0) * .026f, Vector3.UnitZ, new Skin(.8f).Color); } for (int k = 0; k < n; k++) s.Triangle(top, (uint)(first + 1 + k), (uint)(first + 1 + (k + 1) % n)); s.Soften(first, start); }
        // Every upright ends in an iron shoe with a point.
        static void Point(Shape s, Vector3 tip, float wide)
        {
            float w = wide / 2 + .012f; ReadOnlySpan<(float Y, float R)> rings = [(.44f, w), (.24f, w), (0, .006f)]; var c = new Skin(1, .7f, .4f).Color;
            for (int r = 0; r < 2; r++) for (int k = 0; k < 4; k++) { float a = PI / 4 + k * PI / 2, b = a + PI / 2; Vector3 P(float t, (float Y, float R) q) => tip + new Vector3(Cos(t) * q.R * 1.414f, q.Y, Sin(t) * q.R * 1.414f); s.Face(P(b, rings[r + 1]), P(a, rings[r + 1]), P(a, rings[r]), P(b, rings[r]), c); }
        }
    }

    public static void Build(Masonry st)
    {
        var way = new Masonry.Way(21, p => p.Y < 1.4f ? .7f : .05f, p => p.Y > 11 ? .05f : .004f, p => Relief.Smooth(1.4f, -.4f, p.Y) * .6f); var dry = way with { Sky = 0, Look = StoneLook.Sheltered, Boss = null, Loss = null, Wet = p => .35f * Relief.Smooth(1.1f, 0, p.Y) };
        // Front between the towers.
        const float front = 5.4f; const float ring = .62f;
        Gap Door(float middle) => new(middle - GateHalf, middle + GateHalf, -9, Spring); Gap Head(float middle) => new(middle - GateHalf - ring + .05f, middle + GateHalf + ring - .05f, Spring, Spring + GateHalf + ring - .05f, Spring, false);
        var slits = new List<Gap> { Door(front), Head(front) };
        // Three machicolations over the arch carry a small balcony of stone, from which things were poured.
        st.Wall(new(-front, GateSouth), new(front, GateSouth), -1.2f, Roof, way, [.. slits]);
        st.Arch(new(0, Spring, GateSouth - .38f), Vector3.UnitX, Vector3.UnitZ, GateHalf, ring, 1.0f, 2, 910, bevel: .03f, stone: .44f); foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 7; k++) { float h = Spring / 7; bool wide = (k & 1) == 0; float w = wide ? .74f : .5f; st.Block(new Vector3(s * (GateHalf + w / 2 - .01f), (k + .5f) * h, GateSouth - .32f), new(w, h - .012f, .92f), Quaternion.Identity, (uint)(920 + k + (s > 0 ? 20 : 0)), .028f, .012f, .45f); }
        Balcony(st, new(0, 8.1f, GateSouth));
        // The passage: walls, a groove for the portcullis, a barrel of wedge stones and ribs.
        foreach (int s in (int[])[-1, 1])
        {
            float a = GateSouth - .8f, b = GateNorth + .8f; float From(float z) => s < 0 ? a - z : z - b; Gap groove = new(Min(From(Portcullis - Slot), From(Portcullis + Slot)), Max(From(Portcullis - Slot), From(Portcullis + Slot)), -1, 9);
            st.Wall(new(s * GateHalf, s < 0 ? a : b), new(s * GateHalf, s < 0 ? b : a), -.4f, Spring, dry, groove);
            foreach (int e in (int[])[-1, 1]) for (int k = 0; k < 8; k++) st.Block(new Vector3(s * (GateHalf + .16f), (k + .5f) * Spring / 8, Portcullis + e * (Slot + .15f)), new(.36f, Spring / 8 - .01f, .30f), Quaternion.Identity, (uint)(950 + k + (s > 0 ? 10 : 0) + (e > 0 ? 20 : 0)), .02f, .006f, .3f, 0, StoneLook.Sheltered);
        }
        st.Arch(new(0, Spring, (GateNorth + .8f + Portcullis - Slot) / 2), Vector3.UnitX, Vector3.UnitZ, GateHalf, .38f, Portcullis - Slot - GateNorth - .8f, 8, 980, sky: 0, look: StoneLook.Sheltered, stone: .46f); st.Arch(new(0, Spring, (GateSouth - .85f + Portcullis + Slot) / 2), Vector3.UnitX, Vector3.UnitZ, GateHalf, .38f, GateSouth - .85f - Portcullis - Slot, 1, 981, sky: 0, look: StoneLook.Sheltered, stone: .46f);
        foreach (float z in (float[])[33.9f, 36.1f, 38.3f]) st.Arch(new(0, Spring, z), Vector3.UnitX, Vector3.UnitZ, GateHalf - .10f, .24f, .34f, 1, (uint)(990 + z), sky: 0, look: StoneLook.Sheltered, stone: .5f);
        // The towers.
        foreach (int s in (int[])[-1, 1])
        {
            var c = new Vector3(s * GateTowerX, 0, TowerZ); const float r = GateTowerRadius, from = -2.05f, to = 2.05f; float Radius(float y) => r + .55f * Relief.Smooth(2.4f, -9, y); var track = Kit.Circle(c, r, from); float At(float a) => (a - from) * r; var gaps = new List<Gap>(); uint seed = s > 0 ? 1000u : 1100u;
            foreach (var (a, y) in (ReadOnlySpan<(float, float)>)[(s * -.75f, 2.1f), (s * .35f, 4.6f), (s * -.25f, 8.2f), (s * .95f, 8.8f), (s * -.9f, 11.6f), (s * .4f, 12.2f)]) { var g = Kit.Slit(st, track, At(a), y, seed++); gaps.Add(g with { From = g.From / r + from, To = g.To / r + from }); }
            st.Round(c, Radius, from, to, -11, GateTowerTop - 1.6f, way with { Seed = s + 30 }, [.. gaps]);
            foreach (float y in (float[])[6.6f, 14.2f]) Kit.String(st, track, 0, At(to), y, seed + 9 + (uint)y);
            var whole = Kit.Circle(c, r); Kit.Battlement(st, whole, 0, Tau * r, GateTowerTop - 1.05f, seed + 20, over: .5f, loss: s > 0 ? .1f : .4f, gone: s < 0 ? p => p.X < -9.5f && p.Z < 39 && p.Y > GateTowerTop - .2f : null);
            st.Round(c, _ => r, to, Tau + from, Roof - .3f, GateTowerTop - 1.6f, way with { Seed = s + 40 }); st.Drum(c, y => Radius(y) - .13f, -11, GateTowerTop - 1.1f, 28);
            // A roof of slates stands inside the crown. The western one burnt.
            var eaves = new Vector3(c.X, GateTowerTop - .15f, c.Z); st.Drum(c, _ => r - .55f, GateTowerTop - 1.2f, GateTowerTop + .05f, 24); if (s > 0) Kit.Cone(st, eaves, r - .25f, 8.6f, 1200, (a, h) => a > 3.6f && a < 4.5f && h > .16f && h < .55f - .3f * Abs(a - 4.05f), .3f); else Kit.Cone(st, eaves, r - .25f, 7.2f, 1300, (a, h) => Relief.Noise(new(a * 1.4f, h * 5, 2), 7) > -.42f + (h < .1f ? .5f : 0), -.5f);
        }
        // The side toward the ward.
        var north = Kit.Line(new(Wide, GateNorth), new(-Wide, GateNorth)); var holes = new List<Gap> { Door(Wide), Head(Wide) }; uint n = 1400;
        st.Arch(new(0, Spring, GateNorth + .38f), Vector3.UnitX, Vector3.UnitZ, GateHalf, ring, 1.0f, 2, 1401, bevel: .03f, stone: .44f); foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 7; k++) { float h = Spring / 7, w = (k & 1) == 0 ? .74f : .5f; st.Block(new Vector3(s * (GateHalf + w / 2 - .01f), (k + .5f) * h, GateNorth + .32f), new(w, h - .012f, .92f), Quaternion.Identity, (uint)(1410 + k + (s > 0 ? 20 : 0)), .028f, .012f, .45f); }
        foreach (float u in (float[])[4.1f, 8.2f, 18.8f, 22.9f]) holes.Add(Kit.Slit(st, north, u, 9.8f, ++n)); foreach (float u in (float[])[3.2f, 23.8f]) holes.Add(Kit.Slit(st, north, u, 2.6f, ++n));
        foreach (float x in (float[])[-4.6f, 0, 4.6f]) { holes.Add(new(Wide + x - .62f - .28f, Wide + x + .62f + .28f, 7.6f, 9.6f)); holes.Add(new(Wide + x - .62f - .28f, Wide + x + .62f + .28f, 9.6f, 9.6f + 1.35f, 9.6f, true, 1.55f)); Pointed(st, new(x, 7.6f, GateNorth), -Vector3.UnitZ, .62f, 2.0f, 1.27f, 1450 + (uint)(x * 4 + 40)); }
        st.Wall(new(Wide, GateNorth), new(-Wide, GateNorth), -.4f, Roof, way with { Seed = 44 }, [.. holes]); Kit.String(st, north, 0, 2 * Wide, 6.7f, 1480); Kit.Battlement(st, north, 0, 2 * Wide, Roof + .35f, 1490, over: .38f, loss: .3f);
        foreach (int s in (int[])[-1, 1]) { var side = s < 0 ? Kit.Line(new(-Wide, GateNorth), new(-Wide, TowerZ)) : Kit.Line(new(Wide, TowerZ), new(Wide, GateNorth)); st.Wall(new(s * Wide, s < 0 ? GateNorth : TowerZ), new(s * Wide, s < 0 ? TowerZ : GateNorth), -8, Roof, way with { Seed = 50 + s }); Kit.Corner(st, s * Wide, GateNorth, -s, 1, -.4f, Roof, (uint)(1500 + s)); Kit.Battlement(st, side, 0, TowerZ - GateNorth, Roof + .35f, (uint)(1520 + s), over: .38f, loss: .3f); }
        st.Core(new(-Wide + .13f, -8, GateNorth + .13f), new(-GateHalf - .5f, Roof, TowerZ)); st.Core(new(GateHalf + .5f, -8, GateNorth + .13f), new(Wide - .13f, Roof, TowerZ)); st.Core(new(-GateTowerX, -2, TowerZ - .1f), new(-GateHalf - .5f, Roof, GateSouth - .13f)); st.Core(new(GateHalf + .5f, -2, TowerZ - .1f), new(GateTowerX, Roof, GateSouth - .13f)); st.Core(new(-GateHalf - .5f, GateTall + .55f, GateNorth + .13f), new(GateHalf + .5f, Roof, GateSouth - .13f));
        Kit.Brazier(st, Hearth, 1600, 0);
        foreach (int s in (int[])[-1, 1]) Kit.Torch(st, new(s * 3.45f, 2.75f, GateSouth), Vector3.UnitZ, (uint)(1610 + s));
        Hangings(st);
    }

    /// <summary>A pointed blind window: two orders of stone around a dark niche, for walls that keep the weather out.</summary>
    public static void Pointed(Masonry st, Vector3 sill, Vector3 outward, float half, float jamb, float rise, uint seed, float deep = .55f)
    {
        var along = Vector3.Cross(Vector3.UnitY, outward); float radius = (half * half + rise * rise) / (2 * half); var turn = Quaternion.CreateFromRotationMatrix(new(along.X, along.Y, along.Z, 0, 0, 1, 0, 0, outward.X, outward.Y, outward.Z, 0, 0, 0, 0, 1));
        st.Arch(sill + new Vector3(0, jamb, 0) - outward * (deep / 2 - .05f), along, outward, half, .30f, deep, 1, seed, radius, .3f); foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 5; k++) { float h = jamb / 5; st.Block(sill + along * s * (half + .14f) + new Vector3(0, (k + .5f) * h, 0) - outward * (deep / 2 - .05f), new(.29f, h - .01f, deep), turn, seed * 3 + (uint)(k + (s > 0 ? 9 : 0)), .022f, .008f, .3f); }
        st.Block(sill - new Vector3(0, .13f, 0) - outward * (deep / 2 - .12f), new(half * 2 + .9f, .26f, deep + .12f), turn, seed * 3 + 30, .026f, .01f, .4f);
    }

    private static void Balcony(Masonry st, Vector3 at)
    {
        for (int k = 0; k < 4; k++) for (int j = 0; j < 3; j++) { float x = -1.65f + k * 1.1f, out_ = .28f + j * .26f; st.Block(at + new Vector3(x, -.95f + j * .32f, out_ / 2 - .2f), new(.34f, .31f, out_ + .4f), Quaternion.Identity, (uint)(1650 + k * 4 + j), .05f, .01f, .3f); }
        var track = Kit.Line(new(-2.05f, at.Z), new(2.05f, at.Z)); Kit.Row(st, track, 0, 4.1f, at.Y, .28f, .2f, .92f, 1.1f, 1670); for (int k = 0; k < 4; k++) Kit.Row(st, track, 0, 4.1f, at.Y + .28f + k * .36f, .36f, -.56f, .86f, .7f, 1672 + (uint)k, gone: k is 1 or 2 ? p => Abs(Abs(p.X) - .9f) < .32f : null);
        foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 4; k++) st.Block(at + new Vector3(s * 1.9f, .46f + k * .36f, .28f), new(.30f, .35f, .56f), Quaternion.Identity, (uint)(1690 + k + s), .022f, .008f, .3f);
        // Its roof of slabs leans back to the wall.
        for (int j = 0; j < 4; j++) Kit.Row(st, track, -.1f + j * .04f, 4.2f - j * .04f, at.Y + 1.72f + j * .23f, .25f, .18f, .98f - j * .24f, 1.05f, 1700 + (uint)j, chips: .5f);
    }

    // The lord's colours, frozen stiff and torn.
    private static void Hangings(Masonry st)
    {
        foreach (var (x, z, o, seed) in (ReadOnlySpan<(float, float, float, int)>)[(-3.9f, GateSouth, 1, 3), (3.9f, GateSouth, 1, 9), (-8.4f, GateNorth, -1, 5), (8.4f, GateNorth, -1, 7)])
        {
            float top = 12.9f, wide = 1.45f, tall = o > 0 ? 5.6f : 6.2f, off = .34f; var at = new Vector3(x, top - 2, z + o * off);
            st.Work(at, (s, level) => Cloth.Sheet(s, level, 20, 72, (u, v) => { float y = v, fold = .055f * Sin(u * 15 + y * 2 + seed) * (.35f + y) + .06f * Relief.Noise(new(u * 3, y * 4, seed), 2) * y; return new Vector3(x + o * (u - .5f) * wide * (1 - .10f * y * Sin(PI * u)), top - v * tall, z + o * (off + fold + .05f)); }, (u, v) => { float n = Relief.Cloud(new(u * 5, v * 11, seed), 3, seed); return v > .72f + .20f * Abs(u - .5f) * 2 + .16f * n || n > .78f - .28f * v; }, new Vector2(wide, tall), seed), StoneLook.Banner);
            st.Work(at, (s, level) => { Timber.Round(s, level, [new(x - wide / 2 - .16f, top + .03f, z + o * (off + .05f)), new(x + wide / 2 + .16f, top + .03f, z + o * (off + .05f))], .035f, .035f, (uint)seed, cell: .3f); foreach (int e in (int[])[-1, 1]) Timber.Round(s, level, [new(x + e * wide * .4f, top + .22f, z), new(x + e * wide * .4f, top + .2f, z + o * off), new(x + e * wide * .4f, top + .04f, z + o * (off + .10f)), new(x + e * wide * .4f, top - .02f, z + o * (off + .03f))], .014f, .012f, (uint)seed, cell: .12f); }, StoneLook.Iron);
        }
    }

    public static void Ground(Shape s)
    {
        Kit.Floor(s, -GateHalf - .1f, GateHalf + .1f, GateNorth - .05f, GateSouth, .16f, (x, z) => .005f + .008f * Relief.Cloud(new(x * 2, 1, z * 2), 2, 5) - .022f * (Exp(-Pow((x - .75f) / .11f, 2)) + Exp(-Pow((x + .75f) / .11f, 2))), (x, z) => new(.35f + .65f * Relief.Smooth(38, GateSouth, z) + .4f * Relief.Smooth(35, GateNorth, z), .60f * Relief.Smooth(39.5f, GateSouth, z) + .4f * Relief.Smooth(34, GateNorth, z), 1, Math.Clamp(Relief.Smooth(39, 41.5f, z) + Relief.Smooth(34, 32, z), 0, 1)));
    }
}
