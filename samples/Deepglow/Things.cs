using System.Numerics;
using Mantis.Core;

namespace MantisProject;

internal enum BitKind : byte { Chip, Shard, Ember }

/// <summary>Crystals on the wall. Two or more blows break them.</summary>
internal sealed class Cluster(Sprout sprout, int body)
{
    public readonly Sprout Sprout = sprout;
    public readonly int Body = body;
    public int Cracks, StruckAt = -9999, BrokenAt = -1;
    public bool Broken => BrokenAt >= 0;
    public int Strength => Sprout.Size > 1.4f ? 4 : Sprout.Size > .8f ? 3 : 2;
}

/// <summary>A piece that flies: a chip of rock, or a shard that the player gathers.</summary>
internal sealed class Bit
{
    public BitKind Kind;
    public Hue Hue;
    public int Body, Born, Seed, FlyAt = -1, Value;
    public float Size;
    public Vector3 Before, Now, Way;
    public Quaternion TurnBefore = Quaternion.Identity, Turn = Quaternion.Identity;
}

internal sealed class Stick
{
    public int Body, Born;
    public Vector3 Before, Now;
    public Quaternion TurnBefore = Quaternion.Identity, Turn = Quaternion.Identity;
}

internal enum HeartState : byte { Resting, Carried, Placed }

internal sealed class Heart(Vector3 at)
{
    public Vector3 At = at, Before = at;
    public float Speed;
    public HeartState State;
    public int Since;
}

internal readonly record struct Prop(string Model, Vector3 Half, Vector3 Middle);

/// <summary>A crate or a barrel that can be pushed and blown away.</summary>
internal sealed class Loose(string model, int body, Vector3 offset)
{
    public readonly string Model = model;
    public readonly int Body = body;
    public readonly Vector3 Offset = offset;
    public Vector3 Before, Now;
    public Quaternion TurnBefore = Quaternion.Identity, Turn = Quaternion.Identity;
}

/// <summary>What the picture and the sounds need to know about a blow, a blast or a break.</summary>
internal readonly record struct Mark(int Id, int Tick, string Kind, Vector3 At, Vector3 Out, float Size, Hue Hue, byte Material);
