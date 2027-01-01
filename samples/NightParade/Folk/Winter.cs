using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>What people of the winter country wear over their clothes: a coat of rice straw, a wide hat or a hood, and boots. Every halm is there, over a dark layer that closes the gaps.</summary>
internal static class Winter
{
    private static readonly PbrMaterial Dry = new(Vector4.One, 0, .82f);
    private static float Dice(int i, uint s) => SeededNoise.At(i, (int)s);

    private sealed class Sheaf
    {
        public readonly List<Vertex> At = []; public readonly List<uint> Ix = []; public readonly List<float> Low = [];

        /// <summary>One halm with three sides, thin at its end. Straw is pale where the light has been, brown where it is bound, and wet at the tips.</summary>
        public void Halm(Vector3[] way, float wide, Vector3 color, Vector3 up, float root = .7f, float tip = .15f)
        {
            uint start = (uint)At.Count; int n = way.Length; for (int k = 0; k < n; k++)
            {
                var g = Vector3.Normalize(way[Math.Min(k + 1, n - 1)] - way[Math.Max(k - 1, 0)]); var x = Vector3.Normalize(Vector3.Cross(up, g)); var y = Vector3.Cross(g, x); float t = k / (n - 1f), w = wide * (root + (1 - root) * Min(1, t * 4)) * (1 - (1 - tip) * t * t * t);
                for (int i = 0; i < 3; i++) { float a = Tau * i / 3 + PI / 2; var d = x * Cos(a) + y * Sin(a) * .7f; At.Add(new(way[k] + d * w / 2, Vector3.Normalize(d), new(color * (.50f + .50f * Min(1, t * 2.5f)), 1), default)); }
            }
            for (uint k = 0; k + 1 < n; k++) for (uint i = 0; i < 3; i++) { if (i == 1) continue; /* nobody sees the side to the body */ uint q = start + k * 3 + i, r = start + k * 3 + (i + 1) % 3; Ix.AddRange([q, r, r + 3, q, r + 3, q + 3]); }
        }
        public void Sheet(int a, int b, Func<float, float, Vector3> f, Func<float, float, Vector3> color, bool both = false, Func<float, float, bool>? keep = null, int inner = 1)
        {
            // Of the inner side one sees little, so it can be made of fewer pieces.
            var fine = (a, b); for (int back = 0; back < (both ? 2 : 1); back++)
            {
                (a, b) = back == 1 ? (Math.Max(6, fine.a / inner), Math.Max(4, fine.b / inner)) : fine;
                uint start = (uint)At.Count; for (int j = 0; j <= b; j++) for (int i = 0; i <= a; i++)
                {
                    float u = i / (float)a, v = j / (float)b, w = Math.Clamp(v, .004f, .996f); var n = Vector3.Cross(f(u + .004f, w) - f(u - .004f, w), f(u, w + .004f) - f(u, w - .004f)); n = n.LengthSquared() < 1e-16f ? Vector3.UnitY : Vector3.Normalize(n);
                    At.Add(new(f(u, v) - (back == 1 ? n * (inner > 1 ? .008f : .0015f) : default), back == 1 ? -n : n, new(color(u, v) * (back == 1 ? .55f : 1), 1), new(u, v)));
                }
                for (uint j = 0; j < b; j++) for (uint i = 0; i < a; i++) { if (keep != null && !keep((i + .5f) / a, (j + .5f) / b)) continue; uint q = start + j * (uint)(a + 1) + i, r = q + (uint)a + 1; Ix.AddRange(back == 1 ? [q, r + 1, q + 1, q, r, r + 1] : [q, q + 1, r + 1, q, r + 1, r]); }
            }
        }
        public void Rope(Vector3[] way, float thick, Vector3 color, int sides = 6)
        {
            uint start = (uint)At.Count; int n = way.Length; for (int k = 0; k < n; k++)
            {
                var g = Vector3.Normalize(way[Math.Min(k + 1, n - 1)] - way[Math.Max(k - 1, 0)]); var x = Vector3.Normalize(Vector3.Cross(g, new(.2f, .9f, .3f))); var y = Vector3.Cross(g, x);
                for (int i = 0; i < sides; i++) { float a = Tau * i / sides; var d = x * Cos(a) + y * Sin(a); float twist = .5f + .5f * Cos(2 * a - k * 1.3f); At.Add(new(way[k] + d * thick * (.75f + .25f * twist), d, new(color * (.45f + .55f * twist), 1), default)); }
            }
            for (uint k = 0; k + 1 < n; k++) for (uint i = 0; i < sides; i++) { uint q = start + k * (uint)sides + i, r = start + k * (uint)sides + (i + 1) % (uint)sides; Ix.AddRange([q, r, r + (uint)sides, q, r + (uint)sides, q + (uint)sides]); }
        }
        /// <summary>Turns every triangle so that it looks where its corners look.</summary>
        public Mesh Done()
        {
            for (int i = 0; i < Ix.Count; i += 3) { var (a, b, c) = (At[(int)Ix[i]], At[(int)Ix[i + 1]], At[(int)Ix[i + 2]]); if (Vector3.Dot(Vector3.Cross(b.Position - a.Position, c.Position - a.Position), a.Normal + b.Normal + c.Normal) < 0) (Ix[i + 1], Ix[i + 2]) = (Ix[i + 2], Ix[i + 1]); }
            return new([.. At], [.. Ix]) { Material = Dry };
        }
    }
    private static Vector3 Tint(int i, uint seed) { float a = Dice(i, seed), b = Dice(i, seed + 1); return Vector3.Lerp(new(.150f, .100f, .052f), new(.420f, .322f, .190f), a) * (.70f + .40f * b); }
    private static readonly Vector3 Deep = new(.115f, .080f, .044f);

