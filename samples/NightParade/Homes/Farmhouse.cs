using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>
/// The miller's house. Its front looks along +Z. On the left the earth floor with stoves, on the right the raised room with the hearth, behind it two rooms with mats.
/// One bay is 1.8 metres, the measure of a mat.
/// </summary>
internal static partial class Farmhouse
{
    public const float Ken = 1.8f, X = 6.3f, Z = 3.6f, Raised = .5f, Plate = 3.42f, Lintel = 2.32f;
    /// <summary>Where the earth floor ends and the boards begin, and where the rooms with mats begin.</summary>
    public const float Step = -.9f, Rooms = 2.7f;

    public static readonly ThatchRoof Roof = new() { Long = X + 1.18f, Deep = Z + 1.22f, Eave = 2.98f, Ridge = 8.05f, Gable = 6.25f, Top = 4.75f };

    /// <summary>One bay of a wall, with a frame of its own: X along it from its left post, Y up, Z outward.</summary>
    internal readonly struct Bay(Vector3 left, Vector3 along, Vector3 outward)
    {
        public Vector3 On(float x, float y, float z = 0) => left + along * x + new Vector3(0, y, 0) + outward * z;
        public Vector3 Along => along; public Vector3 Out => outward;
    }
    internal static Bay Front(float x, float z = Z) => new(new(x, 0, z), Vector3.UnitX, Vector3.UnitZ);
    internal static Bay Back(float x, float z = -Z) => new(new(x, 0, z), -Vector3.UnitX, -Vector3.UnitZ);
    internal static Bay Right(float z, float x = X) => new(new(x, 0, z), -Vector3.UnitZ, Vector3.UnitX);
    internal static Bay Left(float z, float x = -X) => new(new(x, 0, z), Vector3.UnitZ, -Vector3.UnitX);

    /// <summary>Splashes of rain and mud at the foot of a wall, soot under the eaves.</summary>
    /// <summary>Forty winters of smoke hang under the roof and in the corners.</summary>
    // Black near the fire. In the rooms behind the doors the loam has kept its pale colour.
    private static Vector4 Smoke(Vector3 p) { float away = Easing((Vector2.Distance(new(p.X, p.Z), new(Fire.X, Fire.Z)) - 2.6f) / 2.4f); return new(Vector3.Lerp(new(1), new(1.75f, 1.82f, 1.95f), away) * new Vector3(Sooted(p).X, Sooted(p).Y, Sooted(p).Z) * (1 + .35f * away), 1); }
    private static Vector4 Sooted(Vector3 p) => new(new Vector3(1.05f, 1, .95f) * float.Lerp(1.1f, .34f, Easing((p.Y - 1.3f + .35f * Maker.Wave(p.X * .8f + p.Z, p.Y * .5f, 74)) / 2.1f)) * (p.Y < .75f ? .7f + .3f * Easing((p.Y - .1f) / .6f) : 1), 1);
    private static Vector4 Splashed(Vector3 p)
    {
        float high = .55f + .22f * Maker.Wave(p.X * 1.7f + p.Z * 1.3f, 2, 61) + .10f * Maker.Wave(p.X * 7 + p.Z * 6, 3, 62), mud = Math.Clamp((high - p.Y) / .5f, 0, 1), under = Math.Clamp((p.Y - 2.6f) / .9f, 0, 1); var c = Vector3.Lerp(Vector3.One, new(.42f, .36f, .30f), mud * .85f) * (1 - .35f * under); return new(c, 1 - .5f * mud);
    }

