using System.Diagnostics;
using System.Numerics;
using static Forms;
using static System.MathF;

/// <summary>Oyuki sitting on her heels: the kimono, what it is tied with, her hands with the comb, and her feet in white socks.</summary>
static class Dress
{
    /// <summary>What the people of the island wear, kneeling and standing. Colour and weave come in the game.</summary>
    public static readonly Kimono.Wear[] Shared =
    [
        new("woman_sits"), new("woman_stands", Kneel: 0),
        new("man_sits", Drop: .30f, ObiHigh: .335f, ObiLow: .415f, Man: true), new("man_stands", Drop: .30f, ObiHigh: .335f, ObiLow: .415f, Kneel: 0, Man: true)
    ];

    public static List<Part> Seat(out Pose sits)
    {
        var clock = Stopwatch.StartNew(); var wear = Kimono.Is; bool her = wear.Name == "oyuki"; var (cloth, pose) = Kimono.Drape(wear.Kneel, her ? .0085f : .0115f); sits = pose; var parts = new List<Part>();
        // The hands. Both lie open in her lap, one in the other, and the comb lies in the upper one.
        var comb = pose["hand.L"] + V(-.064f, .019f, .027f); float size = .75f;
        if (her || wear.Kneel == 0) {
        Hand("left", ".L", V(-.88f, -.04f, .46f), V(.10f, -1, .10f), [V(6, 16, 14), V(20, 26, 16), V(20, 30, 18), V(24, 32, 20), V(28, 34, 22)], default);
        Hand("right", ".R", V(.93f, -.10f, .34f), V(-.12f, -1, .14f), [V(2, 14, 10), V(16, 22, 14), V(18, 24, 14), V(20, 26, 16), V(24, 30, 18)], V(0, -.026f, .010f));
        }
        else
        {
            // Whoever kneels lays the right hand over the left one.
            Hand("left", ".L", V(-.84f, -.10f, .53f), V(.06f, 1, .12f), [V(8, 12, 10), V(12, 16, 10), V(13, 17, 10), V(14, 18, 11), V(16, 20, 12)], V(0, -.006f, -.004f));
            Hand("right", ".R", V(.86f, -.13f, .50f), V(.10f, 1, .14f), [V(8, 14, 10), V(16, 20, 12), V(18, 22, 13), V(20, 24, 14), V(22, 26, 14)], V(0, .012f, .004f));
        }
        void Hand(string name, string side, Vector3 way, Vector3 back, Vector3[] bend, Vector3 shift)
        {
            float s = side == ".L" ? -1 : 1; way = Vector3.Normalize(way); back = Vector3.Normalize(back - way * Vector3.Dot(back, way)); var x = Vector3.Cross(back, -way) * s; // the hand's own x runs away from the thumb
            var place = new Matrix4x4(x.X * size, x.Y * size, x.Z * size, 0, back.X * size, back.Y * size, back.Z * size, 0, -way.X * size, -way.Y * size, -way.Z * size, 0, pose["hand" + side].X + shift.X, pose["hand" + side].Y + shift.Y, pose["hand" + side].Z + shift.Z, 1);
            Matrix4x4.Invert(place, out var home); bool folded = !her && wear.Kneel > 0; var elbow = Vector3.Transform(pose["elbow" + side], home); var palm = new Palm(bend, elbow, folded ? new(14, 4) : default, folded ? .3f : 1); var clay = palm.Clay(); var d = Oven.Quick(clay, .012f); var h = Mesher.Cast(clay, .0008f, 16000); var part = new Part(name, h); h.Uv = [.. h.At.Select(p => new Vector2(p.X + .3f * p.Y, p.Z))];
            // Whoever kneels at a table takes a cup now and then, and the fingers close round it.
            if (!her && wear.Kneel > 0) { var round = new Palm([V(14, 22, 18), V(34, 40, 26), V(38, 44, 28), V(42, 46, 30), V(46, 48, 30)], elbow, new(16, -34)); part.Shapes.Add(("hold", [.. h.At.Select(p => Vector3.TransformNormal(palm.Carry(p, round) - p, place))])); }
            // Round the handle of a tool, a drumstick or a needle for nets: a stick a finger thick that lies across the palm at (0, -.026, -.090) of the hand.
            if (!her) { var fist = new Palm([V(26, 42, 40), V(54, 82, 48), V(58, 84, 50), V(62, 86, 50), V(66, 88, 52)], elbow, new(30, -40), .2f); part.Shapes.Add(("fist" + side, [.. h.At.Select(p => Vector3.TransformNormal(palm.Carry(p, fist) - p, place))])); }
            if (!her) { var fresh = Oven.Quick(new Palm(bend, elbow, folded ? new(14, 4) : default, folded ? .3f : 1).Clay(true), .012f); part.Shapes.Add(("young", [.. h.At.Select(p => { var q = p; for (int k = 0; k < 5; k++) { const float E = .0006f; float e = fresh(q); var g = new Vector3(fresh(q + V(E, 0, 0)), fresh(q + V(0, E, 0)), fresh(q + V(0, 0, E))) - new Vector3(e); if (g.LengthSquared() < 1e-14f) break; q -= Vector3.Normalize(g) * Math.Clamp(e, -.002f, .002f); } return Vector3.TransformNormal(q - p, place); })])); }
            for (int i = 0; i < h.At.Length; i++) { float open = 0; for (int k = 1; k <= 4; k++) { float e = .0015f * k * k; open += Clamp01(d(h.At[i] + h.Normal[i] * e) / e) / 4; } part.Paint[i] = new(open, palm.Paint(h.At[i], h.Normal[i]), 0, 1); h.At[i] = Vector3.Transform(h.At[i], place); h.Normal[i] = Vector3.Normalize(Vector3.TransformNormal(h.Normal[i], place)); }
            if (Matrix4x4.CreateScale(1) is var _ && place.GetDeterminant() < 0) for (int t = 0; t < h.Index.Length; t += 3) (h.Index[t + 1], h.Index[t + 2]) = (h.Index[t + 2], h.Index[t + 1]);
            int bone = Array.FindIndex(pose.Joints, j => j.Name == "hand" + side); part = part.On(bone);
            // The forearm belongs to the elbow, or it would stand out of a bent wrist like a stick.
            if (!her) { int fore = Array.FindIndex(pose.Joints, j => j.Name == "elbow" + side); Vector3 wrist = Vector3.Transform(default, place), up = Vector3.Normalize(pose["elbow" + side] - wrist); for (int i = 0; i < h.At.Length; i++) { float w = Smooth(.000f, .032f, Vector3.Dot(h.At[i] - wrist, up)); (part.Joint[i], part.Weight[i]) = ((bone, fore, 0, 0), new(1 - w, w, 0, 0)); } }
            parts.Add(part);
        }
        if (her) parts.Add(Comb("comb", Matrix4x4.CreateRotationX(-1.25f) * Matrix4x4.CreateRotationY(.45f) * Matrix4x4.CreateTranslation(comb)).On(Bone("hand.L")));
        // White socks with a split for the big toe.
        foreach (string side in (string[])[".L", ".R"])
        {
            Vector3 a = pose["knee" + side], f = pose["foot" + side], t = pose["toe" + side]; float s = side == ".L" ? 1 : -1; var c = new Clay(); var way = Vector3.Normalize(t - f); var out_ = V(s, 0, 0); c.Add(new Tube([new(Vector3.Lerp(f, a, .30f), .036f), new(Vector3.Lerp(f, a, .1f), .031f), new(f, .033f), new(f - way * .010f + V(0, .008f, 0), .032f)], 5), .01f); c.Add(new Tube([new(f, .031f), new(Vector3.Lerp(f, t, .55f), .033f), new(t, .031f)], 5, Vector3.UnitY, .72f), .015f);
            c.Cone(t - out_ * .016f, t - out_ * .018f + way * .038f, .014f, .0125f, .010f); c.Cone(t + out_ * .010f, t + out_ * .012f + way * .030f, .019f, .015f, .012f); c.Skin(.002f, p => (Cloud(p * 45, 2) - .5f) * .004f); var h = Mesher.Cast(c, .0016f, 5000); h.Uv = [.. h.At.Select(p => new Vector2(p.X, p.Z + p.Y))]; var part = new Part(side == ".L" ? "sock" : "tabi", h); for (int i = 0; i < part.Paint.Length; i++) part.Paint[i] = new(.8f, .55f, .95f, 1); parts.Add(part.On(Bone("foot" + side)));
        }
        Belt(cloth, pose, parts); Console.WriteLine($"  things {clock.Elapsed.TotalSeconds:0.0} s");

        // The kimono itself, and the collar of the shirt below it, which shows as a line of clean cloth.
        var n = cloth.Normals(); var open_ = Shade(cloth, n, pose); var silk = new Part("silk", new() { At = cloth.At, Normal = n, Uv = cloth.Flat, Index = [.. cloth.Index] });
        for (int i = 0; i < cloth.At.Length; i++) { silk.Paint[i] = new(open_[i], cloth.Panel[i] == 5 ? 0 : Clamp01((cloth.Flat[i].Y - .55f) / .6f), cloth.Panel[i] / 5f, 1); (silk.Joint[i], silk.Weight[i]) = Hang(cloth.At[i], pose, cloth.Panel[i] is 3 or 4); }
        parts.Add(silk); parts.Add(Shirt(cloth, n, pose)); return parts;
        int Bone(string name) => Array.FindIndex(pose.Joints, j => j.Name == name);
    }

