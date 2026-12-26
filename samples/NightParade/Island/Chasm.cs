using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Mantis.Game;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// The gorge under the rope of the two roofs. In front, toward the road, one can walk into it. Then its ground breaks off, and what is left is a slot in the rock with water at its bottom,
/// so deep that the wind does not reach it. The water comes out of a crack in the mountain, falls the whole way, and goes on under the rock where nobody follows.
/// </summary>
internal static class Chasm
{
    private const float X = -600, Rope = 506, From = 481, To = 514, Floor = -5.4f, Level = -4.1f, Lip = 23.5f, Foot = 3.2f, Rim = 9.8f;
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 1601 + row);
    private static float Smooth(float a, float b, float at) => Easing.Smooth(Math.Clamp((at - a) / (b - a), 0, 1));
    /// <summary>The middle of the gorge, which bends a little.</summary>
    internal static float Middle(float z) => X + 2.3f * SinCos((z - Rope) / 15).Sin;

    /// <summary>How far out of the slot a point is: up to <see cref="Foot"/> is water, and from <see cref="Rim"/> on the land is as it was.</summary>
    private static float Off(float x, float z) { float rough = 1.3f * (SeededNoise.Value(new Vector2(x / 4.5f, z / 4.5f), 1602) - .5f) * Math.Clamp(MathF.Abs(z - Rope) / 5, .25f, 1); return MathF.Max(MathF.Abs(x - Middle(z)) + rough, MathF.Max(Foot + (From - z) * 2.6f, Foot + (z - To) * 1.5f) + rough); }
    public static float Dig(float x, float z, float land) { float off = Off(x, z); return off >= Rim ? land : MathF.Min(land, Mix(Floor + .3f * SeededNoise.Value(new Vector2(x / 2, z / 2), 1603), land, Smooth(Foot, Rim, off))); }
    public static bool Over(Vector3 p) => p.X is > X - 14 and < X + 14 && p.Z is > 468 and < 522 && Off(p.X, p.Z) < Rim;

    /// <summary>How far a point is inside the slot, from 0 at its rim to 1 at the water. In there the ground is wet rock, and nothing grows on it.</summary>
    public static float In(float x, float z) => x is > X - 14 and < X + 14 && z is > 468 and < 522 ? 1 - Smooth(Rim - 2.6f, Rim - .6f, Off(x, z)) : 0;

    /// <summary>Nobody climbs out of there. The water takes whoever falls in under the rock, and gives them back where the ground is flat again.</summary>
    public static void Tick(ProjectGame w)
    {
        var h = w.Hunter; if (!Over(h.Feet) || h.Hanging || Blade.WaterShelf.On(h.Feet)) return;
        // Nobody stands on that wall either. One slides down it.
        if (h.Feet.Y > 6.4f) { if (In(h.Feet.X, h.Feet.Z) < .2f || Ground.Height(h.Feet.X, h.Feet.Z) < h.Feet.Y - .4f) return; float z = Math.Clamp(h.Feet.Z, From + 2, To - 3); var to = new Vector3(Middle(z) - h.Feet.X, 0, z - h.Feet.Z); float far = MathF.Sqrt(to.X * to.X + to.Z * to.Z); if (far > .5f) h.Feet += to / far * .07f; return; }
        w.Cue("splash", h.Feet, 1); h.Feet = h.FeetBefore = Ground.On(new(X + 1.2f, 0, 531)); h.Deck = null;
        w.Tell("The water pulls you under the rock. It is dark for as long as you can hold your breath. Then there are stones under your hands, and the road is in front of you.", 420);
    }

    // ---------------------------------------------------------------- the rock

    private static readonly Look Dry = new("granite", new Wear(.55f, .35f, .34f) { Uneven = 1, Relief = 1.3f, Tint = new(.40f, .405f, .40f, .55f) }, 1, true), Wet = new("granite", new Wear(.35f, .20f, .30f, .40f) { Uneven = 1, Relief = 1.5f, Tint = new(.215f, .23f, .235f, .45f) }, 1, true);
    private static readonly Look Frond = new("canvas", new Wear(.10f, 0) { Uneven = .9f, Both = true, Thin = new(.10f, .20f, .03f), Tint = new(.12f, .24f, .055f, 0) });

    /// <summary>A block as it split from the rock: flat faces with a broken edge round the front, and no corner quite where it should be. Out is where its front looks, half its size along, up and out.</summary>
    internal static void Block(Maker m, Look look, Vector3 middle, Vector3 along, Vector3 up, Vector3 out_, Vector3 half, int seed, Vector3 tint, bool whole = false)
    {
        Vector3 P(float a, float b, float c, int k) => middle + along * (half.X * a * (1 + .30f * (Dice(seed * 8 + k, 5) - .5f))) + up * (half.Y * b * (1 + .30f * (Dice(seed * 8 + k, 6) - .5f))) + out_ * (half.Z * c - (c > 0 ? .50f * MathF.Min(half.X, half.Y) * Dice(seed * 8 + k, 7) : 0));
        var front = new Vector3[4]; var back = new Vector3[4]; (int A, int B)[] at = [(-1, -1), (1, -1), (1, 1), (-1, 1)]; for (int i = 0; i < 4; i++) { front[i] = P(at[i].A, at[i].B, 1, i); back[i] = P(at[i].A, at[i].B, -1, i); }
        float shift = seed * 1.37f % 40; Vector2 Uv(Vector3 p, Vector3 a, Vector3 b) => new(Vector3.Dot(p - middle, a) + shift, -Vector3.Dot(p - middle, b) + shift * .7f);
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 toward, Vector3 u, Vector3 v, float open) => m.Quad(look, a, b, c, d, toward, new(tint * (.85f + .15f * open), open), Uv(a, u, v), Uv(b, u, v), Uv(c, u, v), Uv(d, u, v));
        if (m.Coarse) { Face(front[0], front[1], front[2], front[3], out_, along, up, 1); Face(front[3], front[2], back[2], back[3], up, along, out_, 1); return; }
        float edge = MathF.Min(.16f, .16f * MathF.Min(half.X, half.Y) + .03f); var inner = new Vector3[4]; var mid = (front[0] + front[1] + front[2] + front[3]) / 4;
        for (int i = 0; i < 4; i++) { float size = Vector3.Distance(front[i], mid), chip = edge * (.5f + 1.6f * Dice(seed * 8 + i, 8)); inner[i] = Vector3.Lerp(front[i], mid, MathF.Min(.4f, chip * 1.4f / size)); front[i] -= out_ * chip; }
        // The front broke in more than one plane, and they meet in a point somewhere.
        float bulge = .30f * MathF.Min(half.X, half.Y); var heart = mid + along * (half.X * .9f * (Dice(seed, 81) - .5f)) + up * (half.Y * .9f * (Dice(seed, 82) - .5f)) + out_ * (bulge * (Dice(seed, 83) - .35f)); for (int i = 0; i < 4; i++) { var a = inner[i]; var b = inner[(i + 1) % 4]; Face(a, b, Vector3.Lerp(b, heart, .999f), heart, out_, along, up, 1); }
        Vector3[] sides = [-up, along, up, -along];
        for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; var u = i % 2 == 0 ? along : up; Face(inner[i], inner[j], front[j], front[i], out_ + sides[i] * .6f, u, i % 2 == 0 ? up : along, 1); Face(front[i], front[j], back[j], back[i], sides[i], u, out_, i == 0 ? .45f : .8f); }
        if (whole) Face(back[0], back[1], back[2], back[3], -out_, along, up, .6f);
    }

    /// <summary>A line on the ground that a wall stands round: a place on it, and where the wall is from there.</summary>
    private delegate (Vector3 At, Vector3 Way) Line(float along);
    private static (Vector3, Vector3) Ring(float s)
    {
        const float a = 483, b = 510, straight = b - a, arc = 19; Vector3 On(float z) => new(Middle(z), 0, z);
        if (s < straight) return (On(a + s), Vector3.UnitX); s -= straight; if (s < arc) { var (sin, cos) = MathF.SinCos(MathF.PI * s / arc); return (On(b), new(cos, 0, sin)); } s -= arc;
        if (s < straight) return (On(b - s), -Vector3.UnitX); s -= straight; { var (sin, cos) = MathF.SinCos(MathF.PI * s / arc); return (On(a), new(-cos, 0, -sin)); }
    }
    private const float Round = 92;
    /// <summary>Where the land reaches a height, seen from a line. The land rises all the way there.</summary>
    private static Vector3 Reach(Line line, float s, float y)
    {
        var (at, way) = line(s); float low = 2.4f, high = 12.5f; for (int k = 0; k < 10; k++) { float mid = (low + high) / 2; if (Ground.Height(at.X + way.X * mid, at.Z + way.Z * mid) < y) low = mid; else high = mid; } var p = at + way * high; p.Y = y; return p;
    }
    private static float High(Line line, float s, float far) { var (at, way) = line(s); return Ground.Height(at.X + way.X * far, at.Z + way.Z * far); }

    /// <summary>Layers of blocks that lean all one way, as they were laid down when this was the bottom of a sea of ash.</summary>
    private static void Wall(Maker m, Maker plants, Line line, float length, int seed, Func<Vector3, bool>? gap = null)
    {
        const float Slope = .27f; float low = 99, top = -99; for (float s = 0; s < length; s += 1) { low = MathF.Min(low, High(line, s, 2.6f)); top = MathF.Max(top, High(line, s, 11.5f)); }
        int count = 0; float y = low - 3; for (int row = 0; y < top + 2; row++)
        {
            float h = .55f + 1.25f * Dice(row + seed, 11) * Dice(row + seed, 12) + .25f; float s = 1.5f * Dice(row + seed, 13); while (s < length)
            {
                int id = seed * 1000 + ++count; float wide = .8f + 3.4f * Dice(id, 14) * Dice(id, 15) + .5f * h, mid = s + wide / 2; s += wide; if (mid > length) break; var (at, way) = line(mid);
                float tall = h * (Dice(id, 16) < .10f ? 2.9f : Dice(id, 16) < .26f ? 1.9f : .8f + .4f * Dice(id, 26)), lean = .11f * (at.Z + way.Z * 6 - Rope) - .07f * way.X * 6, y0 = y + lean, bed = High(line, mid, 2.6f), rim = High(line, mid, 10.8f); if (y0 + tall < bed - .2f || y0 + tall * .92f > rim + .2f || rim - bed < 2.2f) continue;
                float up = y0 + tall / 2; var p = Reach(line, mid, up); if (gap?.Invoke(p) == true) continue; var a = Reach(line, mid - .7f, up); var b = Reach(line, mid + .7f, up); var along = b - a; along.Y = 0; if (along.LengthSquared() < .01f) continue; along = Vector3.Normalize(along); var out_ = new Vector3(along.Z, 0, -along.X); if (Vector3.Dot(out_, way) > 0) out_ = -out_;
                float lay = Vector3.Dot(Vector3.Cross(along, out_), Vector3.UnitY) > 0 ? 1 : -1; var turn = Quaternion.CreateFromYawPitchRoll(.50f * (Dice(id, 17) - .5f), 0, 0) * Quaternion.CreateFromAxisAngle(along, Slope * lay + .34f * (Dice(id, 18) - .5f)); var right = Vector3.Transform(along, turn); var face = Vector3.Transform(out_, turn); var over = Vector3.Normalize(Vector3.Cross(right, face)); if (over.Y < 0) over = -over;
                float mass = SeededNoise.Value(new Vector2((p.X + p.Z) / 5.5f + seed * 9, up / 4.5f), 1684), forth = .16f + .70f * Dice(id, 19) * Dice(id, 20) + .9f * Smooth(.45f, .8f, mass), damp = Smooth(9, 1, up + 3 * (Dice(id, 21) - .5f)); var tint = new Vector3(1 + .10f * (Dice(id, 22) - .5f), 1, 1 - .12f * (Dice(id, 22) - .5f)) * (.72f + .5f * Dice(id, 23));
                Block(m, damp > .5f ? Wet : Dry, new Vector3(p.X, up, p.Z) - new Vector3(X, 0, Rope) - face * (1.0f - forth), right, over, face, new(MathF.Min(1.35f, Vector3.Distance(a, b) / 1.4f) * wide * .55f, tall * .56f, 1.0f), id, tint);
                // Something always grows on a ledge, and in what lies back.
                if (forth > .5f && Dice(id, 24) < .42f || Dice(id, 24) < .10f) Fern(plants, new Vector3(p.X, up + tall * .46f, p.Z) - new Vector3(X, 0, Rope) + face * (forth * .7f), face, .35f + .5f * Dice(id, 25), id);
            }
            y += h;
        }
    }

    /// <summary>A fern that hangs out of the wall: fronds that rise a little and then bow down under their own weight.</summary>
    internal static void Fern(Maker m, Vector3 at, Vector3 out_, float size, int seed)
    {
        if (m.Coarse) return; int many = 5 + (int)(4 * Dice(seed, 31)); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, out_)); for (int f = 0; f < many; f++)
        {
            float turn = (f + .5f) / many * 2 - 1 + .25f * (Dice(seed + f * 7, 32) - .5f), l = size * (.7f + .5f * Dice(seed + f * 7, 33)); var way = Vector3.Normalize(out_ * (1.1f - .75f * MathF.Abs(turn)) + side * turn); var flat = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way)); float rise = .45f + .4f * Dice(seed + f * 7, 34); var green = new Vector4(new Vector3(1, 1, 1) * (.65f + .6f * Dice(seed + f, 35)), 1);
            Vector3 On(float t) => at + way * (l * (t - .22f * t * t)) + new Vector3(0, l * (rise * t - 1.15f * t * t), 0); const int leaves = 9;
            for (int k = 1; k <= leaves; k++) { float t = k / (leaves + 1f); var p = On(t); var ahead = Vector3.Normalize(On(t + .05f) - p); float w = l * .26f * MathF.Sin(MathF.PI * MathF.Pow(1 - t, .75f)) + .012f, b = l * .040f; var up = Vector3.Normalize(Vector3.Cross(flat, ahead)); if (up.Y < 0) up = -up; foreach (int q in (int[])[-1, 1]) { var tip = p + flat * (q * w) + ahead * (w * .35f) - new Vector3(0, w * .18f, 0); m.Quad(Frond, p - ahead * b, p + ahead * b, tip + ahead * (b * .25f), tip - ahead * (b * .25f), up, green * new Vector4(.7f + .5f * t, .7f + .5f * t, .7f + .5f * t, 1), new(0, 0), new(.1f, 0), new(.1f, .2f), new(0, .2f)); } }
        }
    }

    private static readonly Lazy<Vector3> Spring = new(() => { var p = Reach(Ring, Round - 9.5f, Lip); return p; });
    /// <summary>Blocks that broke off and lie in the water: where, and how large.</summary>
    private static readonly (Vector3 At, float Size)[] Fallen = [.. Enumerable.Range(0, 32).Select(i => { float z = 479 + 34 * Dice(i, 41), size = .5f + 1.5f * Dice(i, 42) * Dice(i, 43), off = i < 5 ? (Dice(i, 44) - .5f) * 2.6f : (i % 2 * 2 - 1) * (2.4f + 1.1f * Dice(i, 44)); return (new Vector3(Middle(z) + off, 0, z), size); })];

    /// <summary>Blocks that lie on the ground in front. Nobody walks through the larger ones.</summary>
    private static readonly (float X, float Z, float Size)[] Lying = [.. Enumerable.Range(0, 34).Select(i => { float z = 520 + 20 * Dice(i, 61); return (Middle(z) + (i % 2 * 2 - 1) * (2.6f + 2.4f * Dice(i, 62)), z, .3f + 1.1f * Dice(i, 63) * Dice(i, 64)); })];
    public static void Solids(Plan plan) { Blade.WaterShelf.Solids(plan); foreach (var (x, z, size) in Lying) if (size > .6f) plan.Blocks.Add(new(new(x, Ground.Height(x, z) + .1f * size, z), new Vector3(.55f, .45f, .55f) * size, Vector3.UnitZ, default)); }

    /// <summary>All of the rock, in the place where it stands, seen from the middle of the rope at height zero.</summary>
    public static readonly House Walls = new("chasm", (m, fine, _) =>
    {
        var s = Spring.Value; Wall(m, fine, Ring, Round, 1, p => Vector3.Distance(p, s) < 1.5f || Blade.WaterShelf.Free(p) || p.Z > 512 && MathF.Abs(p.X - Middle(513)) < 1.9f && p.Y < Level + 1.3f);
        foreach (int q in (int[])[-1, 1]) Wall(m, fine, along => { float z = 516 + along; return (new(Middle(z), 0, z), new(q, 0, 0)); }, 19, 5 + q);
        // The holes that the water comes out of and goes into are black, because nothing in there has ever seen light.
        Vector3 Here(Vector3 p) => p - new Vector3(X, 0, Rope); void Hole(Vector3 at, Vector3 toward, float wide, float high) { var side = Vector3.Cross(Vector3.UnitY, toward) * wide / 2; var up = new Vector3(0, high / 2, 0); at += toward * .10f; m.Quad(Looks.Black, at - side - up, at + side - up, at + side + up, at - side + up, toward, new(.12f, .12f, .12f, .2f), default, new(1, 0), new(1, 1), new(0, 1)); }
        Hole(Here(s) + new Vector3(0, .35f, 0), Vector3.UnitZ, 3.1f, 2.2f); Hole(Here(Reach(Ring, 27 + 9.5f, Level + .5f)), -Vector3.UnitZ, 4.0f, 2.4f);
        // Blocks lean into the upper hole from all sides, so that it is a crack and no window.
        foreach (var (x, y, wide, high, lean, id) in ((float, float, float, float, float, int)[])[(-.75f, 1.45f, 1.05f, .50f, .22f, 1), (.85f, 1.62f, .95f, .55f, -.30f, 2), (-1.62f, .55f, .50f, .80f, -.18f, 3), (1.66f, .35f, .48f, .95f, .14f, 4), (-1.35f, -.62f, .62f, .30f, .10f, 5), (1.40f, -.70f, .60f, .34f, -.12f, 6)])
        {
            var q = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, lean) * Quaternion.CreateFromYawPitchRoll(.3f * (Dice(id, 91) - .5f), .25f, 0); Block(m, Wet, Here(s) + new Vector3(x, y, .15f + .25f * Dice(id, 92)), Vector3.Transform(Vector3.UnitX, q), Vector3.Transform(Vector3.UnitY, q), Vector3.Transform(Vector3.UnitZ, q), new(wide, high, .7f), 9900 + id, Vector3.One * (1.1f + .3f * Dice(id, 93)));
        }
        int k = 9000; foreach (var (at, size) in Fallen)
        {
            k++; if (m.Coarse && size < .8f) continue; var q = Quaternion.CreateFromYawPitchRoll(MathF.Tau * Dice(k, 51), .9f * (Dice(k, 52) - .5f), .9f * (Dice(k, 53) - .5f)); var over = Vector3.Transform(Vector3.UnitY, q);
            Block(m, Wet, Here(at with { Y = Level - .25f * size + .35f * size * Dice(k, 54) }), Vector3.Transform(Vector3.UnitX, q), over, Vector3.Transform(Vector3.UnitZ, q), new Vector3(.75f, .5f, .6f) * size, k, Vector3.One * (.75f + .5f * Dice(k, 55)), true);
        }
        // On the ground in front lies what broke off there, already round at the edges.
        for (int i = 0; i < Lying.Length; i++)
        {
            k++; var (x, z, size) = Lying[i]; var q = Quaternion.CreateFromYawPitchRoll(MathF.Tau * Dice(k, 51), .5f * (Dice(k, 52) - .5f), .5f * (Dice(k, 53) - .5f)); if (m.Coarse && size < .6f) continue;
            Block(m, Dry, Here(new(x, Ground.Height(x, z) + .15f * size, z)), Vector3.Transform(Vector3.UnitX, q), Vector3.Transform(Vector3.UnitY, q), Vector3.Transform(Vector3.UnitZ, q), new Vector3(.75f, .45f, .6f) * size, k, Vector3.One * (.75f + .5f * Dice(k, 55)), true); if (Dice(i, 65) < .4f) Fern(fine, Here(new(x + .5f * size, Ground.Height(x, z) + .1f, z + .4f)), Vector3.UnitZ, .55f, k);
        }
    }, 30) { Plain = 70, Casts = 0b0111 };

    // ---------------------------------------------------------------- water and mist

    private sealed class Stream
    {
        private readonly Water _water; private readonly WaterGeometry _shown; private long _tick = -1;
        public Stream()
        {
            var s = Spring.Value; float back = s.Z - 4; Vector3 On(float z) => new(z < 484 ? float.Lerp(s.X, Middle(484), Smooth(s.Z, 484, z)) : Middle(z), Level + .3f - .012f * (z - back), z);
            var below = new River(new([.. Enumerable.Range(0, 24).Select(i => On(float.Lerp(back, To + 3.5f, i / 23f)))], 8.6f, 1, 1.4f), 1.1f, .3f, [.. Fallen.Where(f => f.Size > .7f && MathF.Abs(f.At.X - Middle(f.At.Z)) < 3).Select(f => new Vector3(f.At.X, f.At.Z, .45f * f.Size))]) { Margin = 1.2f };
            var above = new River(new([new(s.X, Lip + .06f, s.Z - 1.4f), new(s.X, Lip + .03f, s.Z + 1.4f), new(s.X, Lip, Blade.WaterShelf.Lip)], 5.0f, .4f, .8f), 3.0f, .35f) { Margin = 0 };
            _water = new(null, null, null, above, below); _water.PourInto(_water, new(s.X + 2.35f, Lip - .45f, Blade.WaterShelf.Lip), new(s.X - 1.75f, Lip - .45f, Blade.WaterShelf.Lip)); _shown = new(_water) { Distance = 300, Rivers = new(new(1.9f, 1.25f, 1.35f), new(.007f, .011f, .009f), .03f, .5f, .8f, Painted: true) };
        }
        public void Draw(Canvas canvas, long tick) { if (tick < _tick || tick > _tick + 8) _tick = tick - 1; for (; _tick < tick; _tick++) _water.Step(); _shown.Append(canvas.Scene, canvas.Blend); var foot = _water.Falls[0].Foot; canvas.Scene.Batches.Add(new(Boil.Value, [new(Matrix4x4.CreateTranslation(foot + new Vector3(0, .035f, 0)), new(canvas.Time % 3600, 0, 0, 1))]) { Passes = RenderPass.Transparent }); }
    }
    private static Stream? _stream;
    /// <summary>White water, foam and rings where the fall lands. It lies a finger over the stream, and the walls and blocks cut its edge.</summary>
    private static readonly Lazy<Mesh> Boil = new(() =>
    {
        var shape = new Shape(); const int rings = 18, round = 48; Vertex One(int i, int k) { float r = 6 * MathF.Pow(i / (float)rings, 1.4f); var (s, c) = SinCos(MathF.Tau * k / round); return new(new(r * (float)c, .16f * MathF.Exp(-r * r / 1.1f), r * (float)s), Vector3.UnitY, Vector4.One, new(r * (float)c, r * (float)s)); }
        var points = new Vertex[(rings + 1) * (round + 1)]; for (int i = 0; i <= rings; i++) for (int k = 0; k <= round; k++) points[i * (round + 1) + k] = One(i, k);
        var faces = new List<uint>(); for (int i = 0; i < rings; i++) for (int k = 0; k < round; k++) { uint a = (uint)(i * (round + 1) + k), b = a + 1, c = a + round + 1, d = c + 1; faces.AddRange([a, b, c, b, d, c]); }
        return new(points, [.. faces]) { Shading = Assets.Load(typeof(Chasm).Assembly).Surface("island_foam").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f), new MaterialState { Blend = MaterialBlend.Mix, Cull = MaterialCull.None, Order = -7 }) };
    });
    private static readonly PuffField Mist = new(120, new PuffStyle { Erosion = .30f, Translucency = .55f, Billows = .8f, Strokes = 1 });

    public static bool Beside() => Walls.Beside();
    public static IEnumerable<Action> Parts() { for (int i = 0; i < 3; i++) yield return () => Walls.Ahead(); yield return () => _stream ??= new(); yield return () => _ = Boil.Value; }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        Walls.Draw(canvas, Matrix4x4.CreateTranslation(X, 0, Rope)); float far = Vector3.Distance(canvas.Eye, new(X, 8, 498)); if (far > 160) return; (_stream ??= new()).Draw(canvas, w.Tick); if (far > 90) return;
        // Mist lies over the water and is thickest where the fall comes down. It never gets out of the shadow.
        Mist.Clear(); float night = w.Hour is > 19 or < 5.5f ? .16f : 1; var s = Spring.Value; for (int k = 0; k < 110; k++)
        {
            bool spray = k < 34; float clock = canvas.Time / (spray ? 7 : 19) + Dice(k, 71), turn = MathF.Floor(clock), age = clock - turn; int id = k * 97 + (int)(turn % 1000); float a = SeededNoise.At(id, 1, 1672), b = SeededNoise.At(id, 2, 1673);
            float z = spray ? Blade.WaterShelf.Lip + 3.0f + 5 * age + 2 * b : 482 + 31 * b, x = Middle(z) + (a - .5f) * (spray ? 2 + 4 * age : 6.5f); var p = new Vector3(x + .5f * MathF.Sin(canvas.Time * .2f + k), Level + (spray ? .6f + 5.5f * MathF.Sqrt(age) : .8f + 3.2f * age), z + 1.5f * age); float size = spray ? 2.4f + 5.5f * age : 6.0f + 4.5f * age;
            float cover = (spray ? .15f : .075f) * Smooth(0, .25f, age) * (1 - Smooth(.55f, 1, age)) * Easing.Smooth(Math.Clamp((Vector3.Distance(p, canvas.Eye) - size * .5f) / 4, 0, 1)); if (cover > .01f) Mist.Add(new Puff(p, size, new Vector3(.30f, .34f, .36f) * night, cover, a, 0, age, canvas.Time - age * 19));
        }
        if (Mist.Count > 0) Mist.Draw(canvas.Scene);
    }
}