    private static void Shell(Maker m, Maker fine)
    {
        Ground(m, fine);
        // Stones, a sill on them, posts, and the plate that carries the roof.
        for (float x = -X; x <= X + .1f; x += Ken) foreach (float z in (float[])[-Z, Z]) { m.Stone(Looks.Field, new(x, .02f, z), new(.46f, .30f, .42f), x + z, .7f); }
        foreach (float x in (float[])[-X, X]) for (float z = -Z + Ken; z < Z - .1f; z += Ken) m.Stone(Looks.Field, new(x, .02f, z), new(.44f, .30f, .46f), x + z * 2, .7f);
        foreach (int z in (int[])[-1, 1]) m.Timber(Looks.Smoked, new(-X - .28f, Plate + .02f, z * Z), new(X + .28f, Plate + .03f, z * Z), .19f, .26f, Vector3.UnitZ, null, .008f);
        foreach (int x in (int[])[-1, 1]) m.Timber(Looks.Smoked, new(x * X, Plate - .20f, -Z - .3f), new(x * X, Plate - .19f, Z + .3f), .18f, .24f, Vector3.UnitX, null, .008f);
        m.Timber(Looks.Damp, new(-X - .16f, .23f, -Z), new(X + .16f, .23f, -Z), .17f, .16f, Vector3.UnitZ, null, .004f); m.Timber(Looks.Damp, new(-X - .16f, .23f, Z), new(-4.5f, .23f, Z), .17f, .16f, Vector3.UnitZ, null, .004f); m.Timber(Looks.Damp, new(-2.7f, .23f, Z), new(Step, .23f, Z), .17f, .16f, Vector3.UnitZ, null, .004f);
        foreach (int x in (int[])[-1, 1]) m.Timber(Looks.Damp, new(x * X, .24f, -Z - .14f), new(x * X, .24f, Z + .14f), .17f, .16f, Vector3.UnitX, null, .004f);
        for (float x = -X; x <= X + .1f; x += Ken) foreach (int z in (int[])[-1, 1]) Post(m, x, z * Z);
        for (float z = -Z + Ken; z < Z - .1f; z += Ken) foreach (int x in (int[])[-1, 1]) Post(m, x * X, z);

        // The front from the left: a barred window, the great door, a wall with wood stacked at it, and paper doors on the veranda.
        Window(m, Front(-X), 1.20f, 2.12f); Door(m, Front(-X + Ken)); Clay(m, Front(-X + 2 * Ken));
        for (int i = 3; i < 7; i++) Over(m, Front(-X + i * Ken));
        Slides(m, Front(Step), 1.05f); Slides(m, Front(Rooms), 0);
        for (int i = 0; i < 7; i++) if (i is 2) Window(m, Back(X - i * Ken), 1.5f, 2.1f); else if (i == 5) BackDoor(m, Back(X - i * Ken)); else Clay(m, Back(X - i * Ken));
        for (int i = 0; i < 4; i++) { if (i is 1) Window(m, Left(-Z + i * Ken), 1.35f, 2.1f); else Clay(m, Left(-Z + i * Ken)); Clay(m, Right(Z - i * Ken), true); }
        Veranda(m, fine);
        Roof.Build(m, fine, 5200);
    }

    private static void Post(Maker m, float x, float z)
    {
        int seed = (int)(x * 10 + z * 100); float w = .155f + .02f * Maker.Dice(seed, 5); m.Timber(Looks.Cedar, new(x, .12f, z), new(x, Plate, z), w, w, Vector3.UnitX, new(.78f, .72f, .66f), .005f, default, .014f);
    }

