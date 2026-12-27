using System.Numerics;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;

namespace MantisProject.Great;

/// <summary>
/// What the ape wears without knowing it: the red silk cords of the brides it has kept, wound into locks of its mane, a lacquer comb that one of them
/// put there, and the leaves of its forest.
/// </summary>
internal static class ApeFinds
{
    public const int Silk = 6, Leaf = 7, Lacquer = 8, Straw = 9;

    /// <summary>The locks with a cord, and how far down each it sits.</summary>
    private static readonly (int Lock, float Down)[] Cords = [(1, .20f), (6, .24f), (8, .14f)];

    /// <summary>Where the cord of a lock holds the hair together, if it has one.</summary>
    public static (Vector3 At, Vector3 Way)? Tied(int chain)
    {
        foreach (var (l, down) in Cords) if (l == chain) { var (at, way) = Locks[l]; var away = Vector3.Normalize(new Vector3(way.X, 0, way.Z)); return (at + way * down + away * .150f, way); } return null;
    }

    public static void Add(Flesh flesh, IReadOnlyList<(Vector3 At, Vector3 Out, Vector3 Way, Hold Hold, float Dice)> spots)
    {
        foreach (var (l, _) in Cords)
        {
            var (at, way) = Tied(l)!.Value; var x = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitX + Vector3.UnitZ * .3f)); var y = Vector3.Cross(way, x); var away = Vector3.Normalize(new Vector3(way.X, 0, way.Z)); var hold = new Hold(Mane + l * 2 + 1, 1);
            // The lock that it holds together is a thick strand of its own.
            flesh.Sheet(7, 9, true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = v < .42f ? .062f - .022f * Smooth(.05f, .42f, v) : .040f + .030f * Smooth(.42f, .62f, v); r *= Sqrt(Max(0, 1 - Pow(v, 6))); return at + (x * cos + y * sin) * r + way * ((v - .42f) * .46f) - away * (.10f * Smooth(.3f, 0, v)); }, (_, _) => hold, (u, v) => new(.8f, u, Straw, v), new(.3f, .46f));
            // Three turns, not one like the other.
            Tube(44, .0120f, t => { float a = t * 3.2f * Tau, r = .044f + .004f * Sin(a * .37f + l); return at + (x * Cos(a) + y * Sin(a)) * r + way * ((t - .5f) * .062f + .004f * Sin(a * 1.3f)); }, _ => hold, .55f);
            var knot = at + away * .058f; flesh.Sheet(12, 8, true, (u, v) => { var (s, c) = SinCos(-u * Tau); var (r, z) = SinCos(v * PI); return knot + (x * s * r + y * c * r) * .026f + way * z * -.024f; }, (_, _) => hold, (u, v) => new(.5f, 1, Silk, 0), new(.04f, .03f));
            for (int k = 0; k < 2; k++)
            {
                float length = .15f + .11f * Grain.At(new Vector3(l * 3.7f, k * 5.1f, 2)), side = k * 2 - 1; var across = Vector3.Normalize(Vector3.Cross(way, away)) * side;
                Vector3 Tail(float t) => knot + away * (.012f * Sin(t * PI) + .018f * t) + across * (.010f + .040f * t + .010f * Sin(t * 7 + l)) + Vector3.Normalize(way + new Vector3(0, -.8f, 0)) * length * t;
                Tube(9, .0100f, Tail, _ => hold, .2f);
                // The end has come apart into a tassel.
                var end = Tail(1); flesh.Sheet(6, 3, true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = .012f + .020f * v * (2 - v); return end + new Vector3(cos * r, -.085f * v, sin * r) * (v >= 1 ? new Vector3(.2f, 1, .2f) : Vector3.One); }, (_, _) => hold, (u, v) => new(.6f, 1, Silk, 0), new(.05f, .08f));
            }
        }

        // A comb of black lacquer with a gold wave, half out of the hair above its left ear.
        {
            var at = Head + new Vector3(-.135f, .150f, .020f); var turn = Quaternion.CreateFromYawPitchRoll(-1.05f, -.35f, .42f); var hold = new Hold(Skull, 1); Vector3 P(float x, float y, float z) => at + Vector3.Transform(new Vector3(x, y, z), turn);
            for (int side = 0; side < 2; side++) { float z = side * 2 - 1; flesh.Sheet(28, 8, false, (u, v) => { float a = u * PI; return P(Cos(a) * .066f * (1 - .72f * v), Sin(a) * .044f * (1 - v) + .004f, z * (.0058f - .0040f * Pow(1 - v, 6))); }, (_, _) => hold, (u, v) => new(u, 1, Lacquer, v), new(.13f, .04f), side == 1); }
            flesh.Sheet(28, 2, false, (u, v) => { float a = u * PI; return P(Cos(a) * .066f, Sin(a) * .044f + .004f, (v * 2 - 1) * .0019f); }, (_, _) => hold, (u, v) => new(u, 1, Lacquer, .02f), new(.13f, .004f), true);
            for (int i = 0; i < 21; i++) if (i is not (4 or 5 or 13)) { float x = (i - 10) * .0057f, l = .034f - .010f * Abs(i - 10) / 10; Tube(3, .0017f, t => P(x, .005f - l * t, 0), _ => hold, 0, 5, Lacquer); }
        }

        // Leaves that fell on it while it slept.
        foreach (var (at, out_, way, hold, dice) in spots)
        {
            float size = .060f + .030f * (dice * 17 % 1), spin = dice * 40 % 1 * Tau, curl = .15f + .5f * (dice * 91 % 1); var normal = Vector3.Normalize(out_ + new Vector3(dice * 11 % 1 - .5f, dice * 23 % 1 - .3f, dice * 37 % 1 - .5f) * .9f); var a = Vector3.Normalize(Vector3.Cross(normal, way)); var b = Vector3.Cross(normal, a);
            for (int side = 0; side < 2; side++) flesh.Sheet(28, 2, true, (u, v) =>
            {
                // Five long lobes and two small ones, as on every momiji.
                float t = u * 7, near = Abs(t - Floor(t) - .5f) * 2; int lobe = (int)t; float most = lobe switch { 3 => 1, 2 or 4 => .92f, 1 or 5 => .70f, _ => .40f }, r = v * size * (.26f + (most - .26f) * Pow(1 - near, 1.35f)), angle = spin + (u - .5f) * 5.3f; if (u is <= 0 or >= 1) r = 0;
                return at + (a * Sin(angle) + b * Cos(angle)) * r + normal * (.004f + curl * r * r / size - .10f * r * near + side * -.0006f);
            }, (_, _) => hold, (u, v) => new(dice * 7 % 1, 1, Leaf, v), new(.05f, .02f), side == 1);
        }

        void Tube(int pieces, float radius, Func<float, Vector3> line, Func<float, Hold> hold, float dust, int round = 6, int kind = Silk)
        {
            flesh.Sheet(round, pieces, true, (u, v) =>
            {
                var p = line(v); var w = Vector3.Normalize(line(Min(1, v + .01f)) - line(Max(0, v - .01f))); var x = Vector3.Normalize(Vector3.Cross(w, Abs(w.Y) < .9f ? Vector3.UnitY : Vector3.UnitX)); var y = Vector3.Cross(w, x); var (s, c) = SinCos(u * Tau); return p + (x * c + y * s) * radius * (v is <= 0 or >= 1 ? .3f : 1);
            }, (_, v) => hold(v), (u, v) => new(dust, 1, kind, .5f), new(radius * Tau, .3f));
        }
    }
}
