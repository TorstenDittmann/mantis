using System.Numerics;
using static System.MathF;
using static Forms;

/// <summary>
/// The katana, in metres. +Y is the point, +Z the edge, +X the left face, and the right hand closes around the origin. The grip is straight, and the blade
/// bends back from it in a long curve. Blade/Sword.cs in the game knows the same numbers.
/// </summary>
static class Katana
{
    public const float Guard = .056f, From = .0605f, Long = .80f, Curve = .070f, Tip = .058f, Pommel = -.205f;
    static readonly (string, int, Vector3)[] Joint = [("sword", -1, default)]; static readonly Marrow[] Bone = [new("sword", default, V(0, 1, 0), .02f)];

    public static void Fire(string folder)
    {
        var k = new Kiln("katana", Joint, Bone); string[] b = ["sword"];
        k.Add("blade", "steel", Blade(), b, paint: (p, _) => Burnished(p));
        k.Clay("habaki", "brass", Habaki(), .0009f, 700, b, paint: (_, _) => .2f); k.Clay("washers", "brass", Washers(), .0008f, 700, b, paint: (_, _) => .5f);
        k.Clay("tsuba", "iron", Tsuba(), .0009f, 2600, b, paint: (_, _) => .3f); k.Clay("fittings", "iron", Fittings(), .0009f, 1200, b, paint: (_, _) => .5f);
        k.Clay("grip", "wrap", Grip(), .0010f, 5000, b, paint: (p, _) => Bands(p).Cover);
        k.Fire(folder);
        var s = new Kiln("scabbard", Joint, Bone); s.Clay("saya", "lacquer", Saya(), .0018f, 1500, b); s.Clay("mouth", "horn", Horn(), .0010f, 800, b); s.Add("sageo", "cord", Sageo(), b); s.Fire(folder);
    }

    // ---- the blade

    static float T(float y) => (y - From) / Long;
    /// <summary>How far the middle of the blade has bent back at a height.</summary>
    static float Bent(float y) { float t = T(y); return t <= 0 ? 0 : -Curve * t * t; }
    static float Wide(float t) => Mix(.0400f, .0325f, Pow(Clamp01(t), 1.3f));
    static float Yokote => 1 - Tip / Long;
    // Where the back, the ridge and the edge are at a height, and half the thickness at the ridge and at the back.
    static (float Back, float Ridge, float Edge, float Thick, float Spine) Section(float t)
    {
        float w = Wide(t), back = -w * .52f, edge = w * .48f, ridge = back + w * .38f, thick = Mix(.0050f, .0038f, t), spine = Mix(.0040f, .0028f, t), y = Yokote;
        if (t > y) { float s = Clamp01((t - y) / (1 - y)), full = Pow(1 - Pow(s, 2.05f), .92f); edge = back + w * full; ridge = back + w * .38f * (1 - Pow(s, 1.7f)); float thin = 1 - Pow(s, 1.8f); thick *= .15f + .85f * thin; spine *= .12f + .88f * thin; if (s >= .9999f) (thick, spine, edge, ridge) = (.00004f, .00003f, back + .00005f, back + .00002f); }
        return (back, ridge, edge, thick, spine);
    }
    const int Flat = 4;
    static Vector3 Point(int i, float t)
    {
        var (back, ridge, edge, thick, spine) = Section(t); float y = From + t * Long, z0 = Bent(y); const int Half = Flat + 2; int n = 2 * Half; i %= n; bool left = i > Half; int k = left ? n - i : i; float x, z;
        // 0 is the edge, then up the face to the ridge, the corner of the back and its peak.
        if (k <= Flat) { float s = k / (float)Flat; z = Mix(edge, ridge, s); x = thick * (s * .90f + .10f * Sin(PI / 2 * s)); if (k == 0) x = 0; } else if (k == Flat + 1) { z = back + .0011f * Min(1, spine / .0017f); x = spine; } else { z = back; x = 0; }
        return V(left ? -x : x, y, z + z0);
    }
    static Hide Blade()
    {
        // Close rows at the point, long ones below it.
        const int Low = 30, High = 14, N = 2 * (Flat + 2); float Row(int j) => j <= Low ? Yokote * j / Low : Yokote + (1 - Yokote) * (1 - Pow(1 - (j - Low) / (float)High, 1.7f));
        var hide = Sheet.Loft(N, Low + High, (u, v) => Point((int)Round(u * N), Row((int)Round(v * (Low + High)))), .991f); var line = Enumerable.Range(0, 400).Select(i => { float t = i < 200 ? Yokote * i / 200f : Yokote + (1 - Yokote) * (i - 200) / 199f; float y = From + t * Long; return new Vector2(Section(t).Edge + Bent(y), y); }).ToArray();
        // The surface asks how far it is from the edge, and how high.
        var uv = hide.At.Select(p => { float best = 9; var q = new Vector2(p.Z, p.Y); for (int i = 0; i + 1 < line.Length; i++) { var d = line[i + 1] - line[i]; float s = Clamp01(Vector2.Dot(q - line[i], d) / Max(d.LengthSquared(), 1e-12f)); best = Min(best, Vector2.Distance(q, line[i] + d * s)); } return new Vector2(best, p.Y); }).ToArray();
        return Outward(new() { At = hide.At, Normal = hide.Normal, Index = hide.Index, Uv = uv });
    }
    static float Burnished(Vector3 p) { float t = T(p.Y); var s = Section(t); return p.Z - Bent(p.Y) < s.Ridge - .00002f ? 1 : t > Yokote ? .5f : 0; }
    static Hide Outward(Hide h)
    {
        float volume = 0; for (int i = 0; i < h.Index.Length; i += 3) volume += Vector3.Dot(h.At[h.Index[i]], Vector3.Cross(h.At[h.Index[i + 1]], h.At[h.Index[i + 2]])); if (volume >= 0) return h;
        return new() { At = h.At, Normal = [.. h.Normal.Select(n => -n)], Uv = h.Uv, Index = [.. h.Index.Chunk(3).SelectMany(t => (int[])[t[0], t[2], t[1]])] };
    }

