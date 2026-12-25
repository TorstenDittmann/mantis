using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>What a mark on the ground is. The numbers are those of the surface.</summary>
internal enum Mark { Foot, Knuckles, Paw, Hoof, Sandal, Scuff, Drops, Smear, Pool, Bare, Geta }

/// <summary>
/// Prints and blood that lie on the land. Each one is a small piece of cloth over the ground, and a surface presses the shape into it.
/// Marks do not move, so all of a neighbourhood are one mesh.
/// </summary>
internal sealed class Marks
{
    private const float Square = 20, Seen = 46;
    private static readonly float[] Half = [.27f, .20f, .055f, .085f, .20f, .32f, .30f, .30f, .52f, .19f, .17f];
    /// <summary>The surface of a mark. Its Z of the vertex color is how clear it is up to 1, and above 1 how much deeper than an ordinary one, see <see cref="PrintsPicture"/>.</summary>
    internal static ShaderMaterial Look => field ??= Made();
    // The surface draws the floor of the forest once more, pressed, so it needs the pictures of the island.
    private static ShaderMaterial Made()
    {
        var files = Assets.Load(typeof(Marks).Assembly); return files.Surface("hounds_mark").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f), new MaterialState { Blend = MaterialBlend.Mix, Order = -10 }).With("litter", Woods.Picture(files, "litter")).With("shingle", Woods.Picture(files, "shingle"));
    }

    private sealed class Sheet { public readonly List<Vertex> Points = []; public readonly List<uint> Faces = []; public Batch? Done; }
    private readonly Dictionary<(int, int), Sheet> _sheets = [];
    private int _count;

    /// <param name="ahead">Where the toes point.</param>
    /// <param name="left">The left foot is the right one in a mirror.</param>
    /// <param name="clear">How well one can see it, from 0 to 1. For blood: how wet it still is.</param>
    public Marks Add(Mark what, Vector3 at, Vector3 ahead, bool left = false, float clear = 1, float size = 1)
    {
        ahead = Unit(Flat(ahead)); var right = Right(ahead); float half = Half[(int)what] * size, own = (_count++ * .618034f + .13f) % 1; int n = Math.Clamp((int)(half * 2 / .09f), 2, 9);
        var key = ((int)MathF.Floor(at.X / Square), (int)MathF.Floor(at.Z / Square)); if (!_sheets.TryGetValue(key, out var sheet)) _sheets[key] = sheet = new();
        uint first = (uint)sheet.Points.Count; float lift = .006f + .0006f * (_count % 6), dry = Math.Clamp((MathF.Abs(at.Z - Valley.Stream(at.X)) - 4) / 9, 0, 1);
        for (int k = 0; k <= n; k++) for (int i = 0; i <= n; i++)
        {
            float u = (i / (float)n * 2 - 1) * half, v = (k / (float)n * 2 - 1) * half; var p = Ground.On(at + Scale(right, u) + Scale(ahead, v), lift);
            var up = Vector3.Normalize(new(Ground.Height(p.X - .2f, p.Z) - Ground.Height(p.X + .2f, p.Z), .4f, Ground.Height(p.X, p.Z - .2f) - Ground.Height(p.X, p.Z + .2f)));
            // Two numbers share one: what it is and how much of the ground is path, its own number and how much is moss.
            sheet.Points.Add(new(p, up, new(((int)what + .98f * Woods.Trodden(p.X, p.Z)) / 11, (MathF.Floor(own * 64) + .98f * Woods.Moss(p.X, p.Z)) / 64, clear, dry), new Vector2(left ? -u : u, v) / size));
        }
        for (int k = 0; k < n; k++) for (int i = 0; i < n; i++) { uint a = first + (uint)(k * (n + 1) + i), b = a + (uint)n + 1; sheet.Faces.AddRange([a, a + 1, b + 1, a, b + 1, b]); }
        sheet.Done = null; return this;
    }

    public void Draw(Canvas canvas)
    {
        foreach (var ((x, z), sheet) in _sheets)
        {
            var middle = new Vector3((x + .5f) * Square, canvas.Eye.Y, (z + .5f) * Square); if (!canvas.Sees(middle, Square, Seen)) continue;
            canvas.Scene.Batches.Add(sheet.Done ??= new(new Mesh([.. sheet.Points], [.. sheet.Faces]) { Shading = Look }, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Transparent });
        }
    }

    // ---- The trail of the wounded beast

    private static readonly ConditionalWeakTable<Trail, Marks> Known = [];
    public static Marks Of(Trail trail) => Known.GetValue(trail, Read);

    /// <summary>It walks on two feet and one hand. The other arm is hurt, and bleeds.</summary>
    private static Marks Read(Trail trail)
    {
        var m = new Marks();
        for (int i = 0; i + 1 < Valley.Way.Length; i++) if (i is not (3 or 4 or 5)) m.Walk(Valley.Way[i], Valley.Way[i + 1], i * 3, i == 8 ? .5f : 0);
        m.Walk(Vector3.Lerp(Valley.Way[5], Valley.Way[6], .4f), Valley.Way[6], 91, 0);
        // The false trail: it went in, and came back in its own steps. Every print has two heels.
        m.Walk(Valley.Way[8], Valley.DeadEnd, 47, 0, true);
        for (int i = 0; i < Trail.Strays.Length; i++) m.Walk(Trail.Strays[i].From, Trail.Strays[i].At, 113 + i, .06f);
        for (int i = 0; i < trail.Blood.Count; i++)
        {
            var (at, size) = trail.Blood[i]; var way = Unit(Valley.At(Valley.Near(at).Along + 1) - Valley.At(Valley.Near(at).Along - 1)); if (Far(at, Valley.DeadEnd) + Far(at, Valley.Way[8]) < Far(Valley.DeadEnd, Valley.Way[8]) + .8f) way = Unit(Valley.DeadEnd - Valley.Way[8]);
            m.Add(Mark.Drops, at, way, clear: Fresh(at) - .15f * SeededNoise.At(i, 61), size: .55f + size * 3.4f);
        }
        foreach (var s in trail.Signs) m.At(s);
        return m;
    }

    /// <summary>How wet the blood still is. It shines more, the closer the beast.</summary>
    private static float Fresh(Vector3 at) => Math.Clamp(.15f + .85f * Valley.Near(at).Along / Valley.Near(Valley.Way[^1]).Along, 0, 1);

    private void Walk(Vector3 from, Vector3 to, int seed, float skip, bool twice = false)
    {
        var way = Unit(to - from); var side = Right(way); float far = Far(from, to); int step = 0;
        for (float s = far * skip + .4f; s < far; s += .74f, step++)
        {
            bool left = step % 2 == 0; float dice = SeededNoise.At(step, seed), soft = SeededNoise.Value(new Vector2(from.X + way.X * s, from.Z + way.Z * s) / 5.5f, 71);
            var at = from + Scale(way, s + (dice - .5f) * .12f) + Scale(side, (left ? -.19f : .19f) + (dice * 7 % 1 - .5f) * .05f); if (MathF.Abs(at.Z - Valley.Stream(at.X)) < 3.2f) continue;
            // Hard ground takes no print, and it is never clear for long.
            float clear = Math.Clamp((soft - .30f) * 3.2f, 0, 1); if (twice) clear = MathF.Max(clear, .75f);
            var toes = way + Scale(side, (left ? -.16f : .16f) + (dice - .5f) * .1f);
            if (clear > .12f) { Add(Mark.Foot, at, toes, left, clear, 1.25f); if (twice) Add(Mark.Foot, at + Scale(way, -.085f - .035f * dice) + Scale(side, .025f), toes + Scale(side, .12f), left, .7f, 1.22f); }
            if (left && !twice && clear > .1f) Add(Mark.Knuckles, at + Scale(way, .42f + .1f * dice) - Scale(side, .28f), way - Scale(side, .3f), true, clear, 1.3f);
        }
    }

    /// <summary>What lies around a sign.</summary>
    private void At(Sign s)
    {
        Vector3 P(float x, float z) => s.At + new Vector3(x, 0, z); static Vector3 To(float turn) { var (sin, cos) = SinCos(turn); return new(-sin, 0, -cos); }
        void Foot(float x, float z, float turn, bool left = false) => Add(Mark.Foot, P(x, z), To(turn), left, 1, 1.25f);
        switch (s.Look)
        {
            // It leaned here, bled, and pushed itself up again.
            case "blood": Add(Mark.Scuff, P(.1f, .1f), To(.4f), clear: .8f, size: 1.5f); Add(Mark.Pool, P(0, 0), To(.2f), clear: 1, size: 1.1f); Add(Mark.Smear, P(.35f, -.55f), To(.1f), clear: 1, size: 1.3f); Add(Mark.Drops, P(-.3f, -.6f), To(0), size: 1.4f); Foot(.62f, -.4f, .3f); Foot(-.45f, .25f, .5f, true); Add(Mark.Knuckles, P(-.75f, -.35f), To(.5f), true, 1, 1.3f); break;
            case "branch": Foot(.3f, .4f, .2f); Foot(-.2f, .9f, .1f, true); Add(Mark.Drops, P(.6f, .2f), To(0), size: 1.2f); break;
            // The last prints before the water, deep at the toes.
            case "ford": Foot(0, .2f, 0); Foot(-.45f, -.45f, .1f, true); Foot(.4f, -.9f, 0); Add(Mark.Drops, P(.2f, .5f), To(0), size: 1.3f); break;
            case "back": for (int i = 0; i < 4; i++) { Foot(1 + i * .8f, .3f + .25f * (i % 2), 1.4f, i % 2 == 0); Foot(1.06f + i * .8f, .32f + .25f * (i % 2), 1.4f + MathF.PI, i % 2 == 1); } Add(Mark.Scuff, P(.4f, .4f), To(1.4f), size: 1.2f); break;
            case "camp": for (int i = 0; i < 3; i++) Add(Mark.Sandal, P(.4f + i * .3f, 1.6f - i * .5f), To(.4f), i % 2 == 0, .45f); break;
            // Somebody sat before the doll for hours.
            case "Hihi0": Add(Mark.Scuff, P(.2f, 1.9f), To(0), size: 2.1f); Foot(0, 1.3f, 0, true); Foot(.45f, 1.35f, -.1f); Add(Mark.Knuckles, P(-.45f, 1.45f), To(0), true, 1, 1.3f); break;
            case "Hihi1": Foot(-.3f, .75f, 0, true); Foot(.3f, .8f, 0); Add(Mark.Scuff, P(0, 1.3f), To(0), clear: .6f, size: 1.2f); break;
            // A ring of dancing feet, every other one on its toes.
            case "Hihi2": for (int i = 0; i < 14; i++) { float a = i * .449f, r = 1.25f + .16f * (i % 2); var (sin, cos) = SinCos(a); Foot(r * sin, r * cos, a + 1.2f + .5f * (i % 3), i % 2 == 0); } Add(Mark.Scuff, P(.9f, -.7f), To(1), clear: .7f, size: 1.3f); break;
            case "Hihi3": Foot(.4f, .7f, .3f); Foot(-.2f, .9f, .1f, true); break;
            // It steps neatly over every snare.
            case "Satori0": for (int i = 0; i < 5; i++) Foot(-1.3f + .8f * i, .55f - i % 2 * 1.1f, -1.57f, i % 2 == 0); for (int i = 0; i < 6; i++) Add(Mark.Sandal, P(-1.7f + .6f * i, 1.2f + .14f * (i % 2)), To(-1.5f), i % 2 == 0, .6f); break;
            case "Satori1": Foot(-.24f, 0, 3.2f, false); Foot(.24f, .05f, 3.08f, true); break;
            case "Satori2": for (int i = 0; i < 8; i++) { float a = i * .5f; var (sin, cos) = SinCos(a); Foot(1.35f * sin, 1.35f * cos, a + 1.57f, i % 2 == 0); } break;
            case "Satori3": Foot(0, 0, .2f); Foot(.3f, .5f, 1, true); Foot(-.25f, .3f, -.6f); Add(Mark.Scuff, P(.05f, .1f), To(0), size: 1.3f); break;
            case "Sarugami0": Foot(.1f, -.5f, .4f); Foot(-.4f, -.1f, .2f, true); Add(Mark.Bare, P(1, .7f), To(-.8f), clear: .6f); Add(Mark.Bare, P(1.2f, .95f), To(-.7f), true, .6f); break;
            // Ten steps away from the stone of the dog, all the way round.
            case "Sarugami1": for (int i = 0; i < 9; i++) { float a = i * .42f + .8f; var (sin, cos) = SinCos(a); Foot(3.4f * sin, 3.4f * cos, a + 1.57f, i % 2 == 0); } break;
            case "Sarugami2": Foot(-.5f, .7f, 0, true); Foot(.2f, .75f, -.1f); break;
            // Three metres to the side in one leap: toes dug in here, both feet flat there.
            case "Sarugami3": for (int i = 0; i < 3; i++) Foot(-2.6f + i * .55f, .3f * (i % 2), -1.57f, i % 2 == 0); Add(Mark.Scuff, P(-1.2f, .1f), To(-1.2f), size: 1.4f); Add(Mark.Scuff, P(1.3f, -1.4f), To(-1.4f), size: 1.6f); Foot(1.5f, -1.55f, -1.5f, true); Foot(1.55f, -1.15f, -1.6f); break;
        }
    }

    public static void Shows()
    {
        // One of each kind side by side, on the land of the clearing.
        Show.Add("marks", c =>
        {
            _all ??= Enum.GetValues<Mark>().Aggregate(new Marks(), (m, k) => m.Add(k, new Vector3(((int)k % 5 - 2) * .62f, 0, (int)k / 5 * .8f - 1.3f), new(0, 0, -1)));
            _all.Draw(c);
        });
    }
    private static Marks? _all;
}
