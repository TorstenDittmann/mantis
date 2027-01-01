using System.Numerics;
using static Forms;
using static System.MathF;

/// <summary>
/// The painted people. A clear type for each: what makes one face another is taken a good step further, edges are planes, hair is a few large locks,
/// and brows, lids and lips are shapes that somebody has painted. Whoever has a line in Types is made this way.
/// </summary>
static class Bold
{
    /// <summary>Bone moves that come on top of those in Who, in millimetres, and how high a brow is painted, how far it slopes to the nose, how much stands in the locks, and how many there are.</summary>
    public sealed record Type((Vector3 At, float Round, Vector3 Move)[] Bone, float Brow, float Falls, float Full, int Locks, Func<Who, Who> With);
    public static readonly Dictionary<string, Type> Types = new()
    {
        // The broad smith: a jaw as wide as the brow, a brow like a roof, a nose that was broken.
        ["genzo"] = new([(new(48, -82, -50), 30, new(9, -3, 2)), (new(32, -98, -20), 24, new(8, -5, 6)), (new(0, -104, 4), 24, new(0, -6, 7)), (new(26, 24, 4), 16, new(0, -2, 5)), (new(50, 24, -14), 16, new(4, -1, 4)), (new(54, -20, -24), 16, new(5, 0, 4)), (new(0, -8, 4), 12, new(0, 0, 3)), (new(66, 45, -70), 34, new(-5, 0, 0))],
            5.2f, 3.4f, .005f, 20, w => w with { NoseWide = 1.36f, Tip = 1.36f, Bridge = 5, Neck = 1.62f, Open = .74f, MouthWide = 1.18f, Corner = -3.4f, Bony = 1.5f, Folds = .9f, Ears = 1.22f, Beard = 1 }),
        // The small widow: wide cheekbones over hollow cheeks, a pointed chin, lids that have come down.
        ["oyuki"] = new([(new(55, -22, -26), 20, new(3, 0, 3)), (new(45, -52, -18), 18, new(-2, 0, -2)), (new(48, -82, -50), 26, new(-5, 2, 0)), (new(32, -98, -20), 22, new(-4, 1, 0)), (new(0, -104, 4), 16, new(0, -2, 5)), (new(0, 55, 0), 30, new(0, 3, 3))],
            2.1f, -4.6f, .007f, 22, w => w with { Neck = .86f, Bony = .9f, Hollow = .45f, Folds = .6f, Hood = 1.15f, Open = .92f, Under = .9f, UpperLip = .80f, LowerLip = .90f, Corner = -.8f, NoseWide = .92f, Bridge = 1.6f, MouthWide = .94f, Cords = .9f }),
        // The young bride: an oval with a small chin, a high brow, and all her hair above it.
        ["chiyo"] = new([(new(0, -104, 4), 20, new(0, 3, 2)), (new(30, -98, -22), 32, new(-5, 3, 0)), (new(46, -60, -26), 34, new(1, 1, 3)), (new(0, 50, 2), 30, new(0, 3, 4))],
            2.3f, -1.6f, .010f, 24, w => w with { Neck = .82f, Bony = .7f, Hollow = -.4f, Folds = 0, Open = 1.22f, Under = 1.05f, Hood = .7f, Slant = 1.3f, NoseWide = .82f, Tip = .86f, UpperLip = 1.05f, LowerLip = 1.12f, MouthWide = .80f, Corner = .6f }),
        // The cooper: a ball on a barrel. Cheeks, chin and a second chin, and small things in the middle of it.
        ["gonta"] = new([(new(50, -70, -36), 48, new(9, -2, 5)), (new(0, -108, -34), 40, new(0, -6, 5)), (new(40, -34, -6), 18, new(3, 1, 6)), (new(0, 95, -85), 60, new(0, -5, 0)), (new(0, -38, 14), 14, new(0, 2, 2))],
            4.4f, -1.2f, .005f, 18, w => w with { Bone = [(new(0, 100, -85), 72, new(0, 3, 0)), (new(0, -38, 14), 15, new(0, 3.5f, 1.2f)), (new(26, 24, 4), 13, new(0, -1, 3.4f)), (new(0, -12, 3), 12, new(0, 0, -1.5f))], NoseWide = 1.5f, Tip = 1.75f, Bridge = -3, Neck = 1.75f, Open = .72f, Hood = 1.2f, MouthWide = 1.12f, Corner = 2.2f, Bony = .85f, Hollow = -.7f, Folds = .8f, Beard = .7f })
    };
    /// <summary>How old somebody is. Some have a number of their own that says it with a hundred on top.</summary>
    static int Age(Who w) => w.Name switch { "oyuki" => 58, "aged" => 95, "yuki" => 30, _ => w.Seed % 100 };
    public static Who Made(Who w) => (Types.TryGetValue(w.Name, out var t) ? t.With(w) with { Bone = [.. w.Bone, .. t.Bone] } : Further(w)) with { Painted = true, Lines = 0, Spots = 0, Rough = 0, Uneven = .7f, Loose = 0, Hairs = 1500 };
    static Type Now => Types.TryGetValue(Who.Is.Name, out var t) ? t : _now is { } n && n.Who == Who.Is.Name ? n.Type : (_now = (Who.Is.Name, Read(Who.Is))).Value.Type;
    static (string Who, Type Type)? _now;

