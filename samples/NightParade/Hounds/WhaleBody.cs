using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

/// <summary>
/// A right whale, 14 metres long, as skin and as bones, each one mesh. It looks north (-Z) with the nose at -7.1, and the graphics card bends it: see whale.vert.glsl.
/// Vertex color x is what it is made of: 0 skin, .25 bone, .5 the plates in the mouth, .75 the eye, .875 weed. In skin y is the crust on the head and z how pale it is, in the others y is how old it is.
/// UV of the skin: metres along the body and round it.
/// </summary>
internal static class WhaleBody
{
    public const float Nose = -7.1f, Long = 14.4f;
    private static ShaderMaterial Paint(MaterialState state) => Assets.Load(typeof(WhaleBody).Assembly).Surface("hounds_whale").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f), state);
    private static readonly Lazy<ShaderMaterial> Look = new(() => Paint(new() { Blend = MaterialBlend.Opaque })),
        // The rain on a back that is not there. It comes after the water, and ends where the water begins.
        Thin = new(() => Paint(new() { Blend = MaterialBlend.Mix, Cull = MaterialCull.Back, Order = 8 }));
    private static readonly Lazy<(Mesh Skin, Mesh Film, Mesh Bones, Mesh Eyes)> Near = new(() => Make(.060f, 1)), Afar = new(() => Make(.20f, .4f));
    private static Task? _coming;
    /// <summary>It is made beside the game. True when it is there.</summary>
    public static bool Ahead() { if (OperatingSystem.IsBrowser()) return true; _coming ??= Backstage.Run(() => { _ = Near.Value; _ = Afar.Value; }); if (Show.Stage != null) _coming.Wait(); if (_coming.IsFaulted) _coming.GetAwaiter().GetResult(); return _coming.IsCompleted; }

    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    /// <summary>Where the eye sits, at the left (-1) or at the right (1).</summary>
    public static Vector3 Eye(int side) => Eye_.Value with { X = Eye_.Value.X * side };
    private static readonly Lazy<Vector3> Eye_ = new(() => Body(false).Onto(V(1.75f, -.46f, -3.42f)) - V(.015f, 0, 0));
    public static readonly Vector3 Blows = V(0, 1.66f, -3.55f);

    // ---------------------------------------------------------------- the skin

    // The narrow upper jaw is bent like a bow, and the lower lips stand up beside it like two walls.
    private static readonly Vector3[] Bow = [V(0, 1.30f, -3.30f), V(0, 1.22f, -4.40f), V(0, .92f, -5.50f), V(0, .42f, -6.40f), V(0, -.12f, -6.98f)];
    private static Vector3 Lip(float t, int side) { float a = t * PI * .5f; return V(side * float.Lerp(1.36f, .30f, Pow(t, 1.5f)), float.Lerp(-.42f, 0, Smooth(0, .15f, t)) + 1.02f * Sin(PI * Pow(t, .62f)) * .98f - .62f * t, float.Lerp(-3.45f, -6.95f, Sin(a) * .35f + t * .65f)); }
    private static Clay Body(bool lids = true)
    {
        var c = new Clay();
        c.Rod(0, V(0, 0, -3.3f), V(0, -.05f, -1.0f), 1.46f, 1.70f, 1, .5f).Rod(0, V(0, -.05f, -1.0f), V(0, .05f, 2.2f), 1.70f, 1.18f, 1, .6f).Rod(0, V(0, .05f, 2.2f), V(0, .22f, 4.6f), 1.18f, .56f, .86f, .6f).Rod(0, V(0, .22f, 4.6f), V(0, .26f, 6.2f), .56f, .20f, .62f, .5f);
        for (int i = 0; i + 1 < Bow.Length; i++) c.Rod(0, Bow[i], Bow[i + 1], .50f - .075f * i, .50f - .075f * (i + 1), .88f, .16f);
        // The mouth is closed: what lies between the lips is as dark as they are.
        for (int i = 0; i + 1 < Bow.Length; i++) c.Rod(0, Bow[i] - V(0, .62f, 0), Bow[i + 1] - V(0, .42f, 0), .74f - .115f * i, .74f - .115f * (i + 1), 1.15f, .10f);
        c.Rod(0, V(0, -.95f, -3.4f), V(0, -.98f, -5.4f), .82f, .70f, 1.25f, .5f).Rod(0, V(0, -.98f, -5.4f), V(0, -.62f, -6.75f), .70f, .30f, 1.25f, .4f);
        foreach (int s in (int[])[-1, 1])
        {
            c.Egg(0, V(s * .86f, -.12f, -4.75f), V(.36f, .92f, 1.60f), .30f).Egg(0, V(s * .62f, -.42f, -6.02f), V(.28f, .52f, .92f), .25f);
            // The end of the lip, and the bulge in which the eye lies.
            c.Egg(0, V(s * 1.18f, -.46f, -3.42f), V(.24f, .27f, .36f), .22f);
            for (int k = 2; k < 9; k++) c.Cut(Lip(k / 9f, s) + V(-s * .05f, .05f, 0), Lip((k + 1) / 9f, s) + V(-s * .05f, .05f, 0), Min(.055f, .012f * (k - 1)), Min(.055f, .012f * k), .06f);
            // Two slits, and round them a rim like that of a well.
            c.Rod(0, V(s * .13f, 1.70f, -3.75f), V(s * .27f, 1.66f, -3.35f), .13f, .15f, 1, .20f).Cut(V(s * .10f, 1.88f, -3.78f), V(s * .25f, 1.84f, -3.40f), .055f, .045f, .06f);
        }
        // Two thick lids, and the ball between them.
        if (lids) foreach (int s in (int[])[-1, 1])
        {
            var at = Eye(s); Vector3 Arc(float t, float up) => at + V(s * (.030f - .10f * (t * 2 - 1) * (t * 2 - 1)), up * .105f * Sin(PI * t), .19f * (t * 2 - 1)); foreach (float up in (float[])[1.0f, -.9f]) for (int k = 0; k < 6; k++) c.Rod(0, Arc(k / 6f, up), Arc((k + 1) / 6f, up), .045f, .045f, 1, .05f);
            c.Cut(at + V(s * .10f, 0, -.09f), at + V(s * .10f, 0, .09f), .070f, .070f, .02f);
        }
        return c.Air(.15f);
    }
    // Hard skin on which barnacles and lice live. Each whale has its own pattern, and this is hers.
    private static readonly (Vector3 At, float Wide)[] Crust = [(V(0, .30f, -6.86f), .36f), (V(0, .86f, -6.35f), .26f), (V(.10f, 1.16f, -5.85f), .17f), (V(-.08f, 1.44f, -5.15f), .19f), (V(.05f, 1.62f, -4.55f), .15f), (V(-.10f, 1.74f, -4.05f), .13f),
        (V(1.24f, -.02f, -3.52f), .22f), (V(-1.24f, -.02f, -3.52f), .22f), (V(.55f, -.72f, -6.70f), .20f), (V(-.55f, -.72f, -6.70f), .20f), (V(.84f, -.84f, -6.10f), .15f), (V(-.82f, -.88f, -6.05f), .17f), (V(.98f, -.95f, -5.40f), .12f), (V(-1.0f, -.92f, -5.30f), .11f), (V(.92f, .62f, -5.15f), .11f), (V(-.90f, .66f, -5.0f), .13f)];
    private static float Crusted(Vector3 p) { float much = 0; foreach (var (at, wide) in Crust) much = Max(much, Smooth(wide * 1.25f, wide * .70f, Vector3.Distance(p, at) + .10f * (Cloud(p * 5, 2) - .5f))); return much; }
    private static float Pale(Vector3 p) => Smooth(.62f, .68f, Cloud(p * new Vector3(.8f, .8f, .5f) + V(3, 1, 7), 3) + .20f * Smooth(-.9f, -1.6f, p.Y) - .10f * Smooth(-1.1f, -.2f, p.Y));

    private sealed class Heap
    {
        public readonly List<Vertex> Points = []; public readonly List<uint> Faces = [];
        public void Net(int wide, int high, Func<float, float, Vector3> at, Func<float, float, Vector3, Vector4> dye, Func<float, float, Vector2> uv, bool both = false)
        {
            uint from = (uint)Points.Count; const float e = .006f;
            for (int r = 0; r <= high; r++) for (int c = 0; c <= wide; c++)
            {
                float u = c / (float)wide, v = r / (float)high; var x = at(Min(1, u + e), v) - at(Max(0, u - e), v); var y = at(u, Min(1, v + e)) - at(u, Max(0, v - e)); var n = Vector3.Cross(y, x); var p = at(u, v); Points.Add(new(p, n.LengthSquared() > 1e-16f ? Vector3.Normalize(n) : Vector3.UnitY, dye(u, v, p), uv(u, v)));
                if (r < high && c < wide) { uint a = from + (uint)(r * (wide + 1) + c), b = a + (uint)wide + 1; Faces.AddRange([a, b, b + 1, a, b + 1, a + 1]); if (both) Faces.AddRange([a, b + 1, b, a, a + 1, b + 1]); }
            }
        }
        /// <summary>A closed tube through points, thick as the function says.</summary>
        public void Tube(Vector3[] way, Func<float, float> thick, Vector4 dye, int sides, int each = 2, float flat = 1)
        {
            Vector3 On(float t) { t = Math.Clamp(t, 0, 1) * (way.Length - 1); int i = Math.Min((int)t, way.Length - 2); t -= i; Vector3 a = way[Math.Max(0, i - 1)], b = way[i], c = way[i + 1], d = way[Math.Min(way.Length - 1, i + 2)]; return .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); }
            var main = Vector3.Normalize(way[^1] - way[0]); var up = Abs(main.Z) > .8f ? Vector3.UnitY : Vector3.UnitZ;
            Net(Math.Max(4, sides), (way.Length - 1) * each, (u, v) => { var along = Vector3.Normalize(On(v + .02f) - On(v - .02f)); var side = Vector3.Normalize(Vector3.Cross(along, up)); var top = Vector3.Cross(side, along); var (s, c) = SinCos(-u * Tau); float r = thick(v) * Sqrt(Max(0, 1 - Pow(Abs(v * 2 - 1), 14))) + .001f; return On(v) + (side * s * flat + top * c) * r; }, (_, _, _) => dye, (u, v) => new(u * .5f, v * way.Length * .4f));
        }
        public void Add(Hide hide, Func<Vector3, Vector4> dye, Func<Vector3, Vector2> uv) { uint from = (uint)Points.Count; for (int i = 0; i < hide.At.Length; i++) Points.Add(new(hide.At[i], hide.Normal[i], dye(hide.At[i]), uv(hide.At[i]))); foreach (uint f in hide.Faces) Faces.Add(from + f); }
        public Mesh Done() => new([.. Points], [.. Faces]) { Shading = Look.Value };
    }

    private static Vector2 Around(Vector3 p) => new(p.Z, Atan2(p.X, p.Y) * 1.5f);
    /// <summary>A flat limb: thick in front and sharp behind. Span runs from the body to the tip, and each cut has a front, a back and a thickness.</summary>
    private static void Blade(Heap to, Func<float, (Vector3 Front, Vector3 Back, float Thick)> cut, Vector3 up, int round, int span) => to.Net(round, span, (u, v) =>
    {
        var (front, back, thick) = cut(v); float a = u * Tau, along = .5f - .5f * Cos(a), side = Sin(a) >= 0 ? 1 : -1; float foil = 2.6f * (Sqrt(along) * .385f - .165f * along - .22f * along * along * along); return Vector3.Lerp(front, back, along) + up * (side * thick * Max(0, foil));
    }, (_, _, p) => new(0, 0, Pale(p) * .5f, 1), (u, v) => new(v * 3 + 20, u * 3));

    private static Mesh Skin(float cell, float detail)
    {
        var heap = new Heap(); var hide = Body().Skin(cell); heap.Add(hide, p => new(0, Crusted(p), Pale(p), 1), Around);
        for (int i = 0; i < heap.Points.Count; i++) { var v = heap.Points[i]; if (v.Color.Y > .01f) heap.Points[i] = v with { Position = v.Position + v.Normal * v.Color.Y * (.035f + .075f * Cloud(v.Position * 9, 2)) }; }
        foreach (int s in (int[])[-1, 1])
        {
            Blade(heap, t => { float w = float.Lerp(.42f, .66f, Smooth(0, .55f, t)) * Sqrt(Max(0, 1 - Pow(t, 5))) + .01f; var mid = V(s * (1.10f + 1.55f * t), -.85f - .62f * t * t, -2.35f + 1.30f * t); var way = Vector3.Normalize(V(-s * .55f, 0, 1)); return (mid - way * w * .85f, mid + way * w * 1.05f, .19f * (1 - .75f * t)); }, V(-s * .28f, .96f, .05f), (int)(30 * detail) & ~1, (int)(26 * detail));
            // The tail: a wide half moon with a notch, and points that hang a little.
            Blade(heap, t => { float x = 2.62f * t; var front = V(s * x, .26f - .10f * t * t, 5.30f + 1.42f * Pow(t, 1.35f)); float back = 6.86f + .30f * Sin(PI * Min(1, t * 1.25f)) * .9f - .26f * Exp(-t * t * 160) - .08f * t; return (front, V(s * x, .26f - .10f * t * t, Max(front.Z + .03f, back)), .20f * (1 - .85f * t)); }, V(0, 1, 0), (int)(28 * detail) & ~1, (int)(34 * detail));
        }
        return heap.Done();
    }

    // ---------------------------------------------------------------- the bones

    private static Mesh Bones(float cell, float detail)
    {
        var heap = new Heap(); Vector4 Bone(float age) => new(.25f, age, 0, 1); int S(int n) => Math.Max(4, (int)(n * detail));
        // The skull: a small case for a small brain behind, and from it the bow of the upper jaw.
        var c = new Clay().Egg(0, V(0, .72f, -3.15f), V(1.02f, .52f, .52f), .20f).Egg(0, V(0, .98f, -3.55f), V(.55f, .34f, .55f), .20f).Egg(0, V(0, .35f, -2.80f), V(.34f, .34f, .30f), .15f);
        for (int i = 0; i + 1 < Bow.Length; i++) c.Rod(0, Bow[i] - V(0, .16f, 0), Bow[i + 1] - V(0, .10f, 0), .23f - .045f * i, .23f - .045f * (i + 1), 1.85f - .16f * i, .10f);
        // Along the upper jaw two bones lie side by side, with a groove between them.
        for (int i = 0; i + 1 < Bow.Length; i++) c.Cut(Bow[i] + V(0, .13f - .042f * i, 0), Bow[i + 1] + V(0, .15f - .042f * (i + 1), 0), .055f - .008f * i, .047f - .008f * i, .05f);
        foreach (int s in (int[])[-1, 1])
        {
            c.Rod(0, V(s * .60f, .80f, -3.35f), V(s * 1.22f, .18f, -3.62f), .19f, .15f, 1, .16f).Rod(0, V(s * 1.22f, .18f, -3.62f), V(s * 1.26f, -.10f, -3.20f), .15f, .20f, 1, .12f);
            // The nose opens on top, and behind it lie the hollows for the ears.
            c.Cut(V(s * .13f, 1.40f, -3.9f), V(s * .16f, .95f, -3.45f), .10f, .07f, .06f).Cut(V(s * .62f, .34f, -2.65f), V(s * .55f, .42f, -3.0f), .17f, .10f, .08f).Egg(0, V(s * 1.16f, .06f, -3.44f), V(.17f, .32f, .34f), .10f).Cut(V(s * 1.42f, .02f, -3.46f), V(s * 1.10f, .08f, -3.42f), .22f, .15f, .035f);
        }
        heap.Add(c.Skin(cell * .75f), p => Bone(.45f + .4f * Cloud(p * 1.2f, 2)), p => new(p.Z, p.X + p.Y));
        foreach (int s in (int[])[-1, 1])
        {
            // The lower jaw: two bones like the frames of a boat.
            heap.Tube([V(s * 1.16f, -.28f, -3.18f), V(s * 1.46f, -.52f, -4.0f), V(s * 1.52f, -.72f, -4.9f), V(s * 1.28f, -.82f, -5.9f), V(s * .84f, -.74f, -6.60f), V(s * .34f, -.62f, -6.96f)], t => .125f + .085f * Pow(Abs(t * 2 - 1), 3) + .03f * Sin(PI * t), Bone(.55f), S(14), Math.Max(2, (int)(6 * detail)), .72f);
            // What is left of the plates through which it ate. They hang from the bow like a torn curtain.
            int many = detail > .7f ? 92 : 34; for (int k = 0; k < many; k++)
            {
                float t = .06f + .86f * k / many, own = Craft.Roll(k + (s < 0 ? 500 : 0), 71); if (own < .30f + .25f * Sin(k * .21f + s)) continue; float q = t * (Bow.Length - 1); int i = Math.Min((int)q, Bow.Length - 2); var top = Vector3.Lerp(Bow[i], Bow[i + 1], q - i) + V(s * (.26f - .15f * t), -.26f, 0);
                float tall = (.35f + 1.05f * Sin(PI * Pow(t, .8f))) * (.35f + .65f * Craft.Roll(k, 72)), wide = .20f - .08f * t, lean = .12f * (Craft.Roll(k, 73) - .5f); int strands = detail > .7f ? 3 : 1; for (int h = 0; h < strands; h++) { int hair = h; float ends = 1 - .45f * Craft.Roll(k * 5 + h, 82); heap.Net(1, Math.Max(3, (int)(7 * detail)), (u_, v_) => { float u = (hair + u_ * (1 - .8f * v_)) / strands, v = v_ * ends; return top + V(s * (u - .15f) * wide * (1 - .85f * v) + s * .18f * v, -tall * v, lean * v + .05f * Sin(v * 4 + k)); }, (_, v, _) => new(.5f, v, own, 1), (u, v) => new(u * .3f, v * tall), true); }
            }
        }
        // The back, bone by bone, from the neck to the root of the tail.
        const int Joints = 52; Vector3 Spine(float t) => V(0, .62f - .10f * Sin(PI * t) - .30f * t * t, float.Lerp(-2.62f, 6.35f, 1 - Pow(1 - t, 1.18f)));
        for (int k = 0; k < Joints; k++)
        {
            float t = (k + .5f) / Joints, big = float.Lerp(.215f, .040f, Pow(t, 1.5f)) + .05f * Sin(PI * Min(1, t * 1.6f)), gap = Vector3.Distance(Spine(k / (float)Joints), Spine((k + 1f) / Joints)); var at = Spine(t); float age = .35f + .5f * Craft.Roll(k, 74);
            heap.Tube([at - V(0, 0, gap * .41f), at, at + V(0, 0, gap * .41f)], v => big * (1 - .16f * Sin(PI * v)), Bone(age), S(12), Math.Max(2, (int)(3 * detail))); if (t > .90f) continue;
            float up = (k < 5 ? .16f : .52f * Sin(PI * Pow(t, .55f)) + .10f) * (1 - .3f * t), broken = Craft.Roll(k, 75) < .13f ? .45f : 1; heap.Tube([at + V(0, big * .7f, 0), at + V(0, big + up * .5f * broken, gap * .16f), at + V(0, big + up * broken, gap * .38f)], v => .085f * (1 - .25f * v) * (1 - .4f * t), Bone(age), S(7), 2, .30f);
            if (t < .72f) foreach (int s in (int[])[-1, 1]) { float out_ = (k < 16 ? .30f : .62f * Sin(PI * Math.Clamp((t - .15f) / .62f, 0, 1))) + .12f; heap.Tube([at + V(s * big * .7f, 0, 0), at + V(s * (big + out_ * .5f), -.02f, .02f), at + V(s * (big + out_), -.06f, .05f)], v => .070f * (1 + .25f * v) * (1 - .4f * t), Bone(age), S(6), 1, 1.35f); }
        }
        // Fourteen pairs of ribs. Some are broken off, and between them hangs what grows in the bay.
        for (int k = 0; k < 14; k++) foreach (int s in (int[])[-1, 1])
        {
            float t = (k + 1.2f) / Joints, long_ = 1 - .034f * Abs(k - 5) - (k > 9 ? .07f * (k - 9) : 0), end = Craft.Roll(k + (s < 0 ? 40 : 0), 76) < .16f ? .55f : 1; var at = Spine(t * 1.32f);
            Vector3 On(float q) { float a = q * 2.45f; return at + V(s * (.16f + 1.24f * long_ * Sin(a) * (a > 1.57f ? .94f + .06f * Sin(a) : 1)), .04f + 1.02f * long_ * (Cos(a) - 1) * (a > 1.57f ? 1.04f : .82f), .10f * q + .34f * q * q * long_); }
            heap.Tube([.. Enumerable.Range(0, 9).Select(i => On(i / 8f * end))], v => .048f + .026f * Sin(PI * Min(1, v * 1.3f)), Bone(.30f + .6f * Craft.Roll(k * 2 + (s < 0 ? 1 : 0), 77)), S(9), Math.Max(1, (int)(2 * detail)), .62f);
            if (detail > .7f && Craft.Roll(k + (s < 0 ? 30 : 0), 78) < .5f) for (int j = 0; j < 3; j++) { var from = On(.35f + .16f * j); float tall = .35f + .8f * Craft.Roll(k * 3 + j, 79), own = Craft.Roll(k * 3 + j, 80); heap.Net(2, 9, (u, v) => from + V((u - .5f) * (.05f + .09f * Craft.Roll((int)(v * 9.1f) + j * 11 + k * 40, 81)) * (1 - .5f * v) + .05f * Sin(v * 6 + k), -tall * v, .07f * Sin(v * 5 + j * 2) + .10f * v), (_, v, _) => new(.875f, v, own, 1), (u, v) => new(u, v * tall), true); }
        }
        foreach (int s in (int[])[-1, 1])
        {
            // A shoulder like a fan, a short arm, and in the paddle five fingers.
            var joint = V(s * 1.14f, -.42f, -2.05f); heap.Tube([V(s * .98f, .42f, -1.72f), V(s * 1.12f, -.02f, -1.90f), joint], v => float.Lerp(.44f, .10f, Pow(v, .8f)), Bone(.6f), S(12), 3, .16f);
            var elbow = V(s * 1.48f, -.86f, -1.96f); heap.Tube([joint, elbow], v => .13f + .04f * Abs(v * 2 - 1), Bone(.5f), S(10), 3); foreach (float o in (float[])[-.14f, .16f]) heap.Tube([elbow + V(0, 0, o * .8f), elbow + V(s * .42f, -.17f, .30f + o * 1.3f)], v => .075f + .03f * Abs(v * 2 - 1), Bone(.5f), S(8), 3, .7f);
            for (int f = 0; f < 5; f++) { float fan = (f - 2) / 2f; var from = elbow + V(s * .50f, -.20f, .36f + .11f * (f - 2)); int bones = f is 0 or 4 ? 3 : 5; for (int b = 0; b < bones; b++) { var way = Vector3.Normalize(V(s * .82f, -.42f, .58f + .42f * fan)); var to = from + way * (.19f - .018f * b); heap.Tube([from + way * .012f, to], v => (.043f - .005f * b) * (1 + .35f * Abs(v * 2 - 1)), Bone(.4f + .1f * f), S(6), 2, .7f); from = to; } }
        }
        return heap.Done();
    }

    /// <summary>What the village set up of her on land: the jaw as a gate and the ribs as a way. X is across the way, Z along it, and the land says how high each foot stands.</summary>
    public static Mesh Raised(Func<float, float, float> land, float detail)
    {
        var heap = new Heap(); Vector4 Bone(float age) => new(.25f, age, 0, 1); int S(int n) => Math.Max(4, (int)(n * detail)); int each = Math.Max(2, (int)(5 * detail));
        foreach (int s in (int[])[-1, 1])
        {
            const float z = Jaws; float y = land(s * 1.6f, z); heap.Tube([V(s * 1.50f, y - .5f, z), V(s * 1.72f, y + .7f, z - .02f), V(s * 1.74f, y + 1.9f, z - .05f), V(s * 1.42f, y + 3.1f, z - .04f), V(s * .84f, y + 3.98f, z), V(s * .13f, y + 4.42f, z + .04f)], t => .195f - .085f * t + .05f * Pow(Max(0, .35f - t) / .35f, 2), Bone(.75f), S(18), each, .72f);
            for (int k = 0; k < Pairs; k++)
            {
                float at = First + k * Apart + .10f * (Craft.Roll(k * 2 + s, 90) - .5f), big = 1 - .05f * Abs(k - 2) - .06f * Craft.Roll(k * 3 + s, 91), foot = land(s * 1.6f, at), end = k == 4 && s < 0 ? .62f : 1;
                Vector3 On(float q) { q *= end; float a = q * 2.05f; return V(s * (1.52f + .26f * Sin(a * 1.25f) - 1.42f * big * Pow(q, 2.3f)), foot - .45f + 3.25f * big * Sin(MathF.Min(1.5f, a * .80f)), at + .22f * q * q + .05f * Sin(k * 2.1f + s) * q); }
                heap.Tube([.. Enumerable.Range(0, 9).Select(i => On(i / 8f))], v => .088f + .030f * Sin(PI * Min(1, v * 1.2f)) - .045f * v, Bone(.45f + .45f * Craft.Roll(k * 2 + (s < 0 ? 1 : 0), 92)), S(12), Math.Max(1, (int)(3 * detail)), .60f);
            }
        }
        return heap.Done();
    }
    public const float Jaws = 3.5f, First = 5.0f, Apart = 1.02f; public const int Pairs = 5;
    /// <summary>One bone of the back, lying on its flat side: high enough to put a small house on it, or to sit.</summary>
    public static Mesh Drum(float r, float high, float detail)
    {
        var heap = new Heap(); int S(int n) => Math.Max(6, (int)(n * detail)); var dye = new Vector4(.25f, .8f, 0, 1);
        heap.Net(S(40), S(18), (u, v) => { var (s, k) = SinCos(u * Tau); float q = v < .5f ? 1 : 1 - (v - .5f) * 2, y = v < .5f ? v * 2 * high : high - .02f * Sin(PI * q); float wide = r * q * (1 - .13f * Sin(PI * Min(1, v * 2))) * (1 + .03f * Sin(u * Tau * 3 + 1)); return V(k * wide, y + .012f * Sin(q * 16) * (v > .5f ? q : 0), s * wide); }, (_, _, _) => dye, (u, v) => new(u * 3, v * 2));
        foreach (int s in (int[])[-1, 1]) heap.Tube([V(s * r * .7f, high * .55f, 0), V(s * r * 1.5f, high * .52f, .05f), V(s * r * 2.15f, high * .42f, .12f)], v => .105f * (1 + .35f * v), dye, S(10), Math.Max(1, (int)(3 * detail)), 1.6f);
        return heap.Done();
    }
    public static Batch Laid(Mesh mesh, Matrix4x4 at, string id) => new(mesh, [new(at, default)]) { Id = id, ShadowCascades = 0b0011, StaticTransforms = true };

    /// <summary>The eyes are always there.</summary>
    private static Mesh Eyes(float detail)
    {
        var heap = new Heap(); foreach (int s in (int[])[-1, 1])
        {
            var at = Eye(s); var way = Vector3.Normalize(V(s, -.10f, -.16f)); var along = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way)); var over = Vector3.Cross(way, along);
            heap.Net(Math.Max(8, (int)(32 * detail)), Math.Max(4, (int)(16 * detail)), (u, v) => { var (a, b) = SinCos(u * Tau); var (q, h) = SinCos(v * PI * .5f); return at + (along * b * 1.12f + over * a * .92f) * (q * .088f) + way * (h * .050f); }, (_, v, _) => new(.75f, v, 0, 1), (u, v) => new(Cos(u * Tau) * v, Sin(u * Tau) * v), true);
        }
        return heap.Done();
    }

    private static (Mesh, Mesh, Mesh, Mesh) Make(float cell, float detail) { var skin = Skin(cell, detail); var film = Skin(Max(cell, .11f), Min(detail, .7f)); return (skin, new Mesh(film.Vertices, film.Indices) { Shading = Thin.Value }, Bones(cell, detail), Eyes(detail)); }

    // ---------------------------------------------------------------- the picture

    /// <summary>A small one needs its details only from close by.</summary>
    private static bool Close(Matrix4x4 at, Vector3 eye) => Vector3.Distance(at.Translation, eye) < 45 * at.GetDeterminant() + 11;
    /// <summary>One whale in the scene. Beat is how often the tail has gone up and down, bend how it arches its back, flesh from 0 (bones in the rain) to 1.</summary>
    public static void Draw(Scene scene, Vector3 eye, Matrix4x4 at, float beat, float force, float bend, float flesh, string id)
    {
        var (skin, _, bones, eyes) = Close(at, eye) ? Near.Value : Afar.Value; var own = new Vector4((beat - Floor(beat)) * Tau, force, bend, flesh);
        bool whole = flesh >= .995f; if (!whole) scene.Batches.Add(new(bones, [new(at, own)]) { Id = id + "-bones", ShadowCascades = 1 }); scene.Batches.Add(new(eyes, [new(at, own)]) { Id = id + "-eyes", Passes = RenderPass.Color });
        if (flesh > .01f) scene.Batches.Add(new(skin, [new(at, own)]) { Id = id + "-skin", ShadowCascades = 1 });
    }
    /// <summary>The rain on a back that is not there. It belongs into the scene after the water, which would hide it.</summary>
    public static void Rain(Scene scene, Vector3 eye, Matrix4x4 at, float beat, float force, float bend, float flesh, string id, float rain)
    {
        if (rain < .02f || flesh >= .995f) return; var own = new Vector4((beat - Floor(beat)) * Tau, force, bend, flesh); var film = (Close(at, eye) ? Near.Value : Afar.Value).Film;
        scene.Batches.Add(new(film, [new(at, own with { W = 2 + rain * (1 - flesh) })]) { Id = id + "-film", Passes = RenderPass.Transparent });
    }

    public static void Shows()
    {
        void Add(string name, float flesh, float turn, float size) => Show.Add(name, c => { if (!Ahead()) return; var at = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(0, 2 * size, 0); Draw(c.Scene, c.Eye, at, c.Time * .12f, .5f, 0, flesh, "whale"); Rain(c.Scene, c.Eye, at, c.Time * .12f, .5f, 0, flesh, "whale", 1); });
        Add("whale", 1, 1.2f, .3f); Add("whale-bones", 0, 1.2f, .3f); Add("whale-rain", 0, 1.2f, .3f); Add("whale-half", .45f, 1.2f, .3f); Add("whale-big", 1, 1.2f, 1);
    }
}