    /// <summary>The clothes with hands and feet, as they are in a talk, and light ones for people at a table or in a street.</summary>
    /// <summary>Cloth that hangs with weight: the small wrinkles go, and the large folds stand out further than they did.</summary>
    static void Heavy(Hide h)
    {
        var one = new Dictionary<Vector3, int>(); int[] of = [.. h.At.Select(p => one.TryGetValue(p, out int k) ? k : one[p] = one.Count)]; int n = one.Count; var near = new HashSet<int>[n]; for (int i = 0; i < n; i++) near[i] = []; var count = new Dictionary<(int, int), int>();
        for (int t = 0; t < h.Index.Length; t += 3) for (int k = 0; k < 3; k++) { int a = of[h.Index[t + k]], b = of[h.Index[t + (k + 1) % 3]]; if (a == b) continue; near[a].Add(b); near[b].Add(a); var e = (Math.Min(a, b), Math.Max(a, b)); count[e] = count.GetValueOrDefault(e) + 1; }
        var hem = new HashSet<int>[n]; foreach (var (e, c) in count) if (c == 1) { (hem[e.Item1] ??= []).Add(e.Item2); (hem[e.Item2] ??= []).Add(e.Item1); } int[][] by = [.. Enumerable.Range(0, n).Select(i => (hem[i] ?? near[i]).ToArray())]; var at = new Vector3[n]; foreach (var (p, i) in one) at[i] = p;
        Vector3[] Soft(Vector3[] from, int rounds) { var now = from; for (int r = 0; r < rounds; r++) { var to = new Vector3[n]; Parallel.For(0, n, i => { if (by[i].Length == 0) { to[i] = now[i]; return; } var sum = Vector3.Zero; foreach (int j in by[i]) sum += now[j]; to[i] = Vector3.Lerp(now[i], sum / by[i].Length, .6f); }); now = to; } return now; }
        // The mean of all neighbours pulls everything together a little. The second of the three is what a fold stands out from.
        var calm = Soft(at, 7); var flat = Soft(calm, 60); for (int i = 0; i < h.At.Length; i++) { int k = of[i]; var fold = calm[k] - flat[k]; float l = fold.Length(); h.At[i] = calm[k] + fold * (.85f * Min(1, .016f / Max(l, 1e-6f))); } h.Normal = Smoothed(h); if (h.At.Length != n) { var sum = new Vector3[n]; for (int i = 0; i < of.Length; i++) sum[of[i]] += h.Normal[i]; for (int i = 0; i < of.Length; i++) h.Normal[i] = Vector3.Normalize(sum[of[i]] + new Vector3(0, 1e-9f, 0)); }
    }
    public static void Write(string path, (string, int, Vector3)[] joints, List<Part> parts)
    {
        foreach (var p in parts.Where(p => p.Name == "silk")) Heavy(p.Hide);
        Glb.Write(path + ".glb", joints, parts.Select(p => Reducer.Thin(p, p.Name switch { "silk" => 3000, "left" or "right" => 640, "sock" or "tabi" => 110, "belt" => 280, "knot" => 200, "cord" => 180, "comb" => 400, "shirt" => 140, _ => 100_000 }))); Glb.Write(path + "_mid.glb", joints, parts.Select(p => Reducer.Thin(p, p.Name switch { "silk" => 2900, "left" or "right" => 460, "sock" or "tabi" => 110, "belt" => 260, "knot" => 160, "cord" => 140, "comb" => 200, "shirt" => 140, _ => 100_000 })));
        // From ten metres on a person is cloth, belt and two hands, and the shadow of whoever is nearer comes from this one too.
        Glb.Write(path + "_far.glb", joints, parts.Where(p => p.Name is "silk" or "left" or "right" or "belt" or "knot").Select(p => Reducer.Thin(p, p.Name switch { "silk" => 900, "belt" => 110, "knot" => 50, _ => 120 })));
    }