    /// <summary>For everybody without a line in Types: what was measured for them once, taken a step further away from the first face.</summary>
    static Who Further(Who w)
    {
        int age = Age(w); bool child = age < 15, man = w.Beard > 0; static float Far(float v, float by, float lo, float hi) => Math.Clamp(1 + (v - 1) * by, lo, hi);
        // A child stays soft, and grows no larger eyes.
        float by = child ? 1.15f : 1.55f; return w with
        {
            Bone = [.. w.Bone, .. w.Bone.Select(b => (b.At, b.Round, b.Move * Min(child ? .12f : man ? .55f : .36f, Max(0, 9.5f / Max(.1f, b.Move.Length()) - 1))))], NoseWide = Far(w.NoseWide, by, .74f, 1.6f), Tip = Far(w.Tip, by, .72f, 1.8f), Bridge = w.Bridge * by, Lift = w.Lift * 1.3f,
            Open = Far(w.Open, child ? 1 : 1.1f, .66f, 1.35f), Hood = Far(w.Hood, 1.15f, .6f, 1.5f), Slant = w.Slant * 1.4f, MouthWide = Far(w.MouthWide, by, .78f, 1.32f), Corner = Math.Clamp(w.Corner * 1.4f, -3.4f, 3.2f), UpperLip = Far(w.UpperLip, 1.1f, .62f, 1.25f), LowerLip = Far(w.LowerLip, 1.1f, .70f, 1.3f),
            Folds = Min(1.05f, w.Folds * (man || age > 60 ? .95f : .6f)), Hollow = Math.Clamp(w.Hollow * (man || age > 60 ? 1.15f : .7f), -.7f, 1.25f), Bony = Min(w.Bony * (man ? 1.15f : .8f), 1.4f), Neck = child ? w.Neck : man ? Far(w.Neck, 1.4f, 1.05f, 1.75f) * 1.05f : Far(w.Neck, 1.2f, .82f, 1.2f), Ears = Far(w.Ears, 1.4f, .85f, 1.3f), Cords = Min(w.Cords, 1), Loose = 0
        };
    }
    static Type Read(Who w)
    {
        int age = Age(w); bool child = age < 15, man = w.Beard > 0; return new([], child ? 1.7f : Math.Clamp(1.3f + 2.2f * w.BrowThick * (man ? 1 : .8f), 1.7f, 6.4f), child ? -1 : Math.Clamp(-1.1f * w.Corner - (man ? 0 : 1.4f), -4.2f, 3.4f), w.Hair is Cut.Short ? .004f : .006f, w.Hair is Cut.Short ? 30 : man ? 19 : 22, x => x);
    }

    // ---------------------------------------------------------------- hair

    /// <summary>How far hair stands off the skull at a place, beside the locks.</summary>
    static float Stands(Vector3 p) => Now.Full + (Who.Is.Hair == Cut.Crown ? .016f * Smooth(.035f, .080f, p.Y) * Smooth(-.17f, -.09f, p.Z) + .010f * Smooth(.050f, .070f, Abs(p.X)) * Smooth(-.030f, .01f, p.Y) + .006f * Smooth(-.14f, -.17f, p.Z) : Who.Is.Hair == Cut.Fold ? .002f * Smooth(.05f, .07f, Abs(p.X)) : .004f * Smooth(-.02f, .06f, p.Y));

