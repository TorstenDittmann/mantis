using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A snow monkey bathes in a hot spring. The light starts in front of it, walks around until it stands behind, and
/// then the camera draws back to the rest of the troop.
/// </summary>
public sealed class ProjectGame : Game, ICheckpointableGame
{
    public const int Length = 1500;
    private const float Dt = 1 / 60f;

    // Seconds, then turn, nod and tilt of the head in degrees.
    private static readonly (float At, float Turn, float Nod, float Tilt)[] Moves =
    [
        (0, -24, 4, 0), (1.6f, -22, 6, -2), (3, 12, -2, 3), (4.8f, 16, 0, 5), (6, 4, 8, 0), (7.6f, 2, 9, -3), (9, -30, 0, -4), (11, -34, -2, -2),
        (12.4f, -8, 5, 4), (14.5f, -4, 6, 5), (16, 20, -3, 0), (18.5f, 24, -2, -3), (20, 2, 5, 0), (25, 0, 7, 2)
    ];
    private static readonly float[] Blinks = [1.7f, 4.1f, 6.2f, 9.1f, 12.5f, 13.1f, 16.2f, 19.7f, 23];

    private Vector3 _sway, _speed, _swayBefore;
    private Bath? _bath;

    public override string Title => "Onsen";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Length;
    public override Replay<GameInput> Replay { get; } = new([new(Length, GameInput.None)]);

    internal static float Ease(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>Turn, nod and tilt of the head in radians.</summary>
    internal static Vector3 Head(float seconds)
    {
        int k = 0;
        while (k + 2 < Moves.Length && Moves[k + 1].At <= seconds) k++;
        var (a, b) = (Moves[k], Moves[k + 1]);
        float s = Ease(a.At, b.At, seconds);
        var degrees = Vector3.Lerp(new(a.Turn, a.Nod, a.Tilt), new(b.Turn, b.Nod, b.Tilt), s)
            + new Vector3(1.2f * Sin(seconds * .9f), .8f * Sin(seconds * 1.7f), .6f * Sin(seconds * 1.2f));
        return degrees * PI / 180;
    }

    /// <summary>How far the lids are closed, from 0 to 1.</summary>
    internal static float Lids(float seconds)
    {
        float shut = .12f;
        // The upper lid falls faster than it lifts. Hold the seal briefly.
        foreach (float at in Blinks)
            shut = Max(shut, Ease(at - .10f, at - .018f, seconds) * Ease(at + .19f, at + .026f, seconds));
        // It dozes off while the light is behind it.
        return Max(shut, .86f * Ease(12.6f, 14, seconds) * Ease(16.4f, 15.6f, seconds));
    }

    /// <summary>Where the light stands: 0 in front and 1 behind.</summary>
    internal static float Behind(float seconds) => Ease(7.5f, 12, seconds);

    /// <summary>How far the camera has drawn back, from 0 to 1.</summary>
    internal static float Away(float seconds) => Ease(18.5f, 23.5f, seconds);

    protected override void OnReset() => _sway = _speed = _swayBefore = default;

    protected override void OnTick(GameInput input)
    {
        // Hair is a soft spring behind the head.
        float now = Tick * Dt;
        var moved = (Head(now) - Head(now - Dt)) / Dt;
        _swayBefore = _sway;
        _speed += ((new Vector3(-moved.X, 0, 0) * .006f - _sway) * 90 - _speed * 9) * Dt;
        _sway += _speed * Dt;
        if (Tick == 450) Emit(new("moves", "light", "behind"));
        if (Tick == 1110) Emit(new("moves", "camera", "away"));
    }

    public override JsonObject State
    {
        get
        {
            float now = Tick * Dt;
            return new()
            {
                ["monkey"] = new JsonObject { ["turn"] = Round(Head(now).X, 4), ["lids"] = Round(Lids(now), 4), ["sway"] = Round(_sway.X, 6) },
                ["light"] = new JsonObject { ["behind"] = Round(Behind(now), 4) },
                ["camera"] = new JsonObject { ["away"] = Round(Away(now), 4), ["detail"] = Bath.DetailAt(Bath.Camera(now).Eye.Length()) }
            };
        }
    }

    public byte[] CaptureCheckpoint()
    {
        var data = new byte[24];
        for (int i = 0; i < 3; i++)
        {
            BitConverter.TryWriteBytes(data.AsSpan(4 * i), _sway[i]);
            BitConverter.TryWriteBytes(data.AsSpan(12 + 4 * i), _speed[i]);
        }
        return data;
    }

    public void RestoreCheckpoint(ReadOnlySpan<byte> data)
    {
        for (int i = 0; i < 3; i++)
        {
            _sway[i] = BitConverter.ToSingle(data[(4 * i)..]);
            _speed[i] = BitConverter.ToSingle(data[(12 + 4 * i)..]);
        }
        _swayBefore = _sway;
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>
        (_bath ??= new()).Draw((float)TickAt(blend) * Dt, aspect, Vector3.Lerp(_swayBefore, _sway, blend));
}