    /// <summary>The floor of the yard: beaten earth round the house, and a gutter of pebbles where rain falls from the eaves.</summary>
    private static void Ground(Maker m, Maker fine)
    {
        m.Sheet(Looks.Loam, (u, v) =>
        {
            float x = (u * 2 - 1) * 10.5f, z = (v * 2 - 1) * 8.6f, ax = Max(0, Abs(x) - 7.0f), az = Max(0, Abs(z) - 4.8f), off = Sqrt(ax * ax + az * az) + .35f * Maker.Wave(x * .7f, z * .7f, 71) + .12f * Maker.Wave(x * 2.9f, z * 2.9f, 75);
            float drip = Exp(-Pow((Max(Abs(x) - Roof.Long + .1f, Abs(z) - Roof.Deep + .1f)) / .16f, 2)); return new(x, .10f - .20f * Easing((off - .42f) / .45f) - .05f * drip + .018f * Maker.Wave(x * 1.3f, z * 1.3f, 72) + .008f * Maker.Wave(x * 4, z * 4, 73) + Rise(x, z) * Easing(off / 1.0f), z);
        }, m.Coarse ? 26 : 62, m.Coarse ? 22 : 52, Vector3.UnitY, (u, v) => default, (u, v) => { float x = Abs(u * 2 - 1) * 10.5f, z = Abs(v * 2 - 1) * 8.6f; bool dry = x < Roof.Long - .15f && z < Roof.Deep - .15f; return dry ? new(1.15f, 1.12f, 1.06f, 1) : new(.66f, .62f, .56f, .6f); });
        // Its edge is held by stones from the pond, sunk in, some of them gone.
        for (int i = 0; i < 118; i++)
        {
            float all = (7.35f + 5.15f) * 4, t = (i + .3f * Maker.Dice(i, 85)) / 118 * all, a = 14.7f, b = 10.3f; var p = t < a ? new Vector3(t - 7.35f, 0, 5.15f) : t < a + b ? new(7.35f, 0, t - a - 5.15f) : t < 2 * a + b ? new(t - a - b - 7.35f, 0, -5.15f) : new(-7.35f, 0, t - 2 * a - b - 5.15f); if (Maker.Dice(i, 86) > .93f || p is { Z: > 5, X: > -4.6f and < -2.6f }) continue;
            float s = .26f + .22f * Maker.Dice(i, 87); m.Stone(Looks.Field, new(p.X + .10f * (Maker.Dice(i, 88) - .5f), .03f + Rise(p.X, p.Z), p.Z + .10f * (Maker.Dice(i, 89) - .5f)), new(s * 1.35f, s * .72f, s), i * 1.7f, .6f, null, m.Coarse ? 5 : 9);
        }
        for (int i = 0; i < (fine.Coarse ? 90 : 330); i++)
        {
            float t = Maker.Dice(i, 81) * (Roof.Long + Roof.Deep) * 4, a = Roof.Long * 2, b = Roof.Deep * 2, off = (Maker.Dice(i, 82) - .5f) * .34f - .10f; var p = t < a ? new Vector3(t - Roof.Long, 0, Roof.Deep + off) : t < a + b ? new(Roof.Long + off, 0, t - a - Roof.Deep) : t < 2 * a + b ? new(t - a - b - Roof.Long, 0, -Roof.Deep - off) : new(-Roof.Long - off, 0, t - 2 * a - b - Roof.Deep);
            float s = .10f + .15f * Maker.Dice(i, 83) * Maker.Dice(i, 84); fine.Stone(Looks.Pebble, p + new Vector3(0, .062f, 0), new(s * 1.3f, s * .9f, s), i, .15f, null, fine.Coarse ? 4 : 6);
        }
    }
    /// <summary>How much higher the land lies here than under the middle of the house.</summary>
    private static float Rise(float x, float z) { var h = Homestead.Mill; var p = h.On(x, 0, z); return MantisProject.Ground.Height(p.X, p.Z) - p.Y; }
    private static float Easing(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    /// <summary>Loam between the posts from one height to another, on both sides, with a rail across it.</summary>
    internal static void Fill(Maker m, Bay b, float low, float high, bool lime = false, bool rail = true, bool inside = true)
    {
        int rows = Math.Max(2, (int)((high - low) / .22f)); m.Flat(lime ? Looks.Lime : Looks.Clay, b.On(.05f, low, .028f), b.Along * (Ken - .1f), new(0, high - low, 0), b.Out, null, inside ? 9 : 5, inside ? rows : Math.Max(2, rows / 2), .008f, Splashed); if (inside) m.Flat(Looks.Sooty, b.On(.05f, low, -.028f), b.Along * (Ken - .1f), new(0, high - low, 0), -b.Out, null, 5, rows, .008f, Smoke);
        if (rail && low < 2.2f && high > 2.4f) m.Timber(Looks.Cedar, b.On(.06f, 2.27f, .035f), b.On(Ken - .06f, 2.27f, .035f), .11f, .035f, Vector3.UnitY, new(.7f, .65f, .6f), .003f);
    }

    /// <summary>The same for a town, where walls are seen from a street: fewer nails.</summary>
    internal static void Boarding(Maker m, Bay b, float high, Look look)
    {
        float x = .06f; int i = 0; while (x < Ken - .07f)
        {
            int seed = (int)(b.On(x, 0).X * 71 + b.On(x, 0).Z * 37) + (int)(high * 10); float w = Min(.17f + .10f * Maker.Dice(seed, 6), Ken - .06f - x), gap = .003f + .004f * Maker.Dice(seed, 7);
            m.Timber(look, b.On(x + w / 2, .30f, .052f + i % 2 * .008f), b.On(x + w / 2, high - .01f, .052f + i % 2 * .006f), w - gap, .016f, b.Along, null, .0008f); x += w; i++;
        }
        m.Timber(Looks.Cedar, b.On(.05f, high, .062f), b.On(Ken - .05f, high, .062f), .06f, .055f, Vector3.UnitY, new(.7f, .64f, .58f), .002f); if (high > .8f) m.Timber(look, b.On(.06f, .62f, .078f), b.On(Ken - .06f, .62f, .078f), .045f, .022f, Vector3.UnitY, null, .002f);
    }

    /// <summary>Upright boards that keep the rain off the foot of a wall.</summary>
    private static void Boards(Maker m, Bay b, float high)
    {
        float x = .08f; int i = 0; while (x < Ken - .09f)
        {
            int seed = (int)(b.On(x, 0).X * 71 + b.On(x, 0).Z * 37); float w = Min(.17f + .10f * Maker.Dice(seed, 6), Ken - .08f - x), gap = .003f + .004f * Maker.Dice(seed, 7), sink = .012f * Maker.Dice(seed, 8);
            m.Timber(Looks.Damp, b.On(x + w / 2, .30f + sink, .052f + i % 2 * .008f), b.On(x + w / 2 + .004f * (Maker.Dice(seed, 9) - .5f), high - .01f - sink, .052f + i % 2 * .006f), w - gap, .016f, b.Along, null, .0012f); x += w; i++;
        }
        m.Timber(Looks.Cedar, b.On(.05f, high, .062f), b.On(Ken - .05f, high, .062f), .06f, .055f, Vector3.UnitY, new(.8f, .75f, .7f), .002f); m.Timber(Looks.Damp, b.On(.06f, .62f, .078f), b.On(Ken - .06f, .62f, .078f), .045f, .022f, Vector3.UnitY, null, .002f);
        for (float n = .2f; n < Ken - .1f; n += .23f) foreach (float y in (float[])[.62f]) m.Add(Looks.Steel, NailHead.Mesh, Matrix4x4.CreateFromAxisAngle(b.Along, 0) * Matrix4x4.CreateTranslation(b.On(n, y, .090f)), new(.3f, .22f, .16f));
    }
    private static readonly Solid NailHead = Solid.Sphere(.0095f, 5, 3);

    private static void Clay(Maker m, Bay b, bool lime = false) { Fill(m, b, 1.02f, Plate - .10f, lime); m.Flat(Looks.Sooty, b.On(.05f, .28f, -.028f), b.Along * (Ken - .1f), new(0, .76f, 0), -b.Out, null, 4, 3, .006f); Boards(m, b, 1.05f); }

    /// <summary>A window with square bars that no beast gets through, and paper behind them.</summary>
    private static void Window(Maker m, Bay b, float low, float high)
    {
        Boards(m, b, Min(low - .04f, 1.05f)); if (low > 1.15f) Fill(m, b, 1.02f, low, false, false); m.Flat(Looks.Sooty, b.On(.05f, .28f, -.028f), b.Along * (Ken - .1f), new(0, .76f, 0), -b.Out, null, 4, 3, .006f); Fill(m, b, high, Plate - .10f, false, false);
        foreach (float y in (float[])[low, high]) m.Timber(Looks.Cedar, b.On(.05f, y, .01f), b.On(Ken - .05f, y, .01f), .075f, .14f, Vector3.UnitY, new(.8f, .74f, .68f), .003f);
        for (float x = .135f; x < Ken - .1f; x += .098f) m.Timber(Looks.Cedar, b.On(x, low, .03f), b.On(x, high, .03f), .034f, .034f, b.Along + b.Out, new(.75f, .7f, .64f), .002f);
        Paper(m, b, .07f, low + .04f, Ken / 2 - .05f, high - low - .08f, -.045f, 2, 3, 0, 5); Paper(m, b, .62f, low + .04f, Ken / 2 - .05f, high - low - .08f, -.078f, 2, 3, 0, 9);
    }

    /// <summary>Set while only the light on the paper is made. By day it is not drawn.</summary>
    [ThreadStatic] private static Maker? Glowing;
    public static readonly House Panes = new("farmhouse-panes", (shell, _, _) => { Glowing = shell; var none = new Maker(); Window(none, Front(-X), 1.20f, 2.12f); Slides(none, Front(Step), 1.05f); Slides(none, Front(Rooms), 0); Window(none, Back(X - 2 * Ken), 1.5f, 2.1f); Window(none, Left(-Z + Ken), 1.35f, 2.1f); Glowing = null; }, 8);
    /// <summary>Where the smoke of the hearth finds its way out, at both ends of the ridge.</summary>
    public static readonly Vector3[] Vents = [new(-4.7f, 6.9f, 0), new(4.7f, 6.9f, 0)];

    /// <summary>A frame with paper on it. X and y are its lower left corner, z how far out it stands.</summary>
    internal static void Paper(Maker m, Bay b, float x, float y, float wide, float high, float z, int across, int down, float board, int seed, int only = 0)
    {
        if (Glowing is { } lit) { float low = Max(board, .03f); lit.Sheet(Looks.Lit, (u, v) => b.On(x + .032f + u * (wide - .064f), y + low + v * (high - .045f - low), z - .0045f), 5, 6, b.Out, (u, v) => new(u * wide, v * high), (u, v) => { float d = (u - .5f) * (u - .5f) * 1.6f + (v - .25f) * (v - .25f) * 1.4f, near = Exp(-Pow((b.On(x, 0).X - Fire.X) / 4.2f, 2)); return new(new Vector3(1, .92f, .84f) * (.25f + .85f * near) * (.35f + .7f * Exp(-d * 2.6f)), 1); }); return; }
        Vector3 On(float u, float v, float o = 0) => b.On(x + u, y + v, z + o); var wood = new Vector3(.80f, .68f, .56f) * (.8f + .3f * Maker.Dice(seed, 3)); const float s = .032f, t = .028f;
        // Only 1 is the wood without the paper, 2 the paper without the wood.
        if (only != 2) foreach (float u in (float[])[s / 2, wide - s / 2]) m.Timber(Looks.Hinoki, On(u, 0), On(u, high), s, t, b.Along, wood, .0008f);
        if (only != 2) foreach (float v in (float[])[.028f, high - .022f]) m.Timber(Looks.Hinoki, On(s, v), On(wide - s, v), .05f, t * .96f, Vector3.UnitY, wood, .0008f);
        if (board > 0 && only != 2) { m.Timber(Looks.Hinoki, On(s, board), On(wide - s, board), .034f, t * .96f, Vector3.UnitY, wood, .0008f); m.Timber(Looks.Hinoki, On(wide / 2, .05f), On(wide / 2, board - .015f), wide - s * 2, .008f, b.Along, wood * .85f, .0006f); }
        float foot = Max(board, .03f), rise = high - .045f - foot; if (only != 2) for (int i = 1; i <= across; i++) { float u = s + (wide - 2 * s) * i / (across + 1); m.Timber(Looks.Hinoki, On(u, foot, .004f), On(u, high - .045f, .004f), .0125f, .017f, b.Along, wood, .0004f); }
        if (only != 2) for (int i = 1; i <= down; i++) { float v = foot + rise * i / (down + 1); m.Timber(Looks.Hinoki, On(s, v, .006f), On(wide - s, v, .006f), .0125f, .015f, Vector3.UnitY, wood, .0004f); }
        if (only == 1) return;
        // One sheet for each row, a little loose between the bars, and here and there a hole that a finger has made or a patch in the shape of a leaf.
        int hole = Maker.Dice(seed, 11) > .55f ? (int)(Maker.Dice(seed, 12) * (across + 1) * (down + 1)) : -1, cells = across + 1; float cw = (wide - 2 * s) / cells, ch = rise / (down + 1); int fine = hole < 0 ? 2 : 7;
        m.Sheet(Looks.Paper, (u, v) => { float pu = u * cells % 1, pv = v * (down + 1) % 1; return On(s + u * (wide - 2 * s), foot + v * rise, -.006f - .0022f * Sin(PI * pu) * Sin(PI * pv) * Maker.Dice((int)(u * cells) * 7 + (int)(v * (down + 1)) + seed, 13)); }, cells * fine, (down + 1) * fine, -b.Out, (u, v) => new(u * wide + seed * .37f, v * rise + seed * .21f), (u, v) => new(Vector3.One * (1 - .10f * Maker.Dice((int)(v * (down + 1) * .999f) + seed * 3, 14)), 1), null,
            (u, v) => { if (hole < 0) return false; int cx = (int)(u * cells), cy = (int)(v * (down + 1)); if (cy * cells + cx != hole) return false; float dx = u * cells - cx - .5f, dy = v * (down + 1) - cy - .45f; return dx * dx + dy * dy * 1.4f < .045f + .03f * Maker.Dice(cx + (int)(u * 90) + (int)(v * 90) * 7, 15); });
        for (int i = 0; i < 2; i++) if (Maker.Dice(seed + i, 16) > .5f) { float px = s + cw * (.3f + (across) * Maker.Dice(seed + i, 17)), py = foot + ch * (.4f + down * .6f * Maker.Dice(seed + i, 18)); m.Sheet(Looks.Sheet, (u, v) => { float a = u * Tau, r = v * .035f * (1 + .28f * Cos(a * 5)); return On(px + r * Cos(a), py + r * Sin(a), -.0095f); }, 25, 2, -b.Out, (u, v) => new(u * .1f, v * .1f), (_, _) => new(.95f, .9f, .8f, 1)); }
    }

    /// <summary>Four paper doors in two tracks over two bays. Open is how far the first is pushed aside.</summary>
    private static void Slides(Maker m, Bay b, float open)
    {
        for (int i = 0; i < 4; i++) { float x = .08f + i * .867f, z = i % 2 == 0 ? .03f : -.01f; if (i == 0) x += open * .83f; Paper(m, b, x, Raised + .035f, .90f, Lintel - Raised - .075f, z, 3, 6, .34f, (int)(b.On(0, 0).X * 10) + i * 7 + 100); }
        m.Timber(Looks.Floor, b.On(.05f, Raised - .02f, 0), b.On(2 * Ken - .05f, Raised - .02f, 0), .17f, .11f, b.Out, null, .001f);
    }

    /// <summary>What is above a door: a lintel, then loam up to the plate.</summary>
    private static void Over(Maker m, Bay b) { m.Timber(Looks.Smoked, b.On(-.02f, Lintel + .03f, 0), b.On(Ken + .02f, Lintel + .03f, 0), .15f, .12f, b.Out, null, .003f); Fill(m, b, Lintel + .09f, Plate - .1f, false, false); }

    /// <summary>The great door: planks on battens, pushed to the left before the window. A small door is cut into it for bad weather.</summary>
    private static void Door(Maker m, Bay b)
    {
        Over(m, b); m.Timber(Looks.Damp, b.On(0, .16f, 0), b.On(Ken, .16f, 0), .16f, .07f, b.Out, new(1.3f, 1.2f, 1.1f), .006f); float x0 = -1.06f; Vector3 On(float x, float y, float z = 0) => b.On(x0 + x, y, .135f + z);
        for (int i = 0; i < 6; i++) m.Timber(Looks.Cedar, On(.14f + i * .272f, .22f), On(.14f + i * .272f, 2.30f), .266f, .026f, b.Along, new(.82f, .74f, .66f), .002f);
        foreach (float y in (float[])[.34f, .92f, 1.55f, 2.18f]) { m.Timber(Looks.Cedar, On(0, y, .03f), On(1.64f, y, .03f), .085f, .034f, Vector3.UnitY, new(.66f, .6f, .54f), .002f); for (int i = 0; i < 6; i++) foreach (float s in (float[])[-.02f, .02f]) m.Add(Looks.Iron, NailHead.Mesh, Matrix4x4.CreateScale(1.7f, 1.7f, 1) * Matrix4x4.CreateTranslation(On(.14f + i * .272f + s, y - s * .6f, .048f))); }
        foreach (float x in (float[])[.02f, 1.62f]) m.Timber(Looks.Cedar, On(x, .20f, .006f), On(x, 2.32f, .006f), .06f, .05f, b.Along, new(.7f, .64f, .58f), .002f);
        m.Timber(Looks.Smoked, b.On(-Ken + .1f, 2.40f, .13f), b.On(Ken - .1f, 2.40f, .13f), .10f, .09f, b.Out, null, .003f); m.Timber(Looks.Damp, b.On(-Ken + .1f, .17f, .13f), b.On(Ken - .1f, .17f, .13f), .10f, .07f, b.Out, null, .003f);
        // A hand has pulled here ten thousand times.
        m.Turned(Looks.Iron, On(1.50f, 1.12f, .035f), [new(0, 0), new(.030f, 0), new(.034f, .004f), new(.030f, .008f), new(0, .008f)], null, 20, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2)); m.Cord(Looks.Rope, .006f, On(1.50f, 1.12f, .05f), On(1.47f, 1.02f, .06f), On(1.50f, .94f, .055f), On(1.53f, 1.02f, .06f), On(1.50f, 1.12f, .05f));
    }