    /// <summary>A lock: thin at the root, full in the middle, gathered at the end, and flat on the head.</summary>
    sealed class Lock : Shape
    {
        readonly Vector3[] _p, _up; readonly float _wide, _high; readonly bool _tail; public readonly float[] Way;
        public Lock(Vector3[] line, Vector3[] up, float wide, float high, bool tail = false)
        {
            (_p, _up, _wide, _high, _tail) = (line, up, wide, high, tail); Way = new float[line.Length]; for (int i = 1; i < line.Length; i++) Way[i] = Way[i - 1] + Vector3.Distance(line[i], line[i - 1]);
            var lo = line.Aggregate(Vector3.Min); var hi = line.Aggregate(Vector3.Max); Center = (lo + hi) / 2; Radius = Vector3.Distance(lo, hi) / 2 + Max(wide, high) * 1.2f;
        }
        float Full(float t) => _tail ? Mix(.75f, 1, Smooth(0, .3f, t)) * Mix(1, .22f, Pow(Clamp01((t - .35f) / .65f), 1.6f)) : Mix(.42f, 1, Smooth(0, .34f, t)) * Mix(1, .55f, Smooth(.6f, 1, t));
        /// <summary>Where a place lies in the lock: across from -1 to 1, along in metres, and how far outside it is.</summary>
        public (float Across, float Along, float Off) Lies(Vector3 q)
        {
            float best = 1e9f; int at = 0; float t = 0; for (int i = 0; i + 1 < _p.Length; i++) { var ab = _p[i + 1] - _p[i]; float k = Clamp01(Vector3.Dot(q - _p[i], ab) / Max(ab.LengthSquared(), 1e-12f)), d = Vector3.DistanceSquared(q, _p[i] + ab * k); if (d < best) (best, at, t) = (d, i, k); }
            var way = Vector3.Normalize(_p[at + 1] - _p[at]); var up = Vector3.Lerp(_up[at], _up[at + 1], t); up = Vector3.Normalize(up - way * Vector3.Dot(up, way)); var side = Vector3.Cross(up, way); var o = q - Vector3.Lerp(_p[at], _p[at + 1], t); float along = Mix(Way[at], Way[at + 1], t), full = Full(along / Way[^1]);
            float a = Vector3.Dot(o, side) / (_wide * full), h = Vector3.Dot(o, up) / (_high * Sqrt(full)), l = Vector3.Dot(o, way) / (_high * Sqrt(full)), r = Sqrt(a * a + h * h + l * l); return (a, along, (r - 1) * Min(_high * Sqrt(full), _wide * full) * (r > 1 ? 1 + .6f * Clamp01(Abs(a) / r) * (_wide / _high - 1) * .5f : 1));
        }
        public override float At(Vector3 p) => Lies(p).Off;
    }

