using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Pass;
using static System.MathF;

namespace MantisProject.Hounds;

/// <summary>What the slot looks like: rock in layers with ice on it, the snow that hangs over its edges, the roof while it is whole, and what lies below when it is not.</summary>
internal static class ThinShape
{
    private static float Dice(int k, uint row) => Maker.Dice(k, 6100 + row);
    private static float Wave(float x, float y, uint n) => Maker.Wave(x, y, 6120 + n);
    private static float Smooth(float a, float b, float x) => Easing.Smooth(Math.Clamp((x - a) / (b - a), 0, 1));
    private static float Mix(float a, float b, float t) => a + (b - a) * t;
    private static readonly Look Rock = new("granite", new Wear(.45f, .30f, .32f, .25f) { Uneven = 1, Relief = 1.6f, Tint = new(.34f, .37f, .42f, .5f) }, 1, true), Lost = new("cedar", new Wear(.6f, .35f, .25f) { Uneven = 1, Relief = 1.4f, Tint = new(.52f, .46f, .41f, 1) });

    /// <summary>The height of the land beside the slot, on one side.</summary>
    private static float Edge(float l, int side) => Slot.High(l, Slot.Mid(l) + side * (Slot.Rim(l) + 1.35f));
    /// <summary>How much slot there is: near its mouth there is no wall any more.</summary>
    private static float Deep(float l, int side) => Edge(l, side) - Slot.Bed(l);

    /// <summary>The face of the rock, from 0 at the edge to 1 at the foot. It is broken in a few large blocks that all lean the same way, each with one flat side.</summary>
    private static Vector3 Face(float l, float v, int side)
    {
        float top = Edge(l, side) - .10f, foot = Slot.Bed(l) - .25f, y = Mix(top, foot, v), layer = (y + .16f * l + .22f * Wave(l * .35f, side * 7, 1)) * .72f, step = layer - Floor(layer), across = l * .46f + .37f * Floor(layer), hold = 2 * Dice((int)Floor(layer) * 31 + (int)Floor(across) * 7 + side * 3 + 400, 2) - 1, lean = across - Floor(across) - .5f;
        float out_ = .30f * Smooth(.0f, .14f, step) * (1 - .55f * step) * (.8f + .7f * hold) + .16f * lean * Smooth(0, .12f, .5f - Abs(lean)) + .12f * Wave(l * .7f, y * .6f + side * 5, 3);
        float wide = Mix(Slot.Rim(l) - .10f, Slot.Foot(l) + .06f, Smooth(.0f, 1, v * .75f + .25f * v * v)) - out_ * Smooth(0, .8f, Deep(l, side)); return new(l, y, Slot.Mid(l) + side * MathF.Max(.12f, wide));
    }
    private static readonly House Walls = new("thin-walls", (m, fine, _) =>
    {
        foreach (int side in (int[])[-1, 1]) for (int part = 0; part < 4; part++)
        {
            float a = Slot.From - .3f + part * 10, b = a + 10.02f; m.Sheet(Rock, (u, v) => Face(Mix(a, b, u), v, side), 28, 20, new(0, .15f, -side), (u, v) => new(Mix(a, b, u) * .42f, v * 2.4f), (u, v) => { float open = .35f + .65f * Pow(1 - v, .8f), wet = .85f + .3f * Wave(Mix(a, b, u) * .5f, v * 3, 5); return new(new Vector3(.96f, 1.0f, 1.07f) * wet, open); });
        }
        // The blind end: what has come down there.
        for (int i = 0; i < 17; i++) { float l = Slot.From + 1.1f + 3.4f * Dice(i, 1) * Dice(i, 2) + .4f * Dice(i, 3), z = Slot.Mid(l) + (Dice(i, 4) - .5f) * 1.5f * Slot.Foot(l), s = .28f + .55f * Dice(i, 5) * Dice(i, 6); m.Stone(Rock, new(l, Slot.High(l, z) + s * .15f, z), new(s, s * (.5f + .4f * Dice(i, 7)), s * .8f), Dice(i, 8) * 6, .75f, new Vector3(.9f, .95f, 1.02f) * (.8f + .3f * Dice(i, 9)), 8); }
        // Water has run down here every spring, and stands still for the rest of the year.
        for (int i = 0; i < 22; i++) { int side = i % 2 * 2 - 1; float l = -7.5f + i * 1.12f + .6f * Dice(i, 10), v = .10f + .30f * Dice(i, 11); if (Deep(l, side) < 2) continue; var p = Face(l, v, side); var q = Face(l + .9f + .5f * Dice(i, 12), v + .02f, side); var in_ = new Vector3(0, 0, -side * .10f); Snow.Icicles(fine, p + in_, q + in_, .5f + 1.5f * Dice(i, 13), 6100 + i, .19f); }
        for (int i = 0; i < 9; i++)
        {
            int side = i % 2 * 2 - 1; float l = -6.2f + i * 2.05f + Dice(i, 14), wide = .45f + .8f * Dice(i, 15), from = .12f + .2f * Dice(i, 16); if (Deep(l, side) < 2.4f) continue; int own = i;
            m.Sheet(Snow.Ice, (u, v) => { float w = (u * 2 - 1) * wide * (.45f + .55f * v) * (1 + .25f * Wave(v * 3, own, 6)), at = Mix(from, 1, v); var p = Face(l + w + .12f * Wave(v * 2, own + 9, 7), at, side); float bulge = Sqrt(Max(0, 1 - (u * 2 - 1) * (u * 2 - 1))) * (.10f + .20f * v) * (1 + .5f * Sin(u * 23 + own) * .35f + .3f * Wave(u * 5, v * 9 + own, 8)); return p + new Vector3(0, 0, -side * (bulge - .03f)); }, 12, 14, new(0, .1f, -side), (u, v) => new(u, v), (u, v) => new(.35f + .4f * Wave(u * 3, v * 5 + own, 9), 0, 0, 1));
        }
    }, 24) { Casts = 0b0011, Joined = 60 };

