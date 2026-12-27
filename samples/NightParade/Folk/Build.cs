using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>What a body is built like, so that one knows somebody by the outline alone. Everybody wears one of a few robes, and here it is filled in another way.</summary>
internal sealed partial class Likeness
{
    /// <summary>How wide somebody is at the shoulders, the breast, the waist, the hips and the hem; how far the belly stands out and the upper back is bent, in metres; how thick the arms are, how wide the cuffs, how large the hands and the head. Then how deep the folds of the skirt fall, how far the years have bent somebody, how far the skirt is pulled up, whether the sleeves are tied back, and whether there is an apron of leather. The shoulders stand further out by Broad, in metres, the bags of the sleeves hang deeper by Bag, whoever is Folded never lets the hands hang, Leg says how thick the calves are, and whether they are Wound with cloth.</summary>
    private sealed record Build(float Shoulder = 1, float Breast = 1, float Waist = 1, float Hip = 1, float Hem = 1, float Belly = 0, float Hump = 0, float Arm = 1, float Cuff = 1, float Hand = 1.12f, float Head = 1.12f, float Folds = .040f, float Bent = 0, float Short = 0, bool Bare = false, bool Apron = false, float Broad = 0, float Bag = 0, bool Folded = false, float Leg = 1, bool Wound = true);
    /// <summary>How far the ends of the shoulders lie below the neck of the robe as it was sewn, in metres.</summary>
    private const float Slope = .050f;
    private static readonly Dictionary<string, Build> Builds = new()
    {
        // A wedge that stands on its point.
        ["genzo"] = new(1.42f, 1.30f, .98f, .88f, .80f, .015f, .035f, 1.16f, 1.20f, 1.34f, 1.10f, .040f, 0, .30f, true, true, .034f, 0, false, 1.22f),
        // A bell with a bent handle.
        ["oyuki"] = new(.82f, .90f, .96f, 1.04f, 1.12f, 0, .085f, .86f, 1.18f, 1.08f, 1.17f, .044f, 1.25f, 0, false, false, -.008f),
        // A reed: narrow shoulders and waist, a long line, and large sleeves.
        ["chiyo"] = new(.84f, .86f, .78f, .94f, 1.20f, 0, -.006f, .86f, 1.30f, 1.02f, 1.13f, .055f, 0, 0, false, false, -.010f, .85f, true),
        // A barrel on two short legs.
        ["gonta"] = new(1.06f, 1.18f, 1.32f, 1.20f, .84f, .150f, 0, 1.22f, 1.08f, 1.22f, 1.18f, .034f, 0, .34f, false, false, .012f, 0, false, 1.16f)
    };
    /// <summary>Eight ways to be built. Whoever has no line of their own above is one of these, and a little different from the next one.</summary>
    private static readonly Dictionary<Figure, Build> Kinds = new()
    {
        [Figure.Broad] = new(1.32f, 1.22f, 1.00f, .92f, .84f, .010f, .025f, 1.14f, 1.14f, 1.28f, 1.10f, .038f, 0, .27f, false, false, .028f, 0, false, 1.16f),
        [Figure.Barrel] = new(1.04f, 1.16f, 1.30f, 1.20f, .90f, .125f, 0, 1.16f, 1.06f, 1.20f, 1.16f, .034f, 0, .30f, false, false, .010f, 0, false, 1.12f),
        [Figure.Thin] = new(.82f, .80f, .80f, .84f, .82f, 0, .030f, .82f, .96f, 1.18f, 1.13f, .046f, .32f, .16f, false, false, -.012f, 0, false, .84f),
        [Figure.Bent] = new(.90f, .92f, .98f, 1.02f, 1.06f, 0, .055f, .92f, 1.12f, 1.12f, 1.16f, .044f, 1.15f, .10f, false, false, -.008f, 0, false, .86f),
        [Figure.Slim] = new(.86f, .88f, .80f, .95f, 1.16f, 0, -.004f, .86f, 1.24f, 1.04f, 1.12f, .052f, 0, 0, false, false, -.010f, .06f, true),
        [Figure.Sturdy] = new(1.08f, 1.14f, 1.06f, 1.26f, 1.10f, .030f, 0, 1.12f, 1.06f, 1.18f, 1.13f, .042f, 0, .18f, false, false, .006f, 0, false, 1.08f),
        [Figure.Tall] = new(1.06f, .96f, .84f, .84f, .92f, 0, .006f, .90f, 1.24f, 1.12f, 1.05f, .056f, 0, 0, false, false, .014f, .07f, true),
        [Figure.Child] = new(.84f, .92f, 1.04f, 1.02f, 1.16f, .030f, 0, .94f, 1.16f, 1.04f, 1.06f, .036f, 0, .30f, false, false, -.008f, 0, false, .94f, false)
    };
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Build?> Found = [];
    // No two people of one kind are equal: shoulders, waist and hips differ by a tenth, and the hem by a hand.
    private static Build? Found_(string name, string made)
    {
        if (Builds.TryGetValue(name, out var own)) return own; if (Bodies.Of(name) is not { } kind) return Builds.GetValueOrDefault(made); var b = Kinds[kind]; float Off(int n) => Mantis.Core.SeededNoise.At(name.Sum(c => c), 940 + n) * 2 - 1;
        // Straw boots, trousers and the habit of a monk begin where the makers of them think that the cloth ends.
        bool worn = OfShore(name) || Monk(name) || name is "priest" or "wayfarer" || Outfits[name].Straw is not ("" or "rain" or "salt") || name is "tazu" or "kinu" or "matahachi" or "sakubei" or "jiro" or "sakon" or "yahei" or "rintaro"; float w = 1 + .06f * Off(0);
        return b with { Shoulder = b.Shoulder * (1 + .05f * Off(1)), Waist = b.Waist * w, Hip = b.Hip * (1 + .04f * Off(2)), Hem = b.Hem * (1 + .06f * Off(3)), Belly = b.Belly * (1 + .25f * Off(4)), Short = worn || b.Short == 0 ? 0 : MathF.Max(.06f, b.Short + .05f * Off(5)), Bent = b.Bent * (1 + .2f * Off(6)) };
    }
    /// <summary>Whether somebody has a face and hair that are painted, see Art/folk/Bold.cs.</summary>
    private static bool Painted(string made) => Colours.ContainsKey(made);
    private static Build? Built(Model who) => Found.GetOrAdd(who.Name, _ => Found_(who.Name, who.Made));