    /// <summary>The hair of one head as solid locks over a smooth cap, in three sizes for near, across a room and far.</summary>
    /// <param name="lines">Hairs that were combed from the root to where they are tied.</param>
    public static Part[] Helm(Func<Vector3, float> d, IReadOnlyList<Vector3[]> lines, Vector3 tie, Vector3 lift, int bone)
    {
        Vector3 Out(Vector3 p) { const float E = .0015f; return Vector3.Normalize(new(d(p + new Vector3(E, 0, 0)) - d(p - new Vector3(E, 0, 0)), d(p + new Vector3(0, E, 0)) - d(p - new Vector3(0, E, 0)), d(p + new Vector3(0, 0, E)) - d(p - new Vector3(0, 0, E)) + 1e-9f)); }
        var clay = new Clay(); // The skull is known well only near its skin, so the cap is that skin moved outward, not a distance far from it.
        var core = Head.Mm(0, 15, -80); clay.Add(new Free(core, .150f, p => { float t = Mane.Calm(p); var way = p - core; float l = way.Length(); return l < .02f ? -.02f : d(p - way / l * Mix(-.007f, Stands(p), t)) * .8f; }), 0);
        // The longest hairs of each neighbourhood lead a lock, some of them wide and some narrow.
        static float Long(Vector3[] l) { float way = 0; for (int k = 1; k < l.Length; k++) way += Vector3.Distance(l[k], l[k - 1]); return way; }
        var dice = new Random(Who.Is.Seed); bool brief = Who.Is.Hair is Cut.Short || Who.Is.Fringe; var long_ = lines.Where(l => Long(l) > (brief ? .026f : .055f)).ToArray(); var locks = new List<Lock>(); if (long_.Length > 0 && Who.Is.Hair != Cut.Bare) foreach (int i in Mane.Spread(long_, Now.Locks))
        {
            var line = Tube.Spline([.. long_[i].Select(q => new Vector4(q, 0))], 2).Select(q => q.AsVector3()).ToArray(); var up = new Vector3[line.Length]; int k0 = locks.Count; float size = (k0 % 5) switch { 0 => 1.35f, 1 or 3 => 1, _ => .66f }, wide = .0135f * size, high = .0062f * (.7f + .3f * size), lifts = .0015f + .0035f * dice.NextSingle();
            for (int k = 0; k < line.Length; k++) { float near = Smooth(.030f, .012f, Vector3.Distance(line[k], tie)); var ray = Vector3.Normalize(line[k] - core); float lo = .03f, hi = .16f; for (int step = 0; step < 18; step++) { float half = (lo + hi) / 2; if (d(core + ray * half) < 0) lo = half; else hi = half; } var foot = core + ray * lo; up[k] = Out(foot); line[k] = Vector3.Lerp(foot + ray * (Stands(line[k]) * Mix(.35f, 1, Smooth(0, 6, k)) + lifts * Sin(PI * k / (line.Length - 1f))), line[k], near); }
            // Neighbouring places agree about which way is up, or the lock would tear where it bends.
            for (int round = 0; round < 6; round++) { var was = (Vector3[])up.Clone(); for (int k = 0; k < up.Length; k++) up[k] = Vector3.Normalize(was[Math.Max(0, k - 1)] + was[k] + was[Math.Min(up.Length - 1, k + 1)] + new Vector3(0, 1e-6f, 0)); }
            // The same way in even steps, without the small loops that hairs make where they are tied, or the lock would tear there too.
            (line, up) = Even(line, up, tie); if (line.Length < 4) continue; var one = new Lock(line, up, wide, high, Who.Is.Hair == Cut.Short); locks.Add(one); clay.Add(one, .0012f);
        }
        static (Vector3[], Vector3[]) Even(Vector3[] line, Vector3[] up, Vector3 tie)
        {
            int last = Array.FindIndex(line, q => Vector3.Distance(q, tie) < .016f); if (last < 0) last = line.Length - 1; var way = new float[last + 1]; for (int k = 1; k <= last; k++) way[k] = way[k - 1] + Vector3.Distance(line[k], line[k - 1]); int n = Math.Clamp((int)(way[last] / .011f), 4, 22); var at = new Vector3[n + 1]; var out_ = new Vector3[n + 1];
            for (int j = 0, k = 0; j <= n; j++) { float to = way[last] * j / n; while (k + 1 < last && way[k + 1] < to) k++; float t = last == 0 ? 0 : Clamp01((to - way[k]) / Max(way[k + 1] - way[k], 1e-6f)); at[j] = Vector3.Lerp(line[k], line[Math.Min(k + 1, last)], t); out_[j] = Vector3.Normalize(Vector3.Lerp(up[k], up[Math.Min(k + 1, last)], t)); }
            for (int round = 0; round < 3; round++) { var was = (Vector3[])at.Clone(); var turned = (Vector3[])out_.Clone(); for (int j = 1; j < n; j++) { at[j] = (was[j - 1] + 2 * was[j] + was[j + 1]) / 4; out_[j] = Vector3.Normalize(turned[j - 1] + 2 * turned[j] + turned[j + 1] + new Vector3(0, 1e-6f, 0)); } }
            return (at, out_);
        }
        foreach (var one in Tied(tie)) { locks.Add(one); clay.Add(one, .0012f); }
        Part Made(string name, float cell, int budget)
        {
            var h = Mesher.Cast(clay, cell, budget * 3 / 2); // What lies inside the head is seen by nobody.
            // Nor does hair grow in a mouth or a nostril, where the skin turns inward and the cap below it would look out.
            bool Grows(Vector3 p) => Mane.Calm(p) > .02f || locks.Any(l => Vector3.Distance(p, l.Center) < l.Radius + .004f && l.At(p) < .003f); var keep = h.Index.Chunk(3).Where(t => t.Any(i => d(h.At[i]) > -.0012f) && t.All(i => Grows(h.At[i]))).SelectMany(t => t).ToArray(); var to = new Dictionary<int, int>(); foreach (int i in keep) to.TryAdd(i, to.Count); var from = to.Keys.ToArray(); h = new() { At = [.. from.Select(i => h.At[i])], Normal = [.. from.Select(i => h.Normal[i])], Index = [.. keep.Select(i => to[i])], Uv = new Vector2[from.Length] };
            var paint = new Vector4[h.At.Length]; Parallel.For(0, h.At.Length, i =>
            {
                var p = h.At[i]; float best = 1e9f; int at = 0; (float Across, float Along, float Off) lies = default; for (int k = 0; k < locks.Count; k++) { if (Vector3.Distance(p, locks[k].Center) > locks[k].Radius + .02f) continue; var l = locks[k].Lies(p); if (l.Off < best) (best, at, lies) = (l.Off, k, l); }
                float open = 0; for (int k = 1; k <= 4; k++) { float e = .0016f * k * k; open += Clamp01(clay.At(p + h.Normal[i] * e) / e) / 4; }
                float own = best > .004f ? .5f : at * .618034f % 1; h.Uv[i] = best > .5f ? new(p.Y, p.X) : new(lies.Along + own, lies.Across * .012f + at * .1f); paint[i] = new(own, open, Smooth(0, .05f, lies.Along), 1); h.At[i] = p + lift;
            });
            var part = new Part(name, h) { Paint = paint }; return part.On(bone);
        }
        return [Made("helm", .0020f, 2700), Made("helm_mid", .0028f, 1150), Made("helm_far", .0045f, 380)];
    }

