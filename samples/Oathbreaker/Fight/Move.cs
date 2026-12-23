using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// One drawing of a move. What it leaves out travels smoothly from the key before it to the key after it, and a channel that
/// no key names keeps the kind's own stance. Places are metres in the body's own frame: x is left, y up and z forward.
/// Angles are degrees: yaw to the left, pitch forward, roll to the right.
/// </summary>
internal sealed record Key(float At)
{
    /// <summary>The middle of the pelvis, about .93 high in a stance.</summary>
    public Vector3? Hips { get; init; }
    public Vector3? Pelvis { get; init; }
    public Vector3? Chest { get; init; }
    /// <summary>Leave it out and the head keeps looking at the foe.</summary>
    public Vector3? Head { get; init; }
    /// <summary>The middle of the grip in the right hand.</summary>
    public Vector3? Grip { get; init; }
    /// <summary>Where the blade points. Keep two keys less than 120 degrees apart, or the short way round is taken.</summary>
    public Vector3? Tip { get; init; }
    /// <summary>
    /// The sword arm the way the body feels it: where the grip is from the right shoulder, and where the blade points, both in the
    /// frame of the chest. The arm then goes along with every turn of the trunk, and the wrist turns the edge the way it is
    /// comfortable until the blade cuts. As soon as one key of a move names them, the arm feels its way like this through all its keys.
    /// </summary>
    public Vector3? Hand { get; init; }
    public Vector3? Point { get; init; }
    /// <summary>Where the edge points. Leave it out and the edge leads the way the tip moves.</summary>
    public Vector3? Edge { get; init; }
    /// <summary>The left fist, and the way its shield faces.</summary>
    public Vector3? Fist { get; init; }
    public Vector3? Board { get; init; }
    public Vector3? BoardUp { get; init; }
    public float? ElbowR { get; init; }
    public float? ElbowL { get; init; }
    /// <summary>The body stands still for a moment here, as at the top of a wind-up.</summary>
    public bool Still { get; init; }

    /// <summary>A whole pose from one drawing.</summary>
    public Pose On(in Pose rest) => rest with
    {
        Hips = Hips ?? rest.Hips, Pelvis = Rad(Pelvis) ?? rest.Pelvis, Chest = Rad(Chest) ?? rest.Chest, Head = Rad(Head) ?? rest.Head,
        Grip = Grip ?? rest.Grip, Blade = Tip is { } tip ? Pose.Edge(tip, Edge ?? -Vector3.UnitY) : rest.Blade,
        Fist = Fist ?? rest.Fist, Board = Board is { } board ? Pose.Face(board, BoardUp ?? Vector3.UnitY) : rest.Board,
        ElbowR = ElbowR ?? rest.ElbowR, ElbowL = ElbowL ?? rest.ElbowL,
    };
    internal static Vector3? Rad(Vector3? degrees) => degrees * (PI / 180);
}

/// <summary>How far the body has moved at a tick, in metres from where the move began. A height above zero leaves the ground.</summary>
internal readonly record struct Way(float At, float Forward, float Left = 0, float Up = 0);

internal enum Foot : byte { Left, Right }

/// <summary>A foot leaves the ground at one tick and lands at another, at a place in the body's frame at the landing.</summary>
internal readonly record struct Step(Foot Foot, float Lift, float Land, float Left, float Forward, float Yaw = 0, float Height = .07f);

/// <summary>What a blow does to somebody it is too strong for.</summary>
internal enum Heft : byte
{
    /// <summary>Marks the body but stops nobody.</summary>
    Graze,
    /// <summary>One step back.</summary>
    Light,
    /// <summary>Reels for two steps.</summary>
    Heavy,
    /// <summary>Throws the body on its back.</summary>
    Fell
}