    /// <summary>Her hair behind the tie: it hangs over the collar and down her back, thin at the end. Rows of points, as in Mane.</summary>
    public static Part Tail(IReadOnlyList<Part> worn, Pose pose)
    {
        const int Hairs = 1500; var tie = Head.Mm(0, -80, -159) + Frame.Head + pose["head"] - Frame.Joints[Frame.Bone("head")].At; var behind = new float[80]; Array.Fill(behind, tie.Z + .030f); float floor = tie.Y - 80 * .005f;
        foreach (var p in worn.Where(p => p.Name is "silk" or "belt" or "shirt").SelectMany(p => p.Hide.At)) if (Abs(p.X) < .035f && p.Z < pose["chest"].Z + .02f && p.Y > floor && p.Y < tie.Y) { int j = (int)((tie.Y - p.Y) / .005f); if (j < 80) behind[j] = Min(behind[j], p.Z); } for (int k = 0; k < 8; k++) for (int j = 1; j < 79; j++) behind[j] = Min(behind[j], (behind[j - 1] + behind[j + 1]) / 2);
        var dice = new Random(11); var at = new List<Vector3>(); var uv = new List<Vector2>(); var ix = new List<int>(); var out_ = new List<Vector3>(); int bone = Array.FindIndex(pose.Joints, j => j.Name == "head"), chest = Array.FindIndex(pose.Joints, j => j.Name == "chest");
        for (int h = 0; h < Hairs; h++)
        {
            float a = dice.NextSingle() * Tau, r = Sqrt(dice.NextSingle()), tint = dice.NextSingle(), wide = .17f * (.7f + .7f * dice.NextSingle()), length = Mix(.17f, .33f, Pow(dice.NextSingle(), .6f)); int lock_ = (int)(a / Tau * 5) + (r > .6f ? 5 : 0); float own = dice.NextSingle() * 9;
            for (int k = 0; k < Mane.Points; k++)
            {
                float t = k / (Mane.Points - 1f), down = t * length, thick = Mix(.0065f, .0150f, Smooth(0, .25f, t)) * Mix(1, .45f, Smooth(.45f, 1, t)); var side = new Vector2(Cos(a), Sin(a)) * r * thick; side += new Vector2(Sin(lock_ * 2.1f + down * 24), Cos(lock_ * 1.7f + down * 19)) * .0045f * Smooth(.1f, .8f, t); side += .0045f * t * new Vector2(Noise(new Vector3(own, down * 38, 1)) - .5f, Noise(new Vector3(own, down * 38, 7)) - .5f);
                float y = tie.Y - down * .985f, j = Math.Clamp((tie.Y - y) / .005f, 0, 78.9f), wall = Mix(behind[(int)j], behind[(int)j + 1], j - (int)j), z = Min(tie.Z - .010f * Smooth(0, .03f, down), wall - .004f - thick * .55f) + side.Y * .55f; at.Add(new(side.X * 1.25f + .012f * Sin(down * 7), y, z)); uv.Add(new(tint, wide)); out_.Add(Vector3.Normalize(V(Cos(a) * r, 0, Sin(a) * r - .35f))); if (k + 2 < Mane.Points) ix.AddRange([at.Count - 1, at.Count, at.Count + 1]);
            }
        }
        // As with the hair on the head, a few wide locks first and then some single hairs.
        { const int N = Mane.Points; var lines = Enumerable.Range(0, Hairs).Select(i => at.GetRange(i * N, N).ToArray()).ToArray(); var kept = Mane.Spread(lines, 60); kept.AddRange(Enumerable.Range(0, Hairs).Where(i => i % 19 == 0)); List<T> Few<T>(List<T> l) => [.. kept.SelectMany(i => l.GetRange(i * N, N))]; (at, uv, out_) = (Few(at), Few(uv), Few(out_)); ix = [.. Enumerable.Range(0, kept.Count).SelectMany(i => Enumerable.Range(0, N - 2).SelectMany(k => new[] { i * N + k, i * N + k + 1, i * N + k + 2 }))]; }
        var part = new Part("tail", new() { At = [.. at], Normal = [.. out_], Uv = [.. uv], Index = [.. ix] }); for (int i = 0; i < at.Count; i++) { float w = Smooth(tie.Y - .10f, tie.Y - .01f, at[i].Y); part.Joint[i] = (bone, chest, 0, 0); part.Weight[i] = new(w, 1 - w, 0, 0); } return part;
    }