    /// <summary>The way children wore it for a thousand years: from the crown straight down on all sides, cut in one line over the eyes and in another at the jaw. For the child of the house, who has Koyuki's face.</summary>
    public static Part[] Bob(Func<Vector3, float> d, Vector3 lift, int bone)
    {
        var clay = new Clay(); clay.Add(new Free(Head.Mm(0, -5, -80), .150f, p =>
        {
            var m = p * 1000 - new Vector3(0, 18, -80); float a = Atan2(m.X, m.Z), groove = 1.4f * Abs(Sin(a * 13 + .6f * Sin(a * 3))), r = m.Y > 0 ? new Vector3(m.X / 88, m.Y / 98, m.Z / 104).Length() : new Vector2(m.X / (88 + .05f * -m.Y), m.Z / (104 + .02f * -m.Y)).Length(); float hull = (r - 1) * 88 + groove, hem = -88 - 3 * Sin(a * 5) - (m.Y + 0);
            // The face looks out below the fringe.
            float open = Max(Max(Abs(m.X) - 57, m.Y - (12 + 2 * Sin(a * 21))), 12 - m.Z), shell = Max(Max(hull, hem), -(r * 88 - 78) * (m.Y < 20 ? 1 : 0) - (m.Y < 20 ? 0 : 1000)); return Max(shell, -open) * .0006f;
        }), 0);
        Part Made(string name, float cell, int budget)
        {
            var h = Mesher.Cast(clay, cell, budget); h.Uv = new Vector2[h.At.Length]; var paint = new Vector4[h.At.Length]; for (int i = 0; i < h.At.Length; i++) { var p = h.At[i]; float a = Atan2(p.X, p.Z + .080f), k = a * 13 + .6f * Sin(a * 3); h.Uv[i] = new(p.Y, a * .09f); paint[i] = new(Floor(k / PI) * .618034f % 1 is var own && own < 0 ? own + 1 : own, .25f + .75f * Smooth(0, .5f, Abs(Sin(k))), .6f, 1); h.At[i] = p + lift; }
            return (new Part(name, h) { Paint = paint }).On(bone);
        }
        return [Made("helm_bob", .0018f, 2400), Made("helm_bob_mid", .003f, 1300), Made("helm_bob_far", .005f, 400)];
    }

