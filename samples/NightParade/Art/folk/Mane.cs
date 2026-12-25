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
        float a = Abs(Atan2(p.X, p.Z - Head.Axis(p.Y))) * 180 / PI, over = p.Y * 1000 - Edge(a); float ragged = 9 * (Noise(p * 190) - .5f) + 5 * (Noise(p * 520) - .5f); return Smooth(-3, 11, over + ragged) * (Abs(p.X) < .083f ? 1 : 0);
    }
    readonly record struct Strand(Vector3[] Line, float Tint, float Wide);

    public static Part Grow(Clay clay, Vector3 lift, int bone)
    {
        var d = Oven.Quick(clay); var dice = new Random(5); var all = new List<Strand>(); var tie = Head.Mm(0, -66, -157);
        Vector3 Out(Vector3 p) { const float E = .0012f; return Vector3.Normalize(new(d(p + new Vector3(E, 0, 0)) - d(p - new Vector3(E, 0, 0)), d(p + new Vector3(0, E, 0)) - d(p - new Vector3(0, E, 0)), d(p + new Vector3(0, 0, E)) - d(p - new Vector3(0, 0, E)) + 1e-9f)); }
        var seeds = new List<(Vector3 Root, float A, float B, float C, float D)>(); for (int tries = 0; seeds.Count < 11000 && tries < 600000; tries++)
        {
            // Evenly over the skull: a direction out of its middle, and thinned by how thick hair is there.
            float z = dice.NextSingle() * 2 - 1, a = dice.NextSingle() * Tau, r = Sqrt(1 - z * z); var way = new Vector3(r * Cos(a), z, r * Sin(a)); var from = Head.Mm(0, 20, -80); var p = from + way * .13f; for (int i = 0; i < 60; i++) { float e = d(p); if (e < 2e-5f) break; p -= way * Math.Clamp(e * .8f, 2e-5f, .01f); }
            float thick = Thick(p); if (dice.NextSingle() < thick * (.30f + .70f * Max(Smooth(.030f, .004f, Abs(p.X)) * Smooth(-.09f, -.05f, p.Z), 1 - thick + Smooth(.9f, .2f, thick)))) seeds.Add((p, dice.NextSingle(), dice.NextSingle(), dice.NextSingle(), dice.NextSingle()));
        }
        var made = new Strand[seeds.Count]; Parallel.For(0, seeds.Count, i =>
        {
            var (p, a, b, c, e) = seeds[i]; float s = p.X >= .0015f * Sin(p.Z * 90) ? 1 : -1; bool loose = a < .022f && Abs(p.X) > .048f && p.Z > -.085f && p.Y < .066f, stray = a > .965f; float layer = .0008f + .0052f * b * b + .0020f * Smooth(.02f, .09f, p.Y); var line = new List<Vector3> { p - Out(p) * .0006f }; var at = p; var go = Vector3.Zero;
            float left = loose ? .03f + .045f * c : 9; float gone = 0; var wave = new Vector3(a * 40, b * 40, c * 40);
            for (int k = 0; k < 90; k++)
            {
                var n = Out(at); Vector3 to; if (loose) to = at + new Vector3(s * .10f, -1, .12f); else
                {
                    // From the parting it falls to the side, over the ear, and then back to the cord.
                    float ahead = Smooth(-.112f, -.060f, at.Z); var over = new Vector3(s * .074f, Math.Clamp(at.Y - .035f, .016f, .06f), -.108f); to = Vector3.Lerp(tie, over, ahead * Smooth(-.02f, .02f, at.Y + .025f));
                }
                var want = Vector3.Normalize(to - at); want += .22f * (new Vector3(Noise(at * 60 + wave * .02f), Noise(at * 60 + new Vector3(7)), Noise(at * 60 + new Vector3(13))) - new Vector3(.5f)) + (stray ? .3f : .10f) * (new Vector3(Noise(at * 150 + wave), Noise(at * 150 + wave + new Vector3(5)), Noise(at * 150 + wave + new Vector3(9))) - new Vector3(.5f));
                float height = d(at); if (!loose || height < .004f) want -= n * Vector3.Dot(want, n); want = Vector3.Normalize(want); go = go == default ? want : Vector3.Normalize(go * .55f + want * .45f); const float Step = .006f; at += go * Step; gone += Step;
                float hold = layer * Smooth(0, .012f, gone) + (stray ? .0012f * Sin(Min(1, gone / .12f) * PI) : 0); height = d(at); if (!loose || height < .0015f) at += Out(at) * (Max(hold, .0010f) - height) * (loose ? 1 : .8f); line.Add(at);
                if (loose && gone > left || Vector3.Distance(at, tie) < .020f) break;
            }
            if (!loose) { var last = line[^1]; var spread = (last - tie) * .30f; line.Add(tie + spread * 1.2f + new Vector3(0, -.004f, -.002f)); line.Add(tie + spread + new Vector3(0, -.014f, -.001f)); }
            made[i] = new(Even(line), e, .00017f * (.7f + .7f * c));
        });
        all.AddRange(made); Lock(all, .0085f, .55f); Lock(all, .0035f, .5f); Console.WriteLine($"  {all.Count} hairs");
        var pos = new List<Vector3>(); var uv = new List<Vector2>(); var ix = new List<int>(); foreach (var h in all) for (int k = 0; k < Points; k++) { if (k + 2 < Points) ix.AddRange([pos.Count, pos.Count + 1, pos.Count + 2]); pos.Add(h.Line[k] + lift); uv.Add(new(h.Tint, h.Wide * 1000)); }
        // Each point also knows which way is out of the skull, for the wide locks.
        Vector3[] Outward() { var n = new Vector3[pos.Count]; Parallel.For(0, n.Length, i => { var p = pos[i] - lift; n[i] = Vector3.Normalize(Out(p) + (p - Head.Mm(0, 0, -85)) * 3); }); return n; }
        return new Part("hair", new() { At = [.. pos], Normal = Outward(), Uv = [.. uv], Index = [.. ix] }).On(bone);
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

    /// <summary>Brows and lashes: few hairs that move with the skin they grow on.</summary>
    public static Part Bristles(Clay clay, Vector3 lift, int bone)
    {
        var dice = new Random(11); float R(float a, float b) => a + (b - a) * dice.NextSingle(); var d = Oven.Quick(clay); var pos = new List<Vector3>(); var normal = new List<Vector3>(); var uv = new List<Vector2>(); var ix = new List<int>(); var root = new List<Vector3>(); var lash = new List<bool>();
        void Tube(Vector3[] line, float wide, Vector3 at, bool isLash, float tint)
        {
            int start = pos.Count; var side = Vector3.Zero; for (int k = 0; k < line.Length; k++) { float t = k / (line.Length - 1f); var way = Vector3.Normalize(line[Math.Min(k + 1, line.Length - 1)] - line[Math.Max(k - 1, 0)]); side -= way * Vector3.Dot(side, way); if (side.LengthSquared() < 1e-6f) side = Vector3.Cross(way, Abs(way.Y) < .9f ? Vector3.UnitY : Vector3.UnitX); side = Vector3.Normalize(side); var up = Vector3.Cross(way, side); for (int j = 0; j < 3; j++) { var n = side * Cos(Tau * j / 3) + up * Sin(Tau * j / 3); pos.Add(line[k] + n * (wide * .5f * (1 - .8f * t * t))); normal.Add(n); uv.Add(new(tint, t)); root.Add(at); lash.Add(isLash); } }
            for (int k = 0; k + 1 < line.Length; k++) for (int j = 0; j < 3; j++) { int a = start + k * 3 + j, b = start + k * 3 + (j + 1) % 3; ix.AddRange([a, b, b + 3, a, b + 3, a + 3]); }
        }
        Head.Both(s =>
        {
            // Her brows have become thin, and the outer third is nearly gone.
            for (int i = 0; i < 420; i++)
            {
                float t = MathF.Pow(dice.NextSingle(), 1.25f), x = Mix(14.5f, 47, t), y = 15.5f + 5.2f * Sin(t * 2.25f) - 2.5f * t, tall = Mix(3.6f, 1.4f, t); if (dice.NextSingle() < .55f * t) continue; float off = R(-1, 1); var p = Head.Front(clay, s * x, y + off * tall); var n = Vector3.Normalize(new(s * .3f * t, .1f, 1));
                var way = Vector3.Normalize(new Vector3(s * (.35f + .9f * t), .85f - 1.15f * t - .35f * off, .22f) + new Vector3(R(-.25f, .25f), R(-.25f, .25f), 0)); float l = R(.0055f, .0085f) * (1 - .3f * t); var line = new Vector3[4]; for (int k = 0; k < 4; k++) { float u = k / 3f; var q = p + way * (l * u) + new Vector3(s * .25f, -.3f, 0) * (l * u * u * .6f); float e = d(q); line[k] = k == 0 ? p - n * .0004f : q + n * (Max(.0003f + .0006f * u, e) - e); } Tube(line, R(.00008f, .00013f), p, false, dice.NextSingle());
            }
            foreach (bool upper in (bool[])[true, false]) for (int i = 0; i < (upper ? 62 : 34); i++)
            {
                float x = R(-10.5f, 12.4f), y = upper ? Head.Upper(x) : Head.Lower(x); var e = Head.Eye with { X = Head.Eye.X * s }; float r = Head.Ball + .75f; var q = new Vector3(s * x, y + (upper ? .1f : -.1f), 0); q.Z = Sqrt(Max(4, r * r - x * x - y * y)); var p = (e + q) / 1000; float l = (upper ? R(.0042f, .0062f) : R(.0022f, .0034f)) * (.7f + .3f * Smooth(-10, 6, x)); var forward = Vector3.Normalize(q with { Y = 0 });
                var line = new Vector3[4]; for (int k = 0; k < 4; k++) { float u = k / 3f; line[k] = p + (forward * (u - .15f * u * u) + new Vector3(s * (x * .035f + R(-.03f, .03f)), upper ? -.55f + .55f * u : -.35f * u, 0) * u) * l; } Tube(line, .00008f, p, true, dice.NextSingle());
            }
        });
        var part = new Part("bristles", new() { At = [.. pos.Select(p => p + lift)], Normal = [.. normal], Uv = [.. uv], Index = [.. ix] }).On(bone); for (int i = 0; i < pos.Count; i++) part.Paint[i] = new(lash[i] ? 1 : 0, 0, 0, 1);
        foreach (var (name, by) in Moves.All()) { bool lid = name.StartsWith("eye"); float side = name.EndsWith("Left") ? 1 : -1; var way = new Vector3[pos.Count]; float most = 0; for (int i = 0; i < way.Length; i++) { way[i] = (lash[i] && lid ? Moves.Lash(name, root[i] * 1000, pos[i] * 1000, side) : by(root[i] * 1000)) / 1000; if (way[i].LengthSquared() < 1e-10f) way[i] = default; most = Max(most, way[i].LengthSquared()); } if (most > 1e-7f) part.Shapes.Add((name, way)); }
        return part;
    }
}
