using System.Numerics;
using static Forms;
using static System.MathF;

/// <summary>
/// Hair grown on the clay. Each strand starts at a root, runs along the skull over what lies in its way, and ends in the cord at the nape.
/// Strands go into the model as rows of points, and the game makes them as thick as the distance asks.
/// </summary>
static class Mane
{
    public const int Points = 12;
    // Where hair begins, in millimetres of height for each angle around the head, from the brow to the nape.
    static readonly Func<float, float> Edge = Curve((0, 60), (12, 59.5f), (24, 57), (36, 50), (47, 41), (56, 27), (63, 12), (69, -6), (74, -12), (80, 8), (90, 22), (100, 12), (110, -12), (122, -40), (140, -62), (180, -72));
    /// <summary>How thickly hair grows at a place, from 0 to 1.</summary>
    public static float Thick(Vector3 p)
    {
        float a = Abs(Atan2(p.X, p.Z - Head.Axis(p.Y))) * 180 / PI, over = p.Y * 1000 - Edge(a) - Who.Is.Brow * Smooth(75, 45, a); float ragged = 9 * (Noise(p * 190) - .5f) + 5 * (Noise(p * 520) - .5f); // Men shave the front of the crown, from the brow to where the tail lies.
        float bare = Who.Is.Hair == Cut.Fold ? Smooth(0, 8, Smooth(46, 54, p.Y * 1000) * 46 - Abs(p.X * 1000) + ragged * .4f) * Smooth(-136, -126, p.Z * 1000 + ragged * .3f) * Smooth(40, 50, p.Y * 1000) : 0;
        return Smooth(-3, 11, over + ragged) * (Abs(p.X) < .083f ? 1 : 0) * (1 - bare);
    }
    /// <summary>The same with a smooth line, for hair that is painted.</summary>
    public static float Calm(Vector3 p)
    {
        float a = Abs(Atan2(p.X, p.Z - Head.Axis(p.Y))) * 180 / PI, over = p.Y * 1000 - Edge(a) - Who.Is.Brow * Smooth(75, 45, a) + Peak(a, p.X), bare = Who.Is.Hair == Cut.Fold ? Smooth(0, 5, 48 - Abs(p.X * 1000) - 6 * Smooth(-60, -20, p.Z * 1000)) * Smooth(-134, -126, p.Z * 1000) * Smooth(42, 47, p.Y * 1000) : 0; return Smooth(-1.5f, 3.5f, over) * (Abs(p.X) < .083f ? 1 : 0) * (1 - bare);
    }
    // Nobody's hair begins in a straight line: it comes down in the middle, goes back over the temples, and is a little ragged between.
    static float Peak(float a, float x)
    {
        int seed = Who.Is.Seed; float own = .6f + .7f * (seed * .618034f % 1), child = seed % 100 < 15 ? .3f : 1; return Smooth(70, 50, a) * child * (own * (5.5f * Exp(-a * a / 70) - 6.5f * Exp(-(a - 27) * (a - 27) / 170)) + 1.5f * Sin(x * 190 + seed) + .9f * Sin(x * 430 + seed * 2.3f));
    }
    readonly record struct Strand(Vector3[] Line, float Tint, float Wide);

