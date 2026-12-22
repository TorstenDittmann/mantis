using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The castle that nobody enters: towers and halls that together read as a crowned figure on a throne of rock. It stands on its own crag
/// across the gorge and faces the pass. Measures here are in the figure's own frame: X to the onlooker's right, +Z toward them.
/// </summary>
internal sealed class Keep
{
    public static readonly Matrix4x4 Seat = Matrix4x4.CreateScale(1.12f, 1.03f, 1.12f) * Matrix4x4.CreateRotationY(-19 * PI / 180) * Matrix4x4.CreateTranslation(100, 0, -150);
    private readonly ResidentScene _scene = new();
    private readonly Mesh _glow;
    public int Triangles { get; }

    public Keep()
    {
        var g = new Gothic { Place = Seat }; var rock = new Shape();
        Parallel.Invoke(() => Body(g), () => Throne(rock));
        var stone = StoneLook.Courses.With("tone", new Vector4(.135f, .135f, .14f, .9f)).With("other", new Vector4(.19f, .175f, .155f, .8f)).With("span", new Vector4(5, .8f, .55f, 2));
        var slate = StoneLook.Courses.With("tone", new Vector4(.055f, .06f, .072f, .62f)).With("other", new Vector4(.075f, .07f, .072f, .6f)).With("span", new Vector4(3, .8f, .34f, .7f));
        void Add(Shape s, ShaderMaterial look) { if (s.Vertices.Count > 0) _scene.Add(new Batch(s.Finish(look), [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color }); }
        Add(g.Walls, stone); Add(g.Roofs, slate); Add(rock, StoneLook.Rock.With("span", new Vector4(26, 7, 1, 0)));
        _scene.Add(new Batch(new Mesh([.. g.Dark.Vertices.Select(v => v with { Color = Vector4.One })], [.. g.Dark.Indices]) { Material = new PbrMaterial(new(.012f, .014f, .02f, 1), 0, .25f) }, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        _glow = new Mesh([.. g.Glow.Vertices.Select(v => v with { Color = Vector4.One })], [.. g.Glow.Indices]) { Material = new PbrMaterial(new(.02f, .01f, .01f, 1), 0, .4f, new Vector3(.85f, .06f, .018f)) };
        Triangles = g.Walls.Triangles + g.Roofs.Triangles + g.Dark.Triangles + rock.Triangles;
    }

    public void AppendTo(Scene scene)
    {
        _scene.AppendTo(scene);
        scene.Batches.Add(new(_glow, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color, StaticTransforms = true });
    }

    private static void Body(Gothic g)
    {
        // The torso: a keep with a breastbone and ribs, windows between them, and a waist.
        g.Drum(new(0, 0), 8, -22, 56, 16.5f, 13.2f, PI / 8, open0: .5f); g.Hall(new(0, 40, -9), new(0, 40, 8.5f), 20, 56, 68, 3, buttress: 1.2f);
        g.Buttress(new(0, -20, 13), Vector3.UnitZ, 2.4f, 5, 74, 9, 5);
        for (int k = 0; k < 6; k++)
            foreach (int s in (int[])[-1, 1])
            {
                // Ribs spring from the breastbone and bend back into the flanks.
                float y = 18 + k * 6.4f, reach = 11.5f + 1.6f * Sin((k + 1) / 6f * PI); var last = new Vector3(s * 1.0f, y + 2.5f, 17.5f - k * .35f);
                for (int j = 1; j <= 7; j++) { float a = j / 7f * PI * .56f; var next = new Vector3(s * (1 + reach * Sin(a)), y + 2.5f - 4.6f * (1 - Cos(a)) + 1.4f * Sin(a * 2), 17.5f - k * .35f - 13 * (1 - Cos(a))); g.Beam(last, next, 1.0f, 1.5f); last = next; }
                g.Window(new(s * 5.6f, y - 2, 12.2f), Vector3.UnitZ, 3, 5.6f, 2, .4f);
            }
        // Neck and head: an eight-sided lantern under a crown of spikes. Two narrow windows are lit.
        g.Drum(new(0, 0), 8, 54, 69, 6.6f, 4.9f, PI / 8); g.Drum(new(0, 0), 8, 69, 73, 4.9f, 7.3f, PI / 8, open0: .5f); g.Drum(new(0, 0), 8, 73, 80, 7.3f, 6.9f, PI / 8);
        g.Buttress(new(0, 69, 5.6f), Vector3.UnitZ, 1.0f, 2.2f, 9.5f, 5, 3);
        foreach (int s in (int[])[-1, 1])
        {
            g.Window(new(s * 2.5f, 74.6f, 6.75f), Vector3.UnitZ, .95f, 3.0f, 1, .42f, g.Glow, .6f);
            foreach (float a in (float[])[.785f, 1.57f, 2.36f]) { var o = Gothic.Turned(s * a, 1); g.Window(new(o.X * 6.8f, 73.6f, o.Y * 6.8f), new(o.X, 0, o.Y), 2.2f, 5.4f, 2, .35f); }
            g.Beam(new(s * 1.0f, 78.9f, 7.6f), new(s * 5.4f, 80.2f, 6.3f), 1.1f, .9f);
        }
        g.Crown(new(0, 0), 16, 79.4f, 6.9f, .9f, 1.8f, 0, .8f, .1f);
        for (int k = 0; k < 10; k++) { float a = (k + .5f) * Tau / 10, front = Cos(a); var p = Gothic.Turned(a, 7); g.Pinnacle(new(p.X, 79.6f, p.Y), 1.35f, 3.4f, 7.2f + (k % 2) * 2.4f, a + PI / 4, .42f); }
        g.Drum(new(0, 0), 8, 80, 84, 4.6f, 4.3f, PI / 8); g.Spire(new(0, 0), 8, 84, 12.5f, 4.7f, PI / 8, .55f);

        foreach (int s in (int[])[-1, 1])
        {
            float X(float x) => s * x;
            // Shoulders: roofs fall from the neck to a stout tower, like a mantle with a high collar.
            Slope(g, new(X(4.4f), 70.5f, 0), new(X(20), 57.5f, 0), 7.4f, 20); g.Tower(new(X(21), 0), 6.5f, -20, 58, s < 0 ? 17 : 15, 12, storey: 10, openings: 3);
            for (int k = 0; k < 6; k++) { float t = (k + .4f) / 6; g.Pinnacle(new(X(5.5f + 14 * t), 66.4f - 12.4f * t, 0), 1, 3.6f, 4.6f, thorns: .3f); }
            g.Tower(new(X(27.4f), 3.4f), 2.6f, 6, 50, 12, 8, storey: 8, thorns: .3f);
            g.Tower(new(X(13.5f), 8.6f), 2.1f, -10, 60, 9.5f, 8, storey: 9, thorns: .3f, cut: s < 0 ? 1 : .55f);
            // The upper arm steps down to the elbow.
            Vector3 last = new(X(25), 49, 4); for (int k = 0; k < 5; k++) { var next = new Vector3(X(27.4f + 2.1f * k), 45 - 4.6f * k, 8 + 4.1f * k); g.Buttress(new(next.X, -24, next.Z), new Vector3(s, 0, 0), 2, 4.6f, next.Y + 24, 7.5f, 4); g.Flyer(next + new Vector3(0, -1, 0), last, 1.6f, 1.8f); last = next; }
            g.Hall(new(X(29), -24, 2), new(X(33), -24, 24), 11, 30, 40, 3, buttress: 1.4f);
            // The forearm is a hall on arches, the hand a bastion whose claws grip the rock.
            g.Hall(new(X(33), -22, 22), new(X(33), -22, 68), 10.5f, 17, 26, 7, true, true, 2.2f, s > 0 ? [new(.38f, .62f)] : [new(.70f, .82f)]);
            g.Tower(new(X(33), 70), 6.6f, -40, 24, 0, 12, storey: 9, foot: 1.25f);
            for (int k = 0; k < 5; k++)
            {
                float a = (k - 2) * .52f + s * .12f; var o = Gothic.Turned(a, 1); var root = new Vector2(X(33) + o.X * 6.4f, 70 + o.Y * 6.4f); float top = 21 + (k is 1 or 2 or 3 ? 4 : 0) + (k == 2 ? 2 : 0);
                g.Tower(root, 1.45f, 4, top, 8 + (k == 2 ? 3 : 0), 8, a, .3f, 7, .3f, openings: 1);
                // Each finger bends over the edge and ends in a nail.
                Vector3 from = new(root.X, 8, root.Y); for (int j = 1; j <= 6; j++) { float t = j / 6f; var to = new Vector3(root.X + o.X * (3.6f * Sin(t * 2.2f)), 8 - 46 * t, root.Y + o.Y * (3.6f * Sin(t * 2.2f))); g.Beam(from, to, 2.4f - 1.7f * t, 3.1f - 2.2f * t, open: .7f); from = to; }
            }
            // Thigh, knee and shin.
            g.Hall(new(X(11), -30, 8), new(X(11.5f), -30, 56), 12, 6.5f, 14.5f, 6, buttress: 1.6f, holes: s > 0 ? [new(.30f, .42f)] : []);
            g.Tower(new(X(11.5f), 58), 6, -62, 11, 0, 12, storey: 11, foot: 1.32f); g.Tower(new(X(11.5f), 58), 3.3f, 9, 16, 9, 8, storey: 20, thorns: .35f);
            foreach (float a in (float[])[-.9f, 0, .9f]) { var o = Gothic.Turned(a, 1); g.Buttress(new(X(11.5f) + o.X * 6.2f, -62, 58 + o.Y * 6.2f), new(o.X, 0, o.Y), 1.7f, 5.4f, 66, 6, 5); }
            // Finials of the throne's back.
            float high = s < 0 ? 84 : 73; g.Tower(new(X(41), -16), 3.1f, high * .30f, high - 4, 16, 8, storey: 7, thorns: .45f); g.Tower(new(X(46.6f), -15), 1.9f, high * .15f, high * .76f, 10, 8, storey: 7, thorns: .3f); g.Tower(new(X(35.6f), -14), 1.8f, high * .22f, high * .82f, 10, 8, storey: 7, thorns: .3f, cut: s > 0 ? .6f : 1);
            g.Flyer(new(X(35.6f), high * .74f, -14), new(X(26), 52, -4), 1.2f, 1.6f); g.Flyer(new(X(46.6f), high * .60f, -15), new(X(42), high * .72f, -16), 1, 1.3f);
        }
        // Between the knees hangs the robe: an apse of tall windows that falls into the dark.
        g.Tower(new(0, 30), 7.4f, -70, 4, 13, 10, PI / 10, storey: 12, openings: 5, foot: 1.2f); for (int k = -2; k <= 2; k++) { var o = Gothic.Turned(k * .5f, 1); g.Buttress(new(o.X * 7.6f, -70, 30 + o.Y * 7.6f), new(o.X, 0, o.Y), 1.4f, 5, 66, 7, 4); }
    }

    // A roof that falls sideways from one point to another, with a wall under it.
    private static void Slope(Gothic g, Vector3 high, Vector3 low, float deep, float wall)
    {
        const int strips = 12;
        for (int k = 0; k < strips; k++)
        {
            Vector3 a = Vector3.Lerp(high, low, k / (float)strips), b = Vector3.Lerp(high, low, (k + 1f) / strips); a.Y -= 1.6f * Sin(k / (float)strips * PI); b.Y -= 1.6f * Sin((k + 1f) / strips * PI); var o = new Vector3(0, 0, deep);
            var (l, r) = a.X < b.X ? (a, b) : (b, a); g.Box(new(l.X, Min(a.Y, b.Y) - wall, -deep * .92f), new(r.X, Min(a.Y, b.Y) - 2.6f, deep * .92f), .9f);
            // Two planes from the ridge down to the eaves.
            var drop = new Vector3(0, -7.5f, 0); g.Plane(l, l + o + drop, r + o + drop, r); g.Plane(r, r - o + drop, l - o + drop, l);
        }
    }

    // The crag: a seat, two arms and a back of standing needles, all falling into the gorge.
    private static void Throne(Shape all)
    {
        var parts = new List<Action<Shape>>();
        void Needle(float x, float z, float top, float wide, float tip, int seed, float lean = 0, float foot = -125, float squash = 1, float turn = 0) => parts.Add(s => Crag.Needle(s, new(x, foot, z), new(x + lean, top, z), wide, tip, seed, 1.7f, squash, turn));
        Needle(-41, -21, 66, 30, 4.4f, 11, 1); Needle(-53, -22, 72, 21, 1.4f, 12, 3); Needle(-30, -26, 70, 19, 1.6f, 13, 2); Needle(42, -21, 56, 30, 4.4f, 14, -1); Needle(55, -22, 58, 22, 1.4f, 15, 3); Needle(-64, -24, 44, 22, 1.4f, 33, -3); Needle(66, -20, 34, 22, 1.4f, 34, 2); Needle(28, -24, 47, 20, 2, 16);
        Needle(-14, -27, 49, 22, 2.4f, 17); Needle(13, -28, 44, 22, 2.4f, 18); Needle(0, -30, 56, 18, 1.6f, 19);
        Needle(-60, -8, 12, 24, 2, 20, 5); Needle(62, -6, 4, 26, 2, 21, -4);
        // Under the body, the arms and the feet.
        Needle(0, 4, 2, 52, 20, 22, 0, -125, .8f); Needle(-33, 48, -9, 30, 9, 23, 0, -125, 1.4f); Needle(33, 48, -8, 30, 9, 24, 0, -125, 1.4f); Needle(-33, 72, -26, 21, 8, 25); Needle(33, 72, -28, 21, 8, 26);
        Needle(0, 36, -34, 38, 14, 27); Needle(-12, 62, -54, 22, 8, 28); Needle(12, 62, -56, 22, 8, 29); Needle(-22, 88, -70, 16, 2, 30); Needle(8, 92, -78, 18, 2, 31); Needle(38, 90, -62, 15, 2, 32);
        var built = parts.AsParallel().AsOrdered().Select(p => { var s = new Shape(); p(s); return s; }).ToArray(); foreach (var s in built) all.Append(s, Seat);
    }
}
