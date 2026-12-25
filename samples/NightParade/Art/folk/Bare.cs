using System.Numerics;
using static Forms;
using static System.MathF;

/// <summary>Shoulders, breast and arms of somebody who sits in hot water. What lies below the water is not made, because nobody sees it.</summary>
static class Bare
{
    /// <summary>How somebody sits: with the arms below the water, with both arms on a log behind the back, or asleep on the folded arms.</summary>
    public enum Way { Soaks, Rests, Sleeps }
    /// <summary>Whose shoulders they are, by whose face they were made, how one sits, how broad and how strong one is, how much fat there is, and how many years hang on it.</summary>
    public sealed record Build(string Name, string Face, Way Way, float Wide, float Strong, float Fat, float Old);
    public static readonly Build[] All = [new("tokuji", "tokuji", Way.Soaks, .96f, .35f, 1, .8f), new("dokai", "dokai", Way.Soaks, .98f, .25f, .05f, .75f), new("kanbei", "kanbei", Way.Rests, 1.10f, 1, .45f, .3f), new("roku", "jinbei", Way.Sleeps, 1.0f, .8f, 0, 0)];

    static Matrix4x4 Hand(Vector3 at, Vector3 way, Vector3 back, float s, float size)
    {
        way = Vector3.Normalize(way); back = Vector3.Normalize(back - way * Vector3.Dot(back, way)); var x = Vector3.Cross(back, -way) * s;
        return new(x.X * size, x.Y * size, x.Z * size, 0, back.X * size, back.Y * size, back.Z * size, 0, -way.X * size, -way.Y * size, -way.Z * size, 0, at.X, at.Y, at.Z, 1);
    }

