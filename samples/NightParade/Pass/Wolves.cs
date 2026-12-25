using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Clay = MantisProject.Hounds.Clay;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Homes.Things;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// The wolf shrine: a rock on a knoll beside the pass road, with a rope round it, and two wolves of stone before it. The last people who asked the wolves to guard the road kept their word,
/// so somebody still brings red rice. In the snow two rows of prints go up side by side, a woman's and a wolf's. Points are metres east and south of the middle of the place.
/// </summary>
internal static class Wolves
{
    private static readonly Vector3 Middle = Ground.On(Isle.Of("wolves").At);
    private static float Dice(int k) => Maker.Dice(k, 1700);
    private static Vector3 At(Vector2 p, float up = 0) => new(p.X, Ground.Height(Middle.X + p.X, Middle.Z + p.Y) - Middle.Y + up, p.Y);
    // From the road up to the rock.
    private static readonly Vector2 Fork = new(-.6f, .9f), Rock = new(8.1f, 12.2f), Aside = Vector2.Normalize(Rock - Fork), Across = new(-Aside.Y, Aside.X);
    private static readonly float Way = Vector2.Distance(Rock, Fork);
    private static Vector2 On(float along, float side) => Fork + Aside * along + Across * side;
    private static float Turn(Vector2 way) => Atan2(way.X, way.Y);
    private const float Torii = 3.6f, Seats = 8.7f, Bowls = 10.9f, Large = 1.55f, Stand = .52f;

    private static readonly Look Stone = new("granite", new Wear(.5f, .55f, .30f) { Uneven = .95f, Relief = .8f, Tint = new(.80f, .82f, .84f, .7f) }, .34f, true), Boulder = new("fieldstone", new Wear(.5f, .5f, .34f) { Uneven = 1, Tint = new(.62f, .64f, .66f, .6f) }, 1.4f, true),
        Raw = new("cedar", new Wear(.6f, .45f, .22f) { Uneven = 1, Tint = new(.66f, .60f, .56f, .8f) }), Rice = new("clay", new Wear(.1f, 0) { Tint = new(.95f, .50f, .42f, .8f) }, .1f, true), Bean = new("lacquer", new Wear(.1f, 0) { Tint = new(.22f, .035f, .03f, .7f) }), Cut = new("granite", new Wear(.6f, 0) { Tint = new(.16f, .15f, .13f, .5f) }, .5f);

    // ---------------------------------------------------------------- the wolves

