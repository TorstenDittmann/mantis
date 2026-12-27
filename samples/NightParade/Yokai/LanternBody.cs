using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using Joint = Mantis.Rendering.Bone;

namespace MantisProject.Yokai;

/// <summary>
/// An old paper lantern that nobody carries, after the "Bura-bura" of Toriyama Sekien. Twenty-one hoops of split bamboo with washi between them, a lacquered lid and a
/// lacquered foot. Between the eighth and the ninth hoop it has torn, and that is its mouth. Built hanging straight, the foot at y 0, the mouth toward -Z.
/// </summary>
internal static class LanternBody
{
    public const int Gaps = 20, Tear = 8, Hoop = 0, Fold = 21, Top = 41, Foot = 42, Tongue = 43, Tongues = 10, Eye = 53, Bail = 55, Bones = 56;
    // What a point is made of, in w of the vertex color. x is the angle from the mouth in turns, y the height in metres, z how far between two hoops.
    public const float Paper = 0, Bamboo = 1, Lacquer = 2, Iron = 3, Soot = 2.75f, Meat = 4, Splinter = 5, Coal = 6;
    public const float Rise = .026f, High = Gaps * Rise, TongueStep = .066f, LidHigh = .046f;
    public static readonly Vector3 Root = new(0, (Tear + .15f) * Rise, .125f);
    public const float EyeTurn = .47f, EyeHigh = .345f, EyeDeep = .112f;
    /// <summary>The coals did not burn through at the same height.</summary>
    public static float Lift(float a) => a > 0 ? .024f : -.010f;

    /// <summary>How wide it is at a height from 0 to 1.</summary>
    public static float Wide(float t) { float k = Math.Abs(2 * t - 1); return .090f + .084f * (1 - k * k * k * Sqrt(k)) * (.80f + .38f * t); }
    private static Vector3 Around(float a, float r, float y) => new(Sin(a) * r, y, -Cos(a) * r);

    public static readonly (Vector3 At, Quaternion Turn)[] Bind = Joints();
    public static readonly Joint[] Rest = [.. Bind.Select((b, i) => new Joint($"l{i}", -1, b.At, b.Turn, Vector3.One))];
    private static (Vector3, Quaternion)[] Joints()
    {
        var all = new (Vector3, Quaternion)[Bones]; void Put(int i, Vector3 at) => all[i] = (at, Quaternion.Identity);
        for (int i = 0; i <= Gaps; i++) Put(Hoop + i, new(0, i * Rise, 0)); for (int i = 0; i < Gaps; i++) Put(Fold + i, new(0, (i + .5f) * Rise, 0));
        Put(Top, new(0, High, 0)); Put(Foot, default); for (int i = 0; i < Tongues; i++) Put(Tongue + i, Root - new Vector3(0, 0, i * TongueStep));
        for (int s = 0; s < 2; s++) Put(Eye + s, Around((s == 0 ? -1 : 1) * EyeTurn, EyeDeep, EyeHigh + Lift(s == 0 ? -1 : 1))); Put(Bail, new(0, High + LidHigh * .6f, 0)); return all;
    }

    /// <summary>How far a point of the paper is from the holes of the eyes, in metres. Below 0 there is no paper.</summary>
    /// <remarks>One is a great round hole, the other a slit.</remarks>
    internal static float Hole(float a, float y)
    {
        if (Abs(a) > 1.3f) return 1; float x = Abs(a) * .165f - .0775f, up = y - EyeHigh - Lift(a); bool great = a > 0; up -= great ? .10f * x : .42f * x; float r = new Vector2(x / (great ? .060f : .046f), up / (great ? .047f : up > 0 ? .0125f : .0165f)).Length() - 1;
        return r * (great ? .046f : .016f) + (great ? .010f : .005f) * (Noise.At(new Vector3(a * .165f, y, 3) * 70) - .5f);
    }

    /// <summary>How far a lip of torn paper reaches into the gap, at an angle from the mouth. Behind, both lips meet.</summary>
    private static float Lip(float a, int lip)
    {
        float back = Clay.Smooth(1.85f, 2.05f, Abs(a)); int c = (int)Floor(a * 26 + 400); float teeth = float.Lerp(Noise.Dice(c, lip, 41), Noise.Dice(c + 1, lip, 41), a * 26 + 400 - c), slow = .5f + .5f * Sin(a * 3.1f + lip * 2.2f);
        return float.Lerp(.12f + .62f * teeth * teeth + .34f * slow, .5f, back);
    }