    /// <summary>The back door, away from the pond. Somebody has nailed three planks across it, not long ago: the wood is still yellow.</summary>
    private static void BackDoor(Maker m, Bay b)
    {
        Over(m, b); m.Timber(Looks.Damp, b.On(0, .2f, 0), b.On(Ken, .2f, 0), .16f, .1f, b.Out, null, .004f);
        for (int i = 0; i < 7; i++) m.Timber(Looks.Cedar, b.On(.17f + i * .243f, .26f, 0), b.On(.17f + i * .243f, Lintel - .03f, 0), .238f, .026f, b.Along, new(.8f, .72f, .64f), .002f);
        foreach (float y in (float[])[.5f, 1.3f, 2.1f]) m.Timber(Looks.Cedar, b.On(.06f, y, -.035f), b.On(Ken - .06f, y, -.035f), .08f, .04f, Vector3.UnitY, new(.6f, .54f, .48f), .002f);
        foreach (var (y0, y1) in ((float, float)[])[(.72f, .94f), (1.36f, 1.22f), (1.78f, 1.95f)]) { m.Timber(Looks.Clean, b.On(-.12f, y0, .098f), b.On(Ken + .10f, y1, .098f), .15f, .024f, Vector3.UnitY, null, .002f); foreach (float x in (float[])[0, .04f, Ken - .03f, Ken + .02f]) m.Add(Looks.Iron, NailHead.Mesh, Matrix4x4.CreateScale(1.8f, 1.8f, 1.2f) * Matrix4x4.CreateTranslation(b.On(x, float.Lerp(y0, y1, x / Ken) + (x is 0 or > 1.8f ? .03f : -.03f), .112f))); }
    }