    /// <summary>The clay in the space of Frame, and what the hands know about nails and red knuckles.</summary>
    static (Clay Clay, Func<Vector3, Vector3, float> Red) Sculpt(Build b)
    {
        var c = new Clay(); float w = b.Wide, m = b.Strong, f = b.Fat, old = b.Old, neck = Who.Is.Neck; var red = new List<Func<Vector3, Vector3, float>>(); Vector4 K(float x, float y, float z, float r) => new(x, y, z, r);
        // Ribs, wide at the breast and flat from front to back, and a belly before those who have one.
        c.Add(new Tube([K(0, .84f, .004f, .122f + .032f * f), K(0, .94f, .002f, .130f + .028f * f), K(0, 1.04f, 0, .146f * w + .014f * f), K(0, 1.11f, -.006f, .144f * w + .008f * f), K(0, 1.165f, -.014f, .116f * w), K(0, 1.20f, -.022f, .070f * w)], 5, Vector3.UnitZ, .60f + .12f * f), 0);
        // From shoulder to shoulder.
        c.Add(new Tube([K(-.150f * w, 1.160f, -.018f, .042f), K(0, 1.150f, -.018f, .062f), K(.150f * w, 1.160f, -.018f, .042f)], 5), .050f);
        if (f > .2f) c.Add(new Egg(V(0, .90f, .060f), V(.125f, .110f, .085f) * (.8f + .3f * f)), .05f);
        foreach (int side in (int[])[1, -1])
        {
            float s = side; Vector3 S(float x, float y, float z) => new(x * s, y, z);
            // The breast muscle runs from the breastbone to the arm. With the years it sinks and becomes thin.
            float sag = .020f * old * (.4f + f); c.Add(new Egg(S(.070f * w, 1.108f - sag, .058f + .010f * f), V(.076f * w, .050f + .008f * f, .026f + .012f * m + .012f * f), Quaternion.CreateFromYawPitchRoll(s * .28f, -.12f, s * -.22f)), .028f);
            c.Line(-.0045f * (.3f + m + .6f * f), .016f, S(.018f, 1.064f - sag, .088f), S(.070f * w, 1.052f - sag * 1.2f, .084f), S(.128f * w, 1.076f - sag, .052f)); c.Line(.0022f, .0052f, S(.079f * w, 1.082f - sag * 1.3f, .092f + .016f * f)); c.Ball(S(.079f * w, 1.081f - sag * 1.3f, .0875f + .018f * f + .008f * m), .0032f, .006f);
            // Collar bone, the hollow above it, and the slope of the shoulder.
            float thin = 1 - .65f * f; c.Line(.0060f * thin + .0015f, .0105f, S(.013f, 1.193f, .040f), S(.052f, 1.200f, .046f), S(.100f * w, 1.211f, .028f), S(.150f * w, 1.215f, .002f)); c.Line(-.0040f * thin, .024f, S(.060f, 1.226f, .012f), S(.095f * w, 1.226f, .000f));
            c.Add(new Tube([K(s * .026f * neck, 1.285f, -.040f, .030f * neck), K(s * .060f * w, 1.243f, -.038f, .032f + .006f * m), K(s * .105f * w, 1.214f, -.030f, .032f + .006f * m), K(s * .155f * w, 1.190f, -.018f, .034f)], 5), .030f);
            // Blades and what lies between them.
            c.Add(new Egg(S(.084f * w, 1.092f, -.068f), V(.050f, .074f, .026f), Quaternion.CreateFromYawPitchRoll(s * -.18f, .10f, s * .14f)), .030f); c.Line(.0040f * thin + .001f, .020f, S(.052f, 1.035f, -.092f), S(.062f, 1.080f, -.094f), S(.072f, 1.130f, -.088f)); c.Line(.0045f * thin + .001f, .020f, S(.072f, 1.145f, -.088f), S(.110f * w, 1.166f, -.076f), S(.158f * w, 1.186f, -.046f));
            c.Muscle(S(.030f, .860f, -.066f), S(.022f, 1.225f, -.056f), .026f + .006f * m, .045f, ends: .7f); c.Muscle(S(.120f * w, .930f, -.040f), S(.150f * w, 1.110f, -.050f), .030f + .016f * m, .035f, ends: .35f, peak: .6f);

            // The arm.
            Vector3 a = S(.170f * w, 1.166f, -.014f), e, h, way, back; switch (b.Way)
            {
                case Way.Rests: a = S(.168f * w, 1.172f, -.022f); e = S(.375f, 1.126f, -.166f); h = S(.572f, 1.118f, -.190f); way = S(.90f, -.26f, .34f); back = S(.20f, .95f, .15f); break;
                case Way.Sleeps: a = S(.158f * w, 1.166f, .012f); e = S(.225f, 1.092f, .212f); h = side > 0 ? V(-.012f, 1.128f, .262f) : V(.020f, 1.092f, .240f); way = S(-1, 0, .10f); back = V(0, 1, .2f); break;
                default: e = S(.212f * w, .930f, .035f); h = S(.105f, .868f, .205f); way = S(-.5f, -.2f, .8f); back = V(0, 1, 0); break;
            }
            Vector3 along = e - a, turn = Vector3.Normalize(Vector3.Cross(along, h - e)), bow = Vector3.Normalize(Vector3.Cross(turn, along)); float stout = .8f + .25f * m + .22f * f;
            c.Add(new Egg(a + Vector3.Normalize(along) * .016f + S(.012f, .004f, 0), V(.043f + .010f * m, .060f + .008f * m, .048f + .008f * m), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, s * .12f)), .026f);
            c.Add(new Tube([new(a, .042f * stout), new(a + along * .5f, .036f * stout), new(e, .031f)], 4), .024f);
            // The breast muscle and the one of the back both reach the arm, and between them is the pit.
            c.Muscle(S(.085f * w, 1.128f - .5f * sag, .050f), a + along * .16f + V(0, 0, .014f), .036f + .008f * m, .034f, ends: .75f); c.Muscle(S(.100f * w, 1.090f, -.055f), a + along * .16f + V(0, 0, -.016f), .034f + .008f * m, .034f, ends: .75f);
            // Two muscles of the upper arm, and the flesh below it that has come loose with age.
            c.Muscle(a + along * .18f + bow * -.010f, e - along * .06f + bow * -.006f, .025f + .013f * m + .006f * f, .016f, ends: .3f, peak: .55f); c.Muscle(a + along * .12f + bow * .012f, e - along * .10f + bow * .010f, .026f + .012f * m + .008f * f + .004f * old, .016f, bow: new(0, -.010f * old, 0), ends: .35f, peak: .4f);
            var fore = h - e; c.Add(new Tube([new(e, .031f), new(e + fore * .24f, (.034f + .006f * m) * (.9f + .1f * f)), new(e + fore * .62f, .027f + .003f * m), new(h, .0205f)], 5), .016f); c.Ball(e + bow * .018f, .017f, .016f);
            if (b.Way == Way.Soaks) continue;
            const float Size = .86f; var place = Hand(h, way, back, s, Size); Matrix4x4.Invert(place, out var home); bool lax = b.Way == Way.Rests;
            var palm = new Palm(lax ? [V(10, 16, 12), V(16, 22, 14), V(22, 28, 16), V(27, 32, 18), V(30, 34, 20)] : [V(6, 12, 10), V(10, 14, 8), V(12, 16, 9), V(14, 18, 10), V(16, 20, 12)], Vector3.Transform(e, home), default, .8f); var clay = palm.Clay(b.Old < .2f); var d = Oven.Quick(clay, .012f); var middle = h + Vector3.Normalize(way) * .075f;
            c.Add(new Free(middle, .135f, p => { var q = Vector3.Transform(p, home); return Max(d(q) * Size, Vector3.Distance(p, middle) - .130f); }), .006f); red.Add((p, n) => Vector3.Distance(p, middle) > .125f ? 0 : palm.Paint(Vector3.Transform(p, home), Vector3.Normalize(Vector3.TransformNormal(n, home))));
        }
        // The furrow of the back and the bones in it, of which one stands out at the neck. The breastbone in front.
        float show = .0030f * (1 - .8f * f) + .0008f; c.Skin(.0085f, p =>
        {
            if (Abs(p.X) > .06f) return 0; float behind = Smooth(-.020f, -.050f, p.Z), before = Smooth(.030f, .055f, p.Z), low = Smooth(1.215f, 1.15f, p.Y), knob = Pow(.5f + .5f * Cos((p.Y - .93f) / .031f * Tau), 2);
            return behind * (-.0068f * low * Bell(p.X, .019f) + show * (.7f + .5f * old) * knob * Bell(p.X, .0075f) * Smooth(1.25f, 1.20f, p.Y) + .0045f * Bell(p.X, .014f) * Bell(p.Y - 1.228f, .013f)) - before * .0042f * (.35f + m) * Bell(p.X, .015f) * Smooth(1.17f, 1.12f, p.Y);
        });
        // Ribs show on the thin ones.
        if (f < .3f) for (int i = 0; i < 4; i++) foreach (float s in (float[])[1, -1]) c.Line(.0026f * (1 - f) * (.4f + .6f * old), .008f, V(s * .055f, 1.030f - .030f * i, .098f), V(s * .110f, 1.012f - .030f * i, .062f), V(s * .140f, 1.018f - .030f * i, .005f), V(s * .110f, 1.045f - .030f * i, -.075f));
        // The neck is the one that carries the head, so that one skin runs into the other.
        c.Add(new Joined(Head.Sculpt(), Matrix4x4.CreateTranslation(Frame.Head)), .016f); c.Skin(.0016f, p => (Cloud(p * 28, 3) - .5f) * .0030f + (Cloud(p * 90, 2) - .5f) * .0010f * (.4f + old));
        return (c, (p, n) => { float most = 0; foreach (var r in red) most = Max(most, r(p, n)); return most; });
    }

    /// <summary>The near part of whoever was made last, for a picture.</summary>
    public static Part? Last;
    /// <summary>Three parts for three distances: near, mid and far.</summary>
    public static void Write(string folder, Build b)
    {
        Who.Is = Who.Of(b.Face); var (clay, red) = Sculpt(b); var d = Oven.Quick(clay, .02f); var middle = V(0, 1.10f, 0); const float Low = .955f, High = 1.350f;
        // In front it ends below the chin, and behind it climbs the neck until it lies under the skin of the head all round.
        static float Rim(Vector3 p) => Mix(1.262f, High, Smooth(.030f, -.035f, p.Z));
        var skull = Oven.Quick(Head.Sculpt(), .01f); Vector3 Off(Vector3 p) { const float E = .0012f; return Vector3.Normalize(new(skull(p + V(E, 0, 0)) - skull(p - V(E, 0, 0)), skull(p + V(0, E, 0)) - skull(p - V(0, E, 0)), skull(p + V(0, 0, E)) - skull(p - V(0, 0, E)) + 1e-9f)); }
        // Only the shoulders are asked for: the head belongs to somebody else, and the floor of the pool is dark.
        var only = new Clay(); only.Add(new Free(middle, .74f, p => { float cut = Max(Low - .012f - p.Y, p.Y - High); return cut > .06f ? cut : Max(d(p), cut); }), 0);
        static float Care(Vector3 p) => Abs(p.X) > .50f ? 7 : p.Y > 1.0f ? 1.4f : .5f; var parts = new List<Part>();
        foreach (var (name, cell, budget) in new[] { ("near", .0024f, 15000), ("mid", .004f, 3000), ("far", .008f, 520) })
        {
            var h = Mesher.Cast(only, cell, budget, name == "far" ? null : Care); var keep = new List<int>(); foreach (var t in h.Index.Chunk(3)) { var m = (h.At[t[0]] + h.At[t[1]] + h.At[t[2]]) / 3; if (m.Y > Low && m.Y < Rim(m)) keep.AddRange(t); }
            var used = keep.Distinct().ToArray(); var to = used.Select((v, i) => (v, i)).ToDictionary(q => q.v, q => q.i); var part = new Part(name, new() { At = [.. used.Select(i => h.At[i])], Normal = [.. used.Select(i => h.Normal[i])], Uv = [.. used.Select(i => { var p = h.At[i]; return new Vector2(p.X + .62f * p.Z, p.Y + .47f * p.Z); })], Index = [.. keep.Select(i => to[i])] });
            Parallel.For(0, used.Length, i =>
            {
                var p = part.Hide.At[i]; var n = part.Hide.Normal[i]; float open = 0; for (int k = 1; k <= 5; k++) { float e = .0022f * k * k; open += Clamp01(d(p + n * e) / e) / 5; }
                // Heat draws the blood into the shoulders and the breast.
                float hot = .10f + .16f * Smooth(.42f, .68f, Cloud(p * 11, 3)) * Smooth(1.0f, 1.12f, p.Y), hand = red(p, n); part.Paint[i] = new(open, hand > .5f ? hand : Max(hot, hand), Clamp01(.5f + p.Z), 1);
                // Where the skin of the head lies over it, it stays below, and it bends with it.
                float mm = (p.Y - Frame.Head.Y) * 1000, w = Smooth(-165, -85, mm - .25f * ((p.Z - Frame.Head.Z) * 1000 + 70)), low = Smooth(-165, -205, mm), inside = Max(Smooth(.110f, .070f, Abs(p.X)), Smooth(1.245f, 1.295f, p.Y)); w *= inside; low = 1 - (1 - low) * inside;
                p -= n * .0018f * Smooth(-172, -150, mm) * inside;
                // At its edge the skin closes round the neck, also where strong shoulders climb up beside it.
                var q = p - Frame.Head; float gap = skull(q), close = Smooth(-.042f, -.010f, p.Y - Rim(p)); close *= 1 - Smooth(.012f, .022f, gap); if (gap > -.002f && close > 0) p -= Off(q) * ((gap + .002f) * close); part.Hide.At[i] = p; part.Joint[i] = (Frame.Bone("head"), Frame.Bone("neck"), Frame.Bone("chest"), 0); part.Weight[i] = new(w, (1 - w) * (1 - low), (1 - w) * low, 0);
            });
            if (name == "near") Last = part; parts.Add(part);
        }
        Glb.Write(Path.Combine(folder, b.Name + "_bath.glb"), Frame.Joints, parts);
    }
}