    /// <summary>What becomes of the hair behind the cord.</summary>
    static IEnumerable<Lock> Tied(Vector3 tie)
    {
        static Lock Along(float wide, float high, bool tail, Func<Vector3, Vector3> up, params Vector3[] way) { var line = Tube.Spline([.. way.Select(q => new Vector4(q, 0))], 5).Select(q => q.AsVector3()).ToArray(); return new(line, [.. line.Select(up)], wide, high, tail); }
        var who = Who.Is; if (who.Hair == Cut.Fold)
        {
            // A thick tail with wax in it, that lies forward on the shaved crown like the handle of a pot.
            yield return Along(.0125f, .0120f, false, _ => Vector3.UnitY, tie + Head.Mm(0, -2, -4), tie + Head.Mm(0, 12, -13), tie + Head.Mm(0, 27, -10), tie + Head.Mm(0, 34, 10), tie + Head.Mm(0, 32, 34), tie + Head.Mm(0, 27, 58));
            foreach (float s in (float[])[-1, 1]) yield return Along(.0070f, .0085f, false, _ => new Vector3(s, .4f, 0), tie + Head.Mm(s * 6, 8, -12), tie + Head.Mm(s * 8, 24, -9), tie + Head.Mm(s * 9, 31, 12), tie + Head.Mm(s * 8, 28, 48));
        }
        else if (who.Hair == Cut.Crown)
        {
            // Three fat rolls that lie over each other across the crown. On a bride who has walked all night they have slipped.
            var m = who.Undone ? Head.Mm(6, 121, -128) : Head.Mm(0, 126, -126); float lean = who.Undone ? -7 : 0; foreach (var (y, z, wide, half) in new[] { (2f, 14f, .019f, 46f), (13, -8, .021f, 52), (-4, -26, .018f, 44) })
                yield return Along(wide, wide * .92f, false, _ => Vector3.UnitY, m + Head.Mm(-half, y - 16 - lean, z), m + Head.Mm(-half * .62f, y + 1 - lean * .6f, z + 2), m + Head.Mm(0, y + 4, z), m + Head.Mm(half * .62f, y + 1 + lean * .6f, z - 2), m + Head.Mm(half, y - 16 + lean, z));
            // Two strands have come loose before the ears.
            if (who.Undone) { yield return Along(.0062f, .0052f, true, _ => Vector3.UnitX, Head.Mm(66, 22, -46), Head.Mm(72, -8, -44), Head.Mm(70, -42, -38), Head.Mm(62, -76, -34), Head.Mm(66, -112, -30)); yield return Along(.0056f, .0050f, true, _ => -Vector3.UnitX, Head.Mm(-65, 18, -50), Head.Mm(-71, -14, -50), Head.Mm(-68, -48, -46), Head.Mm(-64, -84, -44)); }
        }
        else if (who.Hair == Cut.High)
        {
            // Tied up high: a brush that stands off the cord and falls behind.
            yield return Along(.0105f, .0105f, false, _ => -Vector3.UnitZ, tie + Head.Mm(0, -6, 4), tie + Head.Mm(0, 6, -8), tie + Head.Mm(0, 14, -18));
            foreach (var (x, wide, end) in new[] { (0f, .0170f, -92f), (-9, .0115f, -70), (10, .0115f, -78) }) yield return Along(wide, wide * .80f, true, _ => -Vector3.UnitZ, tie + Head.Mm(x * .2f, 10, -14), tie + Head.Mm(x * .7f, 22, -30), tie + Head.Mm(x, 6, -46), tie + Head.Mm(x * 1.2f, -34, -46), tie + Head.Mm(x * 1.5f, end, -36));
        }
        else if (who.Hair == Cut.Bun)
        {
            var m = tie + Head.Mm(0, 2, -14); for (int k = 0; k < 3; k++) { float a0 = k * Tau / 3; yield return Along(.0135f, .0125f, false, _ => -Vector3.UnitZ, [.. Enumerable.Range(0, 7).Select(i => { float a = a0 + i * .5f; return m + new Vector3(Cos(a) * .019f, Sin(a) * .019f, -.004f * i); })]); }
        }
        else if (who.Hair == Cut.Nape) yield return Along(.0125f, .0115f, false, _ => -Vector3.UnitZ, tie + Head.Mm(0, 10, 0), tie + Head.Mm(0, 0, -5), tie + Head.Mm(0, -14, -5), tie + Head.Mm(0, -26, -2));
    }

    // ---------------------------------------------------------------- the painted face