    /// <summary>Which bones carry a piece of cloth. Between the legs it hangs on both of them, or a step would tear it apart like trousers.</summary>
    static ((int, int, int, int), Vector4) Hang(Vector3 p, Pose pose, bool sleeve)
    {
        var joints = pose.Joints; int B(string n) => Array.FindIndex(joints, j => j.Name == n); string s = p.X > 0 ? ".L" : ".R"; (string A, string B)[] bones = [("hips", "spine"), ("spine", "chest"), ("chest", "neck"), ("arm" + s, "elbow" + s), ("elbow" + s, "hand" + s), ("thigh" + s, "knee" + s)];
        var near = bones.Select((b, i) => { Vector3 a = pose[b.A], c = pose[b.B]; var ab = c - a; float t = Clamp01(Vector3.Dot(p - a, ab) / ab.LengthSquared()); float d = Vector3.Distance(p, a + ab * t) - (i < 3 ? .09f : i == 5 ? .06f : .03f); if (sleeve && i is < 3 or 5) d += .08f; if (!sleeve && i is 3 or 4) d += .06f; return (Bone: B(b.A), W: Exp(-Max(0, d) / .022f)); }).SelectMany(q => q.Bone == B("thigh" + s) ? [(q.Bone, W: q.W * Smooth(-.10f, .10f, Abs(p.X))), (Bone: B(p.X > 0 ? "thigh.R" : "thigh.L"), W: q.W * (1 - Smooth(-.10f, .10f, Abs(p.X))))] : new[] { q }).OrderByDescending(q => q.W).Take(4).ToArray();
        float sum = near.Sum(q => q.W) + 1e-9f; return ((near[0].Bone, near[1].Bone, near[2].Bone, near[3].Bone), new Vector4(near[0].W, near[1].W, near[2].W, near[3].W) / sum);
    }

    /// <summary>How open each place of the cloth is to the sky, asked with a few rays through a coarse map of where cloth and body are.</summary>
    static float[] Shade(Cloth c, Vector3[] n, Pose pose)
    {
        const float Cell = .014f; var full = new HashSet<(int, int, int)>(); (int, int, int) Key(Vector3 p) => ((int)Floor(p.X / Cell), (int)Floor(p.Y / Cell), (int)Floor(p.Z / Cell)); foreach (var p in c.At) full.Add(Key(p)); var body = Oven.Quick(pose.Body(), .03f); var open = new float[c.At.Length]; var ways = Enumerable.Range(0, 40).Select(i => { float z = 1 - (i + .5f) / 20, a = i * 2.39996f, r = Sqrt(Max(0, 1 - z * z)); return new Vector3(r * Cos(a), z, r * Sin(a)); }).ToArray();
        Parallel.For(0, open.Length, i =>
        {
            // The side that one sees decides.
            float Side(Vector3 up) { float sum = 0, all = 0; foreach (var w in ways) { float k = Vector3.Dot(w, up); if (k <= .05f) continue; all += k; bool free = true; for (float t = .024f; t < .20f; t += .013f) { var q = c.At[i] + up * .008f + w * t; if (q.Y < 0 || full.Contains(Key(q)) || t > .03f && body(q) < 0) { free = false; break; } } if (free) sum += k; } return sum / all; }
            open[i] = Max(Side(n[i]), Side(-n[i]) * .8f);
        });
        for (int round = 0; round < 7; round++) { var sum = (float[])open.Clone(); var count = Enumerable.Repeat(1f, open.Length).ToArray(); foreach (var t in c.Ties) { sum[t.A] += open[t.B]; sum[t.B] += open[t.A]; count[t.A]++; count[t.B]++; } for (int i = 0; i < open.Length; i++) open[i] = sum[i] / count[i]; }
        return open;
    }

