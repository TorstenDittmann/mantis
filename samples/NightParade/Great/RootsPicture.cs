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
            thick *= 1 + .10f * MathF.Sin(i * .8f + own); var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way) + new Vector3(1e-5f, 0, 0)); var y = Vector3.Cross(way, x); var (sin, cos) = MathF.SinCos(i * .12f + own * 1.3f); (x, y) = (x * cos + y * sin, y * cos - x * sin); var at = (a + b) * .5f; float z = l / Creeper.Each; (i == Line.Count - 1 && r.Severed < 0 ? tips : i % 5 == 2 ? some : all).Add(new(new(x.X * thick, x.Y * thick, x.Z * thick, 0, y.X * thick, y.Y * thick, y.Z * thick, 0, way.X * z, way.Y * z, way.Z * z, 0, at.X, at.Y, at.Z, 1), new(glow * (.35f + .65f * MathF.Exp(-back * .10f)), dies, i * Creeper.Each, MathF.Exp(-back * .35f))));
        }
        Crept.Many(canvas, [.. all], "all"); Clings.Many(canvas, [.. some], "all"); Tips.Many(canvas, [.. tips], "all");
    }
    private static ShaderMaterial? _young; private static ShaderMaterial Young() => _young ??= Assets.Load(typeof(ProjectGame).Assembly).Surface("great_creeper").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f) { ScatterDepth = .004f });
    private static readonly Look Bark = new("cedarbark", default) { Own = Young };
    /// <summary>A piece of a root on the floor, along +Z, with two thin ones at its sides that hold on to the earth.</summary>
    private static House Crept_(bool thin) => new("great-roots-crept" + thin, (m, _, _) => { const float l = .27f; m.Tube(Bark, [.. Enumerable.Range(0, 7).Select(i => { float t = i / 6f; return new Vector3(.006f * Sin(t * PI) * Sin(t * 9), .005f * Sin(t * PI), l * (t - .5f)); })], t => .040f * (1 + .10f * Sin(t * PI)), new(1, 0, 0), m.Coarse ? 6 : 12, (t, a) => 1 + .09f * Sin(a * 3 + 1) + .05f * Sin(a * 7), 0, false); if (thin) foreach (int s in (int[])[-1, 1]) m.Tube(Bark, [new(s * .028f, -.006f, s * .03f), new(s * .062f, -.010f, .05f + s * .04f), new(s * .088f, -.022f, .11f + s * .06f), new(s * .098f, -.042f, .19f + s * .08f)], t => .0085f * (1.1f - .9f * t), new(.8f, .5f, 0), 5); }, .3f);
    private static readonly House Crept = Crept_(false), Clings = Crept_(true);
    /// <summary>The end that grows: it parts into five thin ones that feel their way, as at her fingers.</summary>
    private static readonly House Tips = new("great-roots-tip", (m, _, _) => { m.Tube(Bark, [new(0, 0, -.14f), new(0, .002f, -.05f), new(0, .006f, .04f), new(.004f, .004f, .12f)], t => .041f * (1.02f - .72f * t), new(1, .35f, 0), m.Coarse ? 6 : 12, null, 0, true); for (int i = 0; i < 5; i++) { float a = i * 1.2566f + .3f, l = .16f + .05f * (i * 7 % 5); var (sn, cs) = SinCos(a); m.Tube(Bark, [new(0, .004f, .06f), new(sn * .020f, .004f + cs * .016f, .13f), new(sn * .055f, .006f + cs * .034f, .10f + l * .6f), new(sn * .085f, -.012f + cs * .030f, .10f + l), new(sn * .078f, -.040f + cs * .020f, .13f + l * 1.25f)], t => .0165f * (1.08f - t), new(1, .8f, 0), m.Coarse ? 4 : 7, null, i, true); } }, .3f);

    /// <summary>What holds her in the wall: roots out of the ribs of the hollow that have grown round her arms, her waist and her hem. In metres of the world, her feet at the origin, looking south. 0 and 1 are her arms, 2 is the rest.</summary>
    private static House Hold_(int part) => new("great-roots-hold" + part, (m, _, _) =>
    {
        const float Size = NurseBones.Size; static float D(int i, int k) => Exact.SinCos(i * 12.9898f + k * 78.233f).Sin * 437.58f is var x ? x - MathF.Floor(x) : 0; int sides = m.Coarse ? 5 : 10;
        void Way(Vector3[] by, float from, float to, int seed) { var line = new List<Vector3>(); for (int i = 0; i + 1 < by.Length; i++) { Vector3 a = by[Math.Max(0, i - 1)], b = by[i], c = by[i + 1], d = by[Math.Min(by.Length - 1, i + 2)]; int n = m.Coarse ? 2 : 5; for (int k = 0; k < n; k++) line.Add(Curve(a, b, c, d, k / (float)n)); } line.Add(by[^1]); m.Tube(Bark, [.. line], t => float.Lerp(from, to, MathF.Pow(t, .7f)) * (1 + .14f * Sin(t * 23 + seed)), new(.85f, 0, 0), sides, (t, a) => 1 + .09f * Sin(a * 3 + seed + t * 5), seed, true); }
        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));
        if (part < 2)
        {
            float s = part == 0 ? 1 : -1; Vector3 wrist = new Vector3(s * .575f, 1.385f, -.085f) * Size, elbow = new Vector3(s * .375f, 1.300f, -.020f) * Size; var along = Vector3.Normalize(wrist - elbow); var x = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitY)); var y = Vector3.Cross(x, along);
            for (int i = 0; i < 9; i++) { float a = i / 9f * Tau, high = float.Lerp(-1.5f, 1.55f, D(i, 1)); var wall = wrist + new Vector3(s * (.75f + 1.0f * D(i, 2)), high, -.95f - .4f * D(i, 3)); Vector3 Ring(float t, float r) { var (sn, cs) = SinCos(a + t * (2.2f + 1.5f * D(i, 4)) * (i % 2 == 0 ? 1 : -1)); return Vector3.Lerp(wrist + along * .16f, elbow, t) + (x * cs + y * sn) * r; } Way([wall, Vector3.Lerp(wall, wrist, .45f) + new Vector3(0, .22f * (D(i, 5) - .5f) - .10f, -.05f), Ring(0, .10f), Ring(.22f, .058f), Ring(.42f, .060f), Ring(.60f, .066f)], .050f + .035f * D(i, 6), .010f, i + part * 20); }
            return;
        }
        // From above behind her shoulders, round her waist, and from her hem over the floor.
        for (int i = 0; i < 10; i++) { float s = i % 2 == 0 ? 1 : -1, w = .10f + .16f * D(i, 11); Way([new(s * (.3f + 1.1f * D(i, 12)), 3.6f + .8f * D(i, 13), -1.0f - .3f * D(i, 14)), new(s * (.25f + .5f * D(i, 15)), 2.7f + .3f * D(i, 16), -.62f), new(s * w * Size, 1.95f, -.30f), new(s * (w + .05f) * Size, 1.55f - .3f * D(i, 17), -.27f), new(s * (w - .02f) * Size, 1.05f - .3f * D(i, 18), -.36f)], .055f + .045f * D(i, 19), .018f, 50 + i); }
        for (int i = 0; i < 7; i++) { float s = i % 2 == 0 ? 1 : -1, y = 1.25f + .30f * D(i, 21); Vector3 Round(float a, float down) { var (sn, cs) = SinCos(a); return new(s * sn * .285f, y - down, cs * .215f - .035f); } Way([new(s * (1.3f + D(i, 22)), y + 1.2f * (D(i, 23) - .4f), -1.0f), new(s * .72f, y + .10f, -.50f), Round(1.75f, 0), Round(1.0f, .05f), Round(.35f, .09f), Round(-.3f - .5f * D(i, 24), .11f)], .050f + .03f * D(i, 25), .011f, 70 + i); }
        for (int i = 0; i < 26; i++) { float a = (i + .6f * D(i, 31)) / 26 * Tau, l = .7f + 1.1f * D(i, 32) + .5f * (1 - Cos(a)) * .5f, bend = 1.1f * (D(i, 33) - .5f); Vector3 On(float r, float y, float t) { var (sn, cs) = SinCos(a + bend * t); return new(sn * r, y, cs * r); } Way([On(.27f, .85f + .25f * D(i, 34), 0) , On(.36f, .42f, .1f), On(.50f, .10f, .2f), On(.55f + l * .35f, .035f, .5f), On(.55f + l * .7f, .02f, .8f), On(.55f + l, -.05f, 1)], .022f, .012f, 90 + i); }
    }, .8f);
    private static readonly House[] Holds = [Hold_(0), Hold_(1), Hold_(2)];
    public static IEnumerable<Action> Parts() { foreach (var one in (House[])[Crept, Clings, Tips, .. Holds]) { yield return () => one.Ahead(); yield return () => one.Ahead(); yield return () => one.Ahead(); } }
    /// <summary>The roots that hold her. One of her arms may be free. When she has torn herself loose they hang dry at the wall.</summary>
    public static void Held(Canvas canvas, Vector3 feet, float sap, bool free, float torn)
    {
        for (int i = 0; i < 3; i++) { float off = i == 1 && free ? .55f : torn; var m = Matrix4x4.CreateScale(1 + .16f * off, 1 - .10f * off, 1 - .25f * off) * Matrix4x4.CreateTranslation(feet + new Vector3(i < 2 ? (i == 0 ? .30f : -.30f) * off : 0, -.04f * off, -.42f * off)); Holds[i].Many(canvas, [new(m, new Vector4(sap * (1 - torn), torn, i * 3.3f, 0))], "all", RenderPass.Color); }
    }
    private static House Earth => Roots.Fills;
    /// <summary>The earth in the grave: how high it stands, from 0 to 1.</summary>
    public static void Fill(Canvas canvas, float much) { if (much > .01f) Earth.Draw(canvas, Matrix4x4.CreateTranslation(Roots.Middle + new Vector3(0, float.Lerp(-1.42f, .02f, much), 0))); }
}