    /// <summary>The snow that hangs over an edge: it lies on the land, bends over, and goes back to the rock below. Its layers are the storms of this winter.</summary>
    private static Mesh Hangs(bool broken)
    {
        var s = new Snow(); foreach (int side in (int[])[-1, 1]) for (int part = 0; part < 2; part++)
        {
            float a = Slot.From - 1 + part * 20, b = a + 20.05f; s.Sheet(44, 20, (u, v) =>
            {
                float l = Mix(a, b, u), mid = Slot.Mid(l), rim = Slot.Rim(l), deep = Smooth(.5f, 2.2f, Deep(l, side)), edge = Edge(l, side), roof = Smooth(Slot.RoofTo + .6f, Slot.RoofTo - .6f, l) * Smooth(Slot.From - .5f, Slot.From + 1.2f, l);
                // Where the roof broke off, it broke in pieces as long as an arm.
                float torn = .30f * Wave(l * .55f, side * 3, 10) + .22f * Wave(Floor(l * 1.9f + .5f * Wave(l * .7f, 4, 11)) * 2.7f, side * 5, 12) + .07f * Wave(l * 5, side, 13), over = broken ? Mix(.22f + .16f * Wave(l * .8f, side * 6, 14), .42f + torn, roof) : .16f + .12f * Wave(l * .8f, side * 6, 14); over = Max(.04f, over) * deep;
                float lies = Min(1, v / .34f), bends = Smooth(.34f, .50f, v), under = Smooth(.50f, .64f, v), down = Smooth(.60f, 1, v);
                float off = Mix(rim + 1.7f, rim - over, lies); off = Mix(off, rim - over * .82f, bends); off = Mix(off, rim + .02f - .06f * Wave(l * 2, v * 6, 15), under); off = Mix(off, rim - .02f - .22f * down, down);
                float thick = .30f + .12f * Wave(l * .5f, side * 2, 16), y = Mix(Slot.High(l, mid + side * (rim + 1.7f)) - .05f, edge + .10f - .10f * over, Smooth(0, .8f, lies)); y -= bends * thick * deep; y -= under * .10f * deep; y -= down * (.55f + .30f * Wave(l * .6f, side * 8, 17)) * deep * Min(1.4f, Deep(l, side) * .3f); return new(l, y, mid + side * off);
            }, (u, v) => new(0, .30f * Smooth(.36f, .60f, v) + .10f * Sin(v * 90) * Smooth(.62f, .7f, v), 0, Mix(1, .62f, Smooth(.40f, .75f, v))), null, p => p + new Vector3(0, -1.2f, side * 1.6f));
        }
        return s.Done();
    }