[Flags]
internal enum Traits : byte
{
    None = 0,
    /// <summary>Goes through a guard.</summary>
    NoBlock = 1,
    /// <summary>Cannot be parried.</summary>
    NoParry = 2,
    /// <summary>On contact both bodies enter the pair in <see cref="Move.Pair"/>.</summary>
    Grab = 4,
    /// <summary>Breaks pillars: calls <see cref="World.Strike"/> where it touches the castle.</summary>
    Breaks = 8,
    /// <summary>Passes through walls and pillars without a clang.</summary>
    Ghost = 16,
}

internal enum Stuff : byte { Steel, Wood, Flesh, Claw, Bone }

/// <summary>Something that strikes: a segment with a radius that rides on a bone, in the bone's own frame.</summary>
internal sealed record Edge(int Bone, Vector3 From, Vector3 To, float Radius = .03f, Stuff Stuff = Stuff.Steel);

/// <summary>The ticks in which an edge cuts, and what it does. One cut touches the same body once.</summary>
/// <param name="Stance">What it takes from the stance of the one it hits. An empty stance breaks and opens the body.</param>
internal sealed record Cut(int From, int To, float Damage, float Stance)
{
    /// <summary>The striking edge, or null for the weapon in the right hand.</summary>
    public Edge? With { get; init; }
    public Heft Heft { get; init; } = Heft.Light;
    public Traits Traits { get; init; }
    /// <summary>Metres that it throws the other body back.</summary>
    public float Push { get; init; } = .5f;
    /// <summary>How far somebody reels who gives way to it, times the usual.</summary>
    public float Flings { get; init; } = 1;
    /// <summary>Ticks for which both bodies hang on the blow.</summary>
    public int Stop { get; init; } = 4;
}

/// <summary>Something to be heard or seen at a tick of a move, at the end of a bone.</summary>
internal readonly record struct Note(int At, string Cue, float Strength = 1, int Bone = Rig.Chest);

/// <summary>
/// Everything about one attack, dodge or gesture. A move is data: copy one with <c>with</c> to change its timing or its force.
/// Times are ticks from its start, sixty to a second.
/// </summary>
internal sealed record Move(string Name, int Length)
{
    public Key[] Keys { get; init; } = [];
    public Step[] Steps { get; init; } = [];
    /// <summary>How the body travels. It starts at zero.</summary>
    public Way[] Way { get; init; } = [];
    public Cut[] Cuts { get; init; } = [];
    public Note[] Notes { get; init; } = [];
    /// <summary>The tick at which the blade drives into the ground, whoever was in its way.</summary>
    public int Digs { get; init; }
    /// <summary>The tick from which the next attack may start. It defaults to the end.</summary>
    public int Next { get; init; } = Length;
    /// <summary>The tick from which walking, guarding and dodging may end the move.</summary>
    public int Free { get; init; } = Length;
    /// <summary>Which moves follow on which act after <see cref="Next"/>, by name. Other acts start as from a stance.</summary>
    public (Act Act, string Move)[] Then { get; init; } = [];
    /// <summary>What it takes from the stamina.</summary>
    public float Cost { get; init; }
    /// <summary>The body turns toward its foe until this tick, by this many degrees a tick.</summary>
    public int Aim { get; init; }
    public float Turn { get; init; } = 9;
    /// <summary>The distance between both bodies at which the first cut lands best. The way stretches or shrinks to arrive there.</summary>
    public float Reach { get; init; }
    /// <summary>From one tick to before another, nothing can touch the body.</summary>
    public (int From, int To) Safe { get; init; }
    /// <summary>From one tick to before another, no blow short of <see cref="Heft.Heavy"/> interrupts it.</summary>
    public (int From, int To) Steady { get; init; }
    /// <summary>The tick at which the body waits while the button is held, and for how many ticks at most. The blow gains up to its own damage again.</summary>
    public (int At, int Most) Charge { get; init; }
    /// <summary>For a blow out of a fall: the tick from which the body waits until the ground is near. <see cref="Alights"/> ticks later it lands. The blow gains up to its own damage again with the depth of the fall.</summary>
    public int Falls { get; init; }
    public const int Alights = 4;
    /// <summary>For a grab: what the attacker and the one in its hands do together, and how far apart they stand.</summary>
    public Pair? Pair { get; init; }
    /// <summary>The ticks in which the blade of a pair draws a trail. Cuts draw theirs anyway.</summary>
    public (int From, int To) Trail { get; init; }
    /// <summary>The way follows the direction that is asked for, or leads backward without one, while the body keeps facing its foe.</summary>
    public bool Steered { get; init; }
    /// <summary>The tick at which a flask heals, and the share of the full health that it gives.</summary>
    public (int At, float Share) Sip { get; init; }
    /// <summary>The legs are free to walk meanwhile, this fast in metres a second.</summary>
    public float Walks { get; init; }
    /// <summary>The first ticks in which it may still be taken back for a dodge or a guard, or grow into a heavy blow while the same press goes on.</summary>
    public int Yield { get; init; }