    static float Stroke(Vector2 p, float wide, float peak, params Vector2[] line) => Wash(p, wide, peak, .45f, line);
    static float Wash(Vector2 p, float wide, float peak, float soft, params Vector2[] line)
    {
        // How much of a stroke covers a place: full in the middle, thin at both ends, with a clear edge.
        var way = Tube.Spline([.. line.Select(q => new Vector4(q.X, q.Y, 0, 0))], 6); float best = 1e9f, at = 0; for (int i = 0; i + 1 < way.Length; i++) { var a = new Vector2(way[i].X, way[i].Y); var ab = new Vector2(way[i + 1].X, way[i + 1].Y) - a; float t = Clamp01(Vector2.Dot(p - a, ab) / Max(ab.LengthSquared(), 1e-9f)), d = Vector2.Distance(p, a + ab * t); if (d < best) (best, at) = (d, (i + t) / (way.Length - 1)); }
        float full = at < peak ? Smooth(-.12f, peak, at) : Smooth(1.04f, peak, at), w = wide * full; return Smooth(w + soft, w - soft, best) * Smooth(.05f, .3f, full);
    }
    static Vector2 P(float x, float y) => new(x, y);
    public static Vector3 Look(Vector3 m)
    {
        var who = Who.Is; var type = Now; float x = Abs(m.X), y = m.Y, front = Smooth(-62, -30, m.Z), up = Head.Short, w = who.NoseWide; var at = P(x, y); static float Spot(Vector2 p, float x, float y, float a, float b) => Smooth(1.25f, .55f, new Vector2((p.X - x) / a, (p.Y - y) / b).Length());
        var c = who.Tone * 1.10f; var light = who.Tone * new Vector3(1.42f, 1.34f, 1.18f); var shade = who.Tone * new Vector3(.60f, .43f, .43f); var blood = Vector3.Lerp(who.Tone, who.Blood, .72f) * 1.08f; void Lay(Vector3 color, float much) => c = Vector3.Lerp(c, color, Clamp01(much));
        // Large planes first: brow, nose and cheekbone towards the light, temples, sockets and the hollow below the bone away from it.
        Lay(light, .46f * front * Spot(at, 0, 46, 42, 20)); Lay(shade, .40f * Smooth(50, 62, x) * Smooth(-14, 10, y) * Smooth(70, 50, y)); Lay(shade, front * .50f * Spot(at, 29, 8.5f, 20, 9)); Lay(shade, front * .34f * Spot(at, 12, 4, 6, 13));
        Lay(shade, (.16f + .36f * Clamp01(who.Hollow)) * Wash(at, 8, .55f, 8, P(62, -30), P(50, -46), P(38, -62))); Lay(light, .30f * front * Spot(at, 42, -19, 13, 7));
        Lay(blood, front * (.46f + .24f * who.Flush) * (who.Beard > 0 ? .6f : .9f) * Spot(at, 38, -32, 19, 12)); Lay(blood * new Vector3(1, .86f, .84f), .80f * Smooth(66, 71, x) * Smooth(-48, -30, y) * Smooth(24, 8, y));
        // Round the mouth it is cooler, and blue where a beard was shaved.
        if (who.Beard > 0) Lay(new Vector3(.175f, .150f, .150f), who.Beard * .56f * (1 - Spot(at, 0, -66, 19, 7)) * Max(Spot(at, 0, -92, 46, 26) * front, Max(Spot(at, 0, -57, 25, 5.5f), .9f * Smooth(-62, -78, y) * Smooth(-116, -100, y) * Smooth(-86, -66, m.Z)))); else Lay(who.Tone * new Vector3(.93f, .97f, .98f), .4f * front * Smooth(-50, -64, y));
        // The nose is a block with four planes, as one learns to draw it: a lit back, a side in shadow, a side in half light, and the dark underside with its shade on the lip.
        // The light comes from the same side on everybody, a little from above.
        float tip = -36 + up, side = m.X, mild = Age(who) < 15 ? .72f : who.Beard > 0 || who.Folds > .5f ? 1 : .80f, down = Clamp01((6 - y) / (6 - tip)), back = Mix(3.4f, 4.6f * Mix(1, w, .5f), down), wing = Mix(8.5f, 15.5f * w, down * down); var deep = who.Tone * new Vector3(.50f, .32f, .36f);
        float along = Smooth(12, 2, y) * Smooth(tip - 12, tip - 7, y), // The edge of the shadow swings in at the bridge and out round the tip, and fades toward the brow.
              edge = back - 1.0f * Sin(PI * down) + 3.0f * w * Pow(down, 5), dark = along * Mix(1, Smooth(9, -8, y), mild < 1 ? 1 : .45f) * Smooth(-edge + 1.1f, -edge - 1.1f, side) * Smooth(-wing - 3.4f, -wing + .6f, side), half_ = along * Smooth(back - 1.2f, back + 1.6f, side) * Smooth(wing + 3.5f, wing - 1, side);
        Lay(blood, front * (.34f + .20f * who.Flush) * Spot(at, 5 * w, tip, 11 * w, 9)); Lay(deep, front * mild * dark * Mix(.80f, .58f, down)); Lay(shade, front * half_ * Mix(.42f, .20f, down)); Lay(light * 1.10f, front * .78f * along * Smooth(back + .4f, back - 1.0f, Abs(side)) * Smooth(tip - 7, tip - 1, y)); Lay(light * 1.35f, front * .70f * Spot(P(side, y), 1.0f, tip + 1.5f, 3.4f, 3.0f));
        // The wing is a small round of its own, with a line behind it.
        Lay(deep, front * .55f * Wash(at, 1.5f, .55f, .9f, P(11.5f * w, tip - 1), P(15.6f * w, tip - 6), P(14.2f * w, tip - 11.5f)));
        float over = x / (13.5f * w), under = Smooth(tip - 7.6f, tip - 9.4f, y - 2.6f * over * over) * Smooth(tip - 15.6f, tip - 13.6f, y - 5.2f * over * over) * Smooth(1.06f, .90f, over); Lay(deep * .80f, front * .86f * under); Lay(shade, front * .60f * Spot(P(side + 4, y), 0, tip - 17, 11 * w, 5));
        Lay(new(.110f, .026f, .020f), front * Spot(at, 6.3f * w, tip - 11.6f, 3.4f * w, 1.8f));
        if (Who.Is.Hair == Cut.Fold) Lay(who.Tone * new Vector3(.62f, .66f, .74f), .55f * Smooth(44, 58, y));
        Lay(deep * 1.1f, front * .74f * Wash(at, 3.8f, 0, 1.3f, P(0, -80.5f), P(9, -80), P(17, -77))); Lay(light, front * .40f * Spot(at, 0, -94, 13, 7)); // under the lower lip, and the chin that comes forward again
        Lay(deep, .80f * Smooth(-105, -112, y));
        // What the years have drawn, in a few strokes.
        float old = who.Folds; if (old > .1f)
        {
            Lay(shade * .82f, front * .70f * old * Stroke(at, 1.9f, .45f, P(15 * w, -33 + up), P(24, -47), P(31, -60), P(33, -74))); Lay(shade * .9f, front * .55f * old * Stroke(at, 1.4f, .5f, P(17, -9), P(27, -15), P(38, -14), P(45, -9)));
            foreach (float line in (float[])[37, 46, 55]) Lay(shade, front * .52f * old * Stroke(at, 1.15f, .3f, P(0, line + (line > 40 ? 1.5f : 0)), P(14, line + 2.4f), P(29 - .3f * (line - 37), line - .5f))); foreach (float end in (float[])[7, -2, -11]) Lay(shade, .50f * old * Stroke(at, 1.1f, .3f, P(49, -2 + end * .2f), P(55, end * .6f), P(62, end)));
        }
        // The upper lip lies in shade, the lower one takes the light.
        float seam = Head.Seam(x), mw = who.MouthWide, half = 24.5f * mw, across = x / half, top = (6.9f * who.UpperLip - 1.6f * Bell(x, 2.4f)) * Pow(Max(0, 1 - across * across), .75f), low = 8.6f * who.LowerLip * Pow(Max(0, 1 - across * across), .7f); var lips = Vector3.Lerp(who.Tone * new Vector3(1.02f, .72f, .66f), who.Lips * new Vector3(1.30f, .92f, .86f), who.Beard > 0 ? .15f : who.Folds > .5f || Age(who) < 15 ? .40f : who.Name is "chiyo" or "yuki" or "kuzuha" or "otama" ? 1 : .65f);
        if (across < 1) { Lay(lips * .72f, front * Smooth(-.4f, .4f, top - (y - seam)) * Smooth(-.6f, .1f, y - seam)); Lay(lips * 1.12f, front * Smooth(-.5f, .5f, low - (seam - y)) * Smooth(-.6f, .1f, seam - y)); Lay(lips * 1.9f, front * .38f * Spot(at, 5, seam - low * .52f, 7 * mw, 1.7f)); }
        Lay(new(.070f, .020f, .016f), front * Stroke(at, .95f, 0, P(0, Head.Seam(0)), P(half * .5f, Head.Seam(half * .5f)), P(half, Head.Seam(half)), P(half + 3.5f, Head.Seam(half) + who.Corner * .5f)));
        // The lids are drawn with ink: thick above and to the outside, thin below.
        var ink = new Vector3(.026f, .016f, .014f); float ex = Head.Eye.X; Vector2 U(float a) => P(ex + a, Head.Upper(a) + .9f); Vector2 L(float a) => P(ex + a, Head.Lower(a) - .7f);
        Lay(ink, front * Stroke(at, 1.55f, .68f, U(-13), U(-7), U(0), U(7), U(12), P(ex + 17.5f, Head.Upper(13) + .4f + .5f * who.Slant))); Lay(shade * .55f, front * .8f * Stroke(at, .85f, .7f, L(-9), L(0), L(8), L(12.5f))); Lay(shade * .7f, front * .75f * Stroke(at, .95f, .6f, P(ex - 12, Head.Upper(-10) + 3.4f), P(ex, Head.Upper(0) + 4.4f), P(ex + 10, Head.Upper(9) + 4.1f), P(ex + 17, Head.Upper(13) + 1.2f)));
        // A brow is one stroke of a full brush.
        float Lean(float t) => Head.Arch + Head.Bow(t) + 1.2f - type.Falls * (1 - t); Vector2 B(float t) => P(Mix(12, 50, t), Lean(t)); Lay(Vector3.Lerp(ink * 1.15f, new(.36f, .34f, .32f), Smooth(52, 84, Age(who))), Smooth(-34, -14, m.Z) * Stroke(at, type.Brow, .30f, B(0), B(.25f), B(.5f), B(.75f), B(1)));
        return Vector3.Clamp(c, new(.006f), Vector3.One);
    }
}