    /// <summary>The veranda: five long boards, silver outside and dark where people sit, on short posts, with a stone to step up.</summary>
    private static void Veranda(Maker m, Maker fine)
    {
        float x0 = Step - .10f, x1 = X + .12f;
        for (int i = 0; i < 5; i++) for (int part = 0; part < 2; part++) { float cut = x0 + (x1 - x0) * (i % 2 == 0 ? .52f : .40f), a = part == 0 ? x0 - .02f * Maker.Dice(i, 91) : cut + .002f, b = part == 0 ? cut - .002f : x1 + .03f * Maker.Dice(i, 92), z = Z + .19f + i * .172f; m.Timber(i < 4 ? Looks.Floor : Looks.Cedar, new(a, Raised - .035f - .003f * i, z), new(b, Raised - .035f - .003f * i, z), .168f, .036f, Vector3.UnitZ, i < 3 ? new(1.25f, 1.12f, 1) : i == 3 ? new(1.45f, 1.36f, 1.26f) : new(.78f, .72f, .66f), .0016f); }
        m.Timber(Looks.Damp, new(x0, Raised - .115f, Z + .86f), new(x1, Raised - .115f, Z + .86f), .10f, .12f, Vector3.UnitZ, null, .004f);
        for (int i = 0; i < 5; i++) { float x = x0 + .12f + i * (x1 - x0 - .24f) / 4; m.Stone(Looks.Field, new(x, .06f, Z + .86f), new(.34f, .20f, .30f), i, .6f); m.Timber(Looks.Damp, new(x, .12f, Z + .86f), new(x, Raised - .17f, Z + .86f), .10f, .10f, null, null, .004f); m.Timber(Looks.Damp, new(x, Raised - .09f, Z + .05f), new(x, Raised - .09f, Z + .84f), .07f, .07f, Vector3.UnitX, null, .003f); }
        // The stone that everybody steps on. Its middle is worn bright.
        m.Slab(Looks.Granite, new(.15f, .09f, Z + 1.30f), new(1.14f, .36f, .56f), .05f, new(1.1f, 1.08f, 1.04f));
        // Rain shutters stand in their box at the right end.
        for (int i = 0; i < 4; i++) m.Timber(Looks.Cedar, new(X - .68f + i * .21f, Raised + .02f, Z + .13f), new(X - .68f + i * .21f, Lintel - .02f, Z + .13f), .205f, .018f, Vector3.UnitX, null, .0012f); foreach (float y in (float[])[Raised + .12f, 1.4f, Lintel - .14f]) m.Timber(Looks.Cedar, new(X - .80f, y, Z + .15f), new(X + .07f, y, Z + .15f), .05f, .03f, Vector3.UnitY, new(.7f, .65f, .6f), .0015f);
        // Posts under the edge of the roof.
        foreach (float x in (float[])[Step - .06f, Rooms, X + .06f]) { float top = Roof.Under(x, Z + .86f) - .16f; m.Stone(Looks.Field, new(x, .06f, Z + 1.0f), new(.34f, .22f, .34f), x, .6f); m.Log(Looks.Cedar, new(x, .14f, Z + 1.0f), new(x, top - .02f, Z + .98f), .066f, .055f, new(.02f, 0, 0), new(.74f, .68f, .62f), .05f); }
        m.Log(Looks.Cedar, new(Step - .4f, Roof.Under(0, Z + .98f) - .13f, Z + .98f), new(X + .5f, Roof.Under(0, Z + .98f) - .13f, Z + .98f), .066f, .058f, default, new(.7f, .64f, .58f), .04f);
    }

