using System.Numerics;
using System.Runtime.Intrinsics;

namespace Mantis.Rendering;

/// <summary>
/// Plays the clips of a <see cref="MotionDatabase"/> for one character. Several times a second it looks for the frame
/// that continues the current stride and follows the wished path best, and goes there when that is clearly better than
/// playing on. The pose never jumps: the difference at the change fades out while the new clip plays at once.
/// Update it in the fixed tick. See docs/motion-matching.md.
/// </summary>
public sealed class MotionMatcher
{
    private const uint Magic = 0x314d4d41; // "AMM1"
    private const float Ln2 = .6931472f, Step = 1 / 60f;

    // What is left of the poses before the changes, as an offset from the clip and its speed.
    private struct Offset
    {
        public Vector3 Move, MoveRate, Turn, TurnRate;
    }

    private readonly MotionDatabase _database;
    private readonly Offset[] _offsets;
    private readonly Bone[] _a, _b, _c, _d;
    private readonly MotionTarget[] _path;
    private readonly Vector128<float>[] _query;
    private readonly int _firstSource;
    private readonly float _firstTime;
    private int _source;
    private float _time, _wait;
    private Vector2 _paceMove;
    private float _paceTurn;
    private bool _hasPath;

    /// <summary>Seconds between searches. A wish that changes abruptly, or the end of a clip, searches at once.</summary>
    public float Interval { get; init => field = Positive(value); } = .1f;
    /// <summary>Seconds until half of the difference between two poses has faded.</summary>
    public float FadeHalfLife { get; init => field = Positive(value); } = .08f;
    /// <summary>
    /// How much cheaper another frame must be before the matcher leaves the clip it plays, as a share of the current
    /// cost. Higher values change less often and follow the wish more loosely.
    /// </summary>
    public float Reluctance
    {
        get;
        init => field = value is >= 0 and < 1 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = .15f;

    public MotionDatabase Database => _database;
    /// <summary>The clip that plays now.</summary>
    public string Clip => _database.Sources[_source].Clip.Name;
    /// <summary>Seconds into the clip.</summary>
    public float ClipTime => _time;
    /// <summary>Ground travel of the last <see cref="Update"/>. Zero after a reset or a restore.</summary>
    public RootStep RootDelta { get; private set; }
    /// <summary>Squared distance between the wish and the frame that plays, from the last search.</summary>
    public float Cost { get; private set; }
    /// <summary>Frames compared by the last <see cref="Update"/>, or zero when it did not search.</summary>
    public int Compared { get; private set; }
    /// <summary>Whether the last <see cref="Update"/> went to another frame.</summary>
    public bool Changed { get; private set; }
    /// <summary>Searches and changes since the last reset.</summary>
    public int Searches { get; private set; }
    public int Changes { get; private set; }

    /// <summary>Start in a clip, such as an idle.</summary>
    public MotionMatcher(MotionDatabase database, string clip, float time = 0)
    {
        ArgumentNullException.ThrowIfNull(database);
        _database = database;
        _firstSource = Array.FindIndex(database.Sources, s => s.Clip.Name == clip);
        if (_firstSource < 0) throw new ArgumentException($"The database has no clip '{clip}'.", nameof(clip));
        if (!(time >= 0 && time <= database.Sources[_firstSource].Clip.Duration)) throw new ArgumentOutOfRangeException(nameof(time));
        _firstTime = time;
        int bones = database.Model.Bones.Count;
        _offsets = new Offset[bones];
        (_a, _b, _c, _d) = (new Bone[bones], new Bone[bones], new Bone[bones], new Bone[bones]);
        _path = new MotionTarget[database.Horizons.Length];
        _query = new Vector128<float>[database.QueryLength];
        Reset();
    }

    private static float Positive(float value) => value > 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));

    public void Reset()
    {
        (_source, _time, _wait) = (_firstSource, _firstTime, 0);
        Array.Clear(_offsets);
        (_paceMove, _paceTurn, _hasPath) = (default, 0, false);
        (RootDelta, Cost, Compared, Changed, Searches, Changes) = (default, 0, 0, false, 0, 0);
    }

    /// <summary>
    /// Play on by seconds of game time, then follow the wished path. It has one target per
    /// <see cref="MotionFeatures.Horizons"/>, usually from <see cref="MotionSteering.Predict"/>.
    /// </summary>
    public void Update(float seconds, ReadOnlySpan<MotionTarget> path)
    {
        if (!(seconds > 0 && float.IsFinite(seconds))) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (path.Length != _path.Length) throw new ArgumentException("Expected one target per horizon.", nameof(path));
        foreach (var target in path)
            if (!float.IsFinite(target.Position.X) || !float.IsFinite(target.Position.Y) || !float.IsFinite(target.Turn))
                throw new ArgumentException("Expected finite targets.", nameof(path));

        ref readonly var source = ref _database.Sources[_source];
        float before = _time;
        var step = MotionDatabase.Travel(source, before, before + seconds);
        _time += seconds;
        // The pace fades like the pose, so the character's speed does not jump either.
        float decay = 2 * Ln2 / FadeHalfLife;
        float keep = MathF.Exp(-decay * seconds);
        RootDelta = new(step.Move + _paceMove * seconds, step.Turn + _paceTurn * seconds);
        (_paceMove, _paceTurn) = (_paceMove * keep, _paceTurn * keep);
        for (int b = 0; b < _offsets.Length; b++)
        {
            ref var o = ref _offsets[b];
            Fade(ref o.Move, ref o.MoveRate, seconds, decay, keep);
            Fade(ref o.Turn, ref o.TurnRate, seconds, decay, keep);
        }
        bool ended = false;
        if (source.Loop)
        {
            if (source.Clip.Duration > 0) _time -= MathF.Floor(_time / source.Clip.Duration) * source.Clip.Duration;
            else _time = 0;
        }
        else if (_time >= source.Clip.Duration) (_time, ended) = (source.Clip.Duration, true);

        bool abrupt = !_hasPath;
        for (int i = 0; i < path.Length && !abrupt; i++)
            abrupt = Vector2.Distance(path[i].Position, _path[i].Position) > .15f || MathF.Abs(path[i].Turn - _path[i].Turn) > .25f;
        path.CopyTo(_path);
        _hasPath = true;
        _wait -= seconds;
        (Compared, Changed) = (0, false);
        if (_wait > 1e-5f && !ended && !abrupt) return;
        _wait = Interval;
        Search(ended);
    }

    private static void Fade(ref Vector3 value, ref Vector3 rate, float seconds, float y, float e)
    {
        var j = rate + value * y;
        value = e * (value + j * seconds);
        rate = e * (rate - j * y * seconds);
    }

    private void Search(bool ended)
    {
        int frame = _database.FrameAt(_source, _time);
        _database.Query(frame, _path, _query);
        Cost = _database.Cost(frame, _query);
        var match = _database.Search(_query, ended ? float.PositiveInfinity : Cost * (1 - Reluctance));
        Searches++;
        Compared = match.Compared;
        if (match.Frame < 0) return;
        var (source, time) = _database.Locate(match.Frame);
        // The neighbors of the current frame are the same motion.
        if (source == _source && !ended)
        {
            float apart = MathF.Abs(time - _time);
            if (_database.Sources[source].Loop) apart = MathF.Min(apart, _database.Sources[source].Clip.Duration - apart);
            if (apart < .15f) return;
        }
        Cost = match.Cost;
        Go(source, time);
    }

    private void Go(int next, float time)
    {
        ref readonly var from = ref _database.Sources[_source];
        ref readonly var to = ref _database.Sources[next];
        // Both speeds come from two poses a sixtieth of a second apart. A clip that ended stands still.
        _database.Pose(from, from.Loop ? _time - Step : MathF.Max(0, _time - Step), _a);
        _database.Pose(from, _time, _b);
        float start = to.Loop ? time : MathF.Min(time, MathF.Max(0, to.Clip.Duration - Step));
        _database.Pose(to, start, _c);
        _database.Pose(to, start + Step, _d);
        for (int b = 0; b < _offsets.Length; b++)
        {
            ref var o = ref _offsets[b];
            var shown = Quaternion.Normalize(Exp(o.Turn) * _b[b].Rotation);
            o.Move += _b[b].Translation - _c[b].Translation;
            o.MoveRate += ((_b[b].Translation - _a[b].Translation) - (_d[b].Translation - _c[b].Translation)) / Step;
            o.Turn = Log(shown * Quaternion.Conjugate(_c[b].Rotation));
            o.TurnRate += (Log(_b[b].Rotation * Quaternion.Conjugate(_a[b].Rotation)) - Log(_d[b].Rotation * Quaternion.Conjugate(_c[b].Rotation))) / Step;
        }
        var old = MotionDatabase.Travel(from, _time, _time + Step);
        var pace = MotionDatabase.Travel(to, time, time + Step);
        _paceMove += (old.Move - pace.Move) / Step;
        _paceTurn += (old.Turn - pace.Turn) / Step;
        (_source, _time) = (next, time);
        Changed = true;
        Changes++;
    }

    private static Vector3 Log(Quaternion q)
    {
        if (q.W < 0) q = -q;
        var axis = new Vector3(q.X, q.Y, q.Z);
        float length = axis.Length();
        return length < 1e-6f ? 2 * axis : axis * (2 * MathF.Atan2(length, q.W) / length);
    }

    private static Quaternion Exp(Vector3 turn)
    {
        float angle = turn.Length();
        return angle < 1e-6f ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(turn / angle, angle);
    }

    /// <summary>
    /// Write the pose as local transforms, one per bone. Lay other clips over it with <see cref="Bone.Lerp"/>, or pass
    /// it to IK and <see cref="SkinPose.SetLocal(ReadOnlySpan{Bone})"/>.
    /// </summary>
    public void Evaluate(Span<Bone> local)
    {
        if (local.Length != _offsets.Length) throw new ArgumentException("Expected one transform per bone.", nameof(local));
        _database.Pose(_database.Sources[_source], _time, _a);
        for (int b = 0; b < local.Length; b++)
        {
            ref readonly var o = ref _offsets[b];
            local[b] = _a[b] with { Translation = _a[b].Translation + o.Move, Rotation = Quaternion.Normalize(Exp(o.Turn) * _a[b].Rotation) };
        }
    }

    /// <summary>Save the clip, its time and every fading offset. Restore into a matcher of the same database.</summary>
    public byte[] Capture()
    {
        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream))
        {
            w.Write(Magic);
            w.Write(_database.Frames);
            w.Write(_offsets.Length);
            w.Write(_path.Length);
            w.Write(_source);
            foreach (float f in (float[])[_time, _wait, _paceMove.X, _paceMove.Y, _paceTurn, Cost]) w.Write(f);
            w.Write(Searches);
            w.Write(Changes);
            w.Write(_hasPath);
            foreach (var p in _path) { w.Write(p.Position.X); w.Write(p.Position.Y); w.Write(p.Turn); }
            foreach (var o in _offsets)
                foreach (var v in (Vector3[])[o.Move, o.MoveRate, o.Turn, o.TurnRate]) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
        }
        return stream.ToArray();
    }

    public void Restore(ReadOnlySpan<byte> data)
    {
        using var r = new BinaryReader(new MemoryStream(data.ToArray()));
        float Read() => r.ReadSingle() is var f && float.IsFinite(f) ? f : throw new InvalidDataException("Invalid number in a motion snapshot.");
        try
        {
            if (r.ReadUInt32() != Magic) throw new InvalidDataException("Not a motion matching snapshot.");
            if (r.ReadInt32() != _database.Frames || r.ReadInt32() != _offsets.Length || r.ReadInt32() != _path.Length)
                throw new InvalidDataException("The snapshot belongs to another motion database.");
            int source = r.ReadInt32();
            if ((uint)source >= _database.Sources.Length) throw new InvalidDataException("Invalid clip in a motion snapshot.");
            float time = Read(), wait = Read();
            if (!(time >= 0 && time <= _database.Sources[source].Clip.Duration)) throw new InvalidDataException("Invalid time in a motion snapshot.");
            var paceMove = new Vector2(Read(), Read());
            float paceTurn = Read(), cost = Read();
            int searches = r.ReadInt32(), changes = r.ReadInt32();
            bool hasPath = r.ReadBoolean();
            var path = new MotionTarget[_path.Length];
            for (int i = 0; i < path.Length; i++) path[i] = new(new(Read(), Read()), Read());
            Vector3 Vector() => new(Read(), Read(), Read());
            var offsets = new Offset[_offsets.Length];
            for (int i = 0; i < offsets.Length; i++)
                offsets[i] = new() { Move = Vector(), MoveRate = Vector(), Turn = Vector(), TurnRate = Vector() };
            if (r.BaseStream.Position != r.BaseStream.Length) throw new InvalidDataException("Trailing motion data.");
            (_source, _time, _wait, _paceMove, _paceTurn, _hasPath) = (source, time, wait, paceMove, paceTurn, hasPath);
            (Cost, Searches, Changes, Compared, Changed, RootDelta) = (cost, searches, changes, 0, false, default);
            path.CopyTo(_path, 0);
            offsets.CopyTo(_offsets, 0);
        }
        catch (EndOfStreamException)
        {
            throw new InvalidDataException("Truncated motion matching snapshot.");
        }
    }
}