    /// <summary>A mountain wolf as masons up here cut them: hungry, with ribs one can count, a deep chest and a thick neck. It sits and looks along Z. One has its mouth open and says the first sound, the other says the last.</summary>
    private static Clay Wolf(bool open)
    {
        static Vector3 V(float x, float y, float z) => new(x, y, z); var c = new Clay();
        c.Rod(0, V(0, .13f, -.120f), V(0, .27f, -.050f), .088f, .074f, .92f, .05f).Rod(0, V(0, .27f, -.050f), V(0, .385f, .030f), .078f, .100f, .86f, .05f).Rod(0, V(0, .40f, .030f), V(0, .550f, .055f), .092f, .062f, .95f, .05f);
        foreach (int s in (int[])[-1, 1])
        {
            c.Egg(0, V(s * .076f, .125f, -.090f), V(.048f, .104f, .112f), .030f).Rod(0, V(s * .092f, .028f, -.050f), V(s * .092f, .024f, .062f), .030f, .023f, 1, .018f);
            c.Rod(0, V(s * .056f, .360f, .055f), V(s * .052f, .190f, .100f), .042f, .027f, 1, .025f).Rod(0, V(s * .052f, .190f, .100f), V(s * .050f, .035f, .100f), .025f, .022f, 1, .015f).Egg(0, V(s * .050f, .021f, .122f), V(.030f, .021f, .040f), .012f);
            for (int t = 0; t < 3; t++) c.Cut(V(s * .050f + (t - 1) * .0165f, .036f, .165f), V(s * .050f + (t - 1) * .0165f, .012f, .140f), .0036f, .0036f, .003f);
            for (int k = 0; k < 5; k++) c.Cut(V(s * .080f, .345f - .030f * k, -.012f - .020f * k), V(s * .084f, .250f - .026f * k, .040f - .028f * k), .0062f, .0040f, .008f);
            // The ruff stands away from the cheeks in tufts.
            for (int k = 0; k < 4; k++) c.Rod(0, V(s * .050f, .580f - .040f * k, .040f), V(s * (.096f - .006f * k), .535f - .050f * k, .022f - .010f * k), .034f, .007f, .8f, .014f);
            c.Rod(0, V(s * .042f, .642f, .030f), V(s * .060f, .722f, .018f), .0300f, .0060f, .8f, .012f).Cut(V(s * .046f, .660f, .056f), V(s * .059f, .705f, .036f), .0130f, .0036f, .006f);
            // Deep eyes under a heavy brow.
            c.Cut(V(s * .0240f, .6180f, .1360f), V(s * .0520f, .6320f, .1000f), .0080f, .0060f, .005f).Rod(0, V(s * .0180f, .6360f, .1280f), V(s * .0580f, .6500f, .0860f), .0100f, .0070f, 1, .006f).Egg(0, V(s * .0350f, .6240f, .1130f), V(.0085f, .0075f, .0085f), .002f);
        }
        c.Egg(0, V(0, .610f, .065f), V(.068f, .060f, .070f), .030f).Rod(0, V(0, .602f, .110f), V(0, .590f, .222f), .0400f, .0235f, .95f, .022f).Egg(0, V(0, .6060f, .2380f), V(.0140f, .0105f, .0110f), .005f).Rod(0, V(0, .5600f, .110f), V(0, open ? .5350f : .5640f, .200f), .0290f, .0170f, .95f, .012f);
        foreach (int s in (int[])[-1, 1])
        {
            if (!open) { c.Cut(V(s * .0060f, .5780f, .2340f), V(s * .0400f, .5790f, .1180f), .0045f, .0030f, .003f); continue; }
            c.Cut(V(s * .0060f, .5630f, .2300f), V(s * .0260f, .5760f, .1240f), .0120f, .0050f, .004f); c.Rod(0, V(s * .0135f, .5740f, .2130f), V(s * .0130f, .5520f, .2140f), .0050f, .0014f, 1, .002f); c.Rod(0, V(s * .0115f, .5470f, .2030f), V(s * .0115f, .5640f, .2040f), .0044f, .0014f, 1, .002f);
        }
        // The tail lies round the feet.
        return c.Rod(0, V(0, .060f, -.200f), V(.095f, .040f, -.205f), .034f, .040f, .9f, .03f).Rod(0, V(.095f, .040f, -.205f), V(.150f, .036f, -.090f), .040f, .036f, .9f, .03f).Rod(0, V(.150f, .036f, -.090f), V(.142f, .030f, .040f), .035f, .010f, .9f, .03f);
    }
    private static readonly Dictionary<(bool, float), Mesh> Carved = [];
    private static void Carve(Maker m, bool open, float cell, Matrix4x4 at) { Mesh? mesh; lock (Carved) if (!Carved.TryGetValue((open, cell), out mesh)) { var hide = Wolf(open).Skin(cell); Carved[(open, cell)] = mesh = new Mesh([.. hide.At.Select((p, i) => new Vertex(p, hide.Normal[i], Vector4.One, default))], hide.Faces); } m.Add(Stone, mesh, at); }
    private static Matrix4x4 Seat(int s) => Matrix4x4.CreateScale(Large) * Matrix4x4.CreateRotationY(Turn(-Aside) - s * .34f) * Matrix4x4.CreateTranslation(At(On(Seats, s * 1.42f), Stand));

    // ---------------------------------------------------------------- what stands there