    /// <summary>The same robe, filled by this body. Every bone has its own say about the places that hang on it.</summary>
    private static List<SkinPart> Filled(List<SkinPart> parts, SkinnedModel from, Build b, bool sits, int seed, int level)
    {
        float own = seed % 97 * .37f, calm = level == 2 ? .55f : 1; bool cloth = false;
        var rest = Worlds([.. from.Bones]); Vector3 On(string bone) => rest[from.FindBone(bone)].Translation; float hips = On("hips").Y, neck = On("neck").Y, Belt = .865f + (sits ? neck - 1.225f : 0), floor = sits ? hips - .30f : .06f; var axis = On("spine"); var kind = new int[from.Bones.Count]; var ends = new (Vector3 A, Vector3 B, float From, float To)[from.Bones.Count];
        for (int i = 0; i < kind.Length; i++)
        {
            string name = from.Bones[i].Name; string side = name.EndsWith(".L", StringComparison.Ordinal) ? ".L" : ".R"; if (name.StartsWith("arm", StringComparison.Ordinal)) { kind[i] = 1; ends[i] = (On("arm" + side), On("elbow" + side), Lerp(b.Shoulder, b.Arm, .6f), b.Arm); }
            else if (name.StartsWith("elbow", StringComparison.Ordinal)) { kind[i] = 1; ends[i] = (On("elbow" + side), On("hand" + side), b.Arm, b.Cuff); } else if (name is "root" or "hips" or "spine" or "chest" or "neck" || name.StartsWith("collar", StringComparison.Ordinal) || name.StartsWith("thigh", StringComparison.Ordinal) || name.StartsWith("knee", StringComparison.Ordinal)) kind[i] = 2;
        }
        float Wide(float y)
        {
            float t = (y - hips) / (neck - hips); if (t < 0) return Lerp(b.Hip, b.Hem, Smooth_(Math.Clamp((hips - y) / (hips - floor), 0, 1))); (float T, float V)[] k = [(0, b.Hip), (.28f, b.Waist), (.62f, b.Breast), (.90f, b.Shoulder), (1.1f, Lerp(1, b.Shoulder, .55f))]; int i = 0; while (i + 2 < k.Length && t > k[i + 1].T) i++; return Lerp(k[i].V, k[i + 1].V, Smooth_(Math.Clamp((t - k[i].T) / (k[i + 1].T - k[i].T), 0, 1)));
        }
        // The shoulders fall away from the neck. The arms come down with them when the body is drawn, see Body.
        float Slopes(Vector3 p) => Slope * Smooth_(Math.Clamp((Abs(p.X) - .030f) / .120f, 0, 1)) * Smooth_(Math.Clamp((p.Y - .95f) / .16f, 0, 1));
        // A sleeve lies on the arm above and beside it, and what is too much of it hangs down flat below the forearm. Nothing holds it out like a balloon.
        Vector3 Slack(Vector3 way, Vector3 off, float t, float thick, bool upper)
        {
            var low = -Vector3.UnitY + way * way.Y; low = Vector3.Normalize(low); var side = Vector3.Cross(way, low); float a = Vector3.Dot(off, low), s = Vector3.Dot(off, side); var rest = off - low * a - side * s; float joins = upper ? Lerp(.45f, 1, Smooth_(Math.Clamp(t / .30f, 0, 1))) : 1;
            static float Soft(float v, float most) => most * MathF.Tanh(v / most); thick = .5f + .5f * thick; float narrow = upper ? 1 : Lerp(1, .55f, Math.Clamp(a / .11f, 0, 1));
            return rest + low * Lerp(a, a > 0 ? upper ? Soft(a, .058f * thick) : a : -Soft(-a, .050f * thick), joins) + side * Lerp(s, Soft(s, (upper ? .056f : .050f) * thick * narrow), joins);
        }
        Vector3 Go(int bone, Vector3 p)
        {
            if (kind[bone] == 1) { var (a, c, f, g) = ends[bone]; var way = c - a; float t = Math.Clamp(Vector3.Dot(p - a, way) / way.LengthSquared(), 0, 1); var on = a + way * t; var off = (p - on) * Lerp(f, g, t); if (cloth) { off.Y -= MathF.Max(0, -off.Y) * (.10f + b.Bag); float l = off.Length(); if (l > 1e-4f) off *= 1 + .013f * calm * Sleeve(bone, t, off) / MathF.Max(l, .03f); if (!sits) off = Slack(way / way.Length(), off, t, Lerp(f, g, t), from.Bones[bone].Name[0] == 'a'); } return on + off + (sits ? default : new Vector3(0, -Slopes(p) + Slope, 0)); }
            if (kind[bone] != 2) return p; if (cloth) { var out_ = new Vector3(p.X, 0, p.Z - axis.Z); p += out_ / MathF.Max(out_.Length(), .02f) * Fold(p).Out; } float w = Wide(p.Y), at = (p.Y - hips) / (neck - hips); if (!sits) p.Y -= Slopes(p); float front = Math.Clamp((p.Z - axis.Z) / .10f, -1, 1); return new(p.X * w, p.Y, axis.Z + (p.Z - axis.Z) * w + b.Belly * (sits ? .35f : 1) * MathF.Max(0, front) * Exp(-(at - .20f) * (at - .20f) / .07f) * (1 - .35f * Math.Clamp(Abs(p.X) / .2f, 0, 1)) - b.Hump * MathF.Max(0, -front) * Exp(-(at - .80f) * (at - .80f) / .05f));
        }
        // Cloth hangs from the belt in a few folds that open toward the hem, round on the back and sharp in the valley, and no two of them are equal. Above the belt it bags, and runs in lines from the shoulders to the knot.
        // How many folds lie between the back and here. It only ever grows, so that every fold can be found again.
        float Along(float round, float d) => round * 9 / Tau + .26f * Sin(round * 2 + own) + .15f * Sin(round * 3 + own * 2.3f) + .14f * Sin(d * 5 + own + round);
        // How deep each fold is. In the valley between two it is something between both, whichever side one asks from.
        float Much(int k) => Mantis.Core.SeededNoise.At((k % 9 + 9) % 9 + seed % 50 * 9, 931);
        (float Out, float Open) Fold(Vector3 p)
        {
            float round = Atan2(p.X, p.Z - axis.Z), d = Belt - p.Y; if (d > 0 && !sits)
            {
                float t = Math.Clamp(d / (Belt - floor), 0, 1), u = Along(round, d), each = Lerp(Much((int)Floor(u - .5f)), Much((int)Floor(u - .5f) + 1), Smooth_(u - .5f - Floor(u - .5f))), ridge = Pow(Abs(Sin(PI * u)), .65f), deep = (.35f + .65f * each) * (.18f + .82f * Pow(t, .7f)) * Math.Clamp(d / .05f, 0, 1);
                return (b.Folds * calm * 1.7f * deep * (ridge - .55f), 1 - 1.15f * MathF.Min(1, deep * 1.6f) * Pow(1 - Abs(Sin(PI * u)), 2.6f));
            }
            if (d > 0) return (0, 1); d = -d; float bag = Math.Clamp(d / .02f, 0, 1) * Exp(-(d - .035f) * (d - .035f) / .0011f), gather = Exp(-d / .055f) * Sin(round * 15 + 1.5f * Sin(round * 2 + own)), run = Sin((Abs(p.X) * .85f + d * .62f) * 40 + own) * Math.Clamp(d / .08f, 0, 1) * Math.Clamp((.44f - d) / .12f, 0, 1);
            return (calm * (.020f * bag + .008f * gather + .008f * run), 1 - .52f * MathF.Max(0, -gather) - .46f * MathF.Max(0, -run));
        }
        float Sleeve(int bone, float t, Vector3 off) => Sin(t * 13 + Atan2(off.Y, off.X) * 1.0f + own + bone);
        // What an apron hides needs no patches.
        if (!sits && parts.Any(p => p.Name == "apron" && p.Mesh.IndexCount > 0)) parts = [.. parts.Where(p => { if (p.Name != "patch" || p.Mesh.IndexCount == 0) return true; var its = p.Mesh.Vertices.ToArray(); var seen = p.Mesh.Indices.ToArray().Select(i => its[i].Position).ToArray(); return seen.Average(q => q.Z) < 0 || seen.Average(q => q.Y) > .95f; })];
        Func<SkinPart, SkinPart>? sewn = null; if (!sits) { parts = [.. parts.Select(p => p.Name == "silk" ? Skirt(p, level) : p.Name == "shade" ? Skirt(p, Math.Min(2, level + 1)) : p)]; if (sewn != null) parts = [.. parts.Select(p => p.Name is "apron" or "patch" && p.Mesh.Vertices.Length > 0 ? sewn(p) : p)]; }
        return [.. parts.Select(part => part.Name == "tail" ? part : part.With(Dressed_(part)))];
        // Below the belt the cloth is made again: a line of corners down every valley, one down every ridge, and little between them. So each fold is one clean stroke, for a tenth of the triangles.
        SkinPart Skirt(SkinPart silk, int fine)
        {
            var old = silk.Mesh.Vertices.ToArray(); var hold = silk.Influences.ToArray(); float Arms(int i) { var w = hold[i]; float sum = 0; foreach (var (j, x) in ((int, float)[])[(w.A, w.Weights.X), (w.B, w.Weights.Y), (w.C, w.Weights.Z), (w.D, w.Weights.W)]) if (kind[silk.Palette[j]] == 1) sum += x; return sum; }
            bool[] low = [.. Enumerable.Range(0, old.Length).Select(i => old[i].Position.Y < Belt - .004f && Arms(i) < .06f)]; var ix = new List<uint>(); var cut = new List<uint>(); var all = silk.Mesh.Indices; for (int i = 0; i + 2 < all.Length; i += 3) { bool below = low[all[i]] && low[all[i + 1]] && low[all[i + 2]]; var to = below ? cut : ix; to.Add(all[i]); to.Add(all[i + 1]); to.Add(all[i + 2]); } if (cut.Count < 60) return silk;
            // How far out it hangs all the way round, at each height, without the folds that it had.
            const int Round = 24, High = 12; float bottom = cut.Min(i => old[(int)i].Position.Y), top = Belt + .012f; var hem = new float[Round]; Array.Fill(hem, 9f); for (int i = 0; i < cut.Count; i++) for (int e = 0; e < 10; e++) { /* along the edges too, since far cloth has few corners */ var p = Vector3.Lerp(old[(int)cut[i]].Position, old[(int)cut[i % 3 == 2 ? i - 2 : i + 1]].Position, e / 10f); int k = (int)((Atan2(p.X, p.Z - axis.Z) / Tau + 1) * Round) % Round; hem[k] = MathF.Min(hem[k], p.Y); } for (int k = 0; k < Round; k++) if (hem[k] > 8) hem[k] = bottom; hem = [.. Enumerable.Range(0, Round).Select(k => (hem[(k + Round - 1) % Round] + 2 * hem[k] + hem[(k + 1) % Round]) / 4)];
            var out_ = new float[Round, High]; for (int k = 0; k < Round; k++) for (int j = 0; j < High; j++)
            {
                float y = MathF.Max(hem[k] + .010f, Lerp(bottom, top - .025f, j / (High - 1f))), a = Tau * k / Round, far = 0; var o = new Vector3(axis.X, y, axis.Z); var d = new Vector3(Sin(a), 0, Cos(a));
                for (int i = 0; i < cut.Count; i += 3) { Vector3 p = old[(int)cut[i]].Position, e = old[(int)cut[i + 1]].Position - p, f = old[(int)cut[i + 2]].Position - p, h = Vector3.Cross(d, f); float det = Vector3.Dot(e, h); if (Abs(det) < 1e-12f) continue; var s = o - p; float u = Vector3.Dot(s, h) / det; if (u is < 0 or > 1) continue; var q = Vector3.Cross(s, e); float v = Vector3.Dot(d, q) / det; if (v < 0 || u + v > 1) continue; far = MathF.Max(far, Vector3.Dot(f, q) / det); } out_[k, j] = far;
            }
            for (int j = 0; j < High; j++) for (int k = 0; k < Round; k++) if (out_[k, j] < .03f) out_[k, j] = MathF.Max(out_[(k + 1) % Round, j], MathF.Max(out_[(k + Round - 1) % Round, j], j > 0 ? out_[k, j - 1] : .12f));
            float Calm(int k, int j) { k = (k % Round + Round) % Round; return (out_[(k + Round - 1) % Round, j] + 2 * out_[k, j] + out_[(k + 1) % Round, j]) / 4; }
            float Wide_(float a, float y) { float u = (a / Tau + 1) * Round, v = Math.Clamp((y - bottom) / (top - .025f - bottom), 0, 1) * (High - 1); int k = (int)Floor(u), j = Math.Min(High - 2, (int)v); return Lerp(Lerp(Calm(k, j), Calm(k + 1, j), u - k), Lerp(Calm(k, j + 1), Calm(k + 1, j + 1), u - k), v - j); }
            float[] steps = fine switch { 0 => [0, .11f, .28f, .5f, .72f, .89f], 1 => [0, .2f, .5f, .8f], _ => [0, .5f] }; int rows = fine switch { 0 => 9, 1 => 6, _ => 4 }, columns = steps.Length * 9; var at = old.ToList(); uint start = (uint)at.Count; var near = cut.Distinct().Select(i => (int)i).ToArray(); var holds = hold.ToList();
            float first = Floor(Along(-PI, 0)); float Hem(float a) { float h = (a / Tau + 1) * Round; int k = (int)Floor(h); return Lerp(hem[(k % Round + Round) % Round], hem[((k + 1) % Round + Round) % Round], h - k); }
            // Where the fold has come to at this height.
            float Turn(float want, float y) { float lo = -PI - 1.6f, hi = PI + 1.6f; for (int b = 0; b < 22; b++) { float mid = (lo + hi) / 2; if (Along(mid, Belt - y) < first + want) lo = mid; else hi = mid; } return (lo + hi) / 2; }
            (Vertex, SkinWeights) Corner(float a, float y, float down, float off)
            {
                // Under the belt it is as narrow as the belt.
                float r = Wide_(a, y) * (1 - .10f * Smooth_(Math.Clamp((y - Belt + .055f) / .06f, 0, 1))) + off; var p = new Vector3(axis.X + Sin(a) * r, y, axis.Z + Cos(a) * r); var v = new Vertex(p, Vector3.Normalize(new(Sin(a), .1f, Cos(a))), new(1, Math.Clamp(.35f + .6f * down, 0, 1), .4f, 1), new(a * .19f, .55f + down * .72f));
                var by = new float[silk.Palette.Count]; float sum = 0; foreach (int i in near) { float away = Vector3.DistanceSquared(old[i].Position, p); if (away > .0036f) continue; float much = 1 - away / .0036f; much *= much; var w = hold[i]; by[w.A] += much * w.Weights.X; by[w.B] += much * w.Weights.Y; by[w.C] += much * w.Weights.Z; by[w.D] += much * w.Weights.W; sum += much; }
                if (!(sum > 1e-3f)) return (v, hold[near.MinBy(i => Vector3.DistanceSquared(old[i].Position, p))]);
                int[] best = [.. Enumerable.Range(0, by.Length).OrderByDescending(i => by[i]).Take(4)]; float four = MathF.Max(1e-6f, best.Sum(i => by[i])); int G(int i) => i < best.Length ? best[i] : 0; float H(int i) => i < best.Length ? by[best[i]] / four : 0; return (v, new(G(0), G(1), G(2), G(3), new(H(0), H(1), H(2), H(3))));
            }
            for (int j = 0; j < rows; j++) for (int n = 0; n <= columns; n++)
            {
                float down = Pow(j / (rows - 1f), .8f), want = n / steps.Length + steps[n % steps.Length], y = top, a = 0; for (int again = 0; again < 3; again++) { a = Turn(want, y); y = Lerp(top, Hem(a), down); }
                a = Turn(want, y); // a hair beside the valley is no valley any more
                var (v, w) = Corner(a, y, down, 0); at.Add(v); holds.Add(w);
            }
            // What is sewn onto the skirt or hangs before it follows the same folds.
            if (silk.Name == "silk") sewn = piece =>
            {
                var its = piece.Mesh.Vertices.ToArray(); var inside = piece.Mesh.Indices.ToArray().Distinct().Select(i => its[i].Position).ToArray(); if (inside.Length == 0) return piece; float up = inside.Max(p => p.Y), down = inside.Min(p => p.Y); if ((up + down) / 2 > Belt) return piece; float x0 = inside.Min(p => p.X), x1 = inside.Max(p => p.X); bool front = inside.Average(p => p.Z) > axis.Z; up = MathF.Min(up, top); float mid = (up + down) / 2, off = piece.Name == "apron" ? .017f : .006f;
                float At(float x) { float r = front ? .15f : -.15f, a = 0; for (int k = 0; k < 6; k++) { a = Atan2(x - axis.X, r); r = (front ? 1 : -1) * MathF.Max(.03f, Sqrt(MathF.Max(0, Pow(Wide_(a, mid), 2) - (x - axis.X) * (x - axis.X)))); } return a; }
                // Behind the back the angle begins again, so it is counted on there.
                float Fold_(float a) => Along(a, Belt - mid) - first; float f0 = Fold_(At(x0)), f1 = Fold_(At(x1)); if (f1 < f0) (f0, f1) = (f1, f0); if (!front && f1 - f0 > 4.5f) (f0, f1) = (f1, f0 + 9); var lines = new List<float> { f0 }; for (int k = (int)Floor(f0); k <= f1; k++) foreach (float t in steps) if (k + t > f0 + .06f && k + t < f1 - .06f) lines.Add(k + t); lines.Add(f1);
                const int Rows = 6; var corners = new List<Vertex>(); var ties = new List<SkinWeights>(); var tri = new List<uint>(); for (int j = 0; j < Rows; j++) for (int n = 0; n < lines.Count; n++) { float y = Lerp(up, down, j / (Rows - 1f)); float a = lines[n] > 9 ? Turn(lines[n] - 9, y) : Turn(lines[n], y); y = MathF.Max(y, Hem(a) + .012f); a = lines[n] > 9 ? Turn(lines[n] - 9, y) : Turn(lines[n], y); var (v, w) = Corner(a, y, .5f, off); corners.Add(v with { UV = new(v.Position.X, v.Position.Y) }); ties.Add(w); if (j + 1 < Rows && n + 1 < lines.Count) { uint q = (uint)(j * lines.Count + n), u = q + (uint)lines.Count; tri.AddRange([q, u, u + 1, q, u + 1, q + 1]); } }
                return new(piece.Name, new Mesh([.. corners], [.. tri]) { Shading = piece.Mesh.Shading! }, [.. silk.Palette], [.. silk.Palette.Select(b => Matrix4x4.Invert(rest[b], out var undo) ? undo : default)], [.. ties], []);
            };
            for (int j = 0; j + 1 < rows; j++) for (int n = 0; n < columns; n++) { uint q = start + (uint)(j * (columns + 1) + n), up = q + (uint)columns + 1; ix.AddRange([q, up, up + 1, q, up + 1, q + 1]); }
            // What nobody uses any more goes.
            var kept = new Dictionary<uint, uint>(); var used = new List<int>(); for (int i = 0; i < ix.Count; i++) { if (!kept.TryGetValue(ix[i], out uint k)) { kept[ix[i]] = k = (uint)used.Count; used.Add((int)ix[i]); } ix[i] = k; }
            var made = silk.Mesh.Shading != null ? new Mesh([.. used.Select(i => at[i])], [.. ix]) { Shading = silk.Mesh.Shading } : new Mesh([.. used.Select(i => at[i])], [.. ix]) { Material = silk.Mesh.Material }; return new(silk.Name, made, [.. silk.Palette], [.. silk.Palette.Select(b => Matrix4x4.Invert(rest[b], out var undo) ? undo : default)], [.. used.Select(i => holds[i])], []);
        }
        Mesh Dressed_(SkinPart part)
        {
            cloth = part.Name is "silk" or "shade" or "apron" or "patch" or "bib"; const float E = .004f; var at = part.Mesh.Vertices.ToArray(); for (int i = 0; i < at.Length; i++)
            {
                var v = at[i]; var p = Place(part, i, v.Position); var u = Vector3.Normalize(Vector3.Cross(v.Normal, Abs(v.Normal.Y) < .9f ? Vector3.UnitY : Vector3.UnitX)); var w = Vector3.Cross(v.Normal, u); var n = Vector3.Cross(Place(part, i, v.Position + u * E) - Place(part, i, v.Position - u * E), Place(part, i, v.Position + w * E) - Place(part, i, v.Position - w * E)) /* on both sides, or the bottom of a fold looks to the left in one row and to the right in the next */; at[i] = v with { Position = p, Normal = n.LengthSquared() > 1e-14f ? Vector3.Normalize(n) : v.Normal, Color = part.Name is "silk" or "apron" or "patch" ? v.Color with { X = v.Color.X * Shade(part, i, v.Position) } : v.Color };
            }
            return part.Mesh.Shading != null ? new(at, [.. part.Mesh.Indices]) { Shading = part.Mesh.Shading } : new(at, [.. part.Mesh.Indices]) { Material = part.Mesh.Material };
        }
        Vector3 Place(SkinPart part, int i, Vector3 p) { var w = part.Influences[i]; var to = Go(part.Palette[w.A], p) * w.Weights.X; if (w.Weights.Y > 0) to += Go(part.Palette[w.B], p) * w.Weights.Y; if (w.Weights.Z > 0) to += Go(part.Palette[w.C], p) * w.Weights.Z; if (w.Weights.W > 0) to += Go(part.Palette[w.D], p) * w.Weights.W; return to; }
        float Shade(SkinPart part, int i, Vector3 p)
        {
            var w = part.Influences[i]; float arm = 0, body = 0; int on = -1; foreach (var (j, x) in ((int, float)[])[(w.A, w.Weights.X), (w.B, w.Weights.Y), (w.C, w.Weights.Z), (w.D, w.Weights.W)]) if (kind[part.Palette[j]] == 1) { arm += x; if (x > 0) on = part.Palette[j]; } else body += x;
            float s = body * Fold(p).Open; if (on >= 0) { var (a, c, _, _) = ends[on]; var way = c - a; float t = Math.Clamp(Vector3.Dot(p - a, way) / way.LengthSquared(), 0, 1); s += arm * (1 - .47f * MathF.Max(0, -Sleeve(on, t, p - a - way * t))); } return s / MathF.Max(arm + body, 1e-4f);
        }
        static float Lerp(float a, float b, float t) => a + (b - a) * t; static float Smooth_(float t) => t * t * (3 - 2 * t);
    }