    /// <param name="gap">How far it is open in front, to each side of the middle, in radians. Whoever needs both arms wears it on the back.</param>
    /// <summary>The coat hangs over the shoulders like a tent: along every direction it follows the outermost line of the body and never comes in again.</summary>
    public static SkinPart Cape(SkinnedModel body, Matrix4x4[] rest, IEnumerable<Vector3> skin, int level, string name_, float low = 0, float gap = .07f)
    {
        level = Math.Max(1, level); // a few broad straws, close by too
        const int Ways = 48; int neck = body.FindBone("neck"), chest = body.FindBone("chest"); var root = rest[neck].Translation; float top = root.Y + .005f; var axis = new Vector2(root.X, root.Z + .012f); var bins = new List<Vector2>[Ways]; for (int i = 0; i < Ways; i++) bins[i] = [new(.078f, top)];
        foreach (var p in skin) { var d = new Vector2(p.X, p.Z) - axis; float r = d.Length(); if (p.Y > top || p.Y < .45f - low * .6f || r < .06f) continue; int k = (int)Round(Atan2(d.X, d.Y) / Tau * Ways) + Ways; for (int o = -1; o <= 1; o++) bins[(k + o) % Ways].Add(new(r, p.Y)); }
        const int Steps = 24; float Hem(float a) => (name_ == "kuzuha" ? .80f : .66f) - low + .10f * Cos(a) + .015f * Sin(a * 5 + name_.Length); var line = new Vector2[Ways][];
        for (int i = 0; i < Ways; i++)
        {
            // The upper hull, from the neck to the widest place, and from there straight down.
            var hull = new List<Vector2>(); foreach (var p in bins[i].OrderBy(p => p.X).ThenByDescending(p => p.Y)) { while (hull.Count > 1 && Turn(hull[^2], hull[^1], p) >= 0) hull.RemoveAt(hull.Count - 1); hull.Add(p); }
            float hem = Hem(Tau * i / Ways); hull.RemoveAll(p => p.Y < hem + .05f && p != hull[0]); hull.Add(new(hull[^1].X + .045f, hem)); float all = 0; for (int k = 1; k < hull.Count; k++) all += Vector2.Distance(hull[k], hull[k - 1]);
            line[i] = [.. Enumerable.Range(0, Steps + 1).Select(s => { float go = all * s / Steps; for (int k = 1; k < hull.Count; k++) { float l = Vector2.Distance(hull[k], hull[k - 1]); if (go <= l || k == hull.Count - 1) return Vector2.Lerp(hull[k - 1], hull[k], Min(1, go / Max(l, 1e-5f))); go -= l; } return hull[^1]; })];
            static float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
        }
        for (int again = 0; again < 3; again++) { var was = line.Select(l => (Vector2[])l.Clone()).ToArray(); for (int i = 0; i < Ways; i++) for (int s = 0; s <= Steps; s++) { var m = (was[(i + 1) % Ways][s] + was[(i + Ways - 1) % Ways][s]) / 2; line[i][s] = Vector2.Lerp(was[i][s], m, .5f); } }
        Vector3 On(float a, float t, float off)
        {
            float f = (a / Tau % 1 + 1) % 1 * Ways, g = Math.Clamp(t, 0, 1) * Steps; int i = (int)f % Ways, s = Math.Min((int)g, Steps - 1); var p = Vector2.Lerp(Vector2.Lerp(line[i][s], line[i][s + 1], g - s), Vector2.Lerp(line[(i + 1) % Ways][s], line[(i + 1) % Ways][s + 1], g - s), f - (int)f);
            float r = p.X + off * (.35f + .65f * Min(1, t * 3)); return new(axis.X + Sin(a) * r, p.Y + off * .8f * (1 - Min(1, t * 2)), axis.Y + Cos(a) * r);
        }
        var to = new Sheaf(); float Gap = gap; float Open(float t) => Gap + .05f * t;
        to.Sheet(level == 0 ? 96 : 26, level == 0 ? 24 : 6, (u, v) => On(Gap + .09f + (Tau - 2 * Gap - .18f) * u, v * .90f, .008f), (u, v) => Deep * (.5f + .3f * v + .9f * Dice((int)(u * 95.9f), 61)), true);
        // Six rows, each bound at its head and lying over the one below.
        int rows = level == 0 ? 7 : level == 1 ? 4 : 3, seed = 0; for (int row = rows - 1; row >= 0; row--)
        {
            float from = row / (float)rows * .86f, length = 1.45f / rows + .06f; int many = level switch { 0 => 170 + 26 * row, 1 => 42 + 8 * row, _ => 24 }; float wide = level switch { 0 => .0090f, 1 => .045f, _ => .05f };
            for (int i = 0; i < many; i++, seed++)
            {
                float a = Tau * (i + Dice(seed, 11)) / many; float end = Min(1.06f, from + length * (.72f + .42f * Dice(seed, 12))); if (Abs(IEEERemainder(a, Tau)) < Open(from) * (.8f + .5f * Dice(seed, 13))) continue; float drift = (Dice(seed, 14) - .5f) * .16f, lift = .010f + .012f * Dice(seed, 15) + .003f * (rows - row); int n = level == 0 ? 4 : 3;
                var way = Enumerable.Range(0, n).Select(k => { float t = k / (n - 1f); return On(a + drift * t * t, from + (end - from) * t, lift + .022f * t * t * Dice(seed, 16) + .010f * t) - new Vector3(0, Max(0, from + (end - from) * t - 1) * .5f, 0); }).ToArray(); var mid = way[n / 2]; to.Halm(way, wide * (.7f + .7f * Dice(seed, 17)), Tint(seed, 18), Vector3.Normalize(new(mid.X - axis.X, .3f, mid.Z - axis.Y)));
            }
        }
        // A braided collar, and a cord that is tied in front.
        var cord = new Vector3(.30f, .22f, .125f); to.Rope([.. Enumerable.Range(0, 25).Select(k => On(.042f + (Tau - .084f) * k / 24, 0, .016f) + new Vector3(0, .004f, 0))], .011f, cord, level == 0 ? 8 : 5);
        if (level < 2) foreach (float s in (float[])[-1, 1]) { var p = On(0, 0, .024f); to.Rope([.. Enumerable.Range(0, 7).Select(k => { float t = k / 6f; return On(s * (.049f - .06f * t), t * .34f, .030f) + new Vector3(s * .006f * Sin(t * 5), 0, 0); })], .0045f, cord, 5); }
        return Hung("straw", to, [chest], rest, v => new(0, 0, 0, 0, Vector4.UnitX));
    }