    /// <param name="torn">With a mouth, eyes and a tongue. Without them it is a lantern that one can buy.</param>
    /// <param name="far">From six metres on: bare paper, on which hoops and eyes are only painted. Its shadow is always this one.</param>
    public static SkinnedModel Build(ShaderMaterial look, bool torn = true, bool far = false)
    {
        int around = far ? 14 : 30; var flesh = new Flesh(); Hold On(int bone) => new(bone, 1);
        for (int gap = 0; gap < Gaps; gap++)
        {
            int g = gap;
            // The paper sags a little between two hoops. Its middle hangs on a bone of its own, which goes in when the hoops come close.
            Vector3 At(float a, float s, float curl = 0) { float t = (g + s) / Gaps; return Around(a, Wide(t) - .0036f * Sin(s * PI) + .0009f * Sin(a * 9 + g * 2.3f) * Sin(s * PI) + curl, (g + s) * Rise); }
            Hold Held(float s) { float k = Clay.Smooth(0, .5f, s < .5f ? s : 1 - s); return new(s < .5f ? Hoop + g : Hoop + g + 1, 1.0001f - k, Fold + g, k + 1e-5f); }
            if (gap != Tear || !torn)
            {
                // Where the coals have burnt their holes the net is finer, and its points run to the edge of the hole.
                bool burnt = torn && !far && gap is >= 11 and <= 16; int wide = burnt ? around * 3 : around, tall = burnt ? 4 : far ? 1 : 2;
                (float A, float S) Edge(float a, float s) { if (!burnt) return (a, s); for (int n = 0; n < 2; n++) { float y = (g + s) * Rise, d = Hole(a, y); if (Abs(d) > .0021f || s is < .02f or > .98f) break; float x = (Hole(a + .008f, y) - d) / (.008f * .165f), z = (Hole(a, y + .001f) - d) / .001f, l = x * x + z * z + 1e-6f; a -= d * x / l / .165f * .8f; s = Math.Clamp(s - d * z / l / Rise * .8f, .001f, .999f); } return (a, s); }
                flesh.Sheet(wide, tall, (u, v) => { var (a, s) = Edge((u - .5f) * Tau, v); return At(a, s); }, (_, v) => Held(v), (u, v, _) => new(u - .5f, (g + v) * Rise, v, Paper), (u, v) => new(1, !torn ? 2 : far ? 3 : Math.Clamp(Hole((u - .5f) * Tau, (g + v) * Rise) / .04f, 0, 1)), false, burnt ? p => Hole(Atan2(p.X, -p.Z), p.Y) < 0 : null); continue;
            }
            for (int lip = 0; lip < 2; lip++)
            {
                int l = lip; float S(float a, float v) => l == 0 ? v * Lip(a, 0) : 1 - v * Lip(a, 1); float Free(float a) => Clay.Smooth(2.05f, 1.75f, Abs(a));
                flesh.Sheet(far ? around : around * 2, far ? 1 : 3, (u, v) => { float a = (u - .5f) * Tau; return At(a, S(a, v), Free(a) * v * v * (.006f + .018f * Noise.Dice((int)(a * 7 + 50), l, 43))); },
                    (u, v) => { float a = (u - .5f) * Tau, f = Free(a); var h = Held(S(a, v)); return new(Hoop + g + l, f + 1e-5f + (1 - f) * (h.A == Hoop + g + l ? h.a : 0), Fold + g, (1 - f) * (h.b + (h.A == Hoop + g + l ? 0 : h.a)) + 1e-5f); },
                    (u, v, _) => { float a = (u - .5f) * Tau; return new(u - .5f, (g + S(a, v)) * Rise, l == 0 ? v * .5f : 1 - v * .5f, Paper); }, (u, v) => new(1 - Free((u - .5f) * Tau) * v, 1), l == 1);
            }
        }
        // Every second hoop is seen, as a thick line. They burnt through where the great eye is.
        for (int i = 0; i <= Gaps && !far; i++) { if (i % 2 == 1 && i is not (Tear or Tear + 1)) continue; int k = i; float r = Wide(i / (float)Gaps) - .0008f; flesh.Sheet(torn && i is >= 11 and <= 16 ? 60 : 24, 3, (u, v) => { float a = (u - .5f) * Tau; var (s, c) = SinCos(v * Tau); return Around(a, r + c * .0026f, k * Rise + s * .0032f); }, (_, _) => On(Hoop + k), (u, v, _) => new(u - .5f, k * Rise, v, Bamboo), (_, v) => new(1, v), true, torn ? p => Hole(Atan2(p.X, -p.Z), p.Y) < .001f : null); }
        // Lid and foot, turned on a lathe. The lid is open for the smoke.
        if (far) { Turned(Top, High, [(.112f, -.008f), (.112f, .036f), (.0f, .046f)]); Turned(Foot, 0, [(.0f, .010f), (.100f, .004f), (.098f, -.036f), (.0f, -.036f)]); }
        else { Turned(Top, High, [(.094f, -.010f), (.112f, -.008f), (.118f, .004f), (.110f, .036f), (.098f, .046f), (.058f, .046f), (.054f, .010f), (.090f, -.004f), (.094f, -.010f)]);
        Turned(Foot, 0, [(.002f, .010f), (.080f, .010f), (.090f, .006f), (.094f, .007f), (.100f, .004f), (.1015f, -.004f), (.1015f, -.026f), (.098f, -.030f), (.090f, -.032f), (.086f, -.038f), (.070f, -.040f), (.002f, -.036f)]); }
        void Turned(int bone, float at, (float R, float Y)[] line)
        {
            // Two rows close to each corner keep the edges crisp, a little round.
            var fine = new List<(float R, float Y)>(); for (int i = 0; i < line.Length; i++) { var p = line[i]; if (far) { fine.Add(p); continue; } if (i > 0) fine.Add((float.Lerp(p.R, line[i - 1].R, .12f), float.Lerp(p.Y, line[i - 1].Y, .12f))); fine.Add(p); if (i + 1 < line.Length) fine.Add((float.Lerp(p.R, line[i + 1].R, .12f), float.Lerp(p.Y, line[i + 1].Y, .12f))); }
            flesh.Sheet(far ? 8 : 18, fine.Count - 1, (u, v) => { var p = fine[Math.Min(fine.Count - 1, (int)Round(v * (fine.Count - 1)))]; return Around((u - .5f) * Tau, p.R, at + p.Y); }, (_, _) => On(bone), (u, v, p) => new(u - .5f, p.Y, new Vector2(p.X, p.Z).Length(), Lacquer), (_, _) => new(1, 0), true);
        }
        // A bail of forged iron, with a hook in the middle that is worn thin. And the spike and the stump of the candle.
        Rod(Bail, far ? 5 : 12, .0050f, Iron, t => { float a = (t - .5f) * PI; return new(Sin(a) * .089f, High + LidHigh * .55f + Cos(a) * .115f + .012f * Exp(-a * a * 60), 0); });
        for (int s = -1; s <= 1 && !far; s += 2) { int o = s; Rod(Top, 1, .0055f, Iron, t => new(o * (.082f + .012f * t), High + LidHigh * .55f, 0)); }
        if (!far) Rod(Foot, 4, .017f, Splinter + .5f, t => new(0, .008f + .036f * t, 0), t => 1 - .10f * t + .06f * Sin(t * 13));
        void Rod(int bone, int rows, float r, float kind, Func<float, Vector3> line, Func<float, float>? thick = null)
        {
            flesh.Sheet(far ? 3 : 5, rows + 2, (u, v) =>
            {
                float t = Math.Clamp((v * (rows + 2) - 1) / rows, 0, 1), end = v is <= 0 or >= 1 ? 0 : 1; var y = Vector3.Normalize(line(Math.Min(1, t + .01f)) - line(Math.Max(0, t - .01f))); var x = Vector3.Normalize(Vector3.Cross(y, Abs(y.Z) < .9f ? Vector3.UnitZ : Vector3.UnitX)); var z = Vector3.Cross(x, y);
                var (s, c) = SinCos(u * Tau); return line(t) + (x * c + z * s) * r * end * (thick?.Invoke(t) ?? 1);
            }, (_, _) => On(bone), (u, v, p) => new(u, v, kind < 4 ? 0 : p.Y, kind), (_, _) => new(1, 0));
        }
        if (!torn) return new([flesh.Part("lantern", look, Bind)], Rest, []);
        // Teeth: long shreds of paper and split hoop, six above and seven below, none like the next. They stand outside, so that it grins when it is shut.
        for (int lip = 0; lip < 2; lip++) for (int n = 0; n < 6 + lip; n++)
        {
            float D(int k) => Noise.Dice(n, k + lip * 9, 47); int bone = Hoop + Tear + lip; float a = ((n + .5f + .4f * (D(1) - .5f)) / (6 + lip) - .5f) * 2.9f, down = lip == 0 ? 1 : -1, y = (Tear + lip) * Rise, r = Wide(y / High), size = (.046f + .050f * D(2) + .016f * Math.Abs(Cos(a))) * (lip == 0 ? .8f : 1), lean = (D(3) - .5f) * .5f, wide = .0140f + .0090f * D(4), bow = .10f + .22f * D(5);
            flesh.Sheet(far ? 2 : 4, far ? 1 : 3, (u, v) => { var (s, c) = SinCos(u * Tau); float w = wide * Sqrt(1 - v) + .0003f; return Around(a + (lean * size * v + c * w) / r, r + .003f + s * w * .30f + bow * size * v * (1 - .6f * v), y + down * size * v); }, (_, _) => On(bone), (_, v, _) => new(D(6), v, 0, Splinter), (_, v) => new(1, v), lip == 1);
        }
        if (far) return new([flesh.Part("lantern", look, Bind)], Rest, []);
        // Behind each hole a pocket of soot, so that one looks into the dark and not at the lit paper across.
        for (int e = -1; e <= 1; e += 2)
        {
            int o = e; float wide = e > 0 ? .074f : .052f, high = e > 0 ? .058f : .028f; flesh.Sheet(16, 3, (u, v) => { var (sn, cs) = SinCos(u * Tau); float open = Sqrt(Math.Max(0, 1 - v * v)); return Around(o * EyeTurn + cs * wide / .165f * open, Wide((EyeHigh + Lift(o) + sn * high) / High) - .006f - .080f * v, EyeHigh + Lift(o) + (sn * high + cs * o * .014f) * open); }, (_, _) => On(Hoop + 13), (u, v, _) => new(u, v, 0, Soot), (_, _) => new(1, 0), true);
        }
        // Two coals hang behind two holes that they have burnt.
        for (int s = 0; s < 2; s++) { int e = s; float big = s == 1 ? .0370f : .0135f; var at = Bind[Eye + s].At; flesh.Sheet(12, 7, (u, v) => { var (a, b) = SinCos(u * Tau); var (q, w) = SinCos(v * PI); return at + new Vector3(a * q, w, -b * q) * big; }, (_, _) => On(Eye + e), (u, v, p) => { var o = (p - at) / big; return new(o.X, o.Y, o.Z, Coal); }, (_, _) => new(1, 0), true); }
        Triangles = flesh.Triangles; return new([flesh.Part("lantern", look, Bind)], Rest, []);
    }
    public static int Triangles { get; private set; }

    /// <summary>It has no tongue. What licks out of the tear is the flame: two ribbons through each other, on the bones of a tongue.</summary>
    public static SkinnedModel Fire(ShaderMaterial look)
    {
        var flesh = new Flesh();
        for (int cross = 0; cross < 2; cross++) for (int side = 0; side < 2; side++)
        {
            int c = cross; flesh.Sheet(2, 28, (u, v) => { float w = (u - .5f) * .230f; return Root + new Vector3(c == 0 ? w : 0, c == 0 ? 0 : w, .05f - v * ((Tongues - 1) * TongueStep + .05f)); },
                (_, v) => { float t = Math.Clamp(v * (Tongues - 1), 0, Tongues - 1.001f); int k = (int)t; float s = Clay.Smooth(0, 1, t - k); return new(Tongue + k, 1.0001f - s, Tongue + k + 1, s + 1e-5f); }, (_, _, _) => Vector4.One, (u, v) => new(u, v), side == 1);
        }
        return new([flesh.Part("fire", look, Bind)], Rest, []);
    }
}
