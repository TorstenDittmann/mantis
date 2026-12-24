using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Core;

/// <summary>Where a ghost is at one moment.</summary>
public readonly record struct GhostPose(Vector3 Position, Quaternion Orientation);

/// <summary>
/// Records how something moves, to race against it later. Call <see cref="Record"/> in OnReset and in every tick, and
/// <see cref="Return"/> in RestoreCheckpoint. <see cref="Finish"/> gives the track to keep. It takes 28 bytes per tick.
/// </summary>
public sealed class GhostRecorder
{
    private readonly List<GhostPose> _poses = [];
    // Ticks that were skipped and only hold the pose before them.
    private int _gap, _gapEnd = -1;

    /// <summary>The last recorded tick, or -1 when nothing is recorded.</summary>
    public int LastTick { get; private set; } = -1;
    /// <summary>
    /// Whether every tick since tick 0 is recorded. It is false after a hot reload or a jump into the middle of a run, and
    /// for runs longer than <see cref="GhostTrack.MaxTicks"/>. Do not keep such a track.
    /// </summary>
    public bool Complete => LastTick >= 0 && (_gap > _gapEnd || LastTick < _gap);

    /// <summary>Record the pose after a tick. Going back and recording a tick again replaces it.</summary>
    public void Record(int tick, Vector3 position, Quaternion orientation)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        if (!Physics3D.Finite(position)) throw new ArgumentOutOfRangeException(nameof(position), "Expected a finite position.");
        if (!(orientation.LengthSquared() is > .5f and < 2)) throw new ArgumentOutOfRangeException(nameof(orientation), "Expected a unit quaternion.");
        var pose = new GhostPose(position, orientation);
        if (tick > GhostTrack.MaxTicks)
        {
            (_gap, _gapEnd, LastTick) = (0, int.MaxValue, GhostTrack.MaxTicks);
            return;
        }
        if (tick == 0) (_gap, _gapEnd) = (0, -1);
        if (tick > _poses.Count)
        {
            if (_gap > _gapEnd) _gap = _poses.Count;
            _gapEnd = tick - 1;
            var before = _poses.Count > 0 ? _poses[^1] : pose;
            while (_poses.Count < tick) _poses.Add(before);
        }
        if (tick == _poses.Count) _poses.Add(pose);
        else _poses[tick] = pose;
        if (tick == _gap && _gap <= _gapEnd) _gap++;
        LastTick = tick;
    }

    /// <summary>
    /// Follow the game to another tick that was recorded before, such as the one of a restored checkpoint. The way after it
    /// is not part of the track unless the game comes back to it.
    /// </summary>
    public void Return(int tick) => LastTick = Math.Clamp(tick, -1, _poses.Count - 1);

    /// <summary>The track up to <see cref="LastTick"/>.</summary>
    /// <param name="interval">Ticks between two kept poses, from 1 to 60. Three keep a fast car smooth and take 400 bytes per second.</param>
    public GhostTrack Finish(int interval = 3)
    {
        if (LastTick < 0) throw new InvalidOperationException("Nothing is recorded.");
        return new(CollectionsMarshal.AsSpan(_poses)[..(LastTick + 1)], interval);
    }
}

/// <summary>
/// A recorded way to race against. Show it with <see cref="At"/> in Draw. The simulation must not read it, because it
/// comes from outside of the recording.
/// </summary>
public sealed class GhostTrack
{
    /// <summary>Ten minutes.</summary>
    public const int MaxTicks = 36_000;
    private const uint Magic = 0x3148474D; // "MGH1"
    private const int HeaderBytes = 12, SampleBytes = 20;

    private readonly record struct Sample(Vector3 Position, short X, short Y, short Z, short W);

    // One every Interval ticks from tick 0, then the one of the last tick.
    private readonly Sample[] _samples;