    /// <summary>The roof from above and from below. Light comes through it where it is thinnest.</summary>
    private static Mesh Roof()
    {
        var s = new Snow(); Vector3 P(float u, float v, float less) { float l = Mix(Slot.From - .7f, Slot.RoofTo + .35f * Wave(v * 4, 2, 20) + .2f * Wave(v * 11, 5, 21), u), mid = Slot.Mid(l), z = mid + (v * 2 - 1) * (Slot.Rim(l) + 1.3f - less); return new(l, Slot.Roof(l, z), z); }
        s.Sheet(44, 14, (u, v) => { var p = P(u, v, 0); float end = Smooth(.965f, 1, u); return p - new Vector3(0, .16f * end * end, 0); });
        s.Sheet(44, 14, (u, v) => { var p = P(u, v, .75f); float middle = 1 - Abs(v * 2 - 1); return p - new Vector3(0, .16f + .75f * Pow(1 - middle, 2.2f) + .10f * Wave(p.X * .8f, p.Z * .8f, 22) + .05f * Wave(p.X * 2.6f, p.Z * 2.6f, 23), 0); }, (u, v) => new(0, .15f, 0, .75f), null, p => p + new Vector3(0, 3, 0)); return s.Done();
    }

    /// <summary>A block of old snow, with one flat side that was the top.</summary>
    private static void Lump(Snow s, Vector3 at, Vector3 half, Quaternion turn, int seed) => s.Sheet(9, 6, (u, v) =>
    {
        float a = u * Tau, b = (v - .5f) * PI, c = Cos(b); var q = new Vector3(Cos(a) * c, Sin(b), Sin(a) * c); float most = Max(Abs(q.X), Max(Abs(q.Y), Abs(q.Z))); q = Vector3.Lerp(q, q / most, .62f); q *= half * (1 + .16f * Wave(q.X * 1.6f + seed, q.Y * 1.6f + q.Z * 1.3f, 30) + .06f * Wave(q.X * 5 + seed, q.Z * 5 + q.Y * 4, 31)); return at + Vector3.Transform(q, turn);
    }, (u, v) => new(0, .10f + .15f * v, 0, .85f), null, _ => at);
    private static Quaternion Tumbled(int i, float much) => Quaternion.CreateFromYawPitchRoll(Dice(i, 40) * Tau, (Dice(i, 41) - .5f) * much, (Dice(i, 42) - .5f) * much);
    public const int Plates = 54;
    /// <summary>Where a piece of the roof was, and where it lies.</summary>
    public static (Vector3 Was, Vector3 Lies, Vector3 Half, Quaternion Turn) Plate(int i)
    {
        int row = i % 3, col = i / 3; float l = Mix(Slot.From + 2.2f, Slot.RoofTo - .5f, (col + .5f + .4f * (Dice(i, 43) - .5f)) / 18), z = Slot.Mid(l) + (row - 1) * Slot.Rim(l) * .55f + .4f * (Dice(i, 44) - .5f); var half = new Vector3(.42f + .30f * Dice(i, 45), .13f + .09f * Dice(i, 46), .40f + .28f * Dice(i, 47));
        float to = Slot.Mid(l) + (z - Slot.Mid(l)) * .55f; if (Abs(l - 4.5f) < 1.75f) { to = Slot.Mid(l) + .62f + .5f * Dice(i, 55); half *= .72f; } float on = Slot.High(l, to); return (new(l, Slot.Roof(l, z) - half.Y, z), new(l + .5f * (Dice(i, 48) - .5f), on + half.Y * (.5f + 1.7f * Dice(i, 49)), to), half, Tumbled(i, 1.5f));
    }
    private static readonly Lazy<Mesh[]> Piece = new(() => [.. Enumerable.Range(0, 5).Select(i => { var s = new Snow(); Slab(s, i * 7); return s.Done(); })]);
    // From under the middle out to the edge, up the break, over the crust and back to the middle: how far out, and how high.
    private static readonly (float Out, float Up)[] Break = [(0, -.8f), (.45f, -.85f), (.78f, -.70f), (.88f, -.35f), (.93f, .10f), (.90f, .38f), (1, .52f), (1.01f, .80f), (.975f, .97f), (.90f, 1), (.5f, 1.03f), (0, 1.04f)];
    /// <summary>A piece of old snow with a crust: five or six straight breaks around it, flat above and crumbled below.</summary>
    private static void Slab(Snow s, int seed)
    {
        int n = 5 + seed % 2; var corners = new Vector2[n + 1]; for (int k = 0; k < n; k++) { float a = (k + .55f * (Dice(k + seed, 70) - .5f)) / n * Tau; corners[k] = new Vector2(Cos(a), Sin(a)) * (1.12f + .30f * Dice(k + seed, 71)); } corners[n] = corners[0];
        s.Sheet(n * 3, 11, (u, v) =>
        {
            float along = u * n; int k = Math.Min(n - 1, (int)along); var rim = Vector2.Lerp(corners[k], corners[k + 1], along - k); var (out_, up) = Break[Math.Clamp((int)Round(v * 11), 0, 11)]; float rough = up > .9f ? .012f : .07f, low = out_ > 0 && up < .4f ? 1 : 0;
            var p = rim * out_ * (1 + rough * Wave(rim.X * 4 + seed, rim.Y * 4 + up * 3, 72)); return new(p.X, up + (up > .9f ? .10f : .22f * low) * Wave(p.X * 2.2f + seed, p.Y * 2.2f, 73), p.Y);
        }, (u, v) => new(0, .10f + .12f * v, 0, .85f), null, _ => default);
    }
    /// <summary>What lies between the pieces, so that they do not lie on a clean floor.</summary>
    private static Mesh Heap()
    {
        var s = new Snow(); s.Sheet(44, 12, (u, v) => { float l = Mix(Slot.From + 1.6f, Slot.RoofTo + 1.8f, u), z = Slot.Mid(l) + (v * 2 - 1) * (Slot.Foot(l) + .55f), end = Smooth(0, .12f, u) * Smooth(1, .82f, u); return new(l, Slot.High(l, z) - .06f + end * (.20f + .22f * Wave(l * .9f, z * .9f, 32) + .10f * Wave(l * 3, z * 3, 33) + .04f * Wave(l * 9, z * 9, 34)), z); }, (u, v) => new(0, .12f, 0, .9f));
        for (int i = 0; i < 90; i++) { float l = Mix(Slot.From + 2, Slot.RoofTo + 2.2f, Dice(i, 50)), z = Slot.Mid(l) + (Dice(i, 51) * 2 - 1) * Slot.Foot(l) * 1.1f, r = .05f + .16f * Dice(i, 52) * Dice(i, 53); Lump(s, new(l, Slot.High(l, z) + .16f + r * .4f, z), new(r, r * .7f, r * .9f), Tumbled(i + 200, 3), i); } return s.Done();
    }