    /// <summary>The same blow by a heavier hand. It takes longer to wind up and to recover, and the cut itself stays as fast. Force goes into the damage, the stance and how long the blow hangs.</summary>
    public Move Weigh(float before, float after, float force)
    {
        float from = Cuts[0].From, to = Cuts[^1].To; float W(float at) => at <= from ? at * before : at <= to ? from * before + at - from : from * before + to - from + (at - to) * after; int T(int at) => (int)Round(W(at));
        return this with
        {
            Length = T(Length), Next = T(Next), Free = T(Free), Aim = T(Aim), Safe = (T(Safe.From), T(Safe.To)), Steady = (T(Steady.From), T(Steady.To)), Charge = (T(Charge.At), Charge.Most), Falls = T(Falls), Trail = (T(Trail.From), T(Trail.To)), Yield = T(Yield),
            Keys = [.. Keys.Select(k => k with { At = W(k.At) })], Way = [.. Way.Select(w => w with { At = W(w.At) })], Steps = [.. Steps.Select(s => s with { Lift = W(s.Lift), Land = W(s.Land) })], Notes = [.. Notes.Select(n => n with { At = T(n.At) })],
            Cuts = [.. Cuts.Select(c => c with { From = T(c.From), To = T(c.To), Damage = c.Damage * force, Stance = c.Stance * force, Stop = (int)Round(c.Stop * (.5f + force)), Push = c.Push * force, Flings = c.Flings * Sqrt(force) })],
        };
    }

    /// <summary>The same move at another speed, such as 1.2 to make it a fifth slower.</summary>
    public Move Stretch(float by)
    {
        int T(int at) => (int)Round(at * by);
        return this with
        {
            Length = T(Length), Next = T(Next), Free = T(Free), Aim = T(Aim), Safe = (T(Safe.From), T(Safe.To)), Steady = (T(Steady.From), T(Steady.To)), Charge = (T(Charge.At), Charge.Most), Falls = T(Falls),
            Keys = [.. Keys.Select(k => k with { At = k.At * by })], Way = [.. Way.Select(w => w with { At = w.At * by })],
            Steps = [.. Steps.Select(s => s with { Lift = s.Lift * by, Land = s.Land * by })], Cuts = [.. Cuts.Select(c => c with { From = T(c.From), To = Max(T(c.From) + 1, T(c.To)) })],
            Notes = [.. Notes.Select(n => n with { At = T(n.At) })],
        };
        static int Max(int a, int b) => Math.Max(a, b);
    }
}

/// <summary>Two bodies in one movement: an execution, a riposte, a bite. The second body is carried along at a fixed distance.</summary>
/// <param name="Wound">The tick of the wound.</param>
internal sealed record Pair(Move Mine, Move Theirs, float Distance, int Wound, float Damage)
{
    /// <summary>The tick at which the second body is let go. If the wound killed it, it falls then.</summary>
    public int Loose { get; init; } = Wound;
    /// <summary>The second body looks the same way, because it is taken from behind.</summary>
    public bool Behind { get; init; }
    /// <summary>The second body stays where it lies, and the first one steps up to it.</summary>
    public bool Lies { get; init; }
    /// <summary>Which way it throws a body that dies of it, in metres a second as the attacker sees it.</summary>
    public Vector3 Throws { get; init; } = new(0, 0, 2.5f);
}

