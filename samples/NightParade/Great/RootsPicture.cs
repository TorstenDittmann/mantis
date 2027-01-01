using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Pass;
using static System.MathF;

namespace MantisProject.Great;

/// <summary>How a root of hers lies on the floor: thick where it comes out of the ground and thin at the tip, a piece for each hand's breadth. Before you it lifts its end, and what has hold of a leg is wound round it.</summary>
internal static class RootsPicture
{
    private static readonly List<Vector3> Line = [];
    public static void Draw(Canvas canvas, ProjectGame w, Creeper r)
    {
        if (r.Mood == Creeps.Waits || r.Line.Count < 1) return; Line.Clear(); Line.AddRange(r.Line); int own = r.Gap; float dies = r.Mood == Creeps.Withers ? Math.Clamp((r.Ticks + canvas.Blend) / Creeper.Dries, 0, 1) : 0, t = r.Ticks + canvas.Blend; var feet = canvas.Between(w.Hunter.FeetBefore, w.Hunter.Feet);
        if (r.Mood == Creeps.Rises)
        {
            // It rears up, and sways as something does that cannot see but listens.
            float k = Mantis.Core.Easing.Smooth(t / (Creeper.Rears * .8f)), strikes = Mantis.Core.Easing.Smooth((t - Creeper.Rears + 6) / 6); int many = Math.Min(9, Line.Count - 1); var way = Vector3.Normalize(Exact.Flat(feet - r.Tip) + new Vector3(0, 0, .001f)); for (int i = 1; i <= many; i++) { float u = i / (float)many; Line[Line.Count - 1 - many + i] += new Vector3(0, .85f * MathF.Pow(u, 1.5f) * k * (1 - .45f * strikes), 0) + way * (u * u * (-.38f * k + .95f * strikes)) + Vector3.Cross(way, Vector3.UnitY) * (.05f * u * MathF.Sin(t * .16f) * (r.Watched ? 0 : 1)); }
        }
        else if (r.Mood == Creeps.Holds) for (int i = 0; i < 22; i++) { float a = i * .55f, high = .05f + .021f * i; var (s, c) = MathF.SinCos(a + own); Line.Add(feet + new Vector3(s * (.10f + .02f * MathF.Sin(i)), high, c * (.10f + .02f * MathF.Cos(i * 1.3f)))); }
        // While it grows the sap runs bright to its tip. While you look at it, it only smoulders.
        float glow = r.Mood == Creeps.Withers ? .8f * MathF.Max(0, 1 - 6 * dies) : r.Watched ? .22f : .85f + .25f * MathF.Sin(t * .11f); List<Instance> all = new(Line.Count), some = [], tips = []; float whole = Line.Count + r.Next;
        for (int i = 0; i < Line.Count; i++)
        {
            var a = i == 0 ? Line[0] : Line[i - 1]; var b = Line[i]; if (r.Mood != Creeps.Holds) { a.Y -= .22f * MathF.Exp(-(i - 1) * .7f); b.Y -= .22f * MathF.Exp(-i * .7f); } var way = b - a; float l = way.Length(); if (l < .001f) { if (Line.Count > 1) continue; way = Vector3.UnitZ; l = .05f; } way /= l;
            // How old a piece is says how thick it is. A cut one shrinks, and what lies beyond the cut goes first.
            float back = whole - i, thick = .60f + 2.2f * (1 - MathF.Exp(-back * Creeper.Each / 2.4f)); if (i == Line.Count - 1) l *= .5f + .5f * (r.Mood == Creeps.Grows ? float.Lerp(r.NextBefore, MathF.Max(r.Next, r.NextBefore), canvas.Blend) : 1); if (dies > 0) { float d = Math.Clamp(dies * 1.6f - (i >= r.Severed && r.Severed >= 0 ? 0 : .5f), 0, 1); thick *= 1 - .92f * d; if (thick < .05f) continue; a.Y -= .05f * d; b.Y -= .05f * d; if (r.Severed >= 0 && Math.Abs(i - r.Severed) < 1 && t > 3) continue; }
            thick *= 1 + .10f * MathF.Sin(i * .8f + own); var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way) + new Vector3(1e-5f, 0, 0)); var y = Vector3.Cross(way, x); var (sin, cos) = MathF.SinCos(i * .12f + own * 1.3f); (x, y) = (x * cos + y * sin, y * cos - x * sin); var at = (a + b) * .5f; float z = l / Creeper.Each; (i == Line.Count - 1 && r.Severed < 0 ? tips : i % 5 == 2 ? some : all).Add(new(new(x.X * thick, x.Y * thick, x.Z * thick, 0, y.X * thick, y.Y * thick, y.Z * thick, 0, way.X * z, way.Y * z, way.Z * z, 0, at.X, at.Y, at.Z, 1), new(glow * (.35f + .65f * MathF.Exp(-back * .10f)), dies, i * Creeper.Each, Math.Clamp(1.25f - back * .085f, 0, 1))));
        }
        if (r.Burnt && r.Mood == Creeps.Withers) Blade.Ablaze.Along(canvas, r.Line, r.Severed, t); Crept.Many(canvas, [.. all], "all"); Clings.Many(canvas, [.. some], "all"); Tips.Many(canvas, [.. tips], "all");
    }
    private static ShaderMaterial? _young; private static ShaderMaterial Young() => _young ??= Assets.Load(typeof(ProjectGame).Assembly).Surface("great_creeper").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f) { ScatterDepth = .004f });
    internal static readonly Look Bark = new("cedarbark", default) { Own = Young };
    /// <summary>A piece of a root on the floor, along +Z, with two thin ones at its sides that hold on to the earth.</summary>
    private static House Crept_(bool thin) => new("great-roots-crept" + thin, (m, _, _) => { const float l = .27f; m.Tube(Bark, [.. Enumerable.Range(0, 7).Select(i => { float t = i / 6f; return new Vector3(.006f * Sin(t * PI) * Sin(t * 9), .005f * Sin(t * PI), l * (t - .5f)); })], t => .040f * (1 + .10f * Sin(t * PI)), new(1, 0, 0), m.Coarse ? 5 : 8, (t, a) => 1 + .09f * Sin(a * 3 + 1) + .05f * Sin(a * 7), 0, false); if (thin) foreach (int s in (int[])[-1, 1]) m.Tube(Bark, [new(s * .028f, -.006f, s * .03f), new(s * .062f, -.010f, .05f + s * .04f), new(s * .088f, -.022f, .11f + s * .06f), new(s * .098f, -.042f, .19f + s * .08f)], t => .0085f * (1.1f - .9f * t), new(.8f, .5f, 0), 5); }, .3f);
    private static readonly House Crept = Crept_(false), Clings = Crept_(true);
    /// <summary>The end that grows: it parts into five thin ones that feel their way, as at her fingers.</summary>
    private static readonly House Tips = new("great-roots-tip", (m, _, _) => { m.Tube(Bark, [new(0, 0, -.14f), new(0, .002f, -.05f), new(0, .006f, .04f), new(.004f, .004f, .12f)], t => .041f * (1.02f - .72f * t), new(1, .35f, 0), m.Coarse ? 5 : 8, null, 0, true); for (int i = 0; i < 5; i++) { float a = i * 1.2566f + .3f, l = .16f + .05f * (i * 7 % 5); var (sn, cs) = SinCos(a); m.Tube(Bark, [new(0, .004f, .06f), new(sn * .020f, .004f + cs * .016f, .13f), new(sn * .055f, .006f + cs * .034f, .10f + l * .6f), new(sn * .085f, -.012f + cs * .030f, .10f + l), new(sn * .078f, -.040f + cs * .020f, .13f + l * 1.25f)], t => .0165f * (1.08f - t), new(1, .8f, 0), m.Coarse ? 4 : 7, null, i, true); } }, .3f);

    /// <summary>What holds her in the wall: roots out of the ribs of the hollow that have grown round her arms, her waist and her hem. In metres of the world, her feet at the origin, looking south. 0 and 1 are her arms, 2 is the rest.</summary>
    private static House Hold_(int part) => new("great-roots-hold" + part, (m, _, _) =>
    {
        const float Size = NurseBones.Size; static float D(int i, int k) => Exact.SinCos(i * 12.9898f + k * 78.233f).Sin * 437.58f is var x ? x - MathF.Floor(x) : 0; int sides = m.Coarse ? 5 : 7;
        void Way(Vector3[] by, float from, float to, int seed, bool rib = false) { var line = new List<Vector3>(); for (int i = 0; i + 1 < by.Length; i++) { Vector3 a = by[Math.Max(0, i - 1)], b = by[i], c = by[i + 1], d = by[Math.Min(by.Length - 1, i + 2)]; int n = m.Coarse ? 2 : 3; for (int k = 0; k < n; k++) line.Add(Curve(a, b, c, d, k / (float)n)); } line.Add(by[^1]); m.Tube(Bark, [.. line], t => float.Lerp(from, to, MathF.Pow(t, .7f)) * (1 + .14f * Sin(t * 23 + seed)), new(.9f, 0, rib ? 1 : 0), rib ? sides + 3 : sides, (t, a) => 1 + (rib ? .13f : .09f) * Sin(a * 3 + seed + t * 5) + (rib ? .06f * Sin(a * 8 + t * 9) : 0), seed, true); }
        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));
        if (part < 2)
        {
            float s = part == 0 ? 1 : -1; Vector3 wrist = new Vector3(s * .575f, 1.385f, -.085f) * Size, elbow = new Vector3(s * .375f, 1.300f, -.020f) * Size; var along = Vector3.Normalize(wrist - elbow); var x = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitY)); var y = Vector3.Cross(x, along);
            for (int i = 0; i < 9; i++) { float a = i / 9f * Tau, high = float.Lerp(-1.5f, 1.55f, D(i, 1)); var wall = wrist + new Vector3(s * (.75f + 1.0f * D(i, 2)), high, -.95f - .4f * D(i, 3)); Vector3 Ring(float t, float r) { var (sn, cs) = SinCos(a + t * (2.2f + 1.5f * D(i, 4)) * (i % 2 == 0 ? 1 : -1)); return Vector3.Lerp(wrist + along * .16f, elbow, t) + (x * cs + y * sn) * r; } Way([wall, Vector3.Lerp(wall, wrist, .45f) + new Vector3(0, .22f * (D(i, 5) - .5f) - .10f, -.05f), Ring(.62f, .085f), Ring(.44f, .056f), Ring(.27f, .046f), Ring(.12f, .038f)], .050f + .035f * D(i, 6), .010f, i + part * 20); }
            // Two of the ribs themselves have closed over her upper arm.
            for (int i = 0; i < 2; i++) { var from = new Vector3(s * (.95f + .5f * i), 3.5f - .9f * i, -.30f); Way([from, Vector3.Lerp(from, elbow, .5f) + new Vector3(s * .05f, .16f, -.10f), elbow + new Vector3(s * (.02f - .16f * i), .10f, .03f), elbow + new Vector3(s * (.02f - .16f * i), -.16f, .02f), new(s * (.62f + .30f * i), 1.0f - .3f * i, -.22f), new(s * (.80f + .35f * i), -.1f, -.20f)], .105f, .085f, i + 7, true); }
            return;
        }
        // The wood of the hollow has closed over her from both sides: thick folds from beside her head over shoulder and hip to the floor.
        for (int i = 0; i < 10; i++) { float s = i % 2 == 0 ? 1 : -1, o = i / 2 * .10f, w = .225f + o; Way([new(s * (.55f + 2.2f * o), 3.9f, -.35f), new(s * (.36f + 1.5f * o), 2.75f, -.22f), new(s * (w + .08f), 1.98f, -.10f - .3f * o), new(s * (w + .07f), 1.55f, -.02f - .4f * o), new(s * (w + .03f), 1.05f, .04f - .4f * o), new(s * (w + .10f), .45f, .16f - .3f * o), new(s * (w + .32f), -.05f, .42f + .3f * D(i, 41))], .060f + .07f * D(i, 42), .075f + .06f * D(i, 43), 120 + i, true); }
        // From above behind her shoulders, round her waist, and from her hem over the floor.
        for (int i = 0; i < 10; i++) { float s = i % 2 == 0 ? 1 : -1, w = .10f + .16f * D(i, 11); Way([new(s * (.3f + 1.1f * D(i, 12)), 3.6f + .8f * D(i, 13), -1.0f - .3f * D(i, 14)), new(s * (.25f + .5f * D(i, 15)), 2.7f + .3f * D(i, 16), -.62f), new(s * w * Size, 1.95f, -.30f), new(s * (w + .05f) * Size, 1.55f - .3f * D(i, 17), -.27f), new(s * (w - .02f) * Size, 1.05f - .3f * D(i, 18), -.36f)], .055f + .045f * D(i, 19), .018f, 50 + i); }
        for (int i = 0; i < 7; i++) { float s = i % 2 == 0 ? 1 : -1, y = 1.25f + .30f * D(i, 21); Vector3 Round(float a, float down) { var (sn, cs) = SinCos(a); return new(s * sn * .285f, y - down, cs * .215f - .035f); } Way([new(s * (1.3f + D(i, 22)), y + 1.2f * (D(i, 23) - .4f), -1.0f), new(s * .72f, y + .10f, -.50f), Round(1.75f, 0), Round(1.0f, .05f), Round(.35f, .09f), Round(-.3f - .5f * D(i, 24), .11f)], .050f + .03f * D(i, 25), .011f, 70 + i); }
        for (int i = 0; i < 26; i++) { float a = (i + .6f * D(i, 31)) / 26 * Tau, l = .7f + 1.1f * D(i, 32) + .5f * (1 - Cos(a)) * .5f, bend = 1.1f * (D(i, 33) - .5f); Vector3 On(float r, float y, float t) { var (sn, cs) = SinCos(a + bend * t); return new(sn * r, y, cs * r); } Way([On(.27f, .85f + .25f * D(i, 34), 0) , On(.36f, .42f, .1f), On(.50f, .10f, .2f), On(.55f + l * .35f, .035f, .5f), On(.55f + l * .7f, .02f, .8f), On(.55f + l, -.05f, 1)], .022f, .012f, 90 + i); }
    }, .8f);
    /// <summary>What lies on the floor of the hall: fine roots that have crept over the trodden earth for forty years, clods, and leaves of bark. In metres from the middle of the hall.</summary>
    private static readonly House Floor = new("great-roots-floor", (m, _, _) =>
    {
        static float D(int i, int k) => Exact.SinCos(i * 12.9898f + k * 78.233f).Sin * 437.58f is var x ? x - MathF.Floor(x) : 0; static bool In(Vector3 p) => p.X * p.X / 118 + p.Z * p.Z / 62 < 1 || Abs(p.X) < 2.7f && p.Z is > -11.2f and < 0; static bool Pit(Vector3 p) => Abs(p.X) < 1.25f && Abs(p.Z) < 2.0f || Exact.Far(p, new(-2.35f, 0, .5f)) < 1.6f;
        static Vector3 On(Vector3 p, float up) => Roots.Bed(p.X, p.Z) - Roots.Middle + new Vector3(0, up, 0); int many = m.Coarse ? 50 : 130;
        for (int i = 0; i < many; i++)
        {
            // Each comes from the foot of a pillar or from the wall and feels its way to the grave.
            Vector3 p; if (i % 3 > 0) { var q = Roots.Pillars[i % 8]; var (sn, cs) = SinCos(D(i, 1) * Tau); p = new(q.X + sn * (q.Y + .5f + D(i, 6)), 0, q.Z + cs * (q.Y + .5f + D(i, 6))); } else { var (sn, cs) = SinCos(D(i, 1) * Tau); p = new(sn * 9.8f, 0, cs * 7.0f); if (i % 9 == 0) p = new(4.4f * (D(i, 6) - .5f), 0, -10.6f); }
            float turn = Atan2(-p.X, -p.Z) + 2.4f * (D(i, 2) - .5f), wave = 9 * D(i, 5), r = .018f + .040f * D(i, 3) * D(i, 3); int n = 7 + (int)(15 * D(i, 4)); var line = new List<Vector3>(); for (int k = 0; k < n && In(p) && !Pit(p); k++) { line.Add(On(p, r * (.45f + .55f * Sin(k * 1.7f + wave)))); turn += .62f * Sin(k * 1.1f + wave) + .35f * (D(i * 41 + k, 7) - .5f); p += new Vector3(Sin(turn), 0, Cos(turn)) * .27f; }
            if (line.Count < 4) continue; m.Tube(Bark, [.. line], t => r * (1.1f - .9f * t), new(.62f + .3f * D(i, 8), .12f * D(i, 9), 0), m.Coarse ? 3 : 5, null, i, false);
        }
        if (m.Coarse) return; for (int i = 0; i < 150; i++) { var (sn, cs) = SinCos(D(i, 21) * Tau); float e = Sqrt(D(i, 22)); var p = i % 4 == 0 ? new Vector3(-2.35f + sn * 2.6f * e, 0, .5f + cs * 2.9f * e) : new Vector3(sn * 10 * e, 0, cs * 7.2f * e); if (!In(p) || Pit(p)) continue; float size = .022f + .060f * D(i, 23) * D(i, 23) * D(i, 23) + .014f * D(i, 24); m.Stone(Roots.Dug, On(p, size * .25f), new(size * 2.2f, size * 1.4f, size * 1.9f), D(i, 25) * 6, .35f, new(.8f + .5f * D(i, 26)), 4); }
    }, 2);
    public static void Ground(Canvas canvas, Matrix4x4 here) => Floor.Many(canvas, [new(here, new(0, .15f, 0, 0))], "all");
    private static readonly House Clod = new("great-roots-clod", (m, _, _) => m.Stone(Roots.Dug, default, new(.05f, .038f, .044f), .4f, .3f, new(1.5f, 1.3f, 1.15f), 8), .1f);
    /// <summary>A little earth comes down where a root has moved, for whoever has not heard it.</summary>
    public static void Crumbs(Canvas canvas, ProjectGame w, Nurse nurse)
    {
        List<Instance> all = []; foreach (var r in nurse.Roots_) foreach (var (at, tick) in r.Earth)
        {
            float t = (w.Tick - tick + canvas.Blend) / 60; if (t > 2.6f) continue; for (int i = 0; i < 16; i++) { float D(int k) => Exact.SinCos((tick % 997 + i) * 12.9898f + k * 78.233f).Sin * 437.58f is var x ? x - MathF.Floor(x) : 0; float s = t - .35f * D(1), high = 3.9f, fall = MathF.Max(0, s) is var u ? high - 4.9f * u * u : 0; if (s < 0) continue; float land = MathF.Sqrt(high / 4.9f), jump = s > land ? MathF.Max(0, 1.1f * (s - land) - 4.9f * (s - land) * (s - land)) : 0, size = (.25f + 1.1f * D(2) * D(2)) * Math.Clamp((2.6f - t) * 3, 0, 1); var o = new Vector3(.55f * (D(3) - .5f), MathF.Max(.01f, fall) + jump, .55f * (D(4) - .5f)) * new Vector3(1 + .3f * MathF.Min(1, jump * 9), 1, 1); all.Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromYawPitchRoll(D(5) * 6 + 5 * MathF.Min(s, land), D(6) * 6, 0) * Matrix4x4.CreateTranslation(at + o), Vector4.One)); }
        }
        Clod.Many(canvas, [.. all], "all", RenderPass.Color);
    }
    private static readonly House[] Holds = [Hold_(0), Hold_(1), Hold_(2)];
    public static IEnumerable<Action> Parts() { foreach (var one in (House[])[Crept, Clings, Tips, Floor, Clod, NurseGift.Piece, Bloom, .. Holds]) { yield return () => one.Ahead(); yield return () => one.Ahead(); yield return () => one.Ahead(); } foreach (var one in Spade.Parts()) yield return one; }
    /// <summary>The roots that hold her. One of her arms may be free. When she has torn herself loose they hang dry at the wall.</summary>
    public static void Held(Canvas canvas, Vector3 feet, float sap, bool free, float torn)
    {
        for (int i = 0; i < 3; i++) { float off = i == 1 && free ? .55f : torn; var m = Matrix4x4.CreateScale(1 + .16f * off, 1 - .10f * off, 1 - .25f * off) * Matrix4x4.CreateTranslation(feet + new Vector3(i < 2 ? (i == 0 ? .30f : -.30f) * off : 0, -.04f * off, -.42f * off)); Holds[i].Many(canvas, [new(m, new Vector4(sap * (1 - torn), torn, i * 3.3f, 0))], "all", RenderPass.Color); }
    }
    /// <summary>What the spade has thrown: from the blade in a bow into the grave, and there it falls apart.</summary>
    public static void Thrown(Canvas canvas, Vector3 from, float t, int stroke, float level)
    {
        if (t is < 0 or > 1.6f) return; List<Instance> all = []; for (int i = 0; i < 46; i++)
        {
            float D(int k) => Exact.SinCos((stroke * 57 + i) * 12.9898f + k * 78.233f).Sin * 437.58f is var x ? x - MathF.Floor(x) : 0; float flies = .42f + .20f * D(1), s = t - .06f * D(2); if (s < 0) continue; var to = Roots.Middle + new Vector3(1.3f * (D(3) - .5f), level + .04f, 2.4f * (D(4) - .5f)); var at = from + new Vector3(D(5) - .5f, .3f * D(6), D(7) - .5f) * .16f; float u = MathF.Min(1, s / flies);
            var p = Vector3.Lerp(at, to, u) + new Vector3(0, 4 * u * (1 - u) * (.24f + .2f * D(8)), 0); float after = MathF.Max(0, s - flies), size = (.35f + 1.15f * D(9) * D(9)) * Math.Clamp((1.6f - t) * 3, 0, 1); p += new Vector3(D(10) - .5f, 0, D(11) - .5f) * MathF.Min(.18f, after * .8f); all.Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromYawPitchRoll(D(12) * 6 + 7 * MathF.Min(s, flies), D(13) * 6, 0) * Matrix4x4.CreateTranslation(p), Vector4.One));
        }
        Clod.Many(canvas, [.. all], "thrown", RenderPass.Color);
    }
    private static readonly Look White = new("washi", new Wear(.04f, 0) { Uneven = .2f, Both = true, Tint = new(.97f, .94f, .86f, .5f), Thin = new(.42f, .36f, .26f) }), Green = new("washi", new Wear(.04f, 0) { Uneven = .3f, Both = true, Tint = new(.30f, .38f, .20f, .9f) });
    /// <summary>A white flower of the dark woods on a thin stem. One stands at the edge of the grave for each of the nineteen.</summary>
    private static readonly House Bloom = new("great-roots-bloom", (m, _, _) =>
    {
        Vector3 Stem(float t) => new(.035f * t * t, .21f * t, .012f * Sin(t * 4)); m.Tube(Green, [.. Enumerable.Range(0, 7).Select(i => Stem(i / 6f))], t => .0034f - .0014f * t, null, 5);
        for (int i = 0; i < 4; i++) { var (s, c) = SinCos(i * 1.7f + .4f); Vector3 way = new(s, .55f, c), side = new Vector3(c, 0, -s) * .013f, foot = Stem(.05f + .05f * i); m.Quad(Green, foot, foot + way * .055f + side, foot + way * .11f - new Vector3(0, .02f, 0), foot + way * .055f - side, Vector3.UnitY, new(1), default, new(.01f, 0), new(.01f, .01f), new(0, .01f)); }
        var top = Stem(1); for (int ring = 0; ring < 2; ring++) for (int i = 0; i < 6; i++) { var (s, c) = SinCos((i + .5f * ring) * Tau / 6); float open = ring == 0 ? .45f : 1.1f, l = ring == 0 ? .062f : .046f; var way = Vector3.Normalize(new Vector3(s, open, c)); var side = new Vector3(c, 0, -s) * l * .36f; m.Quad(White, top, top + way * l * .6f + side, top + way * l, top + way * l * .6f - side, Vector3.UnitY, new(1), default, new(.01f, 0), new(.01f, .01f), new(0, .01f)); }
        m.Stone(White, top + new Vector3(0, .010f, 0), new(.008f, .007f, .008f), 0, .2f, new(1.1f, .85f, .35f), 4);
    }, .4f);
    /// <summary>They open one after the other with their names, and stay open for good. They give a little light, as the roots did.</summary>
    public static void Blooms(Canvas canvas, int many, float since, int before, float glow)
    {
        if (many == 0) return; List<Instance> all = []; float bright = 0; for (int i = 0; i < many; i++)
        {
            float t = i < before ? 1 : Math.Clamp((since - 16 - 9 * (i - before)) / 46, 0, 1); if (t <= 0) continue; t = 1 - (1 - t) * (1 - t) * (1 - t); bright += t; var at = Place(i); float wide = (.35f + .65f * t) * (1.5f + .5f * (i * 7 % 5) / 4); all.Add(new(Matrix4x4.CreateScale(wide, t * (1.25f + .7f * (i * 3 % 7) / 6), wide) * Matrix4x4.CreateRotationZ(.05f * MathF.Sin(canvas.Time * .8f + i)) * Matrix4x4.CreateRotationY(i * 2.4f) * Matrix4x4.CreateTranslation(at), Vector4.One));
        }
        Bloom.Many(canvas, [.. all], "all"); foreach (int s in (int[])[-1, 1]) canvas.Lights.Add(LocalLight.Point(Roots.Middle + new Vector3(.2f * s, .75f, 1.5f * s), new Vector3(1, .86f, .62f) * (.26f * bright * glow), 6.5f, false) with { Scatter = .15f });
    }
    /// <summary>In a ring round the grave, as people stand round it. The place at the heap is left free for whoever has the spade.</summary>
    private static Vector3 Place(int i) { var (s, c) = SinCos((i * 8 % 19 + .5f) / 19f * Tau * .80f - Tau * .15f); float r = 1 + .10f * MathF.Sin(i * 5.1f); return Roots.Bed(1.62f * c * r, 2.40f * s * r); }
    private static House Earth => Roots.Fills;
    /// <summary>The earth in the grave: how high it stands, from 0 to 1.</summary>
    public static void Fill(Canvas canvas, float much) { if (much > .01f) Earth.Draw(canvas, Matrix4x4.CreateTranslation(Roots.Middle + new Vector3(0, float.Lerp(-1.42f, .02f, much), 0))); }
}