    static Part Shirt(Cloth c, Vector3[] n, Pose pose)
    {
        // The strip of the outer collar, a little further in and a little higher.
        var from = new Dictionary<int, int>(); var at = new List<Vector3>(); var normal = new List<Vector3>(); var uv = new List<Vector2>(); var ix = new List<int>(); var neck = pose["neck"];
        // Cloth trembles from thread to thread, and a line of white would show every bit of it.
        n = [.. n]; for (int round = 0; round < 14; round++) { var sum = (Vector3[])n.Clone(); foreach (var t in c.Ties) { sum[t.A] += n[t.B]; sum[t.B] += n[t.A]; } for (int i = 0; i < n.Length; i++) n[i] = Vector3.Normalize(sum[i] + V(0, 1e-9f, 0)); }
        for (int t = 0; t < c.Index.Count; t += 3) { int[] q = [c.Index[t], c.Index[t + 1], c.Index[t + 2]]; if (!q.Any(i => c.Panel[i] == 5) || q.Any(i => c.At[i].Y < neck.Y - .115f)) continue; foreach (int i in q) { if (!from.TryGetValue(i, out int j)) { from[i] = j = at.Count; var into = neck + V(0, .02f, .01f) - c.At[i]; into = Vector3.Normalize(into with { Y = Max(0, into.Y) }); var side = n[i] * (Vector3.Dot(n[i], c.At[i] - neck with { Y = c.At[i].Y }) > 0 ? -1 : 1); at.Add(c.At[i] + side * .0050f + into * .0095f); normal.Add(n[i]); uv.Add(c.Panel[i] == 5 ? c.Flat[i] : c.Flat[i]); } ix.Add(j); } }
        var part = new Part("shirt", new() { At = [.. at], Normal = [.. normal], Uv = [.. uv], Index = [.. ix] }); for (int i = 0; i < at.Count; i++) { part.Paint[i] = new(.8f, 0, .95f, 1); (part.Joint[i], part.Weight[i]) = Hang(at[i], pose, false); } return part;
    }

    /// <summary>The skin below the throat, with the two bones that meet there.</summary>
    public static Part Throat()
    {
        // On a standing body, like the head, and it goes where the head goes.
        var pose = Pose.Of(1, 0); float wide = Who.Is.Neck; var c = pose.Body(.031f * wide); var neck = pose["neck"]; var up = Frame.Joints[Frame.Bone("neck")].At - neck; foreach (int s in (int[])[1, -1]) { c.Line(.0050f, .009f, neck + V(s * .012f, -.030f, .062f), neck + V(s * .034f, -.024f, .060f), neck + V(s * .058f, -.017f, .050f)); c.Line(-.004f, .014f, neck + V(s * .050f, .004f, .048f), neck + V(s * .085f, .016f, .022f)); }
        // The neck itself is the one that carries the head, so that one skin runs into the other.
        c.Add(new Joined(Head.Sculpt(), Matrix4x4.CreateTranslation(Frame.Head + neck - Frame.Joints[Frame.Bone("neck")].At)), .012f);
        c.Line(-.004f, .010f, neck + V(0, -.032f, .070f), neck + V(0, -.10f, .085f)); var near = Oven.Quick(c, .02f); var only = new Clay(); only.Add(new Free(neck + V(0, -.04f, 0), .15f, p => Max(near(p), Vector3.Distance(p, neck + V(0, -.04f, 0)) - .145f)), 0); var h = Mesher.Cast(only, .0022f, 26000); var keep = new List<int>(); foreach (var t in h.Index.Chunk(3)) { var m = (h.At[t[0]] + h.At[t[1]] + h.At[t[2]]) / 3 - neck; if (m.Y > -.12f && m.Y < .040f && Abs(m.X) < .105f && m.Z > -.075f) keep.AddRange(t); }
        var used = keep.Distinct().ToArray(); var to = used.Select((v, i) => (v, i)).ToDictionary(q => q.v, q => q.i); var part = new Part("throat", new() { At = [.. used.Select(i => h.At[i])], Normal = [.. used.Select(i => h.Normal[i])], Uv = [.. used.Select(i => new Vector2(h.At[i].X, h.At[i].Y))], Index = [.. keep.Select(i => to[i])] }); for (int i = 0; i < used.Length; i++) { part.Paint[i] = new(.75f, .02f, 0, 1); 
            // Where the skin of the head still lies over it, it stays below, and it bends with it.
            var m = (part.Hide.At[i] + up - Frame.Head) * 1000; part.Hide.At[i] -= part.Hide.Normal[i] * .0018f * Smooth(-172, -150, m.Y); float w = Smooth(-165, -85, m.Y - .25f * (m.Z + 70)), low = Smooth(-165, -205, m.Y); part.Joint[i] = (Frame.Bone("head"), Frame.Bone("neck"), Frame.Bone("chest"), 0); part.Weight[i] = new(w, (1 - w) * (1 - low), (1 - w) * low, 0); part.Hide.At[i] += up;
        }
        return part;
    }