    private static readonly Lazy<Mesh> Whole = new(() => Hangs(false)), Torn = new(() => Hangs(true)), Lid = new(Roof), Lying = new(Heap);
    public static IEnumerable<Action> Parts() { yield return () => { while (Walls.Ahead()) { } }; yield return () => _ = Whole.Value; yield return () => _ = Torn.Value; yield return () => _ = Lid.Value; yield return () => { _ = Lying.Value; _ = Piece.Value; }; }

    /// <param name="age">Seconds since the roof broke, less than nothing while it holds.</param>
    /// <param name="first">Where it broke first, along the slot.</param>
    public static void Draw(Canvas canvas, float age, float first)
    {
        var middle = Slot.At(6, 3, 0); if (Vector3.Distance(canvas.Eye, middle) > 190) return; Walls.Draw(canvas, Slot.Its); bool broken = age >= 0;
        void Put(Mesh mesh, string name) => canvas.Scene.Batches.Add(new(mesh, [new(Slot.Its, Vector4.One)]) { Id = name, Passes = RenderPass.Both, ShadowCascades = 0b0011, StaticTransforms = true });
        Put((broken ? Torn : Whole).Value, broken ? "thin-torn" : "thin-hangs"); if (!broken) { Put(Lid.Value, "thin-roof"); return; } if (age > .9f) Put(Lying.Value, "thin-heap");
        for (int kind = 0; kind < 5; kind++) canvas.Scene.Batches.Add(new(Piece.Value[kind], [.. Enumerable.Range(0, Plates).Where(i => i % 5 == kind).Select(i => new Instance(Falls(i, age, first) * Slot.Its, Vector4.One))]) { Id = "thin-piece-" + kind, Passes = RenderPass.Both, ShadowCascades = 0b0011, StaticTransforms = age > 6 });
        Dust(canvas, age, first);
    }
    /// <summary>What was powder on the roof: it goes down with the pieces, comes up again between the walls, and hangs in the light for a while.</summary>
    private static readonly PuffField Powder = new(44, new PuffStyle { Erosion = .5f, Translucency = .8f, Billows = 1.5f, Strokes = 1 });
    private static void Dust(Canvas canvas, float age, float first)
    {
        if (age is < 0 or > 9) return; Powder.Clear();
        for (int i = 0; i < 44; i++)
        {
            float l = -2.5f + 11 * Dice(i, 61), t = age - Abs(l - first) * .055f - .5f * Dice(i, 62); if (t < 0) continue; float down = Min(1, t / 1.0f), up = Max(0, t - .9f), high = 1 - Exp(-up * .9f), fades = Min(1, t * 3) * Math.Clamp((8 - t) / 6, 0, 1);
            float from = Slot.Roof(l, Slot.Mid(l)), y = from + (.5f - from) * down * down + (2 + 4.5f * Dice(i, 63)) * high; var at = Slot.At(l + (Dice(i, 64) - .5f) * 2 * high, y, Slot.Mid(l) + (Dice(i, 65) - .5f) * Slot.Rim(l) * (.8f + .7f * high));
            Powder.Add(new Puff(at, .30f + 1.15f * (1 - Exp(-t * .8f)), new(.74f, .80f, .90f), .42f * fades, Dice(i, 66), 0, .2f + .07f * t, canvas.Time, .3f));
        }
        if (Powder.Count > 0) Powder.Draw(canvas.Scene);
    }
    /// <summary>One piece on its way: it tips first, then nothing holds it any more, and at the bottom it rocks once.</summary>
    private static Matrix4x4 Falls(int i, float age, float first)
    {
        var (was, lies, half, turn) = Plate(i); float t = age - Abs(was.X - first) * .055f - .10f * Dice(i, 54), high = was.Y - lies.Y, takes = Sqrt(2 * Max(.1f, high) / 9.8f) + .12f, u = Math.Clamp(t / takes, 0, 1), after = Max(0, t - takes); var at = Vector3.Lerp(was, lies, u) with { Y = u < 1 ? Max(lies.Y, was.Y - .5f * 9.8f * Pow(Max(0, t - .12f), 2)) : lies.Y + .10f * Abs(Sin(after * 14)) * Exp(-after * 9) };
        return Matrix4x4.CreateScale(half) * Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(Quaternion.Identity, turn, Pow(u, 1.3f))) * Matrix4x4.CreateTranslation(at);
    }
}
