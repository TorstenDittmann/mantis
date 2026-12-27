using System.Numerics;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using Joint = Mantis.Rendering.Bone;

namespace MantisProject.Great;

/// <summary>How one wing is held.</summary>
internal struct WingPose
{
    /// <summary>0 folded like a wet coat, 1 open as far as it goes.</summary>
    public float Open;
    /// <summary>How far the wing is lifted at the shoulder, and how much further its hand is, in radians. Below 0 it goes down.</summary>
    public float Lift, Hand;
    /// <summary>How far the front edge is turned down, and how far the whole wing is drawn back, in radians.</summary>
    public float Pitch, Back;
    /// <summary>How hard the air pushes from below: the ends of the feathers bend up, and the fingers of the wing come apart.</summary>
    public float Load;

    public static readonly WingPose Folded = new(), Glide = new() { Open = 1, Lift = .10f, Hand = .16f, Load = .55f };
    public static WingPose Mix(in WingPose a, in WingPose b, float t) { float F(float x, float y) => x + (y - x) * t; return new() { Open = F(a.Open, b.Open), Lift = F(a.Lift, b.Lift), Hand = F(a.Hand, b.Hand), Pitch = F(a.Pitch, b.Pitch), Back = F(a.Back, b.Back), Load = F(a.Load, b.Load) }; }
}

/// <summary>
/// The bones of a pair of wings, in metres, measured from the middle between the shoulders of whoever wears them. It looks north (-Z). Built wide open and flat.
/// Every flight feather has two bones of its own, and the small feathers in front of them are carried by bones that stay on the arm and turn with the feather behind.
/// </summary>
internal static class Wings
{
    /// <summary>Ten feathers on the hand, eleven on the forearm and four on the upper arm, from the tip of the wing to the body.</summary>
    public const int Primaries = 10, Seconds = 11, Thirds = 4, Feathers = Primaries + Seconds + Thirds, Rows = 2,
        Upper = 0, Fore = 1, Hand = 2, Alula = 3, Feather = 4, Covert = Feather + Feathers * 2, Scapular = Covert + Feathers * Rows, Side_ = Scapular + 1, Root = Side_ * 2, Count = Root + 1;
    public const float UpperLong = .62f, ForeLong = .80f, HandLong = .46f, Bends = .42f;
    public static readonly Vector3 Shoulder = new(.24f, .02f, .10f);

    /// <summary>How long a feather is, how wide, and where on its bone it sits, from 0 at the near end to 1 at the far one.</summary>
    public static readonly (int Bone, float On, float Long, float Wide)[] Plan = [.. Enumerable.Range(0, Feathers).Select(i =>
    {
        if (i < Primaries) { float t = i / (Primaries - 1f); return (Hand, 1 - .97f * t, 1.60f - .42f * t - .40f * Pow(1 - t, 5), .150f + .050f * t); }
        if (i < Primaries + Seconds) { float t = (i - Primaries) / (Seconds - 1f); return (Fore, .985f - .93f * t, 1.24f - .06f * t, .205f); }
        { float t = (i - Primaries - Seconds) / (Thirds - 1f); return (Upper, .93f - .66f * t, 1.14f - .24f * t, .215f); }
    })];
    /// <summary>The way of a feather in the plane of the wing: 0 out along the span, a quarter turn straight back.</summary>
    private static float Splay(int i, float spread, float arm, float fore, float hand)
    {
        if (i < Primaries) { float t = i / (Primaries - 1f); return hand + float.Lerp(.02f + .10f * t, -.02f + 1.22f * Pow(t, .92f), spread); }
        if (i < Primaries + Seconds) { float t = (i - Primaries) / (Seconds - 1f); return float.Lerp(hand + .13f + .10f * t, 1.32f + .30f * t, spread); }
        { float t = (i - Primaries - Seconds) / (Thirds - 1f); return float.Lerp(hand + .24f + .10f * t, 1.64f + .10f * t, spread); }
    }

    public static readonly (Vector3 At, Quaternion Turn)[] Bind = Make();
    public static readonly Joint[] Rest = [.. Bind.Select((b, i) => new Joint($"w{i}", -1, b.At, b.Turn, Vector3.One))];
    public static Matrix4x4 At(int i) => Matrix4x4.CreateFromQuaternion(Bind[i].Turn) * Matrix4x4.CreateTranslation(Bind[i].At);
    private static (Vector3, Quaternion)[] Make() { var all = new (Vector3, Quaternion)[Count]; all[Root] = (default, Quaternion.Identity); for (int s = 0; s < 2; s++) Hang(new() { Open = 1 }, s, all, default); return all; }