    public static Part[] Grow(Clay clay, Vector3 lift, int bone)
    {
        var d = Oven.Quick(clay); var dice = new Random(5); var all = new List<Strand>(); var cut = Who.Is.Hair; float wild = Who.Is.Loose; var tie = cut switch { Cut.Bun => Head.Mm(0, 6, -174), Cut.Fold => Head.Mm(0, Who.Is.Bony > 0 ? 81 : 74, -150), Cut.High => Head.Mm(0, 70, -158), Cut.Crown => Head.Mm(0, 104, -122), _ => Head.Mm(0, -66, -157) }; bool parted = cut is Cut.Nape or Cut.Bun;
        Vector3 Out(Vector3 p) { const float E = .0012f; return Vector3.Normalize(new(d(p + new Vector3(E, 0, 0)) - d(p - new Vector3(E, 0, 0)), d(p + new Vector3(0, E, 0)) - d(p - new Vector3(0, E, 0)), d(p + new Vector3(0, 0, E)) - d(p - new Vector3(0, 0, E)) + 1e-9f)); }
        var seeds = new List<(Vector3 Root, float A, float B, float C, float D)>(); for (int tries = 0; seeds.Count < Who.Is.Hairs && tries < 600000; tries++)
        {
            // Evenly over the skull: a direction out of its middle, and thinned by how thick hair is there.
            float z = dice.NextSingle() * 2 - 1, a = dice.NextSingle() * Tau, r = Sqrt(1 - z * z); var way = new Vector3(r * Cos(a), z, r * Sin(a)); var from = Head.Mm(0, 20, -80); var p = from + way * .13f; for (int i = 0; i < 60; i++) { float e = d(p); if (e < 2e-5f) break; p -= way * Math.Clamp(e * .8f, 2e-5f, .01f); }
            float thick = Thick(p); if (dice.NextSingle() < thick * (.30f + .70f * Max(Smooth(.030f, .004f, Abs(p.X)) * Smooth(-.09f, -.05f, p.Z), 1 - thick + Smooth(.9f, .2f, thick)))) seeds.Add((p, dice.NextSingle(), dice.NextSingle(), dice.NextSingle(), dice.NextSingle()));
        }
        var made = new Strand[seeds.Count]; Parallel.For(0, seeds.Count, i =>
        {
            var (p, a, b, c, e) = seeds[i]; float s = p.X >= .0015f * Sin(p.Z * 90) ? 1 : -1; bool shorn = cut == Cut.Bare, fringe = Who.Is.Fringe && p.Z > -.062f - .010f * a && Abs(p.X) < .046f + .006f * b, brief = cut == Cut.Short || shorn || fringe, loose = !brief && Who.Is.Bony <= 0 && a < .022f * wild && Abs(p.X) > .048f && p.Z > -.085f && p.Y < .066f, stray = a > .965f; float layer = .0008f + .0052f * b * b + .0020f * Smooth(.02f, .09f, p.Y); var line = new List<Vector3> { p - Out(p) * .0006f }; var at = p; var go = Vector3.Zero;
            float calm = Who.Is.Painted ? .2f : 1; float left = fringe ? .16f : shorn ? .0016f + .0016f * c : brief ? .030f + .030f * c + .018f * Smooth(.04f, .09f, p.Y) : loose ? .03f + .045f * c : 9; float gone = 0; var wave = new Vector3(a * 40, b * 40, c * 40);
            // Combed up over a pad: high above the brow, wide over the ears, and a little loose at the nape.
            float whole = Vector3.Distance(p, tie) * 1.35f + .001f, pad = cut == Cut.Crown && !loose ? (.017f * Smooth(-.09f, -.03f, p.Z) + .012f * Smooth(.03f, .07f, Abs(p.X)) + .007f * Smooth(-.13f, -.17f, p.Z)) * (.75f + .25f * b) : 0;
            for (int k = 0; k < 90; k++)
            {
                var n = Out(at); Vector3 to; if (loose) to = at + new Vector3(s * .10f, -1, .12f); else if (brief) { var whorl = fringe ? Head.Mm(0, 96, -150) : Head.Mm(8, 91, -124); var away = at - whorl; to = at + Vector3.Normalize(away) + new Vector3(0, -.55f, 0) + .8f * new Vector3(Noise(p * 45) - .5f, 0, Noise(p * 45 + new Vector3(3)) - .5f); } else if (!parted) to = tie + new Vector3(0, .004f, .004f); else
                {
                    // From the parting it falls to the side, over the ear, and then back to the cord.
                    float ahead = Smooth(-.112f, -.060f, at.Z); var over = new Vector3(s * .074f, Math.Clamp(at.Y - .035f, .016f, .06f), -.108f); to = Vector3.Lerp(tie, over, ahead * Smooth(-.02f, .02f, at.Y + .025f));
                }
                var want = Vector3.Normalize(to - at); want += calm * .22f * (new Vector3(Noise(at * 60 + wave * .02f), Noise(at * 60 + new Vector3(7)), Noise(at * 60 + new Vector3(13))) - new Vector3(.5f)) + calm * (fringe ? .16f : stray || brief ? .3f : .10f) * (new Vector3(Noise(at * 150 + wave), Noise(at * 150 + wave + new Vector3(5)), Noise(at * 150 + wave + new Vector3(9))) - new Vector3(.5f));
                float height = d(at); if (!loose || height < .004f) want -= n * Vector3.Dot(want, n); want = Vector3.Normalize(want); go = go == default ? want : Vector3.Normalize(go * .55f + want * .45f); float Step = shorn ? .0006f : .006f; at += go * Step; gone += Step;
                float hold = layer * (fringe ? .8f : brief ? 1.6f + 1.4f * gone / left : 1) * Smooth(0, .012f, gone) + pad * Pow(Max(0, Sin(PI * Pow(Min(1, gone / whole), .62f))), .8f) + (stray ? .0012f * Sin(Min(1, gone / .12f) * PI) : 0); height = d(at); if (!loose || height < .0015f) at += Out(at) * (Max(hold, .0010f) - height) * (loose ? 1 : .8f); line.Add(at);
                if ((loose || brief) && gone > left || fringe && at.Y < .027f + .010f * c || Vector3.Distance(at, tie) < .020f && !brief) break;
            }
            if (!loose && !brief) { var last = line[^1]; var spread = (last - tie) * .30f; line.Add(tie + spread * 1.2f + (cut == Cut.Nape ? new Vector3(0, -.004f, -.002f) : new Vector3(0, .001f, -.004f))); line.Add(tie + spread + (cut switch { Cut.Nape => new Vector3(0, -.014f, -.001f), Cut.Bun => new(0, 0, -.012f), Cut.Crown => new(0, .012f, 0), _ => new(0, .010f, -.006f) })); }
            made[i] = new(Even(line), e, .00017f * Who.Is.Thick * (.7f + .7f * c));
        });
        if (Who.Is.Painted) return [.. Bold.Helm(d, [.. made.Select(h => h.Line)], tie, lift, bone), .. Who.Is.Name == "koyuki" ? Bold.Bob(d, lift, bone) : []];
        bool fine = Who.Is.Bony > 0; all.AddRange(made); Lock(all, .0085f, fine ? .26f : .55f); Lock(all, .0035f, fine ? .34f : .5f); int grown = all.Count; var turned = new List<Vector3>(); Tied(all, turned, tie, dice); Console.WriteLine($"  {all.Count} hairs");
        // The wide locks begin a little behind the edge, where the hair is thick. Before them come single hairs on a dark ground.
        Vector3[] Behind(Vector3[] line)
        {
            float gone = 0; float most = fine ? .022f : .013f, dense = fine ? .985f : .9f; for (int k = 0; k + 1 < line.Length && gone < most; k++) { float l = Vector3.Distance(line[k], line[k + 1]); for (float t = 0; t < l && gone < most; t += .001f, gone += .001f) { var p = Vector3.Lerp(line[k], line[k + 1], t / l); if (Thick(p) > dense) return gone < .001f ? line : Even([p, .. line[(k + 1)..]]); } } return Even([Vector3.Lerp(line[1], line[2], .5f), .. line[3..]]);
        }
        bool AtEdge(int i) => i < grown && Thick(all[i].Line[0]) < .93f && all[i].Line[0].Z > -.11f;
        // Only some are kept: first the wide locks, each the one that is farthest from all before it, and then the single hairs that are drawn over them.
        var kept = Spread([.. all.Select(h => h.Line)], Locks, i => i >= grown ? 2.6f : 1); int locks = kept.Count, many = 0; for (int i = 0; i < all.Count; i++) if (AtEdge(i)) many++; kept.AddRange(Enumerable.Range(0, all.Count).Where(i => i * .6180339887498949 % 1 < (AtEdge(i) ? AtBrow / (double)Math.Max(1, many) : (fine ? 90 : Singles) / (double)all.Count))); turned = [.. kept.SelectMany(i => Enumerable.Range(0, Points).Select(k => i >= grown ? turned[(i - grown) * Points + k] : default))]; all = [.. kept.Select((i, k) => k < locks && i < grown ? all[i] with { Line = Behind(all[i].Line) } : all[i])];
        // Over all this lies a third layer: loose veils of a few hairs each, that stand off a little, so that light comes through them at the edge. Their width carries a mark.
        if (fine)
        {
            var from = all; var veils = new List<Strand>(); for (int i = 0, tries = 0; i < Veils && tries < 40000; tries++)
            {
                var h = made[dice.Next(made.Length)]; if (h.Line[0].Z < -.150f && dice.NextSingle() < .5f || i % 5 < 2 && Thick(h.Line[0]) > .95f) continue; float off = .0004f + .0030f * Pow(dice.NextSingle(), 2.2f), lean = (dice.NextSingle() - .5f) * .010f; var line = new Vector3[Points];
                for (int k = 0; k < Points; k++) { float t = k / (Points - 1f); var n = Out(h.Line[k]); var way = h.Line[Math.Min(k + 1, Points - 1)] - h.Line[Math.Max(k - 1, 0)]; line[k] = h.Line[k] + (n * off + Vector3.Cross(n, Vector3.Normalize(way + new Vector3(0, 1e-9f, 0))) * lean) * Sin(PI * Pow(t, .7f)); }
                veils.Add(new(line, dice.NextSingle(), .010f)); i++;
            }
            all = [.. all, .. veils]; turned.AddRange(new Vector3[veils.Count * Points]);
        }
        var pos = new List<Vector3>(); var uv = new List<Vector2>(); int row = 0; foreach (var h in all)
        {
            // How thick the hair is on both sides of a wide lock says how wide it may be there, so that none ends in a straight edge at the temple.
            for (int k = 0; k < Points; k++)
            {
                pos.Add(h.Line[k] + lift); float room = 1; if (fine && row < locks) { var n = Out(h.Line[k]); var side = Vector3.Normalize(Vector3.Cross(n, h.Line[Math.Min(k + 1, Points - 1)] - h.Line[Math.Max(k - 1, 0)] + new Vector3(0, 1e-9f, 0))); foreach (float s in (float[])[-.007f, -.003f, .003f, .007f]) { var q = h.Line[k] + side * s; if (Vector3.Distance(q, tie) > .04f) room = Min(room, Smooth(.55f, .97f, Thick(q))); } } uv.Add(new(h.Tint, fine && row < locks ? room : h.Wide * 1000));
            }
            row++;
        }
        // Each point also knows which way is out of the skull, for the wide locks.
        Vector3[] Outward() { var n = new Vector3[pos.Count]; Parallel.For(0, n.Length, i => { if (turned[i] != default) { n[i] = turned[i]; return; } var p = pos[i] - lift; n[i] = Vector3.Normalize(Out(p) + (p - Head.Mm(0, 0, -85)) * 3); }); return n; }
        return [new Part("hair", new() { At = [.. pos], Normal = Outward(), Uv = [.. uv], Index = [0, 1, 2] }).On(bone)];
    }
    /// <summary>What becomes of the hair behind the cord. Each strand also says which way is out of the bundle.</summary>
    static void Tied(List<Strand> all, List<Vector3> out_, Vector3 tie, Random dice)
    {
        float R(float a, float b) => a + (b - a) * dice.NextSingle();
        if (Who.Is.Hair == Cut.Crown)
        {
            // A roll of hair that lies across the crown, from the front over the top and under again.
            var middle = Knot; var slip = Who.Is.Undone ? Matrix4x4.CreateRotationZ(-.20f) * Matrix4x4.CreateRotationY(.12f) : Matrix4x4.Identity; float slack = Who.Is.Undone ? .0045f : 0; for (int i = 0; i < 1700; i++)
            {
                float u = R(-1, 1), lat = u * 1.45f, deep = .90f + .10f * Sqrt(dice.NextSingle()), from = R(2.0f, 2.35f), to = R(-2.5f, -1.9f), skew = R(-.10f, .10f); var line = new Vector3[Points]; for (int k = 0; k < Points; k++) { float t = k / (Points - 1f), f = Mix(from, to, t), l = lat + skew * Sin(t * 4), waist = 1 - .16f * Exp(-u * u / .02f); var n = new Vector3(Sin(l), Cos(l) * Cos(f), Cos(l) * Sin(f)); line[k] = middle + Vector3.Transform(n * new Vector3(.043f, .024f * waist, .031f * waist) * deep, slip) + slack * new Vector3(0, Noise(new Vector3(u * 3, t * 2, 4)) - .5f, Noise(new Vector3(u * 3, t * 2, 9)) - .5f); out_.Add(Vector3.Normalize(n * new Vector3(.6f, 1.2f, 1))); }
                all.Add(new(line, dice.NextSingle(), .00018f * R(.7f, 1.4f)));
            }
        }
        else if (Who.Is.Hair == Cut.Bun)
        {
            // Wound twice around itself, flat against the head.
            var middle = tie + Head.Mm(0, 2, -15); float size = Who.Is.Name == "suma" ? .021f : .028f;
            for (int i = 0; i < 1500; i++)
            {
                float turn = R(0, Tau), round = R(0, Tau), thick = size * .46f * (.75f + .3f * Sqrt(dice.NextSingle())), long_ = R(2.2f, 4.2f), lean = R(-.25f, .25f); var line = new Vector3[Points]; for (int k = 0; k < Points; k++) { float t = k / (Points - 1f), a = turn + long_ * t, b = round + 1.1f * t + lean * Sin(t * 5); var way = new Vector3(Cos(a), Sin(a), 0); var n = way * Cos(b) + new Vector3(0, 0, -Sin(b)); line[k] = middle + way * size * .54f + n * thick * new Vector3(1, 1, .82f); out_.Add(Vector3.Normalize(n + new Vector3(0, 0, -.2f))); }
                all.Add(new(line, dice.NextSingle(), .00018f * R(.7f, 1.4f)));
            }
        }
        else if (Who.Is.Hair is Cut.Fold or Cut.High)
        {
            // A tail with wax in it, bound twice, that lies forward on the crown. Or one that nobody has bound again since yesterday, and it hangs back.
            bool fold = Who.Is.Hair == Cut.Fold; float up_ = Who.Is.Bony > 0 ? 5 : 0; /* over a rounder skull it lies higher */ Vector4[] way = fold ? [new(tie + Head.Mm(0, 2, -2), .0075f), new(tie + Head.Mm(0, 13, -7), .0070f), new(tie + Head.Mm(0, 25, -3), .0085f), new(tie + Head.Mm(0, 31 + up_ * .6f, 13), .0095f), new(tie + Head.Mm(0, 30 + up_, 34), .0105f), new(tie + Head.Mm(0, 27.5f + up_ * 1.3f, 54), .0095f)] : [new(tie + Head.Mm(0, 2, -2), .008f), new(tie + Head.Mm(0, 14, -14), .009f), new(tie + Head.Mm(3, 12, -34), .013f), new(tie + Head.Mm(6, -14, -50), .016f), new(tie + Head.Mm(7, -48, -52), .015f), new(tie + Head.Mm(5, -86, -46), .010f)];
            var path = Tube.Spline(way, 8); for (int i = 0; i < 1300; i++)
            {
                float a = R(0, Tau), r = Sqrt(dice.NextSingle()), end = fold ? R(.93f, 1) : R(.6f, 1), own = R(0, 9); var line = new Vector3[Points]; for (int k = 0; k < Points; k++) { float t = k / (Points - 1f) * end * (path.Length - 1.001f); int j = (int)t; var q = Vector4.Lerp(path[j], path[j + 1], t - j); var g = Vector3.Normalize((path[j + 1] - path[j]).AsVector3()); var side = Vector3.UnitX; var up = Vector3.Normalize(Vector3.Cross(g, side)); var n = side * Cos(a) * 1.15f + up * Sin(a) * .8f; float rough = fold ? .0006f : .0045f * k / Points; line[k] = q.AsVector3() + n * (r * q.W) + rough * new Vector3(Noise(new Vector3(own, k * .5f, 1)) - .5f, Noise(new Vector3(own, k * .5f, 5)) - .5f, Noise(new Vector3(own, k * .5f, 9)) - .5f); out_.Add(Vector3.Normalize(n + 1e-4f * side)); }
                all.Add(new(line, dice.NextSingle(), .00018f * R(.7f, 1.4f)));
            }
        }
    }
    // A bride who has walked through the woods all night no longer has her knot in the middle.
    static Vector3 Knot => Who.Is.Undone ? Head.Mm(7, 118, -134) : Head.Mm(0, 126, -126);
    /// <summary>A comb of boxwood before the knot, a lacquered pin through it with a bead at each end, and a red cord round its foot.</summary>
    public static Part[] Comb(Vector3 lift, int bone)
    {
        var at = new List<Vector3>(); var normal = new List<Vector3>(); var paint = new List<Vector4>(); var ix = new List<int>(); Vector2[]? uvs = null;
        void Sheet(int a, int b, Func<float, float, Vector3> f, Vector3 color)
        {
            int start = at.Count; const float E = .002f; for (int j = 0; j <= b; j++) for (int i = 0; i <= a; i++) { float u = i / (float)a, v = j / (float)b; var p = f(u, v); float v0 = Math.Clamp(v, .02f, .98f); var n = Vector3.Cross(f(u + E, v0) - f(u - E, v0), f(u, v0 + E) - f(u, v0 - E)); at.Add(p); normal.Add(Vector3.Normalize(n + new Vector3(0, 1e-12f, 0))); paint.Add(new(color, 1)); }
            for (int j = 0; j < b; j++) for (int i = 0; i < a; i++) { int q = start + j * (a + 1) + i; ix.AddRange([q, q + 1, q + a + 2, q, q + a + 2, q + a + 1]); }
        }
        void Rod(Vector3 from, Vector3 to, Func<float, float> thick, Vector3 color) { var way = Vector3.Normalize(to - from); var x = Vector3.Normalize(Vector3.Cross(way, new(.1f, 1, .2f))); var y = Vector3.Cross(way, x); Sheet(12, 24, (u, v) => Vector3.Lerp(from, to, v) + (x * Cos(Tau * u) + y * Sin(Tau * u)) * thick(Math.Clamp(v, 0, 1)), color); }
        if (!Who.Is.Undone) {
        // The comb is a half moon, thick at the back and thin at the teeth, and leans against the roll.
        var foot = Knot + Head.Mm(0, -6, 33); var up = Vector3.Normalize(new Vector3(0, 1, .22f)); var front = Vector3.Normalize(new Vector3(0, -.22f, 1)); const float W = .027f, H = .019f;
        Sheet(48, 10, (u, v) => { float a = PI * (1 - 2 * Abs(u - .5f)), side = u < .5f ? 1 : -1, r = Sin(PI * v * .5f); float c = Cos(a) * r, h = Sin(a) * r; return foot + Vector3.UnitX * (W * c * (u < .5f ? 1 : 1)) + up * (H * h) + front * (side * .0024f * Sqrt(Max(0, 1 - r * r * .92f))); }, new(.200f, .085f, .026f));
        Rod(Knot + Head.Mm(-74, 5, 4), Knot + Head.Mm(74, -3, 4), v => .0019f, new(.055f, .012f, .010f));
        foreach (float s in (float[])[-1, 1]) { var c = Knot + Head.Mm(s * 74, 1 - s * 4, 4); Rod(c - new Vector3(.0053f, 0, 0), c + new Vector3(.0053f, 0, 0), v => .0054f * Sqrt(Max(0, 1 - (2 * v - 1) * (2 * v - 1))), new(.21f, .020f, .014f)); }
        }
        Sheet(40, 8, (u, v) => Knot + Head.Mm(0, -20, 2) + new Vector3(Cos(Tau * u), 0, -Sin(Tau * u)) * new Vector3(.027f, 1, .023f) * (1 + .16f * Cos(Tau * v)) + new Vector3(0, -.0045f * Sin(Tau * v), 0), new(.33f, .040f, .024f));
        return Who.Is.Name != "otama" ? [Reducer.Thin(Made("comb", bone), 700)] : [Reducer.Thin(Made("comb", bone), 700), Reducer.Thin(Cloth(), 3200)];
        // The persimmon cloth that she winds high round her neck, twice, with the end tucked in at the side. She says that she feels the cold there.
        Part Cloth()
        {
            at.Clear(); normal.Clear(); paint.Clear(); ix.Clear(); var flat = new List<Vector2>(); float mid = Head.Axis(-.13f);
            void Lay(int a, int b, float wide, float tall, Vector2 from) { for (int j = 0; j <= b; j++) for (int i = 0; i <= a; i++) flat.Add(from + new Vector2(i / (float)a * wide, j / (float)b * tall)); }
            // Three turns that lie over each other askew, each pulled into folds towards the knot.
            const float At = .62f; Vector3 Turn(float u, float v)
            {
                float a = Tau * u, pull = Exp(-Pow(Abs(MathF.IEEERemainder(a - At, Tau)) / 1.1f, 2)), front = Max(0, Cos(a)), y = Mix(-114 - 9 * front, -178, v) + 7 * Sin(a + .6f) * (1 - v) - 6 * Cos(a) * v; y = Mix(y, -152, .42f * pull);
                float fold = v * 3.1f + .42f * Sin(a + .7f) + .20f * Sin(a * 2 + 2) + .6f * (Cloud(new Vector3(Sin(a) * 1.6f, v * 1.5f, Cos(a) * 1.6f) + new Vector3(4), 2) - .5f), into = fold - Floor(fold), roll = Smooth(0, .16f, into) * (1 - .55f * into), pleat = Cloud(new Vector3(Sin(a) * 1.3f, v * 15 + 1.6f * Sin(a + 1), Cos(a) * 1.3f), 2) - .5f, full = Pow(Max(0, 1 - Pow(Abs(2 * v - 1), 5)), .5f), r = 43 + 11 * full + 10 * v * full + (11 * roll - 5 + (9 + 7 * pull) * pleat) * full;
                return Head.Mm(Sin(a) * r * 1.04f, y, mid * 1000 + 2 + Cos(a) * r);
            }
            Sheet(144, 72, Turn, new(1, 0, 0)); Lay(144, 72, .36f, .11f, default); for (int i = 0; i < at.Count; i++)
            {
                var p = at[i]; float r = new Vector2(p.X, p.Z - mid).Length() * 1000, v = i / 145 / 72f, front = Clamp01((p.Z - mid) * 20); paint[i] = new(Math.Clamp((.22f + .78f * Smooth(50, 67, r)) * (1 - .55f * front * Smooth(.42f, .02f, v)), .12f, 1), 0, 0, 1); // the jaw throws its shade on the upper turn
            }
            // The knot at the side, and the two ends that hang from it.
            var knot = Head.Mm(Sin(At) * 74, -154, mid * 1000 + 2 + Cos(At) * 74); var out_ = new Vector3(Sin(At), 0, Cos(At)); var along = new Vector3(Cos(At), 0, -Sin(At)); int before = at.Count;
            Sheet(28, 20, (u, v) => { float a = Tau * u, b = PI * Math.Clamp(v, .001f, .999f); var d = new Vector3(Sin(b) * Cos(a), Cos(b), Sin(b) * Sin(a)); float r = 1 + .13f * Sin(d.Y * 9 + d.X * 5) * Sin(b); return knot + (along * (d.X * .0135f) + Vector3.UnitY * (d.Y * .0165f) + out_ * (d.Z * .0120f)) * r; }, new(.95f, 0, 0)); Lay(28, 20, .06f, .05f, new(.4f, 0));
            foreach (var (s, long_) in ((float, float)[])[(-1, .082f), (1, .064f)]) { Sheet(20, 26, (u, v) => { float x = u * 2 - 1, w = .006f + .017f * Pow(v, .6f), wave = Sin(x * 5.2f + s + v * 2) * .0042f * Smooth(0, .4f, v); return knot + along * (s * (.006f + .017f * v) + x * w) + new Vector3(0, -.008f - long_ * v - .006f * v * x * s, 0) + out_ * (.004f + wave + .016f * v - .006f * v * v); }, new(.9f, 0, 0)); Lay(20, 26, .05f, .09f, new(.5f + .1f * s, 0)); }
            for (int i = before; i < at.Count; i++) if (paint[i].X < .92f) paint[i] = paint[i] with { X = Mix(.35f, .95f, Smooth(-.006f, -.03f, at[i].Y - knot.Y)) }; // under the knot it is dark
            uvs = [.. flat]; return Made("scarf", bone);
        }
        Part Made(string name, int bone) {
        var part = new Part(name, new() { At = [.. at.Select(p => p + lift)], Normal = [.. normal], Uv = uvs ?? new Vector2[at.Count], Index = [.. ix] }).On(bone); for (int i = 0; i < at.Count; i++) part.Paint[i] = paint[i]; return part; }
    }
    public const int Locks = 430, Singles = 420, AtBrow = 620, Veils = 3400;
    /// <summary>Lines in such an order that each is as far as possible from all before it, judged by the root and the middle.</summary>
    public static List<int> Spread(Vector3[][] lines, int count, Func<int, float>? weight = null)
    {
        var to = new List<int>(); var off = new float[lines.Length]; Array.Fill(off, 1e9f); int next = 0;
        for (int g = 0; g < Math.Min(count, lines.Length); g++) { to.Add(next); var a = lines[next]; float most = -1; int far = 0; for (int i = 0; i < lines.Length; i++) { var l = lines[i]; off[i] = Min(off[i], (weight?.Invoke(i) ?? 1) * (Vector3.DistanceSquared(l[0], a[0]) + Vector3.DistanceSquared(l[5], a[5]) + .5f * Vector3.DistanceSquared(l[8], a[8]))); if (off[i] > most) (most, far) = (off[i], i); } next = far; }
        return to;
    }
    static Vector3[] Even(List<Vector3> line)
    {
        var way = new float[line.Count]; for (int i = 1; i < way.Length; i++) way[i] = way[i - 1] + Vector3.Distance(line[i], line[i - 1]); var to = new Vector3[Points]; int at = 0;
        for (int k = 0; k < Points; k++) { float w = way[^1] * Pow(k / (Points - 1f), 1.5f); while (at + 2 < way.Length && way[at + 1] < w) at++; to[k] = Vector3.Lerp(line[at], line[at + 1], Clamp01((w - way[at]) / Max(way[at + 1] - way[at], 1e-6f))); } return to;
    }
    // Hair that has not been washed for days lies in locks: each strand leans to the first of its neighbourhood.
    static void Lock(List<Strand> all, float size, float pull)
    {
        var lead = new Dictionary<(int, int, int), Vector3[]>(); foreach (var h in all)
        {
            var c = h.Line[0] / size; var key = ((int)Floor(c.X), (int)Floor(c.Y), (int)Floor(c.Z)); if (!lead.TryGetValue(key, out var first)) { lead[key] = [.. h.Line]; continue; } if (h.Tint > .9f) continue;
            for (int k = 1; k < Points; k++) { float t = k / (Points - 1f); h.Line[k] = Vector3.Lerp(h.Line[k], first[k] + (h.Line[0] - first[0]) * (1 - .8f * t), pull * Sin(PI * Min(1, t * 1.3f) * .5f)); }
        }
    }