/// <summary>A move drawn out for one kind of body: a pose for every tick. The same tick always gives the same pose.</summary>
internal sealed class Film
{
    private readonly Pose[] _poses;
    public Move Move { get; }
    /// <summary>No key moves the head, so it is free to look at the foe.</summary>
    public bool Looks { get; }

    public Film(Move move, Kind kind, Pose rest)
    {
        Move = move; int n = move.Length + 1; _poses = new Pose[n];
        var keys = move.Keys.OrderBy(k => k.At).ToArray();
        Looks = keys.All(k => k.Head == null);
        var stand = rest;
        var hips = Vectors(k => k.Hips, rest.Hips); var pelvis = Vectors(k => Key.Rad(k.Pelvis), rest.Pelvis); var chest = Vectors(k => Key.Rad(k.Chest), rest.Chest); var head = Vectors(k => Key.Rad(k.Head), rest.Head);
        var grip = Vectors(k => k.Grip, rest.Grip); var fist = Vectors(k => k.Fist, rest.Fist);
        var elbows = Vectors(k => k.ElbowR == null && k.ElbowL == null ? null : new(k.ElbowR ?? stand.ElbowR, k.ElbowL ?? stand.ElbowL, 0), new(rest.ElbowR, rest.ElbowL, 0));
        var board = Turns([.. keys.Where(k => k.Board != null).Select(k => (k.At, Pose.Face(k.Board!.Value, k.BoardUp ?? Vector3.UnitY), k.Still))], rest.Board);
        var blade = Turns(Blades(keys, rest), rest.Blade);
        for (int t = 0; t < n; t++)
            _poses[t] = new()
            {
                Hips = hips.At(t), Pelvis = pelvis.At(t), Chest = chest.At(t), Head = head.At(t), Grip = grip.At(t), Blade = blade.At(t),
                Fist = fist.At(t), Board = board.At(t), ElbowR = elbows.At(t).X, ElbowL = elbows.At(t).Y
            };
        if (keys.Any(k => k.Hand != null || k.Point != null)) Bodily(keys, kind, rest);
        Lead(kind.TwoEdged);

        Track Vectors(Func<Key, Vector3?> read, Vector3 rest) => new([.. Ends(keys.Where(k => read(k) != null).Select(k => (k.At, read(k)!.Value, k.Still)), rest)]);
        Spin Turns(IEnumerable<(float, Quaternion, bool)> given, Quaternion rest) => new([.. Ends(given, rest)]);
        IEnumerable<(float At, T Value, bool Still)> Ends<T>(IEnumerable<(float At, T Value, bool Still)> given, T rest)
        {
            var list = given.ToList();
            if (list.Count == 0 || list[0].At > 0) list.Insert(0, (0, rest, false));
            if (list[^1].At < move.Length) list.Add((move.Length, rest, true));
            return list;
        }
    }

    /// <summary>The pose at a tick, which need not be whole. Before the start and after the end it holds.</summary>
    public Pose At(float tick)
    {
        tick = Math.Clamp(tick, 0, _poses.Length - 1); int i = Math.Min((int)tick, _poses.Length - 2);
        return i < 0 ? _poses[0] : Pose.Lerp(_poses[i], _poses[i + 1], tick - i);
    }

    /// <summary>How far the body has travelled at a tick: left, up and forward.</summary>
    public Vector3 Travel(float tick)
    {
        var way = Move.Way; if (way.Length == 0) return default;
        _way ??= new([.. way.Where(w => w.At > 0).Select(w => (w.At, new Vector3(w.Left, w.Up, w.Forward), false)).Prepend((0, default, way[0].At > 0))]);
        return _way.At(tick);
    }
    private Track? _way;