    private static Matrix4x4 Facing(float along) => Matrix4x4.CreateRotationY(Turn(-Aside)) * Matrix4x4.CreateTranslation(At(On(along, 0)));
    private static void In(Maker m, Matrix4x4 at, Action make) { var was = m.At; m.At = at * was; make(); m.At = was; }

    private static void Build(Maker m, Maker fine)
    {
        // The gate: two trunks with the bark still on, and a third laid over them.
        In(m, Facing(Torii), () =>
        {
            foreach (int s in (int[])[-1, 1]) { m.Log(Raw, new(s * 1.12f, -.5f, 0), new(s * 1.02f, 2.52f, 0), .110f, .092f, new(.03f * s, 0, .02f), null, .09f, 18); m.Lash(Looks.Rope, new(s * 1.035f, 2.02f, 0), Vector3.UnitY, .096f, .013f, 4); m.Stone(Boulder, new(s * 1.30f, .04f, .10f), new(.42f, .34f, .40f), s, .4f); m.Stone(Boulder, new(s * .96f, .02f, -.20f), new(.32f, .26f, .30f), s * 2, .4f); }
            m.Log(Raw, new(-1.62f, 2.60f, 0), new(1.66f, 2.64f, 0), .108f, .090f, new(0, -.05f, 0), null, .08f, 18); m.Log(Raw, new(-1.30f, 2.03f, 0), new(1.28f, 2.05f, 0), .064f, .056f, default, null, .07f, 14);
            Twist(m, [.. Enumerable.Range(0, 49).Select(i => { float t = i / 48f * 2 - 1; return new Vector3(t * .95f, 1.94f - .20f * (1 - t * t), .07f); })], .022f, 9); foreach (float t in (float[])[-.5f, 0, .5f]) Paper(m, new(t * .95f, 1.90f - .20f * (1 - t * t), .085f), .075f);
        });
        // The rock itself, older than any gate, with a rope that is made new each autumn.
        In(m, Facing(Way), () =>
        {
            foreach (var rock in Rocks) m.Sheet(Boulder, (u, v) => Skin(rock, u, v), 88, 60, Vector3.UnitY, (u, v) => new(u * rock.Size.X * 3, v * rock.Size.Y * 1.6f), (u, v) => new(Vector3.One * (.80f + .22f * Maker.Wave(u * 7, v * 5 + rock.Seed, 1781)), .45f + .55f * v), (u, v, n) => { var o = Skin(rock, u, v) - rock.At; return v is < .001f or > .999f ? new(0, v - .5f, 0) : Vector3.Dot(n, o) < 0 ? -n : n; });
            Twist(m, [.. Enumerable.Range(0, 97).Select(i => { float a = i * Tau / 96; return Round(a, 1.62f + .05f * Sin(a * 3), .035f); })], .034f, 34);
            for (int k = 0; k < 4; k++) { var p = Round(PI / 2 + .62f - k * .40f, 1.52f, .16f); Paper(m, p, .105f); }
        });
        foreach (int s in (int[])[-1, 1]) In(m, Matrix4x4.CreateRotationY(Turn(-Aside) - s * .34f) * Matrix4x4.CreateTranslation(At(On(Seats, s * 1.42f))), () => { m.Slab(Stone, new(0, .10f, -.02f), new(.78f, .56f, .88f), 0, new(.80f), 7, null, 36); m.Slab(Stone, new(0, .43f, -.02f), new(.62f, .19f, .72f), .03f, new(.95f), 8, null, 36); });
        foreach (int s in (int[])[-1, 1]) Carve(m, s < 0, m.Coarse ? .026f : .0085f, Seat(s));
        // A board on two stones, and what is on it: a bowl that is still full, and one that has been licked clean.
        In(fine, Facing(Bowls), () =>
        {
            foreach (int s in (int[])[-1, 1]) fine.Stone(Boulder, new(s * .34f, .10f, 0), new(.26f, .30f, .30f), s, .6f); fine.Timber(Raw, new(-.55f, .27f, 0), new(.55f, .27f, 0), .30f, .038f, Vector3.UnitZ, new(1.1f, 1.0f, .9f), .003f);
            Put(fine, new(-.24f, .289f, .01f), 0, q => Bowl(q, Looks.Red, .085f, .062f)); Put(fine, new(.22f, .289f, .02f), 0, q => Bowl(q, Looks.Red, .085f, .062f)); Heap(fine, new(-.24f, .322f, .01f), 1);
        });
        In(fine, Facing(Bowls + .75f), () => { fine.Slab(Stone, new(-1.35f, .42f, 0), new(.34f, 1.25f, .24f), .25f, new(.9f), 6, null, 32); var face = Matrix4x4.CreateRotationY(.25f) * Matrix4x4.CreateTranslation(-1.35f, 0, 0); In(fine, face, () => Brushed.Write(fine, "大口真神", new(-.055f, .88f, .1235f), new(.11f, 0, 0), new(0, -.145f, 0), .10f, Cut)); });
    }
    /// <summary>A rock: a ball with soft corners from which frost has split flat pieces.</summary>
    private readonly record struct Block(Vector3 At, Vector3 Size, float Turn, int Seed);
    private static readonly Block[] Rocks = [new(new(0, 1.05f, -.25f), new(3.5f, 4.1f, 2.6f), .25f, 3), new(new(-1.85f, .30f, .30f), new(1.9f, 1.9f, 1.7f), 1.1f, 17), new(new(1.95f, .12f, .15f), new(1.7f, 1.5f, 1.7f), .4f, 29)];
    private static Vector3 Skin(Block rock, float u, float v)
    {
        float a = u * Tau, b = (v - .5f) * PI; var d = new Vector3(Cos(b) * Cos(a), Sin(b), Cos(b) * Sin(a)); float r = Pow(Pow(Abs(d.X), 2.6f) + Pow(Abs(d.Y), 2.6f) + Pow(Abs(d.Z), 2.6f), -1 / 2.6f);
        for (int k = 0; k < 13; k++) { float w = Dice(rock.Seed * 40 + k) * Tau, h = Dice(rock.Seed * 40 + k + 13) * 1.5f - .55f, q = Sqrt(Max(0, 1 - h * h)), to = Vector3.Dot(d, new(q * Cos(w), h, q * Sin(w))); if (to > .05f) { float cut = (.80f + .20f * Dice(rock.Seed * 40 + k + 26)) / to; if (cut < r) r = float.Lerp(r, cut, .88f); } }
        r *= 1 + .045f * Maker.Wave(d.X * 2.3f + rock.Seed, d.Y * 2.3f + d.Z * 1.7f, 1782) + .016f * Maker.Wave(d.X * 7 + d.Y * 3, d.Z * 7 + rock.Seed, 1783) + .006f * Maker.Wave(d.X * 19 + d.Z * 5, d.Y * 19 + rock.Seed, 1784);
        return rock.At + Vector3.Transform(d * r * rock.Size / 2, Matrix4x4.CreateRotationY(rock.Turn));
    }
    /// <summary>A point on the large rock at a height, seen from its middle in a direction.</summary>
    private static Vector3 Round(float way, float up, float off)
    {
        var rock = Rocks[0]; float u = Fract((way + rock.Turn) / Tau), low = .4f, high = 1; for (int k = 0; k < 14; k++) { float mid = (low + high) / 2; if (Skin(rock, u, mid).Y < up) low = mid; else high = mid; }
        var p = Skin(rock, u, low); var o = new Vector3(p.X - rock.At.X, 0, p.Z - rock.At.Z); return p + Vector3.Normalize(o) * off;
    }
    private static float Fract(float x) => x - Floor(x);
    /// <summary>A rope of three strands that one can follow with a finger.</summary>
    private static void Twist(Maker m, Vector3[] path, float r, float turns)
    {
        int n = path.Length, many = Math.Clamp((int)(turns * 9), n, 420); for (int s = 0; s < 3; s++)
        {
            var strand = new Vector3[many + 1]; for (int i = 0; i <= many; i++) { float t = i / (float)many * (n - 1); int k = Math.Min((int)t, n - 2); var at = Vector3.Lerp(path[k], path[k + 1], t - k); var way = Vector3.Normalize(path[k + 1] - path[k]); var x = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var y = Vector3.Cross(x, way); float a = i / (float)many * turns * Tau + s * Tau / 3; strand[i] = at + (x * Cos(a) + y * Sin(a)) * r * .62f; }
            m.Tube(Looks.Straw, strand, _ => r * .62f, new Vector3(1.05f, .98f, .80f), 7);
        }
    }
    /// <summary>Snow on a rock lies where the rock looks up, and gets thinner toward the edge.</summary>
    private static void Capped(Snow snow, Block rock, float thick)
    {
        float Up(float u, float v) { var a = Skin(rock, u + .012f, v) - Skin(rock, u - .012f, v); var b = Skin(rock, u, Min(1, v + .012f)) - Skin(rock, u, v - .012f); var n = Vector3.Normalize(Vector3.Cross(a, b)); return Abs(n.Y); }
        float Deep(float u, float v) { float w = 0; for (int k = -1; k <= 1; k++) for (int j = -1; j <= 1; j++) w += Up(u + k * .045f, Math.Clamp(v + j * .035f, .5f, .985f)); return Snow.Smooth(.34f, .62f, w / 9 + .08f * Maker.Wave(u * 9, v * 9 + rock.Seed, 1785)) * Snow.Smooth(.50f, .62f, v); }
        // Snow fills the hollows, so it follows the rock only roughly.
        Vector3 Even(float u, float v) { var p = Vector3.Zero; for (int k = -2; k <= 2; k++) for (int j = -2; j <= 2; j++) p += Skin(rock, u + k * .022f, Math.Clamp(v + j * .016f, 0, 1)); return Vector3.Lerp(Skin(rock, u, v), p / 25, .85f); }
        // Where it ends it goes into the rock, so that its edge is as round as snow and not as the grid.
        snow.Sheet(110, 56, (u, v) => { float q = .50f + .50f * v; var p = Even(u, q); float d = Deep(u, q), h = thick * Sqrt(d) * (1 + .25f * Maker.Wave(p.X * 1.3f, p.Z * 1.3f, 1786)); var o = Vector3.Normalize(p - rock.At); return p + new Vector3(0, h, 0) + o * (.05f * d * (1 - Snow.Smooth(.75f, 1, q)) - .07f * (1 - Snow.Smooth(0, .22f, d))); }, (u, v) => new(0, 0, 0, 1), (u, v) => Deep(u, .50f + .50f * v) <= 0 && Deep(u + .02f, .50f + .50f * v) <= 0 && Deep(u - .02f, .50f + .50f * v) <= 0 && Deep(u, .53f + .47f * v) <= 0, p => rock.At with { Y = p.Y - .6f });
    }
    /// <summary>Red rice, heaped as one heaps it for a birth.</summary>
    private static void Heap(Maker m, Vector3 at, int seed)
    {
        m.Stone(Rice, at, new(.135f, .070f, .135f), 0, .1f, null, 18); for (int k = 0; k < 120; k++) { float a = k * 2.4f, r = .064f * Sqrt((k + .5f) / 120), up = .034f * Sqrt(Max(0, 1 - r * r / .0046f)); m.Stone(k % 6 == 0 ? Bean : Rice, at + new Vector3(Cos(a) * r, up, Sin(a) * r), k % 6 == 0 ? new(.011f, .009f, .008f) : new(.0085f, .0045f, .0042f), Dice(k + seed * 200) * 6, .1f, null, 6); }
    }
    private static void Paper(Maker m, Vector3 at, float wide) { for (int k = 0; k < 4; k++) { float x = (k % 2 - .5f) * wide * .62f; m.Flat(Looks.Sheet, at + new Vector3(x - wide / 2, -k * wide * 1.05f, .004f * k), new(wide, 0, 0), new(0, -wide * 1.25f, .012f * (k % 2 == 0 ? 1 : -1)), Vector3.UnitZ, new(1.08f, 1.05f, .98f), 2, 2, .002f); } }