    /// <summary>A narrow belt, wound twice and pulled over itself at the back, with a cord on it.</summary>
    static void Belt(Cloth c, Pose pose, List<Part> parts)
    {
        const int Around = 160, High = 12; var band = Enumerable.Range(0, c.At.Length).Where(i => c.Panel[i] <= 2 && c.Flat[i].Y > Kimono.ObiHigh - .005f && c.Flat[i].Y < Kimono.ObiLow + .005f).Select(i => c.At[i]).ToArray(); float low = band.Min(p => p.Y) + .010f, high = low + (Kimono.ObiLow - Kimono.ObiHigh) * .8f; Vector3 Axis(float y) => new(0, y, Mix(pose["spine"].Z, pose["chest"].Z, Clamp01((y - pose["spine"].Y) / .12f)) + .012f);
        // How far the cloth reaches at each angle, and the belt spans over what is hollow.
        var reach = new float[High + 1, Around]; for (int j = 0; j <= High; j++) { float y = Mix(low, high, j / (float)High); var most = new float[Around]; for (int i = 0; i < c.At.Length; i++) { var p = c.At[i]; if (c.Panel[i] is 3 or 4 || Abs(p.Y - y) > .014f) continue; var d = p - Axis(y); float r = new Vector2(d.X, d.Z).Length(); if (r > .19f) continue; int a = ((int)Round(Atan2(d.X, d.Z) / Tau * Around) + Around) % Around; if (Abs(d.X) > .165f) continue; most[a] = Max(most[a], r); } for (int a = 0; a < Around; a++) { float wide = 0; for (int k = -14; k <= 14; k++) wide = Max(wide, most[(a + k + Around) % Around] * Cos(k * Tau / Around * .92f)); reach[j, a] = wide; } }
        for (int round = 0; round < 10; round++) { var next = (float[,])reach.Clone(); for (int j = 0; j <= High; j++) for (int a = 0; a < Around; a++) { float s = 0; for (int k = -2; k <= 2; k++) for (int l = -2; l <= 2; l++) s += reach[Math.Clamp(j + l, 0, High), (a + k + Around) % Around]; next[j, a] = Max(s / 25, round < 6 ? reach[j, a] - .0015f : 0); } reach = next; }
        float R(float y, float a) { float j = Clamp01((y - low) / (high - low)) * High, t = (a / Tau * Around % Around + Around) % Around; int j0 = Math.Min((int)j, High - 1), a0 = (int)t % Around, a1 = (a0 + 1) % Around; return Mix(Mix(reach[j0, a0], reach[j0, a1], t - (int)t), Mix(reach[j0 + 1, a0], reach[j0 + 1, a1], t - (int)t), j - j0); }
        Vector3 At(float y, float a, float off) { float r = R(y, a) + off; return Axis(y) + new Vector3(Sin(a) * r, 0, Cos(a) * r); }
        // Whatever is thick under the belt is pressed flat by it.
        for (int i = 0; i < c.At.Length; i++) { var p = c.At[i]; if (c.Panel[i] is 3 or 4 || Abs(p.X) > .150f || p.Y < low - .012f || p.Y > high + .012f) continue; var d = p - Axis(p.Y); float a = Atan2(d.X, d.Z), r = new Vector2(d.X, d.Z).Length(), most = R(p.Y, a) - .0008f + 1.1f * Max(0, Max(low - p.Y, p.Y - high)); if (r > most && r < most + .06f) c.At[i] = Axis(p.Y) + new Vector3(Sin(a), 0, Cos(a)) * most; }
        // Two turns that do not lie exactly on each other, thin and with round edges.
        var belt = new Hide(); var at = new List<Vector3>(); var uv = new List<Vector2>(); var index = new List<int>(); Turn(.0010f, low, high - .012f, 0); Turn(.0050f, low + .009f, high, .10f);
        void Turn(float off, float y0, float y1, float tilt)
        {
            const int Long = 240, Wide = 22; int start = at.Count; for (int k = 0; k <= Long; k++) for (int w = 0; w <= Wide; w++)
            {
                float a = -PI + Tau * k / Long, t = Clamp01((w - 1) / (Wide - 2f)), edge = w is 0 or Wide ? -.0035f : 0, y = Mix(y0, y1, t) + tilt * .05f * Sin(a + .6f), fold = .0014f * Sin(y * 310 + 2.5f * Sin(a * 2)) * Smooth(.2f, 1, Abs(Sin(a))) + .0011f * Sin(a * 23 + y * 40) * Smooth(.25f, 0, t); at.Add(At(y, a, off + .0040f + edge + fold - .0012f * Pow(Abs(t * 2 - 1), 6))); uv.Add(new(a * .15f, y - low));
            }
            for (int k = 0; k < Long; k++) for (int w = 0; w < Wide; w++) { int q = start + k * (Wide + 1) + w; index.AddRange([q, q + Wide + 1, q + 1, q + 1, q + Wide + 1, q + Wide + 2]); }
        }
        belt.At = [.. at]; belt.Uv = [.. uv]; belt.Index = [.. index]; belt.Normal = Smoothed(belt); var wound = new Part("belt", belt); for (int i = 0; i < at.Count; i++) wound.Paint[i] = new(.7f + .3f * Smooth(0, .012f, Min(at[i].Y - low, high - at[i].Y)), 0, 0, 1); parts.Add(wound.On(Array.FindIndex(pose.Joints, j => j.Name == "spine")));
        // The knot at the back, the shell mouth: a folded end that looks up, one that hangs down, and the turn between them that holds both. All of soft cloth.
        var knots = new Hide(); var ka = new List<Vector3>(); var ku = new List<Vector2>(); var ki = new List<int>(); var kd = new List<float>(); var back = At((low + high) / 2, PI, .009f);
        Fold(V(.012f, .004f, .003f), .62f, .088f, .043f, .011f, .3f); Fold(V(-.008f, -.004f, .001f), .62f + PI, .092f, .040f, .009f, 1.7f); Wrap(-.95f, .034f, .058f);
        // A loop of the belt that goes out along one way, turns, and comes back above itself.
        void Fold(Vector3 from, float turn, float length, float half, float puff, float seed)
        {
            const int Run = 44, Wide = 18; int start = ka.Count; var way = new Vector3(Sin(turn), Cos(turn), 0); var side = new Vector3(way.Y, -way.X, 0);
            for (int k = 0; k <= Run; k++) for (int w = 0; w <= Wide; w++)
            {
                float t = 2f * k / Run, u = w / (Wide / 2f) - 1, out_ = t < 1 ? t : 2 - t, side_ = t < 1 ? 1 : -1, bow = Sqrt(Max(0, 1 - Pow(out_, 6))) * (puff * (.45f + .55f * Sin(out_ * PI)) + .0012f), pinch = Mix(.52f, 1, Smooth(0, .55f, out_)), pleat = .0030f * Sin(u * 9 + seed + out_ * 2) * Smooth(.75f, .05f, out_) + .0016f * Sin(u * 4 + seed * 3 + out_ * 7), droop = -.010f * out_ * out_ * u * u - .006f * out_ * out_;
                ka.Add(back + from + way * (length * (out_ - .05f * u * u * out_ * Sin(seed))) + side * (u * half * pinch) + V(0, droop, 0) + V(0, 0, -(.006f + side_ * -bow * .5f + bow * .5f + pleat + .010f * Smooth(.6f, 0, out_)))); ku.Add(new(u * half * 1.05f + .8f, out_ * .10f + (side_ > 0 ? 0 : .012f))); kd.Add(Mix(.45f, 1, Smooth(0, .35f, out_)));
            }
            Weave(start, Run, Wide);
        }
        void Wrap(float turn, float half, float length)
        {
            const int Run = 30, Wide = 14; int start = ka.Count; var way = new Vector3(Sin(turn), Cos(turn), 0); var side = new Vector3(way.Y, -way.X, 0); for (int k = 0; k <= Run; k++) for (int w = 0; w <= Wide; w++) { float t = 2f * k / Run - 1, u = w / (Wide / 2f) - 1, high_ = .024f * Pow(Max(0, 1 - Pow(Abs(t), 2.6f)), .6f) * (1 - .16f * Pow(Abs(u), 4)); ka.Add(back + way * (t * length * .62f) + side * (u * half * (1 - .18f * (1 - t * t)) + .004f * t * t) + V(0, 0, -(high_ + .0016f * Sin(u * 8 + t * 2)))); ku.Add(new(u * half + .4f, (t + 1) * .05f)); kd.Add(Mix(1, .5f, Pow(Abs(t), 4))); } Weave(start, Run, Wide);
        }
        void Weave(int start, int run, int wide) { for (int k = 0; k < run; k++) for (int w = 0; w < wide; w++) { int q = start + k * (wide + 1) + w; ki.AddRange([q, q + wide + 1, q + 1, q + 1, q + wide + 1, q + wide + 2]); ki.AddRange([q, q + 1, q + wide + 1, q + 1, q + wide + 2, q + wide + 1]); } }
        // Both sides of the cloth are seen, so each has its own points.
        { int n = ka.Count; var front = new List<int>(); var rear = new List<int>(); for (int t = 0; t < ki.Count; t += 12) { front.AddRange(ki.GetRange(t, 6)); rear.AddRange(ki.GetRange(t + 6, 6).Select(i => i + n)); } knots.At = [.. ka, .. ka]; knots.Uv = [.. ku, .. ku]; knots.Index = [.. front, .. rear]; knots.Normal = Smoothed(knots); for (int i = 0; i < n; i++) knots.At[i + n] -= knots.Normal[i] * .0012f; }
        var bow_ = new Part("knot", knots); for (int i = 0; i < bow_.Paint.Length; i++) bow_.Paint[i] = new(kd[i % ka.Count], 0, 0, 1); parts.Add(bow_.On(Array.FindIndex(pose.Joints, j => j.Name == "spine")));
        if (Kimono.Is.Man) return;
        // A flat cord around the middle, with its knot a little to the side.
        var line = new List<Vector4>(); float mid = Mix(low, high, .54f); for (int i = 0; i <= 90; i++) { float a = .12f + Tau * i / 90; line.Add(new(At(mid + .004f * Sin(a), a, .0115f), .0036f)); } var cord = new Clay(); cord.Add(new Tube([.. line], 1), 0); var knot = At(mid, .12f, .015f); cord.Add(new Tube([new(knot + V(-.012f, .004f, 0), .0036f), new(knot + V(-.003f, .010f, .005f), .0036f), new(knot + V(.008f, .002f, .006f), .0036f), new(knot + V(.001f, -.009f, .005f), .0036f), new(knot + V(-.007f, -.001f, .008f), .0036f), new(knot + V(.004f, .006f, .010f), .0034f)], 5), .0006f);
        cord.Add(new Tube([new(knot, .0034f), new(knot + V(.016f, -.012f, .006f), .0034f), new(knot + V(.024f, -.046f, .013f), .0033f), new(knot + V(.022f, -.072f, .012f), .0045f)], 5), .0006f); cord.Add(new Tube([new(knot, .0034f), new(knot + V(-.012f, -.016f, .007f), .0034f), new(knot + V(-.012f, -.040f, .010f), .0033f), new(knot + V(-.015f, -.060f, .013f), .0045f)], 5), .0006f);
        var g = Mesher.Cast(cord, .0011f, 9000); g.Uv = [.. g.At.Select(p => { var d = p - Axis(p.Y); return new Vector2(Atan2(d.X, d.Z) * .15f, p.Y - low); })]; Seam(g); var tie = new Part("cord", g); parts.Add(tie.On(Array.FindIndex(pose.Joints, j => j.Name == "spine")));
    }
    static Vector3[] Smoothed(Hide h)
    {
        var n = new Vector3[h.At.Length]; for (int t = 0; t < h.Index.Length; t += 3) { var w = Vector3.Cross(h.At[h.Index[t + 1]] - h.At[h.Index[t]], h.At[h.Index[t + 2]] - h.At[h.Index[t]]); for (int k = 0; k < 3; k++) n[h.Index[t + k]] += w; } return [.. n.Select(v => Vector3.Normalize(v + new Vector3(0, 1e-12f, 0)))];
    }
    // Where the angle jumps at the back, triangles get their own points.
    static void Seam(Hide h)
    {
        var at = h.At.ToList(); var n = h.Normal.ToList(); var uv = h.Uv.ToList(); var twin = new Dictionary<int, int>(); for (int t = 0; t < h.Index.Length; t += 3) { float hi = Max(uv[h.Index[t]].X, Max(uv[h.Index[t + 1]].X, uv[h.Index[t + 2]].X)), lo = Min(uv[h.Index[t]].X, Min(uv[h.Index[t + 1]].X, uv[h.Index[t + 2]].X)); if (hi - lo < .45f) continue; for (int k = 0; k < 3; k++) { int i = h.Index[t + k]; if (uv[i].X > 0) continue; if (!twin.TryGetValue(i, out int j)) { twin[i] = j = at.Count; at.Add(at[i]); n.Add(n[i]); uv.Add(uv[i] + new Vector2(Tau * .15f, 0)); } h.Index[t + k] = j; } } (h.At, h.Normal, h.Uv) = ([.. at], [.. n], [.. uv]);
    }