    /// <summary>A track from the pose after each tick, starting with tick 0.</summary>
    public GhostTrack(ReadOnlySpan<GhostPose> poses, int interval = 3)
    {
        if (interval is < 1 or > 60) throw new ArgumentOutOfRangeException(nameof(interval), "Expected 1 to 60 ticks.");
        if (poses.Length is 0 or > MaxTicks + 1) throw new ArgumentOutOfRangeException(nameof(poses), $"Expected 1 to {MaxTicks + 1} poses.");
        Interval = interval;
        LastTick = poses.Length - 1;
        _samples = new Sample[LastTick / interval + 2];
        for (int i = 0; i < _samples.Length - 1; i++) _samples[i] = Pack(poses[i * interval]);
        _samples[^1] = Pack(poses[^1]);
    }

    private GhostTrack(Sample[] samples, int interval, int last) => (_samples, Interval, LastTick) = (samples, interval, last);

    public int Interval { get; }
    /// <summary>The last tick. Divide by 60 for the time of the run in seconds.</summary>
    public int LastTick { get; }

    /// <summary>The pose at a tick with a fraction, such as Tick - 1 + blend. Before the start and after the end it stands still.</summary>
    public GhostPose At(double tick)
    {
        if (double.IsNaN(tick)) throw new ArgumentOutOfRangeException(nameof(tick));
        tick = Math.Clamp(tick, 0, LastTick);
        int index = (int)(tick / Interval), from = index * Interval, to = Math.Min(from + Interval, LastTick);
        var a = Unpack(_samples[index]);
        if (to == from) return a;
        var b = Unpack(_samples[index + 1]);
        float amount = (float)((tick - from) / (to - from));
        return new(Vector3.Lerp(a.Position, b.Position, amount), Quaternion.Slerp(a.Orientation, b.Orientation, amount));
    }

    /// <summary>The track as bytes, for a <c>SaveProfile</c>, a file or a server.</summary>
    public byte[] Save()
    {
        var data = new byte[HeaderBytes + _samples.Length * SampleBytes];
        MemoryMarshal.Write(data, Magic);
        MemoryMarshal.Write(data.AsSpan(4), Interval);
        MemoryMarshal.Write(data.AsSpan(8), LastTick);
        MemoryMarshal.AsBytes(_samples.AsSpan()).CopyTo(data.AsSpan(HeaderBytes));
        return data;
    }

    /// <summary>Read a saved track. Damaged data throws <see cref="InvalidDataException"/>.</summary>
    public static GhostTrack Load(ReadOnlySpan<byte> data)
    {
        if (data.Length < HeaderBytes + 2 * SampleBytes || MemoryMarshal.Read<uint>(data) != Magic)
            throw new InvalidDataException("This is not a ghost track.");
        int interval = MemoryMarshal.Read<int>(data[4..]), last = MemoryMarshal.Read<int>(data[8..]);
        if (interval is < 1 or > 60 || last is < 0 or > MaxTicks || data.Length != HeaderBytes + (last / interval + 2) * SampleBytes)
            throw new InvalidDataException("The ghost track is damaged.");
        var samples = new Sample[last / interval + 2];
        data[HeaderBytes..].CopyTo(MemoryMarshal.AsBytes(samples.AsSpan()));
        foreach (var sample in samples)
            if (!Physics3D.Finite(sample.Position) || sample is { X: 0, Y: 0, Z: 0, W: 0 }) throw new InvalidDataException("The ghost track is damaged.");
        return new(samples, interval, last);
    }

    private static Sample Pack(GhostPose pose) =>
        new(pose.Position, Short(pose.Orientation.X), Short(pose.Orientation.Y), Short(pose.Orientation.Z), Short(pose.Orientation.W));
    private static short Short(float value) => (short)MathF.Round(Math.Clamp(value, -1, 1) * short.MaxValue);
    private static GhostPose Unpack(Sample s) => new(s.Position, Quaternion.Normalize(new(s.X, s.Y, s.Z, s.W)));
}
