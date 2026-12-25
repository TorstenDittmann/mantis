using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// Deep snow as a shape: what lies on roofs and walls and between trodden ways, with round edges and a weight of its own. The weather only paints a thin
/// cover on whatever looks up. The normals of these meshes look sideways, so that it leaves them alone, and Art/pass/snow.glsl does the rest.
/// </summary>
internal sealed class Snow
{
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    private static ShaderMaterial Lying => field ??= Files.Surface("pass_snow").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)).With("picture", Woods.Picture(Files, "shingle"));
    /// <summary>Icicles, and whatever has been wet once too often. The red of the vertex colour is how white it is.</summary>
    public static readonly Look Ice = new("ash", default) { Own = () => Files.Surface("pass_ice").CreateMaterial(new PbrMaterial(Vector4.One, 0, .06f)) };
    public static ShaderMaterial Spring => field ??= Files.Surface("pass_spring").CreateMaterial(new PbrMaterial(new(.01f, .02f, .02f, 1), 0, .05f));

    private readonly List<Vertex> _points = []; private readonly List<uint> _corners = [];
    /// <summary>Everything added is moved by this first.</summary>
    public Matrix4x4 At = Matrix4x4.Identity;
    public int Triangles => _corners.Count / 3;
    /// <param name="keep">How many of the triangles stay.</param>
    public Mesh Done(float keep, bool ground = false) { var (points, corners) = Lean.Snow([.. _points], [.. _corners], keep, ground); return new(points, corners) { Shading = Lying }; }
    public Mesh Done() => new([.. _points], [.. _corners]) { Shading = Lying };
    private static float Dice(int k, uint s) => Maker.Dice(k, s);

    /// <summary>A normal that the weather does not take for the ground. It leans to the side to which the real one leans.</summary>
    internal static Vector3 Aside(Vector3 n) { var h = new Vector2(n.X, n.Z); h = h.LengthSquared() < 1e-6f ? Vector2.UnitX : Vector2.Normalize(h); return new(h.X * .96f, .28f, h.Y * .96f); }

    /// <summary>A sheet over a grid. What stands upright needs a heart, a point behind each place, to know its outside. The colour says how far it has melted, how much feet have pressed it, whether it is a print, and how open it is.</summary>
    public Snow Sheet(int columns, int rows, Func<float, float, Vector3> at, Func<float, float, Vector4>? color = null, Func<float, float, bool>? gone = null, Func<Vector3, Vector3>? heart = null)
    {
        uint first = (uint)_points.Count; int wide = columns + 1; var all = new Vector3[wide * (rows + 1)];
        for (int j = 0; j <= rows; j++) for (int i = 0; i <= columns; i++) all[j * wide + i] = Vector3.Transform(at(i / (float)columns, j / (float)rows), At);
        for (int j = 0; j <= rows; j++) for (int i = 0; i <= columns; i++)
        {
            var a = all[j * wide + Math.Min(i + 1, columns)] - all[j * wide + Math.Max(i - 1, 0)]; var b = all[Math.Min(j + 1, rows) * wide + i] - all[Math.Max(j - 1, 0) * wide + i]; var n = Vector3.Cross(a, b);
            n = n.LengthSquared() < 1e-14f ? Vector3.UnitY : Vector3.Normalize(n); if (heart != null ? Vector3.Dot(n, all[j * wide + i] - heart(all[j * wide + i])) < 0 : n.Y < 0) n = -n; _points.Add(new(all[j * wide + i], Aside(n), color?.Invoke(i / (float)columns, j / (float)rows) ?? new(0, 0, 0, 1), new(n.X, n.Z)));
        }
        for (int j = 0; j < rows; j++) for (int i = 0; i < columns; i++)
        {
            if (gone?.Invoke((i + .5f) / columns, (j + .5f) / rows) == true) continue; uint q = first + (uint)(j * wide + i), r = q + (uint)wide;
            // Its upper side is its front, however the grid was laid.
            var face = Vector3.Cross(all[(j + 1) * wide + i] - all[j * wide + i], all[j * wide + i + 1] - all[j * wide + i]); bool up = heart != null ? Vector3.Dot(face, all[j * wide + i] - heart(all[j * wide + i])) >= 0 : face.Y >= 0; _corners.AddRange(up ? [q, r, q + 1, q + 1, r, r + 1] : [q, q + 1, r, q + 1, r + 1, r]);
        }
        return this;
    }

    /// <summary>From 0 to 1, slower at both ends, so that round edges get enough corners.</summary>
    private static float Dense(float t) => t - .86f * Sin(Tau * t) / Tau;
    private static float Round(float d, float r) { d = 1 - Math.Clamp(d / r, 0, 1); return Sqrt(Max(0, 1 - d * d)); }

    /// <summary>A load of snow on something flat or sloping, from x0 to x1 and z0 to z1. <paramref name="under"/> is what it lies on, and <paramref name="less"/> what warmth has left of it.</summary>
    public Snow Load(float x0, float x1, float z0, float z1, Func<float, float, float> under, float thick, uint seed, Func<float, float, float>? less = null, float round = .30f)
    {
        round = Min(round, Min(x1 - x0, z1 - z0) * .48f); int columns = Math.Clamp((int)((x1 - x0) * 4.5f) + 14, 10, 80), rows = Math.Clamp((int)((z1 - z0) * 4.5f) + 14, 10, 70);
        float Left(float x, float z) => less?.Invoke(x, z) ?? 1;
        return Sheet(columns, rows, (u, v) =>
        {
            float x = float.Lerp(x0, x1, Dense(u)), z = float.Lerp(z0, z1, Dense(v)), edge = Round(Min(x - x0, x1 - x), round) * Round(Min(z - z0, z1 - z), round);
            float high = thick * edge * (1 + .30f * Maker.Wave(x * .7f, z * .7f + 3, seed) + .12f * Maker.Wave(x * 2.3f, z * 2.3f, seed + 1)) * Left(x, z);
            // The edge is never cut with a knife.
            float ox = .05f * Maker.Wave(z * 1.7f, x > (x0 + x1) / 2 ? 9 : 4, seed + 2), oz = .06f * Maker.Wave(x * 1.7f, z > (z0 + z1) / 2 ? 9 : 4, seed + 3); return new(x + ox, under(x, z) + high - .03f * (1 - edge), z + oz);
        }, (u, v) => new(1 - Smooth(.12f, .55f, Left(float.Lerp(x0, x1, Dense(u)), float.Lerp(z0, z1, Dense(v)))), 0, 0, 1), less == null ? null : (u, v) => Left(float.Lerp(x0, x1, Dense(u)), float.Lerp(z0, z1, Dense(v))) < .10f);
    }

    /// <summary>A cap on a post or a stone: a round load.</summary>
    public Snow Cap(Vector3 at, float r, float high, int seed, float deep = 0)
    {
        if (deep == 0) deep = r; return Sheet(22, 9, (u, v) => { float a = u * Tau, q = Sin(v * PI / 2), w = 1 + .10f * Maker.Wave(Cos(a) * 1.4f + seed, Sin(a) * 1.4f, 951); return at + new Vector3(Cos(a) * r * q * w, high * Cos(v * PI / 2) * (1 + .15f * Maker.Wave(Cos(a) * q * 2, Sin(a) * q * 2 + seed, 952)) - .02f * v, Sin(a) * deep * q * w); });
    }

    internal static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>Icicles along an edge. They come in groups, where the snow above melts first, and no two have the same length.</summary>
    public static void Icicles(Maker m, Vector3 a, Vector3 b, float longest, int seed, float every = .11f)
    {
        float l = Vector3.Distance(a, b); int n = (int)(l / every); for (int i = 0; i < n; i++)
        {
            float t = (i + .8f * Dice(seed * 91 + i, 955)) / n, group = Smooth(.38f, .78f, .5f + .5f * Maker.Wave(t * l * .75f, seed, 956)), long_ = longest * (.10f + .90f * group * Pow(Dice(seed * 91 + i, 957), 1.4f)); if (long_ < .05f) continue;
            var p = Vector3.Lerp(a, b, t) + new Vector3(0, .02f, .03f * (Dice(seed * 91 + i, 958) - .5f)); float r = .010f + .026f * long_ * (.7f + .6f * Dice(seed * 91 + i, 959)); int steps = Math.Clamp((int)(long_ / .05f), 4, 12);
            var path = new Vector3[steps + 1]; for (int k = 0; k <= steps; k++) { float q = k / (float)steps; path[k] = p + new Vector3(.010f * Sin(q * 5 + i), -long_ * q, .010f * Sin(q * 4 + i * 2)); }
            m.Tube(Ice, path, q => r * Pow(1 - q, .75f) * (1 + .10f * Sin(q * long_ * 95 + i)) + .0012f, new(.25f + .5f * Dice(seed * 91 + i, 960), 0, 0), 7);
        }
    }
}