    /// <summary>A hat of sedge: a flat cone, sewn round and round, with ribs of bamboo below.</summary>
    public static SkinPart Hat(int head, Matrix4x4 undo, int level, float wide = .245f)
    {
        level = Math.Max(1, level); // a few broad straws, close by too
        Matrix4x4.Invert(undo, out var bone); var middle = new Vector3(0, Crown.Y - .048f, Crown.Z); var to = new Sheaf(); float Wide = wide, Deepness = .150f * wide / .245f; int round = level switch { 0 => 144, 1 => 32, _ => 20 }, down = level switch { 0 => 90, 1 => 8, _ => 4 };
        Vector3 Top(float u, float v) { float a = Tau * u, r = Wide * v * (1 + .012f * Sin(a * 3 + 1) + .006f * Sin(a * 7)); return middle + new Vector3(Sin(a) * r, .040f - Deepness * (v * .86f + .14f * v * v) + (level == 0 ? .0011f * Sin(v * Tau * 30) : 0) + .004f * Sin(a * 2 + .5f) * v, Cos(a) * r); }
        to.Sheet(round, down, Top, (u, v) => { float row = Floor(v * 30), streak = Dice((int)(u * 143) + (int)row * 7, 41); return Vector3.Lerp(new(.200f, .145f, .080f), new(.400f, .320f, .195f), .35f + .4f * streak) * (.72f + .28f * Sin(v * Tau * 30)) * (.85f + .15f * Dice((int)row, 42)); });
        to.Sheet(level == 0 ? 72 : 24, level == 0 ? 10 : 3, (u, v) => Top(1 - u, v) - new Vector3(0, .005f, 0), (u, v) => new Vector3(.20f, .135f, .065f) * (.5f + .5f * v));
        if (level < 2)
        {
            to.Rope([.. Enumerable.Range(0, 33).Select(k => Top(k / 32f, 1) - new Vector3(0, .003f, 0))], .0042f, new(.27f, .20f, .11f), 5);
            // The cord goes from the ring inside down before the ears and is tied below the chin.
            foreach (float s in (float[])[-1, 1]) to.Rope([.. Enumerable.Range(0, 8).Select(k => { float t = k / 7f; var from = Crown + new Vector3(s * .082f, -.055f, .012f); var chin = Crown + new Vector3(s * .006f, -.262f, .050f); var p = Vector3.Lerp(from, chin, t); p.X += s * .016f * Sin(t * PI); return p; })], .0026f, new(.10f, .055f, .040f), 5);
        }
        return new("straw", to.Done(), [head], [undo], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), to.At.Count)], []);
    }
    /// <summary>The top of a head above the eyes, in the place where all heads are made.</summary>
    private static readonly Vector3 Crown = new(0, 1.600f, -.010f);

    /// <summary>What children wear when it snows: a sheaf of straw, tied at the top and opened over the head, so that the face looks out of it.</summary>
    public static SkinPart Hood(int head, Matrix4x4 undo, int level)
    {
        level = Math.Max(1, level); // a few broad straws, close by too
        var to = new Sheaf(); const float High = .070f, Long = .47f; bool Face(float a, float t) { a = IEEERemainder(a, Tau); float y = t * Long; return Abs(a) < .86f * Smooth(.112f, .205f, y) && y > .125f; }
        static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
        Vector3 On(float a, float t, float off) { float r = .016f + .142f * Pow(Min(1, t * 1.5f), .72f) + .060f * Max(0, t - .45f) + off; return Crown + new Vector3(Sin(a) * r, High - t * Long, Cos(a) * r * 1.06f - .012f - .02f * t); }
        to.Sheet(level == 0 ? 96 : 40, level == 0 ? 40 : 14, (u, v) => On(Tau * u, v * .97f, -.004f), (u, v) => Deep * (.6f + .6f * v), true, (u, v) => !Face(Tau * u, v * .97f) && !Face(Tau * u + .14f, v * .97f) && !Face(Tau * u - .14f, v * .97f));
        int seed = 5000; int rows = level == 0 ? 4 : 2; for (int row = rows - 1; row >= 0; row--)
        {
            float from = row == 0 ? .02f : row / (float)rows * .72f; int many = level switch { 0 => 210 + 70 * row, 1 => 44 + 18 * row, _ => 24 }; float wide = level switch { 0 => .0052f, 1 => .022f, _ => .04f };
            for (int i = 0; i < many; i++, seed++)
            {
                float a = Tau * (i + Dice(seed, 21)) / many, end = Min(1.03f, from + (row == 0 ? .46f : 1.5f / rows) * (.8f + .4f * Dice(seed, 22))); int n = level == 0 ? 7 : 4; if (Face(a, from + .02f)) continue;
                // Over the face a halm is cut off, a little unevenly.
                float stop = end; for (int k = 0; k <= 20; k++) { float t = from + (end - from) * k / 20; if (Face(a, t - .035f * Dice(seed, 23))) { stop = t; break; } } if (stop - from < .03f) continue; float lift = .004f + .010f * Dice(seed, 24) + .003f * (rows - row), drift = (Dice(seed, 25) - .5f) * .10f; if (stop < end) drift = 0;
                var way = Enumerable.Range(0, n).Select(k => { float t = k / (n - 1f); return On(a + drift * t * t, from + (stop - from) * t, lift + .010f * t * t * Dice(seed, 26)); }).ToArray(); to.Halm(way, wide * (.7f + .7f * Dice(seed, 27)), Tint(seed, 28), new(Sin(a), .35f, Cos(a)), .45f, .3f);
            }
        }
        // The knot at the top, and the ends that stand out of it.
        if (level < 2) { var tip = On(0, 0, 0) with { X = 0, Z = Crown.Z - .012f }; for (int k = 0; k < 3; k++) { float y = -.012f - .008f * k; to.Rope([.. Enumerable.Range(0, 17).Select(i => tip + new Vector3(Sin(Tau * i / 16) * (.026f + .003f * k), y, Cos(Tau * i / 16) * (.026f + .003f * k)))], .0048f, new(.27f, .19f, .10f), 6); } for (int i = 0; i < 70; i++, seed++) { float a = Tau * Dice(seed, 31), r = .010f + .045f * Dice(seed, 32); to.Halm([tip + new Vector3(Sin(a) * .012f, -.02f, Cos(a) * .012f), tip + new Vector3(Sin(a) * (.012f + r * .3f), .030f, Cos(a) * (.012f + r * .3f)), tip + new Vector3(Sin(a) * r, .055f + .035f * Dice(seed, 33), Cos(a) * r)], .0044f, Tint(seed, 34), new(Sin(a), .2f, Cos(a))); } }
        return new("straw", to.Done(), [head], [undo], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), to.At.Count)], []);
    }

    /// <summary>What a bride wears over her hair: one piece of thick white silk, round over the crown and deep over the brow, so that nobody sees her face before the evening.</summary>
    public static SkinPart Silk(int head, Matrix4x4 undo, int level)
    {
        const float High = .082f, Long = .345f; static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
        // From one edge beside the face round the back of the head to the other edge. Over the brow the two edges meet.
        Vector3 On(float u, float t)
        {
            float y = t * Long, opens = 1.02f * Smooth(.118f, .200f, y), a = opens + (Tau - 2 * opens) * u, front = .5f + .5f * Cos(a), r = .156f * Pow(Min(1, t * 2.1f), .48f) * (1 - .20f * Smooth(.55f, 1, t)) + .0035f * Sin(a * 9 + 1) * t;
            return Crown + new Vector3(Sin(a) * r * .88f, High - y + .012f * front * Smooth(0, .4f, t), Cos(a) * r * 1.02f - .010f + .016f * front * Smooth(.1f, .4f, t));
        }
        var to = new Sheaf(); to.Sheet(level switch { 0 => 72, 1 => 36, _ => 18 }, level switch { 0 => 30, 1 => 15, _ => 8 }, On, (u, v) => new Vector3(.40f, .38f, .34f) * (.90f + .10f * Smooth(0, .12f, Min(u, 1 - u))), true);
        return new("silk", new Mesh([.. to.At], [.. to.Ix]) { Material = new(Vector4.One, 0, .62f) }, [head], [undo], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), to.At.Count)], []);
    }

    /// <summary>Boots of plaited straw to the middle of the shin, with a rolled edge.</summary>
    public static IEnumerable<SkinPart> Boots(SkinnedModel body, Matrix4x4[] rest, int level)
    {
        level = Math.Max(1, level); // a few broad straws, close by too
        var to = new Sheaf(); var feet = new List<(int From, int Foot, int Knee)>();
        foreach (string side in (string[])[".L", ".R"])
        {
            int foot = body.FindBone("foot" + side), knee = body.Bones[foot].Parent; feet.Add((to.At.Count, foot, knee)); var joint = rest[foot].Translation; var up = Quaternion.CreateFromAxisAngle(Vector3.UnitX, Sandals.Flat);
            // From the sole up: the outline of the foot, then the leg.
            Vector3 On(float u, float v)
            {
                float a = Tau * u, x = Sin(a), z = Cos(a); float shaft = Math.Clamp((v - .42f) / .20f, 0, 1); shaft = shaft * shaft * (3 - 2 * shaft); float low = Min(1, v / .14f); low = Sqrt(low * (2 - low));
                float y = -.055f + .200f * v; var sole = new Vector3(x * (.030f + .023f * low), y, .058f + z * (.105f + .032f * low) - (z > 0 ? .30f * Max(0, v - .14f) * z : 0)); var leg = new Vector3(x * .050f, y, -.008f + z * .056f); var p = Vector3.Lerp(sole, leg, shaft); if (level == 0) p += new Vector3(x, 0, z) * (.0022f * Sin(v * 26 * PI) * Sin(a * 18 + Floor(v * 26) * PI)); return joint + Vector3.Transform(p, up);
            }
            to.Sheet(level switch { 0 => 90, 1 => 18, _ => 8 }, level switch { 0 => 72, 1 => 10, _ => 5 }, On, (u, v) => { float row = Floor(v * 26); return Tint((int)(u * 36) + (int)row * 37, 51) * (level == 0 ? .55f + .45f * Abs(Sin(v * 26 * PI)) : .72f) * (v < .1f ? .5f : 1); }, true, inner: level == 0 ? 4 : 2);
            if (level < 2) to.Rope([.. Enumerable.Range(0, 13).Select(k => On(k / 12f, 1))], .007f, new(.30f, .22f, .125f), 6); if (level == 0) to.Rope([.. Enumerable.Range(0, 25).Select(k => { var p = On(k / 24f, .66f); var c = On(0, .66f) * .5f + On(.5f, .66f) * .5f; return p + (p - c) * .06f; })], .0045f, new(.20f, .14f, .075f), 5);
        }
        int[] joints = [.. feet.SelectMany(f => (int[])[f.Foot, f.Knee])]; int split = feet[1].From; int at = 0; yield return Hung("boots", to, joints, rest, v => { int k = at++ < split ? 0 : 2; float w = Math.Clamp((v.Position.Y - rest[joints[k]].Translation.Y - .03f) / .08f, 0, 1); return new(k, k + 1, 0, 0, new(1 - w, w, 0, 0)); });
    }
    // A stick of bamboo, held at its thick end, and a cord at the thin one.
    private static readonly Homes.House Stick = new("snow-stick", (m, _, _) => { m.Tube(Homes.Looks.Bamboo, [new(0, -.02f, -.10f), new(0, 0, 0), new(0, .035f, .20f), new(0, .045f, .36f)], t => .0070f - .0025f * t, null, 8, null, 0, true); m.Cord(Homes.Looks.Hemp, .0016f, new Vector3(0, .044f, .355f), new Vector3(0, -.034f, .356f)); }, 1);
    /// <summary>The lantern that somebody carries low before the feet. It hangs quite still.</summary>
    public static void Lamp(Canvas canvas, Matrix4x4 hand)
    {
        var ahead = Vector3.Normalize(new Vector3(hand.M31, 0, hand.M33)); var at = hand.Translation + new Vector3(0, -.075f, 0); var place = Matrix4x4.CreateRotationY(Atan2(ahead.X, ahead.Z)) * Matrix4x4.CreateTranslation(at); Stick.Draw(canvas, place); Tale.Kawauso.Lamp(canvas, Vector3.Transform(new Vector3(0, -.15f, .356f), place));
    }
    private static SkinPart Hung(string name, Sheaf to, int[] joints, Matrix4x4[] rest, Func<Vertex, SkinWeights> weigh) => new(name, to.Done(), joints, [.. joints.Select(b => Matrix4x4.Invert(rest[b], out var undo) ? undo : default)], [.. to.At.Select(weigh)], []);
}