    /// <summary>A comb of boxwood, a half moon as wide as a hand, with one tooth missing.</summary>
    public static Part Comb(string name, Matrix4x4 place)
    {
        const float Wide = .046f, Pitch = .00245f; var c = new Clay(); c.Add(new Free(V(0, .016f, 0), .055f, p =>
        {
            float arc = new Vector2(p.X, p.Y + .020f).Length() - .052f, foot = -p.Y, side = Abs(p.X) - Wide, thick = Abs(p.Z) - Mix(.0012f, .0034f, Smooth(0, .024f, p.Y)); float d = Max(Max(arc, foot), Max(side, thick));
            float root = .0195f - .010f * (p.X * p.X) / (Wide * Wide); if (Abs(p.X) < Wide - .004f) { float x = p.X / Pitch; int k = (int)Round(x); float gap = Abs(x - Floor(x) - .5f) * Pitch - .00052f; if (k == 7) gap = Min(gap, Abs(p.X - 7 * Pitch) - .0009f); d = Max(d, -Max(gap, p.Y - root)); } return d * .8f;
        }), 0); c.Line(-.0006f, .0010f, V(-.040f, .0215f, .0034f), V(0, .0265f, .0034f), V(.040f, .0215f, .0034f));
        var h = Mesher.Cast(c, .00042f, 15000); h.Uv = [.. h.At.Select(p => new Vector2(p.X, p.Y + p.Z))]; var part = new Part(name, h); for (int i = 0; i < h.At.Length; i++) { part.Paint[i] = new(Smooth(-.002f, .024f, h.At[i].Y) * .5f + .5f, 0, 0, 1); h.At[i] = Vector3.Transform(h.At[i], place); h.Normal[i] = Vector3.TransformNormal(h.Normal[i], place); } return part;
    }
}