    // Without a given edge, a key turns the edge the way its tip travels, and the faster side of the key decides.
    private static IEnumerable<(float, Quaternion, bool)> Blades(Key[] keys, Pose rest)
    {
        var tips = keys.Where(k => k.Tip != null).ToArray();
        for (int i = 0; i < tips.Length; i++)
        {
            var key = tips[i]; var tip = Vector3.Normalize(key.Tip!.Value);
            if (key.Edge is { } given) { yield return (key.At, Pose.Edge(tip, given), key.Still); continue; }
            var lead = Vector3.Transform(-Vector3.UnitY, rest.Blade) * .02f;
            if (i > 0) lead += Pull(tips[i - 1], key);
            if (i + 1 < tips.Length) lead += Pull(key, tips[i + 1]);
            lead -= tip * Vector3.Dot(lead, tip);
            yield return (key.At, Pose.Edge(tip, lead.LengthSquared() > 1e-6f ? lead : -Vector3.UnitY), key.Still);
        }
        static Vector3 Pull(Key a, Key b)
        {
            var way = Vector3.Normalize(b.Tip!.Value) - Vector3.Normalize(a.Tip!.Value); float speed = way.Length() / Max(1, b.At - a.At);
            return way * speed;
        }
    }

    // The arm as the chest carries it. The edge lies in one plane with the forearm, which is how a fist holds a grip.
    private void Bodily(Key[] keys, Kind kind, Pose rest)
    {
        int n = _poses.Length; var back = Quaternion.Conjugate(Turn.About(rest.Chest)); var last = n - 1;
        Vector3 Own(Vector3 way) => Vector3.Transform(way, back); Vector3 hang = Own(rest.Grip - Skeleton.ShoulderR(rest, kind.Broad)), ahead = Own(Vector3.Transform(Vector3.UnitZ, rest.Blade));
        Vector3 In(float at, Vector3 way) => Vector3.Transform(way, Quaternion.Conjugate(Turn.About(At(at).Chest)));
        List<(float, Vector3, bool)> hands = [.. keys.Where(k => k.Hand != null || k.Grip != null).Select(k => (k.At, k.Hand ?? In(k.At, k.Grip!.Value - Skeleton.ShoulderR(At(k.At), kind.Broad)), k.Still))]; List<(float, Quaternion, bool)> points = []; var roll = Pose.Edge(ahead, -Vector3.UnitY);
        var tips = keys.Where(k => k.Point != null || k.Tip != null).Select(k => (k.At, Vector3.Normalize(k.Point ?? In(k.At, k.Tip!.Value)), k.Still)).ToList(); if (tips.Count == 0 || tips[0].At > 0) tips.Insert(0, (0, ahead, false)); if (tips[^1].At < last) tips.Add((last, ahead, true));
        if (hands.Count == 0 || hands[0].Item1 > 0) hands.Insert(0, (0, hang, false)); if (hands[^1].Item1 < last) hands.Add((last, hang, true));
        // From key to key the blade takes the short way round and does not turn about itself.
        foreach (var (at, tip, still) in tips) { roll = Quaternion.Normalize(Turn.Arc(Vector3.Transform(Vector3.UnitZ, roll), tip) * roll); points.Add((at, roll, still)); }
        var hand = new Track([.. hands]); var point = new Spin([.. points]);
        for (int t = 0; t < n; t++) { ref var p = ref _poses[t]; var chest = Turn.About(p.Chest); p.Grip = Skeleton.ShoulderR(p, kind.Broad) + Vector3.Transform(hand.At(t), chest); p.Blade = Quaternion.Normalize(chest * point.At(t)); }
        var bones = new Bone[Rig.Count]; Span<Quaternion> turn = stackalloc Quaternion[Rig.Count]; Span<Vector3> at_ = stackalloc Vector3[Rig.Count]; var angle = new float[n]; var sure = new float[n]; static Sole Stands(Vector3 foot) => new(new(foot.X, 0, foot.Y), foot.Z * PI / 180, 0); Sole left = Stands(kind.Feet.Left), right = Stands(kind.Feet.Right);
        for (int pass = 0; pass < 3; pass++)
        {
            for (int t = 0; t < n; t++)
            {
                Skeleton.Solve(_poses[t], left, right, false, bones, broad: kind.Broad);
                for (int b = 0; b < Rig.Count; b++) { int parent = Rig.Bind[b].Parent; (turn[b], at_[b]) = parent < 0 ? (bones[b].Rotation, bones[b].Translation) : (Quaternion.Normalize(turn[parent] * bones[b].Rotation), at_[parent] + Vector3.Transform(bones[b].Translation, turn[parent])); }
                var fore = Vector3.Transform(Vector3.Normalize(at_[Rig.HandR] - at_[Rig.ForeR]), Quaternion.Conjugate(_poses[t].Blade));
                angle[t] = Atan2(fore.X, -fore.Y); sure[t] = .02f + fore.X * fore.X + fore.Y * fore.Y;
                if (t > 0) angle[t] = angle[t - 1] + Turn.Wrap(angle[t] - angle[t - 1]);
            }
            for (int t = 0; t < n; t++)
            {
                float sum = 0, total = 0; for (int k = -5; k <= 5; k++) if (t + k >= 0 && t + k < n) { float w = (6 - Abs(k)) * sure[t + k]; sum += angle[t + k] * w; total += w; }
                _poses[t].Blade = Quaternion.Normalize(_poses[t].Blade * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, sum / total));
            }
        }
    }

    // While it cuts, the edge follows the path of the blade exactly.
    private void Lead(bool twoEdged)
    {
        if (Move.Cuts.Length == 0) return;
        int n = _poses.Length; var roll = new float[n]; var weight = new float[n];
        Vector3 Point(int t) { var p = _poses[Math.Clamp(t, 0, n - 1)]; return p.Grip + Vector3.Transform(new(0, 0, .6f), p.Blade); }
        for (int t = 0; t < n; t++)
        {
            float near = Move.Cuts.Where(c => c.With == null).Select(c => t < c.From ? c.From - t : t > c.To ? t - c.To : 0f).DefaultIfEmpty(99).Min();
            var blade = _poses[t].Blade; var local = Vector3.Transform((Point(t + 1) - Point(t - 1)) / 2, Quaternion.Conjugate(blade));
            float speed = Sqrt(local.X * local.X + local.Y * local.Y);
            // A thrust drifts a little to the side as well, but there the point leads and the hand stays as it is.
            weight[t] = (1 - Turn.Smooth(1, 6, near)) * Turn.Smooth(.03f, .07f, speed) * Turn.Smooth(.45f, .80f, speed / Max(1e-4f, local.Length()));
            // Rolling by a positive angle about Z takes the edge, which is -Y, toward +X.
            float angle = speed > 1e-4f ? Atan2(local.X, -local.Y) : 0;
            if (twoEdged && Abs(angle) > PI / 2) angle -= PI * Sign(angle);
            roll[t] = angle * weight[t];
        }
        for (int t = 0; t < n; t++)
        {
            float sum = 0, total = 0;
            for (int k = -2; k <= 2; k++) if (t + k >= 0 && t + k < n) { float w = 3 - Abs(k); sum += roll[t + k] * w; total += w; }
            _poses[t].Blade = Quaternion.Normalize(_poses[t].Blade * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, sum / total));
        }
    }
}