    // ---- brass

    /// <summary>A flat disc with an oval outline: half widths across the faces and from back to edge.</summary>
    static Free Oval(float x, float z, float y0, float y1, float round = .0008f, float at = 0, float square = 2) => new(V(0, (y0 + y1) / 2, at), Max(x, z) + .01f, p =>
    {
        float r = Pow(Pow(Abs(p.X) / x, square) + Pow(Abs(p.Z - at) / z, square), 1 / square), a = (r - 1) * Min(x, z) * .95f + round, b = Max(p.Y - y1, y0 - p.Y) + round; return Min(Max(a, b), 0) + Sqrt(Max(a, 0) * Max(a, 0) + Max(b, 0) * Max(b, 0)) - round;
    });
    static Clay Habaki()
    {
        // A wedge that hugs the blade, filed in slanting lines.
        var c = new Clay(); c.Add(new Free(V(0, .078f, 0), .045f, p => { float t = T(p.Y); var s = Section(Max(t, 0)); float z = p.Z - Bent(p.Y), k = Clamp01((z - s.Back) / (s.Edge - s.Back)), half = Mix(.0066f, .0026f, Pow(k, 1.4f)) + .0014f * Clamp01((.088f - p.Y) / .028f), a = Abs(p.X) - half, b = Max(s.Back - .0013f - z, z - s.Edge - .0010f), d = Max(p.Y - .0960f - .0060f * (1 - k), .0585f - p.Y); return Forms.Melt(Max(Max(a, b), d), 9, 0) * .9f; }), 0);
        return c;
    }
    static Clay Washers()
    {
        var c = new Clay(); foreach (var (y0, y1, grow) in ((float, float, float)[])[(.0574f, .0588f, 0), (.0588f, .0600f, -.0012f), (.0505f, .0522f, .0004f)]) c.Add(Oval(.0165f + grow, .0265f + grow, y0, y1, .0005f), 0);
        return c;
    }
    // ---- iron

    static Clay Tsuba()
    {
        const float R = .0490f; var c = new Clay(); c.Add(Oval(R * .965f, R, .0505f, .0575f, .0022f), 0);
        // The moon stands on one side, and on the other the lights of the parade climb away from it, each a little smaller.
        static Free Hole(float x, float z, float r, float bite = 0, float bx = 0, float bz = 0) => new(V(x, .0546f, z), r + .012f, p => { float d = new Vector2(p.X - x, p.Z - z).Length() - r; return bite > 0 ? Max(d, bite - new Vector2(p.X - x - bx, p.Z - z - bz).Length()) : d; });
        c.Cut(Hole(-.0285f, .0040f, .0135f, .0118f, .0080f, .0040f), .0010f); for (int i = 0; i < 4; i++) { float a = 2.45f - i * .52f, r = .0345f; c.Cut(Hole(Sin(a) * r, Cos(a) * r, .0056f - .0008f * i), .0010f); }
        // A thick rim stands up.
        c.Raise(new Free(V(0, .0546f, 0), R + .01f, p => Abs(Sqrt(p.X * p.X / (.965f * .965f) + p.Z * p.Z) - R + .0030f)), .0022f, .0042f); return c;
    }
    static Clay Fittings()
    {
        var c = new Clay(); c.Add(Oval(.0182f, .0250f, .0395f, .0508f, .0012f, 0, 2.3f), 0); c.Raise(new Free(V(0, .045f, 0), .03f, p => Abs(p.Y - .0410f)), .0009f, .0013f);
        var cap = new Clay(); cap.Add(new Free(V(0, Pommel, 0), .035f, p => { float y = p.Y - Pommel, low = Clamp01((.0105f - y) / .0125f), x = .0190f - .0050f * low * low, z = .0262f - .0060f * low * low; return Max((Pow(Pow(Abs(p.X) / x, 2.4f) + Pow(Abs(p.Z) / z, 2.4f), 1 / 2.4f) - 1) * x * .9f, Max(y - .0110f, -.0030f - y)); }), 0);
        cap.Raise(new Free(V(0, Pommel, 0), .035f, p => Abs(p.Y - Pommel - .0092f)), .0008f, .0012f); c.Add(new Joined(cap, Matrix4x4.Identity), 0); return c;
    }

