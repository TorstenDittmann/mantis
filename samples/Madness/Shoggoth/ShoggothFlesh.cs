using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// How a shoggoth looks: one skin of bubbles over a hull of pieces. A front that heaves, a body along a path that fills its tunnel, and arms that grow where it
/// needs them. The graphics card does all of it, see Art/shoggoth. This class only says where the pieces lie, so it never touches the rules.
/// </summary>
internal sealed class ShoggothFlesh
{
    /// <summary>A piece of a line: where it begins, which way it goes, how it bends, and how wide it is at both ends.</summary>
    internal readonly record struct Piece(Vector3 At, Vector3 Way, Vector3 Bend, float Length, float From, float To);

    /// <summary>What it looks at, and how sure it is of that, from 0 to 1.</summary>
    public Vector4 Gaze { get; set; } = new(0, 1.6f, -8, 1);
    /// <summary>Half as wide and as high as its tunnel, how square that is (2 is round), and how far tongues run ahead of it.</summary>
    public Vector4 Shape { get; set; } = new(2.3f, 2.3f, 5, 1.1f);
    /// <summary>Which share of its bubbles are eyes, and how bright it glows.</summary>
    public Vector2 Look { get; set; } = new(.35f, 1);
    /// <summary>How much it shrinks from light or fire, and how far its eyes are from bursting, both from 0 to 1.</summary>
    public Vector2 Pain { get; set; }
    /// <summary>Added to where the skin sticks. Zero sticks to the walls. Out in the open it moves with the body.</summary>
    public Vector3 Slip { get; set; }
    /// <summary>Its three big eyes: how far each is open, how brightly it throws a beam back, and how far the flesh has drawn away from it. Without it they blink as they like.</summary>
    public (float Open, float Shine, float Bare)[]? Eyes3 { get; set; }
    /// <summary>Where the big eyes are on their way about the front. As a rule that is <see cref="Flow"/>.</summary>
    public float? Phase { get; set; }
    /// <summary>How far the front has rolled on, in doublings of its bubbles.</summary>
    public float Flow { get; set; }

    /// <summary>It runs under the open sky: no tunnel gives it a form, so it swells and thins as it likes, and its arms take hold of the ground.</summary>
    public bool Open { get; set; }

    private ShaderMaterial? _skin;
    private readonly List<Instance> _body = [], _arms = []; private readonly List<Vector4> _bodyData = [], _armData = [];
    private Instance _front; private Vector4 _frontData; private bool _any;

    private static Mesh Grid(float[] along, int round, bool narrow)
    {
        var points = new Vertex[along.Length * (round + 1)]; var order = new List<uint>();
        for (int i = 0; i < along.Length; i++)
            for (int j = 0; j <= round; j++)
            {
                var (s, c) = MathF.SinCos(j * MathF.Tau / round); points[i * (round + 1) + j] = new(new(c, s, along[i]), Vector3.UnitZ, Vector4.One, new(narrow ? along[i] : 2 + along[i], j / (float)round));
                if (i + 1 < along.Length && j < round) { uint a = (uint)(i * (round + 1) + j), b = a + (uint)round + 1; order.AddRange(narrow ? [a, a + 1, b, a + 1, b + 1, b] : [a, b, a + 1, a + 1, b, b + 1]); }
            }
        return new(points, [.. order]);
    }
    // Rings lie closer together where the front bends into the wall.
    private static readonly Mesh Front = Grid([.. Enumerable.Range(0, 150).Select(i => i < 110 ? MathF.Pow(i / 110f, .8f) : 1 + (i - 110) / 39f)], 300, true), Body = Grid([.. Enumerable.Range(0, 37).Select(i => i / 36f)], 176, false), Arm = Grid([.. Enumerable.Range(0, 41).Select(i => i / 40f)], 40, false);