/// <summary>A smooth path through places at uneven times. Its speed at a key never exceeds what the slower side allows, so it does not overshoot.</summary>
internal sealed class Track
{
    private readonly (float At, Vector3 Value, bool Still)[] _keys; private readonly Vector3[] _speed;
    public Track((float At, Vector3 Value, bool Still)[] keys)
    {
        _keys = keys; _speed = new Vector3[keys.Length];
        for (int i = 1; i + 1 < keys.Length; i++)
            if (!keys[i].Still) _speed[i] = Ease((keys[i].Value - keys[i - 1].Value) / (keys[i].At - keys[i - 1].At), (keys[i + 1].Value - keys[i].Value) / (keys[i + 1].At - keys[i].At), keys[i].At - keys[i - 1].At, keys[i + 1].At - keys[i].At);
    }

    internal static Vector3 Ease(Vector3 before, Vector3 after, float spanBefore, float spanAfter)
    {
        var speed = (before * spanAfter + after * spanBefore) / (spanBefore + spanAfter);
        // A turn in the path slows it down, and a slow side holds back a fast one.
        float along = Max(0, Vector3.Dot(speed, before) > 0 && Vector3.Dot(speed, after) > 0 ? 1 : .35f), most = 2.2f * Min(before.Length(), after.Length()), length = speed.Length();
        return length < 1e-7f ? default : speed * (along * Min(1, most / length));
    }