    /// <summary>A turn whose Y is <paramref name="y"/> and whose Z is nearly <paramref name="z"/>.</summary>
    private static Quaternion Facing(Vector3 y, Vector3 z) { y = Vector3.Normalize(y); z = Vector3.Normalize(z - y * Vector3.Dot(y, z)); var x = Vector3.Cross(y, z); return Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)); }
    private static float Soft(float a, float b, float t) => Grain.Smooth(a, b, t);

    /// <summary>Put the bones of one side where they belong. Along a bone goes its Y, out of the upper face of the wing its Z.</summary>
    /// <param name="flutter">How far the end of each feather is bent besides, or nothing.</param>
    public static void Hang(in WingPose p, int side, Span<(Vector3 At, Quaternion Turn)> to, ReadOnlySpan<float> flutter)
    {
        // The shoulder opens first, then the elbow, then the hand, and at last the feathers come apart. It closes the other way round.
        float a = Soft(0, .75f, p.Open), b = Soft(.05f, .90f, p.Open), c = Soft(.12f, 1, p.Open), spread = Soft(.22f, 1, p.Open), wide = Soft(0, .8f, p.Open);
        float arm = float.Lerp(.72f, .42f, a), fore = float.Lerp(-2.84f, -.36f, b), hand = float.Lerp(.10f, .13f, c);
        // The plane of the wing: open it is level, and folded it stands beside the back with its upper face outward.
        var level = Plane(Vector3.UnitX, Vector3.UnitZ); var stands = Plane(Vector3.Normalize(new(.30f, -1, .16f)), Vector3.Normalize(new(-.60f, 0, .80f)));
        float pitch = -p.Pitch, drawn = p.Back;
        Quaternion Of(float t, float lift) => Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.UnitZ, lift * wide) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -drawn * wide) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, pitch * wide) * Quaternion.Slerp(stands, level, t));
        var one = Of(wide, p.Lift); var two = Of(wide, p.Lift + p.Hand * .35f); var three = Of(wide, p.Lift + p.Hand);
        static Quaternion Plane(Vector3 span, Vector3 behind) { behind = Vector3.Normalize(behind - span * Vector3.Dot(span, behind)); var up = Vector3.Cross(behind, span); return Quaternion.CreateFromRotationMatrix(new(span.X, span.Y, span.Z, 0, up.X, up.Y, up.Z, 0, behind.X, behind.Y, behind.Z, 0, 0, 0, 0, 1)); }
        static Vector3 Way(Quaternion plane, float angle, float up = 0) { var (sin, cos) = SinCos(angle); return Vector3.Transform(new Vector3(cos, up, sin), plane); }
        static Vector3 Up(Quaternion plane) => Vector3.Transform(Vector3.UnitY, plane);

        Vector3 shoulder = Shoulder, elbow = shoulder + Way(one, arm) * UpperLong, wrist = elbow + Way(two, fore) * ForeLong, end = wrist + Way(three, hand) * HandLong; int first = side * Side_;
        void Put(Span<(Vector3 At, Quaternion Turn)> all, int bone, Vector3 at, Vector3 way, Vector3 up) => all[first + bone] = Mirror(at, Facing(way, up), side);
        Put(to, Upper, shoulder, elbow - shoulder, Up(one)); Put(to, Scapular, shoulder * .72f + Up(one) * .02f, Way(one, float.Lerp(.30f, 1.60f, spread)), Up(one)); Put(to, Fore, elbow, wrist - elbow, Up(two)); Put(to, Hand, wrist, end - wrist, Up(three)); Put(to, Alula, Vector3.Lerp(wrist, end, .12f), Way(three, hand + float.Lerp(.02f, -.16f - .5f * Max(0, p.Load - .7f), c), .05f), Up(three));
        for (int i = 0; i < Feathers; i++)
        {
            var (bone, on, length, _) = Plan[i]; var (from, till, plane) = bone switch { Hand => (wrist, end, three), Fore => (elbow, wrist, Quaternion.Slerp(two, three, .5f * on)), _ => (shoulder, elbow, Quaternion.Slerp(one, two, .5f * on)) }; float out_ = 1 - i / (Feathers - 1f), finger = i < Primaries ? 1 - i / (Primaries - 1f) : 0;
            // Pushed from below, the fingers open and the longest ones bend most. Each lies over the next one outside like a tile.
            float angle = Splay(i, spread, arm, fore, hand) - .11f * finger * p.Load * spread, bent = (p.Load * (.06f + .52f * finger * finger + .10f * out_) + (flutter.IsEmpty ? 0 : flutter[i])) * Max(.12f, spread); var up = Up(plane); var way = Way(plane, angle); var across = Vector3.Cross(up, way);
            // Folded, they lie on each other, the innermost outside.
            float tile = float.Lerp(.05f, .085f + .20f * p.Load * finger, spread), stack = (i - Feathers / 2f) * .0042f; var root = Vector3.Lerp(from, till, on) + up * (stack * (1 - spread) + stack * .15f);
            var face = Vector3.Normalize(up + across * -tile); way = Vector3.Normalize(way + face * (bent * .30f)); Put(to, Feather + i * 2, root, way, face); var next = root + way * (length * Bends); var tip = Vector3.Normalize(way + face * (bent * .85f)); Put(to, Feather + i * 2 + 1, next, tip, face);
            // What covers its root sits further forward on the arm and turns with it, the first row most.
            for (int r = 0; r < Rows; r++) { float ahead = r == 0 ? .045f : .105f; var small = Way(plane, float.Lerp(Splay(i, spread, arm, fore, hand), 1.25f + .2f * (1 - out_), spread * (r == 0 ? .25f : .55f))); var forward = Vector3.Normalize(till - from); var lead = Vector3.Cross(up, forward); Put(to, Covert + i * Rows + r, Vector3.Lerp(from, till, on) + lead * (ahead * .55f) + up * (.030f + .006f * r + stack * (1 - spread)), small, up); }
        }
    }
    /// <summary>The left wing is the right one in a mirror.</summary>
    private static (Vector3, Quaternion) Mirror(Vector3 at, Quaternion q, int side)
    {
        if (side == 1) return (at, q); Vector3 y = Vector3.Transform(Vector3.UnitY, q), z = Vector3.Transform(Vector3.UnitZ, q); return (at with { X = -at.X }, Facing(y with { X = -y.X }, z with { X = -z.X }));
    }
}