    private static Matrix4x4 Frame(Vector3 at, Vector3 way)
    {
        way = Vector3.Normalize(way); var side = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) > .95f ? Vector3.UnitX : Vector3.UnitY)); var up = Vector3.Cross(side, way);
        return new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, way.X, way.Y, way.Z, 0, at.X, at.Y, at.Z, 1);
    }
    // Round things have no upper side, so their skin turns as little as it can. Measured from what is above, it would snap round when a finger points up or down.
    private static readonly Vector3 Rest = -Vector3.Normalize(new(.25f, .93f, .25f)), Beside = Vector3.Normalize(Vector3.Cross(Rest, Vector3.UnitY)), Above = Vector3.Cross(Beside, Rest);
    private static Matrix4x4 Rolled(Vector3 at, Vector3 way)
    {
        way = Vector3.Normalize(way); var both = (Rest + way) / MathF.Max(1e-4f, 1 + Vector3.Dot(Rest, way)); var side = Vector3.Normalize(Beside - both * Vector3.Dot(Beside, way)); var up = Vector3.Cross(side, way);
        return new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, way.X, way.Y, way.Z, 0, at.X, at.Y, at.Z, 1);
    }
    private static Vector4 Bent(in Matrix4x4 frame, Vector3 bend, float from, float to) => new(bend.X * frame.M11 + bend.Y * frame.M12 + bend.Z * frame.M13, bend.X * frame.M21 + bend.Y * frame.M22 + bend.Z * frame.M23, from, to);

    /// <summary>Where a limb goes that is given at a place, for something that lies around a corner. Without it everything stays where it was put.</summary>
    public Func<Vector3, Matrix4x4>? Fold { get; set; }
    private Matrix4x4 Folded(in Matrix4x4 frame, Vector3 at) => Fold is { } fold ? frame * fold(at) : frame;

    public void Begin() { _body.Clear(); _bodyData.Clear(); _arms.Clear(); _armData.Clear(); _prints.Clear(); _crumbs.Clear(); _any = false; }
    /// <summary>The front, with its rim at a point in the middle of the tunnel.</summary>
    public void Head(Vector3 at, Vector3 way, float deep = 1.5f, float scale = 1, Vector3 swing = default) { var frame = Frame(at, way); _front = new(frame, Bent(frame, swing, .96f, Phase ?? Flow)); _frontData = new(0, deep, Flow, scale); _any = true; }
    public void Add(in Piece p, float scale = 1) { var frame = Frame(p.At, p.Way); _body.Add(new(frame, Bent(frame, p.Bend, p.From, p.To))); _bodyData.Add(new(1, p.Length, Flow, scale)); }
    /// <param name="before">How much of the arm lies before this piece, in metres.</param>
    public void Limb(in Piece p, bool tip, float scale, float before = 0) { var frame = Rolled(p.At, p.Way); _arms.Add(new(Folded(frame, p.At + Vector3.Normalize(p.Way) * p.Length * .5f), Bent(frame, p.Bend, p.From, p.To))); _armData.Add(new(tip ? 3 : 2, p.Length, before, scale)); }

    /// <summary>An eye that looks out of an arm.</summary>
    public void Eye(Vector3 at, Vector3 way, float wide, float open) { var frame = Frame(at, way); _arms.Add(new(Folded(frame, at), new(0, 0, wide, wide))); _armData.Add(new(4, wide, open, 1)); }

    // Where an arm has held on, there is a wet print of it, and crumbs fall from the rock.
    private readonly List<Instance> _prints = [], _crumbs = [];
    private static readonly Mesh Splat = Splash(), Crumb = Chip(); private static readonly Vector4[] Wet = [.. Enumerable.Repeat(new Vector4(2, 0, 0, 0), 64)];
    // A splinter of slate: flat, with six uneven corners.
    private static Mesh Chip()
    {
        Vector3[] p = [new(.55f, .05f, .1f), new(-.6f, -.05f, .05f), new(.1f, .24f, -.1f), new(-.05f, -.22f, .08f), new(.15f, .02f, .62f), new(-.2f, .06f, -.5f)]; int[] f = [0, 2, 4, 2, 1, 4, 1, 3, 4, 3, 0, 4, 2, 0, 5, 1, 2, 5, 3, 1, 5, 0, 3, 5]; var v = new List<Vertex>();
        for (int i = 0; i < f.Length; i += 3) { Vector3 a = p[f[i]], b = p[f[i + 1]], c = p[f[i + 2]], n = Vector3.Normalize(Vector3.Cross(b - a, c - a)); if (Vector3.Dot(n, a + b + c) < 0) { (b, c) = (c, b); n = -n; } foreach (var x in new[] { a, b, c }) v.Add(new(x, n, new(.2f, 0, 0, 1), default)); } return new([.. v], [.. Enumerable.Range(0, v.Count).Select(i => (uint)i)]);
    }
    private static Mesh Splash()
    {
        const int rings = 7, round = 90; var points = new List<Vertex>(); var order = new List<uint>();
        for (int i = 0; i <= rings; i++) for (int j = 0; j <= round; j++)
        {
            float t = i / (float)rings, a = j * MathF.Tau / round, far = .17f + .02f * MathF.Sin(a * 7) + .015f * MathF.Sin(a * 11 + 2); for (int f = 0; f < 5; f++) { float off = MathF.IEEERemainder(a - (f - 2) * .62f, MathF.Tau); far += (.26f + .10f * MathF.Sin(f * 2.7f)) * MathF.Exp(-off * off / .018f); }
            // It bulges at the edge like every drop.
            var (s, c) = MathF.SinCos(a); float high = .022f * MathF.Sqrt(MathF.Max(0, 1 - t * t * t)); points.Add(new(new(s * far * t, c * far * t, high), Vector3.Normalize(new(s * t * t * .8f, c * t * t * .8f, 1.02f - t * t * .6f)), Vector4.One, new(s * t, c * t))); if (i < rings && j < round) { uint b = (uint)(i * (round + 1) + j), d = b + round + 1; order.AddRange([b, d + 1, d, b, b + 1, d + 1]); }
        }
        return new([.. points], [.. order]);
    }
    private void Print(Vector3 at, Vector3 inward, Vector3 ahead, float size) { var side = Vector3.Normalize(Vector3.Cross(ahead, inward)); ahead = Vector3.Cross(inward, side); if (_prints.Count < 64) _prints.Add(new(new(side.X * size, side.Y * size, side.Z * size, 0, ahead.X * size, ahead.Y * size, ahead.Z * size, 0, inward.X, inward.Y, inward.Z, 0, at.X, at.Y, at.Z, 1), Vector4.One)); }
    /// <summary>Crumbs that broke off some seconds ago and fall to the floor.</summary>
    private void Crumble(Vector3 at, Vector3 inward, float floor, float since, int seed)
    {
        if (since is <= 0 or > 2.5f) return;
        for (int i = 0; i < 9; i++)
        {
            float a = seed * 3.7f + i * 2.4f, b = MathF.Sin(a * 5.1f); var from = at + new Vector3(MathF.Sin(a), .6f * b, MathF.Cos(a)) * .22f; float size = .03f + .07f * MathF.Abs(MathF.Sin(a * 3.3f)), low = floor + size * .4f; var fast = inward * (.5f + .6f * MathF.Abs(b)) + new Vector3(MathF.Sin(a), .4f * b, MathF.Cos(a)) * .7f;
            // Where it lands it stays, turned as it came.
            float t = MathF.Min(since, (fast.Y + MathF.Sqrt(fast.Y * fast.Y + 19.6f * MathF.Max(0, from.Y - low))) / 9.8f); var p = from + fast * t; p.Y = MathF.Max(low, p.Y - 4.9f * t * t);
            _crumbs.Add(new(Matrix4x4.CreateScale(size, size * .7f, size * 1.2f) * Matrix4x4.CreateFromYawPitchRoll(a * 3 + t * 9, a + t * 7, a * 2) * Matrix4x4.CreateTranslation(p), Vector4.One));
        }
    }

    /// <summary>An arc that begins at a point in a direction and ends at another point. Pieces that follow each other this way have no kinks.</summary>
    public static Piece Arc(Vector3 from, Vector3 way, Vector3 to, float wide, float end, out Vector3 leaves)
    {
        way = Vector3.Normalize(way); var chord = to - from; float far = chord.Length(); if (far < 1e-3f) { leaves = way; return new(from, way, default, 1e-3f, wide, end); }
        float ahead = Vector3.Dot(chord, way); var side = chord - way * ahead; float off = side.Length(); if (off < 1e-3f * far) { leaves = way; return new(from, way, default, far, wide, end); }
        float curve = 2 * off / (far * far), turn = 2 * MathF.Atan2(off, ahead); side /= off; leaves = way * MathF.Cos(turn) + side * MathF.Sin(turn); return new(from, way, side * curve, turn / curve, wide, end);
    }

    /// <summary>
    /// All of it on a line through its tunnel. It gathers itself and throws itself forward, over and over, it swings its outer side round a bend, and it pulls
    /// itself along with arms that it throws ahead onto the rock and swallows again when it gets there.
    /// </summary>
    /// <param name="line">A point on the floor of the tunnel, some metres ahead of its nose, or behind it below zero.</param>
    /// <param name="went">How far it has come, in metres. The arms know from this where they hold on.</param>
    /// <param name="beat">How often it has thrown itself forward. Whoever changes its speed adds this up, about 1.1 and .12 for each metre per second.</param>
    /// <param name="free">How far ahead there is room for arms.</param>
    public (Vector3 Rim, Vector3 Way) Pose(Func<float, Vector3> line, float went, float speed, float beat, float seconds, float body, float free)
    {
        // The rim of the front lies a little behind its nose.
        var up = new Vector3(0, Shape.Y, 0); var rim = line(-1.3f); var way = Vector3.Normalize(rim - line(-2.6f)); var on = line(2.2f) - line(-.4f); on = on.LengthSquared() > .01f ? Vector3.Normalize(on) : way; var turn = on - way * Vector3.Dot(on, way); float sharp = MathF.Min(1, turn.Length() * 1.5f);
        float stroke = beat - MathF.Floor(beat), throw_ = stroke < .3f ? stroke / .3f : 1 - (stroke - .3f) / .7f; throw_ *= throw_ * (3 - 2 * throw_);
        Head(rim + up + way * (throw_ - .5f) * MathF.Min(.9f, .15f + speed * .16f), way, 1.3f + .5f * throw_, 1, turn.LengthSquared() > 1e-5f ? -Vector3.Normalize(turn) * sharp : default);
        int pieces = Math.Max(1, (int)(body / 2.4f)); var at = rim - way * 1.3f;
        // In the open a swelling runs back along it with every pull, and it ends in a tail that drags over the ground.
        float Wide(int i) => !Open || i == 0 ? 1 : (1 + .20f * MathF.Sin(i * 1.9f - beat * 3.1f)) * MathF.Sqrt(MathF.Max(.02f, 1 - MathF.Pow(i / (pieces + .15f), 2.4f)));
        for (int i = 0; i < pieces; i++) { var to = line(-2.6f - (i + 1) * 2.4f); if ((to - at).LengthSquared() < .01f) break; var leave = Vector3.Normalize(to - at + (i == 0 ? -way : Vector3.Normalize(at - line(-2.6f - (i - 1) * 2.4f))) * 1.2f); Add(Arc(at + up * Wide(i), leave, to + up * Wide(i + 1), Wide(i), Wide(i + 1), out _)); at = to; }
        const float every = 1.15f, far = 4.7f; float calm = 1 - Pain.X;
        for (int k = (int)MathF.Ceiling((went - .4f) / every); k * every < went + far; k++)
        {
            float d = k * every - went, room = Math.Clamp((free - d) * 1.5f, 0, 1); if (room <= 0) continue;
            // Shot out, held, and swallowed. Every one goes to another side of the tunnel.
            float share = Math.Clamp((far - d) / 1.1f, 0, 1); share = 1 - (1 - share) * (1 - share); share *= room; float held = Math.Clamp((share - .85f) / .15f, 0, 1); share *= calm;
            float angle = k * 2.399f + .5f * MathF.Sin(k * 7.7f); var ahead = line(d + .3f) - line(d - .3f); ahead = ahead.LengthSquared() > 1e-4f ? Vector3.Normalize(ahead) : way; var side = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)); var over = Vector3.Cross(side, ahead);
            var (s, c) = MathF.SinCos(angle); float n = Shape.Z, wide = MathF.Pow(MathF.Pow(MathF.Abs(c), n) + MathF.Pow(MathF.Abs(s), n), -1 / n); var outward = side * c + over * s; var hold = Open ? line(d) + side * c * Shape.X * 1.35f + new Vector3(0, .12f, 0) : line(d) + up + outward * wide * (Shape.X - .10f);
            // The rock keeps what it has touched, also when it draws the arm back. Crumbs fall by the way it goes, so when it stands there are none, or they would hang in the air.
            if (held > 0 && !Open) { var wall = -Vector3.Normalize(side * MathF.Pow(MathF.Abs(c * wide), n - 1) * MathF.Sign(c) + over * MathF.Pow(MathF.Abs(s * wide), n - 1) * MathF.Sign(s)); float since = (far - 1.1f - d) / MathF.Max(speed, 2); Print(hold + outward * wide * .07f, wall, ahead, held * (1.1f + .5f * MathF.Min(1, since * 1.5f))); if (speed > .4f) Crumble(hold, wall, line(d).Y, since, k); }
            if (share < .04f) continue;
            var side0 = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var root = rim + up + way * .1f + (side0 * c + Vector3.Cross(side0, way) * s) * wide * Shape.X * .60f; var tip = Vector3.Lerp(root, hold, share); if ((tip - root).Length() < .5f) continue;
            float thick = .19f + .09f * MathF.Abs(MathF.Sin(k * 3.1f)); var middle = Vector3.Lerp(root, tip, .5f) - outward * ((.30f + .25f * MathF.Sin(k * 4.3f)) * share) + side * (.35f * MathF.Sin(k * 5.9f) + .12f * MathF.Sin(seconds * 5 + k * 2) * (1.2f - share)); var upper = Arc(root, way - outward * .25f, middle, thick * 1.7f, thick * .85f, out var leaves); Limb(upper, false, .16f); var lower = Arc(middle, leaves, tip, thick * .85f, thick * .42f, out leaves); Limb(lower, true, .16f, upper.Length); float all = upper.Length + lower.Length;
            // It splays on the rock and holds on with fingers.
            float grip = Math.Clamp((share - .85f) / .15f, 0, 1); if (grip <= 0) continue; var along = Vector3.Normalize(Vector3.Cross(outward, ahead));
            for (int f = 0; f < 5; f++) { var (fs, fc) = MathF.SinCos((f - 2) * .62f + .3f * MathF.Sin(k * 5.3f + f * 2.9f)); var to = ahead * fc + along * fs; float reach = (.75f + .60f * MathF.Abs(MathF.Sin(k * 1.7f + f * 4.1f))) * grip; Limb(Arc(tip - leaves * .16f, leaves + to * .5f, tip + to * reach + outward * .07f, thick * .24f, thick * .05f, out _), true, .045f, all + f * 7); }
        }
        return (rim + up, way);
    }

    // The threads about the eye of the feeler: where round it, how long, how thick, and whether it feels (0), hangs limp (1) or lies against the arm (2).
    private static readonly (float Angle, float Long, float Thick, int Kind)[] Feelers = [(.35f, .34f, .019f, 0), (1.25f, .09f, .027f, 0), (2.05f, .25f, .016f, 1), (2.75f, .36f, .021f, 1), (3.95f, .16f, .024f, 1), (4.75f, .22f, .015f, 1), (5.55f, .30f, .023f, 2), (.95f, .24f, .018f, 2)];

    /// <summary>One thin arm that comes over the heads of whatever stands between, stops before a face, and looks at it, see <see cref="Shoggoth.Feel"/>.</summary>
    public void Feeler(Vector3 rim, Vector3 face, float floor, float age, float seconds, List<LocalLight> lights)
    {
        const float comes = Shoggoth.Comes / 60f, looks = Shoggoth.Looks / 60f, goes = Shoggoth.Goes / 60f; static float Ease(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
        // It comes in three pulls, each shorter than the one before, and goes in one.
        float t = Math.Clamp(age / comes, 0, 1), share = age < comes ? .45f * Ease(t / .4f) + .33f * Ease((t - .36f) / .34f) + .22f * Ease((t - .68f) / .32f) : 1 - Ease((age - comes - looks) / goes); if (share < .02f) return;
        var to = face - rim; to.Y = 0; float far = to.Length(); if (far < 2.2f) return; to /= far; var side = Vector3.Cross(to, Vector3.UnitY); float since = age - comes, open = Ease((since - .25f) / .35f) * (1 - Ease((since - looks + .3f) / .3f));
        // A last slow half step toward him while it looks, and its head turns as if it listened with it.
        float near = 1.02f - .26f * Ease((since - 1) / 1.4f), sway = 1 - .75f * open; var root = rim + to * (Shape.X * .55f) + Vector3.UnitY * .5f; var end = face - to * near + new Vector3(0, -.05f + .035f * MathF.Sin(seconds * 1.9f), 0) + side * (.16f * MathF.Sin(seconds * 1.3f) * sway);
        var over = Vector3.Lerp(root, end, .55f) with { Y = MathF.Max(floor + 2.75f, end.Y + .5f) }; over += side * .35f * MathF.Sin(seconds * .8f + 1); end = Vector3.Lerp(root, end, share) with { Y = float.Lerp(root.Y, end.Y, share) + .5f * MathF.Sin(share * MathF.PI) }; over = Vector3.Lerp(root, over, share);
        var upper = Arc(root - to * .5f, to + Vector3.UnitY * .5f, over, .30f, .135f, out var leaves); Limb(upper, false, .2f); var lower = Arc(over, leaves, end, .135f, .105f, out var way); Limb(lower, false, .2f, upper.Length);
        // The tip swells round the eye like a lip, and thin fingers stand about it, feel the air, and bend toward him.
        var look = Vector3.Normalize(face - end); var ahead = Vector3.Normalize(Vector3.Lerp(way, look, .85f)); Limb(new(end - ahead * .30f, ahead, default, .27f, .10f, .165f), false, .06f, upper.Length + lower.Length); Eye(end - ahead * .075f, look, .122f, .02f + .98f * open);
        var up = Vector3.Normalize(Vector3.UnitY - ahead * ahead.Y); var right = Vector3.Cross(ahead, up);
        // Rolls of flesh lie round the eye, no two alike, and draw apart when it opens.
        for (int l = 0; l < 6; l++)
        {
            float a = l * 1.047f + .3f * MathF.Sin(l * 4.7f), wide = .108f + .016f * open + .008f * MathF.Sin(seconds * 2.1f + l * 1.7f), thick = .034f + .014f * MathF.Abs(MathF.Sin(l * 2.9f)); var (s, c) = MathF.SinCos(a); var (s2, c2) = MathF.SinCos(a + 1.35f); var from = up * c + right * s; var to2 = up * c2 + right * s2;
            Limb(Arc(end + from * wide - ahead * .035f, right * c - up * s + ahead * .5f, end + to2 * wide - ahead * .045f, thick, thick * .8f, out _), false, .035f, l * 5);
        }
        // Few, and no two alike: long ones that feel, stumps, some that hang limp, and two that lie back along the arm.
        foreach (var (a, whole, thick, kind) in Feelers)
        {
            float mine = Math.Clamp(share * 1.4f - .4f, 0, 1), long_ = whole * mine, sweep = .5f * MathF.Sin(seconds * 1.7f + a * 3.7f) * (kind == 0 ? 1 : .2f), lift = .35f + .3f * MathF.Sin(seconds * 1.1f + a * 2.3f) + .35f * open; if (long_ < .03f) continue;
            var (s, c) = MathF.SinCos(a); var out_ = up * c + right * s; var (s2, c2) = MathF.SinCos(a + sweep); var bent = up * c2 + right * s2; var foot = end - ahead * (kind == 2 ? .13f : .10f) + out_ * (kind == 2 ? .135f : .145f); Vector3 first, then;
            if (kind == 2) (first, then) = (out_ * .22f - ahead * .97f, bent * .10f - ahead); else if (kind == 1) (first, then) = (out_ * .55f + ahead * .25f - Vector3.UnitY * .35f, bent * .12f - Vector3.UnitY); else (first, then) = (out_ * lift + ahead * (1 - .5f * lift), bent * (.35f + .4f * lift) + ahead * (.75f - .5f * lift));
            var knee = foot + first * long_ * .5f; var bone = Arc(foot, kind == 2 ? first : out_ * .6f + ahead * .6f, knee, thick, thick * .62f, out var on); Limb(bone, false, thick * .6f, 3 + a * 12); Limb(Arc(knee, on, knee + then * long_ * .6f, thick * .62f, thick * .2f, out _), true, thick * .6f, 3 + a * 12 + bone.Length);
        }
        lights.Add(LocalLight.Point(end + ahead * .20f + up * .16f, new Vector3(.30f, .62f, .24f) * (.03f + .10f * open) * share, 2.0f) with { Specular = .5f, Scatter = 0 }); lights.Add(LocalLight.Point(over + Vector3.UnitY * .7f - to * .3f, new Vector3(.27f, .62f, .24f) * .30f * share, 5) with { Specular = .3f, Scatter = 0 });
    }

    /// <summary>
    /// An arm that bars a tunnel. It waits in a crack, with the tips of its fingers out. They take hold round the crack, then it lashes across and grips the rock on the
    /// other side. Where it bars one half of the way, one comes down from the roof and another from the wall to meet it.
    /// </summary>
    /// <param name="age">Ticks since it noticed somebody, see <see cref="Reach"/>, or less than 0 while it waits.</param>
    public IEnumerable<LocalLight> Across(Vector3 hole, Vector3 end, string kind, float age, float seconds, Vector3 eye, (Vector3 Near, Vector3 Far)? jaws = null)
    {
        // While it waits it breathes in its crack.
        age = MathF.Max(age, 13 + 5 * MathF.Sin(seconds * 2.1f + hole.X)); float share = Reach.Out(age), warn = MathF.Min(1, age / Reach.Warn), since = MathF.Max(0, age - Reach.Warn) / 60, leave = 1 - Math.Clamp((age - Reach.Warn - Reach.Lash - Reach.Stay) / Reach.Leave, 0, 1); var over = Vector3.Normalize(end - hole);
        Look = new(.3f, 1.6f); Begin(); var middle = Vector3.Lerp(hole, end, .5f); float floor = hole.Y - (kind == "low" ? Reach.Low : kind == "high" ? Reach.High : Reach.Half);
        if (kind is "low" or "high") Strand(hole, end, 1, true, 3);
        else if (jaws is var (near, far)) { Half(hole, near, 0); Half(end, far, 11); }
        else { Half(hole, end, 0); middle = end; }
        void Half(Vector3 hole, Vector3 end, int seed)
        {
            var over = Vector3.Normalize(end - hole); var foot = (end + over * .05f) with { Y = floor + .04f }; var top = (end - over * 1.15f) with { Y = floor + 4.45f }; Strand(top, foot, 1.05f, true, 5 + seed); Strand(hole, Vector3.Lerp(top, foot, .72f), .72f, false, 8 + seed);
        }
        // Its light lies behind it, so that it stands black before the wall long before a torch finds it.
        var away = middle - eye; away.Y = 0; away = Vector3.Normalize(away); float glow = (.45f + warn * .55f + .5f * share) * leave * (.9f + .1f * MathF.Sin(seconds * 7));
        yield return LocalLight.Point(middle + away * 1.5f + new Vector3(0, .5f, 0), new Vector3(.27f, .7f, .24f) * 6 * glow * glow, 9) with { Specular = .5f, Scatter = .5f }; yield return LocalLight.Point(hole + over * .5f - away * .7f + new Vector3(0, .3f, 0), new Vector3(.3f, .7f, .27f) * 1.6f * glow, 4) with { Specular = .6f, Scatter = 0 };

        void Strand(Vector3 hole, Vector3 end, float size, bool holds, int seed)
        {
            var across = end - hole; float whole = across.Length(); across /= whole; var up = MathF.Abs(across.Y) > .7f ? away0() : Vector3.UnitY; up = Vector3.Normalize(up - across * Vector3.Dot(up, across)); var side = Vector3.Cross(across, up); float open = warn * (2 - warn) * leave;
            Vector3 away0() => Vector3.Normalize(new Vector3(eye.X - hole.X, 0, eye.Z - hole.Z));
            // The crack runs over with slime, and flesh wells out of it.
            Print(hole + across * .03f, across, up, (.7f + .7f * open) * size); Limb(Arc(hole - across * .30f, across, hole + across * (.05f + .60f * open), .62f * size, .20f * size, out _), true, .42f, seed);
            for (int f = 0; f < 7; f++)
            {
                // They feel their way out one after the other.
                float mine = Math.Clamp(open * 1.6f - f * .085f, 0, 1); if (mine < .05f) continue; var (s, c) = MathF.SinCos(f * .898f + .3f * MathF.Sin(f * 7.3f + seed) + .06f * MathF.Sin(seconds * 3 + f)); var out_ = up * c + side * s; float far = (.62f + .50f * MathF.Abs(MathF.Sin(f * 3.7f + seed))) * mine * size;
                var knuckle = hole + out_ * (.24f + .30f * far) + across * (.10f + .20f * mine); var bone = Arc(hole - across * .12f + out_ * .20f, across + out_ * .1f, knuckle, .085f * size, .060f * size, out var on); Limb(bone, false, .04f, f * 5); Limb(Arc(knuckle, on, hole + out_ * (.24f + far) + across * (.04f + .10f * (1 - mine)), .060f * size, .014f, out _), true, .04f, f * 5 + bone.Length);
            }
            float length = MathF.Max(.7f * warn * warn - .25f, whole * share); if (length <= .1f) return;
            // It swings after the blow and comes to rest under tension.
            float swing = MathF.Sin(since * 26 + seed) * MathF.Exp(-since * 4) * .26f * share, sag = kind == "high" ? .04f : .06f; var bent = hole + across * length * .5f + up * (swing + sag * share * MathF.Sin(seconds * 1.7f + seed)) + side * swing * .6f; var tip = hole + across * length;
            // Thin in the middle, where it is drawn out, and thick again where it presses on the rock.
            var upper = Arc(hole - across * .3f, across + up * (.16f * share), bent, .30f * size, .150f * size, out var way); Limb(upper, false, .34f); var lower = Arc(bent, way, tip, .150f * size, (holds ? .19f : .11f) * size, out way); Limb(lower, !holds || share < .97f, .34f, upper.Length); var to = Vector3.Normalize(eye - tip);
            if (share > .5f) foreach (var (back, wide, late) in ((float, float, float)[])[(.42f, .15f, .25f), (1.15f, .10f, .5f), (whole * .62f, .125f, .8f)]) { if (back > whole * .8f) continue; var at = back < lower.Length ? tip - way * back : bent; var face = Vector3.Normalize(eye - at); face = Vector3.Normalize(face - across * Vector3.Dot(face, across)); Eye(at + face * .13f * size, face, wide * size, Math.Clamp((since - late) * 3.5f, 0, 1) * leave); }
            // Slime runs off it in strings that grow, tear, and grow again.
            for (int d = 0; d < 6 && share > .9f; d++) { float t = (d + .5f) / 6 + .05f * MathF.Sin(d * 5.3f + seed), long_ = seconds * (.35f + .1f * MathF.Sin(d * 3.1f)) + d * .37f; long_ -= MathF.Floor(long_); long_ = (.10f + .55f * long_ * long_) * MathF.Min(1, since * 2) * leave; var from = Vector3.Lerp(hole, tip, t); from.Y = MathF.Max(from.Y - .10f * size, floor + .02f); long_ = MathF.Min(long_, from.Y - floor); if (long_ > .06f) Limb(Arc(from, -Vector3.UnitY, from + new Vector3(.02f * MathF.Sin(seconds * 2 + d), -long_, .02f), .005f, .011f, out _), true, .004f, d * 3); }
            if (holds && share > .97f) { Print(end + across * .10f, -across, up, (1.0f + .4f * MathF.Min(1, since)) * size); Crumble(end + across * .1f, -across, floor, since - .2f, seed); } else if (holds && since > .5f) Print(end + across * .10f, -across, up, 1.4f * size);
            if (holds) for (int f = 0; f < 6; f++)
            {
                float a = f * 1.0472f + .5f + .25f * MathF.Sin(f * 5.1f + seed), bend = .8f * MathF.Sin(seconds * 3.1f + f * 1.9f); var (s, c) = MathF.SinCos(a); var out_ = up * c + side * s; float far = (.66f + .44f * MathF.Abs(MathF.Sin(f * 4.1f + seed))) * MathF.Min(1, share * 1.2f + .2f * warn) * size;
                var at = share > .9f ? tip + out_ * far + across * .06f : tip + way * far * .8f + out_ * (.14f + .07f * bend) + to * .22f * MathF.Max(0, MathF.Sin(seconds * 2.3f + f)); Limb(Arc(tip - way * .22f, way + out_ * .6f, at, .085f * size, .016f, out _), true, .04f, 9 + f * 7);
            }
        }
    }


    /// <summary>The green light that its eyes throw on the walls.</summary>
    public IEnumerable<LocalLight> Glows(Vector3 at, Vector3 way)
    {
        var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY));
        // The whole front shines, not a point in it. A small one inside the rim lights the walls that it touches.
        float beat = Look.Y * (.85f + .15f * MathF.Sin(Flow * 5)) * (1 + Pain.X * .6f + Pain.Y * 6); yield return LocalLight.Area(at + way * 1.6f, new Vector3(.27f, .62f, .26f) * 2 * beat, 11, way, Shape.X * 1.5f, Shape.Y * 1.5f) with { Specular = .6f };
        yield return LocalLight.Point(at + way * .3f, new Vector3(.27f, .62f, .26f) * .85f * beat, 7) with { Specular = 0 };
        float a = Flow * .7f; yield return LocalLight.Point(at + way * 5 + (side * MathF.Cos(a) * Shape.X + Vector3.UnitY * MathF.Sin(a) * Shape.Y) * .2f, new Vector3(.3f, .6f, .3f) * .33f * beat, 7) with { Specular = .3f, Scatter = 0 };
    }

    // Three big eyes, which look for the player. The numbers are those of stare() in body.glsl, where the skin makes room for them.
    private static readonly Vector3[] Big = [new(-.52f, .62f, .52f), new(.78f, .20f, .42f), new(-.02f, -.66f, .36f)];
    private static float Bits(float share) => MathF.Round(Math.Clamp(share, 0, 1) * 127);
    private static Vector2 Place(int k, float phase) => new(Big[k].X + .20f * Exact.SinCos(phase * .51 + k * 2).Sin, Big[k].Y + .15f * Exact.SinCos(phase * .37 + k * 4).Sin);
    /// <summary>For the rules: where one of the big eyes is, in metres to its right and up from the middle of its front. The dome spreads what lies near its middle.</summary>
    public static Vector2 Spot(int k, float phase) => Place(k, phase) * 1.45f;
    private void Stares()
    {
        var m = _front.Model; float deep = _frontData.Y, flow = Flow;
        for (int k = 0; k < Big.Length; k++)
        {
            var on = Place(k, Phase ?? flow); float x = on.X, y = on.Y, s = MathF.Pow(MathF.Pow(MathF.Abs(x) / Shape.X, Shape.Z) + MathF.Pow(MathF.Abs(y) / Shape.Y, Shape.Z), 1 / Shape.Z), wide = Big[k].Z;
            float lean = x / Shape.X * _front.Color.X + y / Shape.Y * _front.Color.Y, z = deep * MathF.Sqrt(1 - s * s) - Pain.X * 1.35f * (1 - s * s) + (lean > 0 ? 1.3f * lean + 2.6f * lean * lean : lean), flat = (s + (1 - MathF.Pow(1 - s, 2.2f) - s) * .55f) / s;
            // Now and then one of them blinks.
            float blink = flow * .23f + k * .37f; blink -= MathF.Floor(blink); float open = Math.Clamp(MathF.Abs(blink - .5f) * 22 - .3f, 0, 1) * (1 - .2f * Pain.X), shine = 0; if (Eyes3 is { } three) { (open, shine, float bare) = three[k]; z -= .40f * bare; }
            var at = Vector3.Transform(new Vector3(x * flat, y * flat, z + .10f + wide * .42f), m); Eye(at, new(m.M31, m.M32, m.M33), wide, shine > 0 ? 1 + shine : open);
        }
    }

    public void Draw(Scene scene, string id = "shoggoth")
    {
        if (_any) Stares();
        _skin ??= Stock.Of("shoggoth").Surface("shoggoth_flesh").CreateMaterial(new PbrMaterial(Vector4.One, .7f, .2f));
        var skin = _skin.With("gaze", Gaze).With("bulk", Shape).With("look", new Vector4(Look, Pain.X, Pain.Y)).With("slip", new Vector4(Slip, Eyes3 is { } three ? Bits(three[0].Bare) + 128 * Bits(three[1].Bare) + 16384 * Bits(three[2].Bare) : 0));
        void Put(Mesh mesh, Instance[] pieces, Vector4[] data, string part) { if (pieces.Length > 0) scene.Batches.Add(new(new Mesh(mesh.Vertices, mesh.Indices) { Shading = skin }, pieces) { Data = data, Passes = RenderPass.Color, Id = id + part }); }
        if (_any) Put(Front, [_front], [_frontData], "-front"); Put(Body, [.. _body], [.. _bodyData], "-body"); Put(Arm, [.. _arms], [.. _armData], "-arms");
        if (_prints.Count > 0) scene.Batches.Add(new(new Mesh(Splat.Vertices, Splat.Indices) { Shading = Burrows.Rock }, [.. _prints]) { Data = Wet[.._prints.Count], Passes = RenderPass.Color, Id = id + "-prints" });
        if (_crumbs.Count > 0) scene.Batches.Add(new(new Mesh(Crumb.Vertices, Crumb.Indices) { Shading = Burrows.Rock }, [.. _crumbs]) { Passes = RenderPass.Color, Id = id + "-crumbs" });
    }
}