    public Vector3 At(float t)
    {
        if (_keys.Length == 1 || t <= _keys[0].At) return _keys[0].Value; if (t >= _keys[^1].At) return _keys[^1].Value;
        int i = 0; while (_keys[i + 1].At < t) i++;
        var (a, b) = (_keys[i], _keys[i + 1]); float span = b.At - a.At, u = (t - a.At) / span, v = 1 - u;
        return a.Value * (v * v * (1 + 2 * u)) + b.Value * (u * u * (1 + 2 * v)) + (_speed[i] * v - _speed[i + 1] * u) * (u * v * span);
    }
}

/// <summary>The same for rotations.</summary>
internal sealed class Spin
{
    private readonly (float At, Quaternion Value, bool Still)[] _keys; private readonly Vector3[] _speed;
    public Spin((float At, Quaternion Value, bool Still)[] keys)
    {
        _keys = keys; _speed = new Vector3[keys.Length];
        for (int i = 1; i + 1 < keys.Length; i++)
            if (!keys[i].Still) _speed[i] = Track.Ease(Vector(keys[i - 1].Value, keys[i].Value) / (keys[i].At - keys[i - 1].At), Vector(keys[i].Value, keys[i + 1].Value) / (keys[i + 1].At - keys[i].At), keys[i].At - keys[i - 1].At, keys[i + 1].At - keys[i].At);
    }

    /// <summary>The turn from one rotation to another as an axis times an angle, in world axes.</summary>
    public static Vector3 Vector(Quaternion from, Quaternion to)
    {
        var q = to * Quaternion.Conjugate(from); if (q.W < 0) q = -q;
        var axis = new Vector3(q.X, q.Y, q.Z); float s = axis.Length();
        return s < 1e-7f ? axis * 2 : axis * (2 * Atan2(s, q.W) / s);
    }
    public static Quaternion Turned(Quaternion from, Vector3 by)
    {
        float angle = by.Length(); return angle < 1e-7f ? from : Quaternion.Normalize(Quaternion.CreateFromAxisAngle(by / angle, angle) * from);
    }

    public Quaternion At(float t)
    {
        if (_keys.Length == 1 || t <= _keys[0].At) return _keys[0].Value; if (t >= _keys[^1].At) return _keys[^1].Value;
        int i = 0; while (_keys[i + 1].At < t) i++;
        var (a, b) = (_keys[i], _keys[i + 1]); float span = b.At - a.At, u = (t - a.At) / span;
        // A cubic curve on the sphere of rotations, by repeated halving of great arcs.
        Quaternion p = a.Value, q = Turned(a.Value, _speed[i] * (span / 3)), r = Turned(b.Value, -_speed[i + 1] * (span / 3)), s = b.Value;
        Quaternion pq = Arc(p, q), qr = Arc(q, r), rs = Arc(r, s);
        return Quaternion.Normalize(Arc(Arc(pq, qr), Arc(qr, rs)));
        Quaternion Arc(Quaternion from, Quaternion to) => Quaternion.Slerp(from, to, u);
    }
}