    // ---------------------------------------------------------------- snow and prints

    /// <summary>Two rows of prints side by side: straw shoes of a small person, and to the right a wolf, who takes care to go no faster.</summary>
    private static readonly (Vector2 At, bool Paw, bool Left)[] Steps = [.. Walk()];
    private static float Bends(float t) => .22f * Sin(t * .62f) + .06f * Sin(t * 1.7f);
    private static IEnumerable<(Vector2, bool, bool)> Walk()
    {
        for (int k = 0; k < 19; k++) yield return (new(-.30f + Bends(k * .54f) + .085f * (k % 2 * 2 - 1) + .03f * (Dice(k + 40) - .5f), .35f + k * .54f), false, k % 2 == 0);
        for (int k = 0; k < 28; k++) yield return (new(.34f + Bends(k * .37f) + .050f * (k % 2 * 2 - 1) + .02f * (Dice(k + 80) - .5f), .20f + k * .37f), true, k % 2 == 0);
    }
    private static float Pressed(float side, float along)
    {
        float deep = 0; foreach (var (p, paw, left) in Steps)
        {
            float x = side - p.X, z = along - p.Y; if (Abs(x) > .16f || Abs(z) > .24f) continue; if (left) x = -x;
            float Egg(float cx, float cz, float rx, float rz) => 1 - Snow.Smooth(.72f, 1.12f, Sqrt((x - cx) * (x - cx) / (rx * rx) + (z - cz) * (z - cz) / (rz * rz)));
            float d = paw ? Max(Egg(0, -.020f, .040f, .034f), Max(Max(Egg(-.020f, .046f, .017f, .025f), Egg(.020f, .046f, .017f, .025f)), Max(Egg(-.046f, .016f, .016f, .023f), Egg(.046f, .016f, .016f, .023f)))) * .95f : Max(Egg(0, .055f, .058f, .080f), Egg(0, -.070f, .046f, .060f)); deep = Max(deep, d);
        }
        return deep;
    }
    private static Mesh Caps() { var snow = new Snow { At = Facing(Way) }; foreach (var rock in Rocks) Capped(snow, rock, rock.Seed == 3 ? .26f : .17f); return snow.Done(); }
    private static Snow Drifts()
    {
        var snow = new Snow();
        // The way up, deep enough for prints. Its borders sink into the snow of the wood.
        (float Side, float Along) Lies(float u, float v) { float x = u * 2 - 1, along = v * (Way - .3f) - .3f; return (x * (.48f + .52f * x * x) * (1.45f + 2.0f * Snow.Smooth(6.6f, 9.6f, along)), along); }
        snow.Sheet(110, 400, (u, v) => { var (side, along) = Lies(u, v); float edge = Snow.Smooth(0, .40f, 1 - Abs(u * 2 - 1) + .08f * Maker.Wave(along * .8f, side, 1712)) * Snow.Smooth(0, .06f, v); return At(On(along, side), .125f * edge - .04f + .022f * Maker.Wave(side * 1.6f, along * .9f, 1710) * edge + .006f * Maker.Wave(side * 7, along * 7, 1711) * edge - .085f * Pressed(side, along) * edge); },
            (u, v) => { var (side, along) = Lies(u, v); float p = Pressed(side, along); return new(0, .25f * p, p, 1 - .35f * p); });
        void By(Matrix4x4 at, Action make) { snow.At = at; make(); snow.At = Matrix4x4.Identity; }
        By(Facing(Torii), () => snow.Load(-1.66f, 1.70f, -.13f, .13f, (x, _) => 2.70f - .05f * (1 - x * x / 2.7f), .15f, 1720, null, .12f));
        // Snow has drifted against the bases.
        foreach (int s in (int[])[-1, 1]) { var foot = On(Seats, s * 1.42f); snow.Sheet(40, 12, (u, v) => { float a = u * Tau, r = .30f + v * (.62f + .25f * Sin(a + 1)); var p = foot + new Vector2(Sin(a), Cos(a)) * r; return At(p, (.30f + .10f * Sin(a + 1)) * Pow(Max(0, Cos(v * PI / 2)), 1.6f) * (1 + .2f * Maker.Wave(p.X * 3, p.Y * 3, 1760)) - .04f * v); }); }
        return snow;
    }
    /// <summary>What lies on the wolf at the left. The other is bare: somebody leans against it every night.</summary>
    private static Mesh Coat(int s)
    {
        var snow = new Snow { At = Seat(s) }; snow.Cap(new(0, .662f, .050f), .060f, .040f, 5, .075f); snow.Cap(new(0, .612f, .175f), .022f, .016f, 6, .055f);
        snow.Sheet(20, 26, (u, v) => { float x = (u * 2 - 1), z = float.Lerp(.000f, -.195f, v), back = float.Lerp(.505f, .165f, Pow(v, .8f)), w = float.Lerp(.055f, .080f, v), edge = Sqrt(Max(0, 1 - x * x)) * Sqrt(Max(0, 1 - Pow(v * 2 - 1, 6))); return new(x * w, back - .030f * x * x + .038f * edge * (1 + .3f * Maker.Wave(x * 3, v * 5, 1770)) - .01f, z - .02f * edge); });
        foreach (int k in (int[])[-1, 1]) snow.Cap(new(k * .080f, .215f, -.080f), .036f, .018f, 8 + k, .060f); return snow.Done();
    }
    private static readonly Lazy<(House All, House Meal, Mesh Snow, Mesh Caps, Mesh Coat)> Made = new(() => (new("wolves", (m, fine, _) => Build(m, fine), 9) { Plain = 34, FineLayer = Shades.Fine }, new("wolves-meal", (m, _, _) => { m.Slab(Rice, default, new(.090f, .075f, .040f), 0, new(1.5f, 2.3f, 2.4f), 2.4f, null, 24); m.Flat(Looks.Black, new(-.022f, -.036f, .0215f), new(.044f, 0, 0), new(0, .040f, 0), Vector3.UnitZ, new(.35f, .45f, .35f), 3, 3, .001f); }, .2f), Drifts().Done(.45f, true), Caps(), Coat(-1)));
    private static Task? _coming;

