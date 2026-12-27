using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// What somebody holds over the head who is outside when it rains or snows: an umbrella of oiled paper, a child the largest leaf it could find, and whoever carries things for a living a mat of straw.
/// It takes the left hand only, so everybody can go on talking and walking with it. Nobody opens it under a roof, and whoever wears straw anyway needs none.
/// </summary>
internal static class Rain
{
    private enum Kind { Paper, Leaf, Mat }
    private static readonly HashSet<string> Small = ["kichi", "mei", "sango", "umi", "koyuki", "suzu", "jiro"], Bears = ["gonta", "jinbei", "roku", "miller", "heita", "haru", "goro", "yohei", "carter", "denzo", "tokuji", "isaku", "matahachi", "yahei"];
    private static Kind Of(string who) => Small.Contains(who) ? Kind.Leaf : Bears.Contains(who) ? Kind.Mat : Kind.Paper;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <summary>One sheet with a notch where the stem begins, veins that lie deeper than the rest, and an edge that hangs.</summary>
    private static readonly House Leaf = new("rain-leaf", (m, _, _) =>
    {
        Vector3 At(float u, float v) { float a = u * Tau, notch = 1 - .62f * Exp(-Pow(IEEERemainder(a + PI / 2, Tau) / .30f, 2)), r = .335f * v * notch * (1 + .035f * Sin(a * 9)); return V(Cos(a) * r, .56f - .34f * v * v * .55f + .012f * v * Cos(a * 9), Sin(a) * r * 1.08f + .06f); }
        m.Sheet(Looks.Leafy, At, 54, 8, Vector3.UnitY, (u, v) => new(u * 2, v * .3f), (u, v) => { float vein = Pow(Abs(Cos(u * PI * 9)), 14); return new(Vector3.Lerp(V(1.05f, 1.45f, .75f), V(1.9f, 2.1f, 1.2f), vein) * (.82f + .30f * v), 1); }, (_, _, n) => n.Y < 0 ? -n : n);
        m.Tube(Looks.Leafy, [V(0, -.10f, 0), V(.006f, .20f, -.012f), V(0, .44f, .02f), V(0, .553f, .06f)], t => .0105f - .003f * t, V(1.7f, 1.9f, 1.1f), 7);
    }, 1);
    /// <summary>In the numbers of a body of a metre and a half. It lies on the crown of the head, hangs over the neck, and its ends stand out.</summary>
    private static readonly House Mat = new("rain-mat", (m, _, _) =>
    {
        m.Sheet(Looks.Straw, (u, v) => { float x = (u - .5f) * .78f, z = (v - .5f) * .66f; return V(x, 1.605f - 1.15f * x * x - .55f * MathF.Max(0, -z) - .30f * MathF.Max(0, z) + .006f * Sin(v * 60), z - .02f); }, 16, 26, Vector3.UnitY, (u, v) => new(v * .66f, u * .78f), (u, v) => new(V(1, .92f, .66f) * (.80f + .22f * Abs(Sin(v * 40)) + .10f * SeededNoise.At((int)(u * 14), 93)), 1), (_, _, n) => n.Y < 0 ? -n : n);
        foreach (float z in (float[])[-.24f, 0, .22f]) m.Tube(Looks.Rope, [.. Enumerable.Range(0, 9).Select(i => (i / 8f - .5f) * .78f).Select(x => V(x, 1.612f - 1.15f * x * x - .55f * MathF.Max(0, -z) - .30f * MathF.Max(0, z), z - .02f))], _ => .0055f, V(1.5f, 1.1f, .7f), 5);
    }, 1);
    // Oil makes paper brown, blue, green. The clear red belongs to others.
    private static readonly Vector3[] Tints = [new(.98f, .66f, .16f), new(.80f, .27f, .06f), new(.07f, .24f, .72f), new(.22f, .46f, .09f), new(.74f, .52f, .24f), new(.27f, .09f, .20f)];

    public static IEnumerable<Action> Ahead() { foreach (var h in (House[])[Leaf, Mat]) yield return () => { while (h.Ahead()) { } }; }
    private static bool Ready(Kind kind) => Show.Still || kind switch { Kind.Leaf => !Leaf.Beside(), Kind.Mat => !Mat.Beside(), _ => !Coast.Workshop.Over[0].Beside() & !Coast.Workshop.Over[1].Beside() & !Coast.Workshop.Under.Beside() };