/// <summary>Things for the turntable: MAD_STAGE=show:shoggoth.</summary>
internal static class ShoggothShow
{
    [ModuleInitializer]
    internal static void Add()
    {
        var flesh = new ShoggothFlesh();
        Show.Add("shoggoth", (scene, tick) =>
        {
            flesh.Begin(); flesh.Flow = tick / 60 * .5f; flesh.Gaze = new(MathF.Sin(tick * .01f) * 4, 1.6f, -7, 1); var at = new Vector3(0, 2.3f, 0); flesh.Head(at, -Vector3.UnitZ);
            var way = Vector3.UnitZ; var last = at + way * 1.4f; foreach (var next in new Vector3[] { new(0, 2.3f, 4), new(1, 2.3f, 7), new(4, 2.3f, 9.4f) }) { flesh.Add(ShoggothFlesh.Arc(last, way, next, 1, 1, out way)); last = next; }
            var from = new Vector3(-1.2f, 1, -.8f); way = new(-.2f, .5f, -1); foreach (var next in new Vector3[] { new(-1.7f, 1.7f, -2.2f), new(-1, 2.2f, -3.3f), new(-.2f, 1.6f, -4) }) { bool tip = next.X > -.5f; flesh.Limb(ShoggothFlesh.Arc(from, way, next, tip ? .2f : next.X < -1.5f ? .42f : .3f, next.X < -1.5f ? .3f : .2f, out way), tip, .45f); from = next; }
            flesh.Draw(scene);
        }, 6);
        Show.Add("corner", (scene, tick) =>
        {
            float seconds = tick / 60, s = 6 + seconds * 4; var eye = new Vector3(-4.6f, 1.66f, 4.9f); var to = new Vector3(6, 2.1f, 6.4f); scene.ViewProjection = (Studio.Eye ?? new CameraPose(eye, to, 1.15f)).ViewProjection(16 / 9f, .05f, 300);
            scene.Lighting = new(Lighting.DirectionalShadow(eye, Vector3.UnitY, 60), new(eye, seconds), new(0, 1, 0, 1), default, default); scene.SunLight = default; scene.SunShadows = null; scene.Environment = new EnvironmentLighting(Dark); scene.ClearColor = new(0, 0, 0, 1); scene.Bloom = new Bloom(1.1f, .3f, .7f, .5f); scene.Batches.Clear(); scene.Atmosphere = new Atmosphere { Density = .02f, Distance = 60, Ambient = new(.0004f), SunIntensity = 0 };
            s_bend ??= Tube(Bend); flesh.Begin(); flesh.Flow = seconds * .8f; flesh.Gaze = new(eye, 1); var line = (float d) => s + d < 0 ? Bend.At(0) - Bend.Way(0) * -(s + d) : Bend.At(s + d); var (at, way) = flesh.Pose(line, s, 4, seconds * (1.1f + .12f * 4), seconds, 9, 30); flesh.Draw(scene);
            scene.Batches.Add(new(new Mesh(s_bend.Vertices, s_bend.Indices) { Shading = Burrows.Rock.With("trail", new Vector4(at, 1)) }, [new(Matrix4x4.Identity, Vector4.One)]) { Id = "tube" });
            scene.LocalLights = [LocalLight.Spot(eye + new Vector3(0, -.2f, -.2f), new Vector3(1, .86f, .66f) * 1500, 45, Vector3.Normalize(to - eye), .2f, .6f) with { Scatter = .05f }, .. flesh.Glows(at, way)];
        }, 6);
        // One of the arms that bar a tunnel, from the warning to the grip.
        Show.Add("reach", (scene, tick) =>
        {
            float age = tick % 120; var eye = new Vector3(0, 1.66f, 0); var to = new Vector3(0, 1.2f, 4); scene.ViewProjection = (Studio.Eye ?? new CameraPose(eye, to, 1.15f)).ViewProjection(16 / 9f, .05f, 300);
            scene.Lighting = new(Lighting.DirectionalShadow(eye, Vector3.UnitY, 60), new(eye, tick / 60), new(0, 1, 0, 1), default, default); scene.SunLight = default; scene.SunShadows = null; scene.Environment = new EnvironmentLighting(Dark); scene.ClearColor = new(0, 0, 0, 1); scene.Bloom = new Bloom(1.1f, .3f, .7f, .5f); scene.Batches.Clear(); scene.Atmosphere = new Atmosphere { Density = .02f, Distance = 60, Ambient = new(.0004f), SunIntensity = 0 };
            s_hall ??= Tube(new(new(0, 0, -6), new(0, 0, 8), new(1, 0, 20), new(5, 0, 32))); scene.Batches.Add(new(new Mesh(s_hall.Vertices, s_hall.Indices) { Shading = Burrows.Rock }, [new(Matrix4x4.Identity, Vector4.One)]) { Id = "tube" }); flesh.Pain = default; flesh.Gaze = new(eye, 1); flesh.Flow = tick / 60;
            string kind = tick < 120 ? "low" : tick < 240 ? "high" : "left"; float high = kind == "low" ? Reach.Low : kind == "high" ? Reach.High : Reach.Half; var lights = flesh.Across(new(-2.25f, high, 3.4f), new(kind == "left" ? .15f : 2.15f, high, 3.4f), kind, age, tick / 60, eye).ToArray(); flesh.Draw(scene);
            scene.LocalLights = [LocalLight.Spot(eye + new Vector3(-.2f, -.2f, 0), new Vector3(1, .86f, .66f) * 560, 45, Vector3.Normalize(to - eye), .2f, .6f) with { Scatter = .05f }, .. lights];
        }, 6);
        // As the player meets it: down a burrow, by the light of a torch and its own.
        Show.Add("burrow", (scene, tick) =>
        {
            float far = MathF.Max(2.2f, 13 - tick / 60 * 5); var eye = new Vector3(.3f, 1.66f, 0); var to = new Vector3(0, 1.9f, 10); var ahead = Vector3.Normalize(to - eye); scene.ViewProjection = new CameraPose(eye, to, 1.15f).ViewProjection(16 / 9f, .05f, 300);
            scene.Lighting = new(Lighting.DirectionalShadow(eye, Vector3.UnitY, 60), new(eye, tick / 60), new(0, 1, 0, 1), default, default); scene.SunLight = default; scene.SunShadows = null; scene.Environment = new EnvironmentLighting(Dark); scene.ClearColor = new(0, 0, 0, 1); scene.Bloom = new Bloom(1.1f, .3f, .7f, .5f); scene.Batches.Clear();
            scene.Atmosphere = new Atmosphere { Density = .02f, Distance = 60, Ambient = new(.0004f), SunIntensity = 0 };
            scene.Add(Rock, [Wall(new(-2.8f, 2.3f, 20), new(1, 6, 60)), Wall(new(2.8f, 2.3f, 20), new(1, 6, 60)), Wall(new(0, -.5f, 20), new(6, 1, 60)), Wall(new(0, 5.1f, 20), new(6, 1, 60))]);
            flesh.Begin(); flesh.Flow = tick / 60 * .9f; flesh.Gaze = new(eye, 1); var at = new Vector3(0, 2.3f, far + 1.5f); flesh.Head(at, -Vector3.UnitZ); flesh.Add(ShoggothFlesh.Arc(at + Vector3.UnitZ * 1.4f, Vector3.UnitZ, at + Vector3.UnitZ * 7, 1, 1, out _)); flesh.Draw(scene);
            scene.LocalLights = [LocalLight.Spot(eye + new Vector3(-.2f, -.2f, 0), new Vector3(1, .86f, .66f) * 560, 45, Vector3.Normalize(new Vector3(0, 2.2f, far) - eye), .16f, .5f) with { Scatter = .15f }, .. flesh.Glows(at, -Vector3.UnitZ)];
        }, 6);
    }
    // How it takes a corner, seen by somebody who should have run.
    private static readonly Path Bend = new(new(9, 0, 30), new(8, 0, 20), new(8.4f, 0, 12), new(6, 0, 6.5f), new(0, 0, 4.6f), new(-6, 0, 4.4f), new(-14, 0, 4));
    private static Mesh? s_bend, s_hall;
    /// <summary>A tunnel along a path, seen from the inside.</summary>
    private static Mesh Tube(Path path)
    {
        const int round = 48; int rows = (int)(path.Length / .3f); var points = new List<Vertex>(); var order = new List<uint>();
        for (int i = 0; i <= rows; i++) for (int j = 0; j <= round; j++) { float s = path.Length * i / rows; var (y, x) = MathF.SinCos(j * MathF.Tau / round); float k = MathF.Pow(MathF.Pow(MathF.Abs(x), 5) + MathF.Pow(MathF.Abs(y), 5), -.2f) * 2.32f; var side = path.Right(s); var p = path.At(s) + new Vector3(0, 2.3f + y * k, 0) + side * x * k; var n = -Vector3.Normalize(side * MathF.Pow(MathF.Abs(x), 4) * MathF.Sign(x) + new Vector3(0, MathF.Pow(MathF.Abs(y), 4) * MathF.Sign(y), 0)); points.Add(new(p, n, Vector4.One, new(s, j * .3f))); if (i < rows && j < round) { uint a = (uint)(i * (round + 1) + j), b = a + round + 1; order.AddRange([a, a + 1, b, a + 1, b + 1, b]); } }
        return new([.. points], [.. order]);
    }
    private static Instance Wall(Vector3 at, Vector3 size) => new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(at), Vector4.One);
    private static readonly EnvironmentMap Dark = EnvironmentMap.Bake(16, 8, [.. Enumerable.Repeat(new Vector3(.004f, .0045f, .005f), 128)]);
    private static Mesh Rock => new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = Burrows.Rock };
}