    /// <summary>Brows and lashes: few hairs that move with the skin they grow on. They go into the model as rows of four points, and the game makes them round.</summary>
    public static Part Bristles(Clay clay, Vector3 lift, int bone)
    {
        var dice = new Random(11); float R(float a, float b) => a + (b - a) * dice.NextSingle(); var d = Oven.Quick(clay); var pos = new List<Vector3>(); var uv = new List<Vector2>(); var root = new List<Vector3>(); var lash = new List<bool>();
        void Tube(Vector3[] line, float wide, Vector3 at, bool isLash, float tint)
        {
            foreach (var p in line) { pos.Add(p); uv.Add(new(tint, wide * 1000)); root.Add(at); lash.Add(isLash); }
        }
        Head.Both(s =>
        {
            // Her brows have become thin, and the outer third is nearly gone.
            for (int i = 0; i < Who.Is.Brows * .42f; i++)
            {
                float t = MathF.Pow(dice.NextSingle(), 1.25f), x = Mix(14.5f, 47, t), y = Head.Arch + Head.Bow(t), tall = Mix(3.6f, 1.4f, t); if (dice.NextSingle() < .55f * t * Clamp01(Who.Is.Folds + .15f)) continue; float off = R(-1, 1); var p = Head.Front(clay, s * x, y + off * tall); var n = Vector3.Normalize(new(s * .3f * t, .1f, 1));
                var way = Vector3.Normalize(new Vector3(s * (.35f + .9f * t), .85f - 1.15f * t - .35f * off, Who.Is.Bony > 0 ? .02f : .22f) + new Vector3(R(-.25f, .25f), R(-.25f, .25f), 0)); float l = R(.0070f, .0110f) * (1 - .3f * t); var line = new Vector3[4]; for (int k = 0; k < 4; k++) { float u = k / 3f; var q = p + way * (l * u) + new Vector3(s * .25f, -.3f, 0) * (l * u * u * .6f); float e = d(q); line[k] = k == 0 ? p - n * .0004f : q + n * (Max(.0003f + .0006f * u, e) - e); } Tube(line, R(.00026f, .00036f) * MathF.Sqrt(Who.Is.BrowThick), p, false, dice.NextSingle());
            }
            foreach (bool upper in (bool[])[true, false]) for (int i = 0; i < (upper ? 84 : 34); i++)
            {
                float x = R(-10.5f, 12.4f), y = upper ? Head.Upper(x) : Head.Lower(x); var e = Head.Eye with { X = Head.Eye.X * s }; float r = Head.Ball + .75f; var q = new Vector3(s * x, y + (upper ? .1f : -.1f), 0); q.Z = Sqrt(Max(4, r * r - x * x - y * y)); var p = (e + q) / 1000; float l = (upper ? R(.0042f, .0062f) : R(.0022f, .0034f)) * (.7f + .3f * Smooth(-10, 6, x)); var forward = Vector3.Normalize(q with { Y = 0 });
                var line = new Vector3[4]; for (int k = 0; k < 4; k++) { float u = k / 3f; line[k] = p + (forward * (u - .15f * u * u) + new Vector3(s * (x * .035f + R(-.03f, .03f)), upper ? -.55f + .55f * u : -.35f * u, 0) * u) * l; } Tube(line, upper ? .00013f : .00008f, p, true, dice.NextSingle());
            }
        });
        var part = new Part("bristles", new() { At = [.. pos.Select(p => p + lift)], Normal = [.. pos.Select(_ => Vector3.UnitZ)], Uv = [.. uv], Index = [0, 1, 2] }).On(bone);
        foreach (var (name, by) in Moves.All()) { bool lid = name.StartsWith("eye"); float side = name.EndsWith("Left") ? 1 : -1; var way = new Vector3[pos.Count]; float most = 0; for (int i = 0; i < way.Length; i++) { way[i] = (lash[i] && lid ? Moves.Lash(name, root[i] * 1000, pos[i] * 1000, side) : by(root[i] * 1000)) / 1000; if (way[i].LengthSquared() < 1e-10f) way[i] = default; most = Max(most, way[i].LengthSquared()); } if (most > 1e-7f) part.Shapes.Add((name, way)); }
        return part;
    }
}