    /// <summary>Legs that carry somebody: a thin ankle, a full calf, a knee, and gaiters of dark cloth wound round the shin. Feet in sandals stand below them.</summary>
    private static void Calves(List<SkinPart> parts, SkinnedModel from, Model who, Matrix4x4[] rest, float thick, Vector4 cloth, bool wound)
    {
        int[] thighs = [from.FindBone("thigh.L"), from.FindBone("thigh.R")], knees = [from.FindBone("knee.L"), from.FindBone("knee.R")]; Matrix4x4 Undo(int b) => Matrix4x4.Invert(rest[b], out var to) ? to : default; int[] four = [knees[0], thighs[0], knees[1], thighs[1]];
        for (int k = 0; k < parts.Count; k++) if (parts[k].Name is "sock" or "tabi") { var p = parts[k]; parts[k] = new(p.Name, new Mesh([.. p.Mesh.Vertices.Select(v => v with { Color = new(1, .06f, 0, 1), UV = new(v.Position.X, v.Position.Y + v.Position.Z) })], Only(p.Mesh, v => v.Position.Y < .092f)) { Shading = who.Flesh }, [.. p.Palette], [.. p.Palette.Select(Undo)], [.. p.Influences], []); }
        // How thick the leg is at a height, in front and behind.
        static float At(float y, ReadOnlySpan<float> v) { float t = Math.Clamp((y - .06f) / .07f, 0, v.Length - 1.001f); int i = (int)t; t -= i; t = t * t * (3 - 2 * t); return v[i] + (v[i + 1] - v[i]) * t; }
        parts.Add(Tube("legs", wound ? .30f : .074f, .62f, wound ? 6 : 10, 0, who.Flesh)); if (wound) parts.Add(Tube("gaiter", .074f, .352f, 14, .005f, Worn("folk_robe", true).With("tone", cloth).With("other", cloth).With("cut", new Vector4(0, .02f, .2f, 0))));
        SkinPart Tube(string name, float low, float high, int rows, float over, ShaderMaterial of)
        {
            const int Round = 12; var at = new List<Vertex>(); var ix = new List<uint>(); var hold = new List<SkinWeights>(); for (int side = 0; side < 2; side++)
            {
                var knee = rest[knees[side]].Translation; float s = side == 0 ? 1 : -1; uint start = (uint)at.Count; for (int j = 0; j <= rows; j++) for (int n = 0; n <= Round; n++)
                {
                    float y = low + (high - low) * j / rows, a = Tau * n / Round, front = At(y, [.030f, .032f, .036f, .041f, .044f, .049f, .052f, .056f, .062f]), back = At(y, [.030f, .034f, .056f, .068f, .056f, .044f, .050f, .062f, .070f]), wide = At(y, [.030f, .034f, .045f, .053f, .049f, .046f, .051f, .060f, .068f]); float z = Cos(a);
                    float turn = over > 0 ? (y * 26 + s * a / Tau + 4) % 1 : 0, wound = over * (1 + .9f * turn) * (j == rows ? .2f : 1); var p = new Vector3(Sin(a) * (wide * thick + wound), y, z * ((z > 0 ? front : back) * thick + wound) - .006f); at.Add(new(p + new Vector3(knee.X, 0, knee.Z), Vector3.Normalize(new(Sin(a), .1f, z)), new(over > 0 ? turn < .16f ? .1f : 1 : .95f, .03f, 0, 1), new(a * .05f + side, y))); float t = Math.Clamp((y - knee.Y) / .09f + .5f, 0, 1); hold.Add(new(side * 2, side * 2 + 1, 0, 0, new(1 - t, t, 0, 0)));
                    if (j < rows && n < Round) { uint q = start + (uint)(j * (Round + 1) + n), up = q + Round + 1; ix.AddRange([q, q + 1, up + 1, q, up + 1, up]); }
                }
            }
            return new(name, new Mesh([.. at], [.. ix]) { Shading = of }, four, [.. four.Select(Undo)], [.. hold], []);
        }
    }
    private static ShaderMaterial Helm => field ??= Files.Surface("folk_helm").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f), Solid_);
    /// <summary>The locks of a painted head, or null for one whose hair is still made of hairs.</summary>
    private static Mesh? Helmet(Model who, int level, bool wet = false)
    {
        var parts = Rig($"folk_{who.Made}_hair").Parts; if (parts[0].Name != "helm") return null; int first = who.Name == "warashi" ? parts.ToList().FindIndex(p => p.Name == "helm_bob") : 0; var m = parts[first + level].Mesh; var (hair, grey, _) = Colours.GetValueOrDefault(who.Name, Colours["oyuki"]); float dark = wet ? .6f : 1; return new([.. m.Vertices], [.. m.Indices]) { Shading = Helm.With("tone", new Vector4(hair.AsVector3() * dark, 0)).With("grey", new Vector4(grey.AsVector3() * dark, grey.W)) };
    }
    /// <summary>The tail behind the tie as one thick rope of three strands.</summary>
    private static SkinPart Rope(Model who, SkinPart tail, SkinnedModel from, int level)
    {
        const int Points = 12; int around = level == 0 ? 18 : level == 1 ? 10 : 6; var rows = tail.Mesh.Vertices; int n = rows.Length / Points; var at = new List<Vertex>(); var ix = new List<uint>(); var weights = new List<SkinWeights>(); var middle = new Vector3[Points]; for (int k = 0; k < Points; k++) { for (int i = 0; i < n; i++) middle[k] += rows[i * Points + k].Position / n; }
        for (int k = 0; k < Points; k++)
        {
            float t = k / (Points - 1f), wide = (.0135f + .0085f * Sin(PI * MathF.Min(1, t * 1.25f))) * (1 - .85f * Pow(t, 4)); var way = Vector3.Normalize(middle[Math.Min(k + 1, Points - 1)] - middle[Math.Max(k - 1, 0)]); var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitZ)); var up = Vector3.Cross(side, way);
            for (int a = 0; a <= around; a++) { float turn = Tau * a / around, lobe = Cos(3 * turn + t * 5); var o = side * Cos(turn) * 1.25f + up * Sin(turn) * .85f; at.Add(new(middle[k] + o * (wide * (1 + .20f * lobe)), Vector3.Normalize(o), new(.2f + .3f * (a * 3 / (around + 1)), .55f + .45f * lobe, 1, 1), new(t * .3f, turn * .02f))); weights.Add(tail.Influences[k]); }
            if (k > 0) for (int a = 0; a < around; a++) { uint q = (uint)((k - 1) * (around + 1) + a), r = q + (uint)around + 1; ix.AddRange([q, q + 1, r + 1, q, r + 1, r]); }
        }
        // Whichever way round it was drawn, the outside is outside.
        var p0 = at[(int)ix[0]]; if (Vector3.Dot(Vector3.Cross(at[(int)ix[1]].Position - p0.Position, at[(int)ix[2]].Position - p0.Position), p0.Normal) < 0) for (int i = 0; i < ix.Count; i += 3) (ix[i + 1], ix[i + 2]) = (ix[i + 2], ix[i + 1]);
        return new("tail", new Mesh([.. at], [.. ix]) { Shading = Helmet(who, 2)!.Shading }, [.. tail.Palette], [.. Undo(from, tail)], [.. weights], []);
    }
}