    /// <summary>What one person has over the head, and how far it is up.</summary>
    internal sealed class Cover(string who, int seed)
    {
        private readonly Kind _kind = Of(who); private float _up, _looked = -9; private bool _roof; private Vector3 _where; private Chore? _chore;
        public float Up => _up;
        /// <summary>Everybody notices the rain at a moment of their own, and waits a little longer until it has really stopped.</summary>
        public Chore? Task(Canvas canvas, Vector3 feet, float dt, bool free)
        {
            var falls = canvas.Scene.Weather; float much = falls == null ? 0 : MathF.Max(falls.Streaks ?? falls.Rain, _kind == Kind.Leaf ? 0 : falls.Snow * 1.3f), late = .22f + .16f * (seed % 7) / 7f; bool wants = free && much > (_up > 0 ? late * .6f : late);
            if (falls != null && (wants || _up > 0)) { if (Abs(canvas.Time - _looked) > .4f || Vector3.DistanceSquared(feet, _where) > 4) { _roof = Under(falls, feet); (_looked, _where) = (canvas.Time, feet); } wants &= !_roof && Ready(_kind); }
            if (!free || dt is < 0 or > .5f) _up = wants ? 1 : 0; else _up = Math.Clamp(_up + (wants ? dt / .9f : -dt / .7f), 0, 1); return _up > 0 ? _chore ??= Make() : null;
        }
        private Chore Make()
        {
            Action<Stance> holds = _kind switch
            {
                Kind.Paper => s => s.Hold(true, V(.125f, 1.035f, .175f), Tip, V(-.75f, 0, .60f), .95f),
                Kind.Leaf => s => s.Hold(true, V(.150f, 1.120f, .165f), V(-.20f, .97f, -.12f), V(-.70f, 0, .65f), .95f),
                _ => s => s.Leans(true, .07f).Hold(true, V(.265f, 1.500f, .115f), V(.10f, .10f, .98f), V(-.55f, .80f, 0), .85f, new(1, -.1f, .25f))
            };
            return new(6, (s, _) => s.Part(_up, holds), s => s.Part(_up, holds), _ => V(0, 1.4f, 3), (c, h) => Draws(c, h));
        }
        private static readonly Vector3 Tip = V(-.13f, .985f, -.05f);
        private void Draws(Canvas c, in Chore.Hands h)
        {
            float k = new Vector3(h.Body.M21, h.Body.M22, h.Body.M23).Length(), open = Easing.Smooth(_up), t = c.Time + seed; var way = Matrix4x4.CreateRotationY(Atan2(h.Body.M31, h.Body.M33)); var at = Matrix4x4.CreateTranslation(h.Left.Translation);
            var leans = Matrix4x4.CreateRotationX(-.05f + .018f * Sin(t * 1.3f)) * Matrix4x4.CreateRotationZ(.13f + .014f * Sin(t * .9f)) * way;
            if (_kind == Kind.Mat) { if (_up > .45f) Mat.Draw(c, h.Body, moves: true, copy: seed); return; }
            if (_kind == Kind.Leaf) { Leaf.Draw(c, Matrix4x4.CreateScale(k * 1.12f * open, k * 1.12f, k * 1.12f * open) * Matrix4x4.CreateRotationX(-.04f + .05f * Sin(t * 2.1f)) * Matrix4x4.CreateRotationZ(.22f) * way * at, moves: true, copy: seed); return; }
            float wide = 1.18f * (.10f + .90f * open); var place = Matrix4x4.CreateTranslation(0, -.18f, 0) * Matrix4x4.CreateScale(wide * k, k * 1.08f, wide * k) * leans * at; var tint = Tints[(seed * 5 + seed / 7) % Tints.Length] * (.9f + .2f * SeededNoise.At(seed, 94));
            Coast.Workshop.Over[seed / 3 % 2].Many(c, [new(place, new(tint, 1))], "over-" + who, Vector3.DistanceSquared(place.Translation, c.Eye) < 30 * 30 ? RenderPass.Both : RenderPass.Color); if (Vector3.DistanceSquared(place.Translation, c.Eye) < 16 * 16) Coast.Workshop.Under.Many(c, [new(place, Vector4.One)], "over-" + who);
        }
    }

    // A roof that the weather knows, a wall so near that its eaves reach further, or a room: from there one cannot see out on both sides of oneself. In a street one can.
    private static bool Under(Weather falls, Vector3 at)
    {
        if (People.Dry(falls, at)) return true; const float eaves = .35f, square = 16, far = 7; int x0 = (int)Floor((at.X - far) / square), x1 = (int)Floor((at.X + far) / square), z0 = (int)Floor((at.Z - far) / square), z1 = (int)Floor((at.Z + far) / square); var near = new List<Block>();
        for (int i = x0; i <= x1; i++) for (int k = z0; k <= z1; k++) foreach (var b in Ground.In(i, k).Blocks) if (b.Top > at.Y + 1.9f && b.Bottom < at.Y + 1.6f && MathF.Max(b.Half.X, b.Half.Z) > .4f && (b.Middle - at).Length() < far + b.Half.Length() && !near.Contains(b)) near.Add(b);
        bool Hits(Vector3 p, float more) { foreach (var b in near) { var (x, z) = b.Inside(p); if (Abs(x) < b.Half.X + more && Abs(z) < b.Half.Z + more) return true; } return false; }
        if (near.Count == 0) return false; if (Hits(at, eaves)) return true;
        bool Free(Vector3 way) { for (float s = .4f; s < far; s += .4f) if (Hits(at + way * s, .15f)) return false; return true; }
        for (int i = 0; i < 6; i++) { var (sin, cos) = SinCos(i * PI / 6 + .1f); var way = V(sin, 0, cos); if (Free(way) && Free(-way)) return false; }
        return true;
    }
}