/// <summary>Moves a pair of wings. Feathers are light, but not without weight: their ends come after.</summary>
internal sealed class WingMotion
{
    public readonly Joint[] Now = [.. Wings.Rest], Was = [.. Wings.Rest]; private readonly float[] _bent = new float[Wings.Feathers * 2], _go = new float[Wings.Feathers * 2]; private readonly (Vector3 At, Quaternion Turn)[] _made = new (Vector3, Quaternion)[Wings.Count]; private readonly Vector3[] _tips = new Vector3[Wings.Feathers * 2]; private int _age; private bool _hung;
    public void Tick(in WingPose left, in WingPose right, float wind = 0, bool cut = false)
    {
        Now.CopyTo(Was, 0); _age++; _made[Wings.Root] = (default, Quaternion.Identity); for (int s = 0; s < 2; s++) Wings.Hang(s == 0 ? left : right, s, _made, _bent.AsSpan(s * Wings.Feathers, Wings.Feathers));
        for (int s = 0; s < 2; s++) for (int i = 0; i < Wings.Feathers; i++)
        {
            // The end of a feather is held back by the air through which it is moved, and swings a little when that stops.
            int k = s * Wings.Feathers + i; var (at, turn) = _made[s * Wings.Side_ + Wings.Feather + i * 2 + 1]; var up = Vector3.Transform(Vector3.UnitZ, turn); var tip = at + Vector3.Transform(Vector3.UnitY, turn) * (Wings.Plan[i].Long * .5f); float pushed = _hung && !cut ? -Vector3.Dot(tip - _tips[k], up) : 0; _tips[k] = tip;
            float want = Math.Clamp(pushed * 4.5f, -.75f, .75f) + wind * .10f * Sin(_age * (.31f + .021f * (i * 7 % 5)) + i * 1.7f + s); _go[k] = (_go[k] + (want - _bent[k]) * .16f) * .74f; _bent[k] += _go[k];
        }
        for (int i = 0; i < Now.Length; i++) Now[i] = Now[i] with { Translation = _made[i].At, Rotation = _made[i].Turn }; if (cut || !_hung) { Now.CopyTo(Was, 0); _hung = true; }
    }
}