    /// <summary>Round rafters tied with straw rope, and canes across them that hold the reed. One sees them from inside and under the eaves.</summary>
    /// <param name="inside">Gets the laths and cords that nobody sees from the yard.</param>
    internal static void Rafters(Maker m, Maker inside, ThatchRoof Roof, float X, float Z)
    {
        bool a0 = m.Spare, b0 = inside.Spare; m.Spare = inside.Spare = true;
        for (int z = -1; z <= 1; z += 2)
        {
            for (float x = -X + .3f; x <= X; x += .9f) { if (Abs(x) > X - 1.3f) { float end = (Roof.Long - .22f - Abs(x)) * 2.5f; var a = new Vector3(x, Roof.Under(x, Z + .95f) - .085f, z * (Z + .95f)); float top = Z + .95f - Math.Clamp(end * .8f, .8f, 3); m.Log(Looks.Smoked, a, new(x, Roof.Under(0, top) - .09f, z * top), .055f, .045f, default, null, .05f, 9); continue; } m.Log(Looks.Smoked, new(x, Roof.Under(0, Z + .95f) - .085f, z * (Z + .95f)), new(x, Roof.Under(0, .06f) - .13f, z * .06f), .068f, .048f, default, null, .05f, 9); }
            for (float d = Z + .88f; d > .2f; d -= .36f) { float y = Roof.Under(0, d) - .022f, reach = Min(Roof.Long - .35f, Roof.Top - .5f + (Roof.Gable - Roof.Eave + .001f > (Roof.Deep - .22f - d) * 1.1f ? (1 - (y - Roof.Eave + Roof.Thick) / (Roof.Gable - Roof.Eave)) * (Roof.Long - Roof.Top) : 0)); (d < Z - .1f ? inside : m).Tube(Looks.Cane, [new(-reach, y, z * d), new(reach, y, z * d)], _ => .022f, null, 5); }
            for (float x = -X + .3f; x <= X - 1.3f; x += .9f) if (Abs(x) <= X - 1.3f) foreach (float d in (float[])[Z + .02f, Z + .88f, 2.0f, .92f]) (d < Z ? inside : m).Lash(Looks.Rope, new(x, Roof.Under(0, d) - .07f, z * d), Vector3.Normalize(new(0, 1.05f, -z)), .060f, .007f, 3, d < Z + .5f);
        }
        for (int x = -1; x <= 1; x += 2)
        {
            float run = (Roof.Gable - Roof.Eave) / (Roof.Long - Roof.Top); float Under(float d) => Roof.Eave - Roof.Thick + (Roof.Long - .22f - d) * run;
            for (float z = -Z + .3f; z <= Z; z += .9f) { float d = Roof.Long - .32f, top = Max(Roof.Top - .5f, Roof.Long - .4f - (Z + 1 - Abs(z)) * 1.1f / run); m.Log(Looks.Smoked, new(x * d, Under(d) - .085f, z), new(x * top, Under(top) - .09f, z), .055f, .045f, default, null, .05f, 9); }
            for (float d = Roof.Long - .34f; d > Roof.Top - .4f; d -= .24f) { float half = Roof.Deep - .4f - (Under(d) - Under(Roof.Long - .22f)) / 1.1f; if (half > .3f) (d < X - .1f ? inside : m).Tube(Looks.Cane, [new(x * d, Under(d) - .022f, -half), new(x * d, Under(d) - .022f, half)], _ => .022f, null, 5); }
        }
        m.Spare = a0; inside.Spare = b0;
    }
}