    // ---- the wrapping

    // Two ribbons of silk cross on the middle of each face and lie side by side on the edges. Their diamonds on one face stand half a step above those of the other.
    const float Step = .0290f;
    static (float Height, float Cover) Bands(Vector3 p)
    {
        if (p.Y > .0392f || p.Y < Pommel + .0110f) return (0, 1); float turn = Atan2(p.Z / 1.42f, p.X) / Tau, f = turn + .052f * Sin(turn * 2 * Tau), y = p.Y / Step, face = Pow(Abs(Cos(turn * Tau)), 2.2f), best = 0, cover = 0; const float Half = .235f;
        for (int s = -1; s <= 1; s += 2)
        {
            float d = y - s * f; int n = (int)Round(d); d -= n; float wide = Half * Mix(1.02f, .84f, face), e = 1 - Abs(d) / wide; if (e <= 0) continue;
            // Each lies over the other at every second crossing, and is folded to a ridge there.
            bool over = ((n % 2 + 2) % 2 == 0) == s > 0; float body = Smooth(0, .22f, e), ridge = Bell(d / wide, .55f) * face * .0014f, h = body * (.0018f + (over ? .0017f * face : 0)) + ridge * body; if (h > best) (best, cover) = (h, Smooth(.0f, .10f, e));
        }
        return (best, cover);
    }
    static Clay Grip()
    {
        // Narrow in the middle, so that the hands know where they are.
        var c = new Clay(); c.Add(new Free(V(0, (Pommel + .040f) / 2, 0), .13f, p => { float t = (p.Y - Pommel) / (.040f - Pommel), waist = 1 - .10f * Sin(PI * Clamp01(t)), x = .0130f * waist, z = .0192f * waist, r = Pow(Pow(Abs(p.X) / x, 2.25f) + Pow(Abs(p.Z) / z, 2.25f), 1 / 2.25f); return Max((r - 1) * x * .95f, Max(p.Y - .0400f, Pommel + .0095f - p.Y)); }), 0);
        // Pale ray skin shows in the diamonds.
        c.Skin(.0052f, p => Bands(p).Height); return c;
    }

    // ---- the scabbard

    static Free Sheath(float y0, float y1, float more) => new(V(0, (y0 + y1) / 2, -.02f), (y1 - y0) / 2 + .06f, p => { float t = Clamp01(T(p.Y)), w = Mix(.0255f, .0225f, t) + more, x = Mix(.0145f, .0125f, t) + more, z = p.Z - Bent(Max(p.Y, From)) + .0004f, end = Clamp01((p.Y - y1 + .018f) / .018f); w *= Sqrt(1 - .75f * end * end); x *= Sqrt(1 - .6f * end * end); float r = Pow(Pow(Abs(p.X) / x, 2.4f) + Pow(Abs(z) / w, 2.4f), 1 / 2.4f); return Max((r - 1) * x * .9f, Max(p.Y - y1, y0 - p.Y)); });
    static Clay Saya() => new Clay().Add(Sheath(.0790f, .905f, 0), 0);
    static Clay Horn() { var c = new Clay(); c.Add(Sheath(.0600f, .0785f, .0007f), 0); c.Add(new Slab(V(-.0165f, .178f, Bent(.178f)), V(.0045f, .013f, .0065f), .0030f), .001f); c.Cut(new Slab(V(-.0180f, .178f, Bent(.178f)), V(.0030f, .0070f, .02f), .0010f), .0006f); return c; }
    static Hide Sageo()
    {
        var parts = new List<Hide>(); const float r = .0042f; for (int k = 0; k < 4; k++) { float y = .150f + k * .0084f; parts.Add(Sheet.Rope([.. Enumerable.Range(0, 25).Select(i => { float a = i * Tau / 24; return new Vector4(Cos(a) * (.0150f + r * .8f), y + .0084f * i / 24, Sin(a) * (.0258f + r * .8f) + Bent(y), r); })], 8, 1, (u, v) => .10f * Sin(u * Tau * 2 + v * 60), .7f)); }
        return Sheet.Join([.. parts]);
    }
}