    // ---------------------------------------------------------------- the place

    public static bool Tended(Vector3 p) { var o = new Vector2(p.X - Middle.X, p.Z - Middle.Z) - Fork; float along = Vector2.Dot(o, Aside), side = Vector2.Dot(o, Across); return along > -.5f && along < Way + 1.8f && Abs(side) < (along > 7 ? 3.1f : 1.7f); }
    /// <summary>One eats at night, when nobody looks.</summary>
    private static bool Eaten(ProjectGame w) => w.Fact("wolves.eaten") != "";
    private static bool Laid(ProjectGame w) => w.Fact("wolves.fed") != "" && !Eaten(w);
    private static Vector3 Board(float x, float up) => Middle + Vector3.Transform(new Vector3(x, up, .02f), Facing(Bowls));
    /// <summary>It comes as soon as the player is far away. Nobody sees it.</summary>
    public static void Step(ProjectGame w) { if (w.Tick % 60 == 0 && Laid(w) && Exact.Far(w.Hunter.Feet, Middle) > 90) w.Facts["wolves.eaten"] = "1"; }

    public static void Solids(Plan plan)
    {
        var clear = new Vector4(1, 1, 1, 0); float turn = Turn(-Aside); foreach (int s in (int[])[-1, 1]) { plan.Post(Middle + At(On(Torii, s * 1.10f)), .13f, 2.6f); plan.Box(Middle + At(On(Seats, s * 1.42f)), new(.74f, 1.55f, .84f), turn - s * .34f, clear); }
        plan.Box(Middle + At(Rock), new(3.4f, 3.2f, 2.3f), turn + .2f, clear); plan.Box(Middle + At(On(Way, 1.75f)), new(1.5f, 1.2f, 1.3f), turn, clear); plan.Box(Middle + At(On(Way, -1.85f)), new(1.3f, .9f, 1.3f), turn, clear); plan.Box(Middle + At(On(Bowls, 0)), new(1.1f, .32f, .32f), turn, clear); plan.Post(Middle + At(On(Bowls + .75f, 1.35f)), .20f, 1.05f);
        plan.Handles.Add(new("wolves.rice", Board(.22f, .33f), "Lay down half of your rice", g => { g.Facts["wolves.fed"] = "1"; g.Cue("cup", Board(.22f, .33f), .5f); g.Tell("Red rice, for a birth. Somebody up here has had young.", 300); }) { Reach = 2.2f, When = g => g.Fact("wolves.fed") == "" });
        plan.Handles.Add(new("wolves.empty", Board(.22f, .33f), "Look into the bowl", g => { g.Facts["wolves.thanks"] = "1"; g.Charms++; g.Cue("paper", Board(.22f, .33f), .7f); g.Tell("Licked clean. Beside it lies a charm, with the marks of teeth, held carefully.", 330); }) { Reach = 2.2f, When = g => Eaten(g) && g.Fact("wolves.thanks") == "" });
        var back = Middle + Vector3.Transform(new Vector3(0, .40f, -.05f), Seat(1)); plan.Handles.Add(new("wolves.warm", back, "Touch the wolf without snow", g => { g.Facts["wolves.warm"] = "1"; g.Cue("rub", back, .5f); g.Tell("The stone is not cold. Grey hairs stick to its side.", 280); }) { Reach = 1.9f, When = g => g.Fact("wolves.warm") == "" });
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, Middle); if (far > 210) return;
        // It is made beside the game, while one is still far away.
        _coming ??= OperatingSystem.IsBrowser() ? Task.CompletedTask : Task.Run(() => { var made = Made.Value; while (made.All.Ahead() || made.Meal.Ahead()) { } }); if (_coming.IsFaulted) _coming.GetAwaiter().GetResult(); if (Show.Stage != null) _coming.Wait(); if (!_coming.IsCompleted) return;
        var here = Matrix4x4.CreateTranslation(Middle); var (all, meal, snow, caps, coat) = Made.Value; if (!canvas.Sees(Middle + At(On(7, 0)), 11, 190)) return; all.Draw(canvas, here);
        canvas.Scene.Batches.Add(new(snow, [new(here, Vector4.One)]) { StaticTransforms = true, Id = "wolves-snow", ShadowCascades = 0b0011, Layers = Shades.Fine }); canvas.Scene.Batches.Add(new(caps, [new(here, Vector4.One)]) { StaticTransforms = true, Id = "wolves-caps", ShadowCascades = 0b0011, Layers = Shades.Fine }); canvas.Scene.Batches.Add(new(coat, [new(here, Vector4.One)]) { StaticTransforms = true, Id = "wolves-coat", ShadowCascades = 1, Layers = Shades.Fine });
        if (Laid(w) && far < 40) meal.Draw(canvas, Matrix4x4.CreateTranslation(.22f, .345f, .02f) * Facing(Bowls) * here);
        // At night two eyes stand between the trees behind the rock. They blink, and are gone when somebody comes close.
        if (w.Hour is > 5.2f and < 18.8f) return; var eyes = Middle + At(On(Way + 5.5f, -3.4f), .78f); float near = Vector3.Distance(canvas.Eye, eyes); if (near < 11 || near > 60) return; float t = canvas.Time + 3; if (t % 5.3f < .13f || t % 23 > 17) return;
        var side = Vector3.Normalize(Vector3.Cross(eyes - canvas.Eye, Vector3.UnitY)); foreach (int s in (int[])[-1, 1]) canvas.Glow(eyes + side * (.040f * s), .0085f);
    }
}
