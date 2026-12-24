using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>A captured scene in the world. The matrix may move, turn and scale evenly.</summary>
public sealed class SplatInstance
{
    /// <summary>Most instances in one scene.</summary>
    public const int Limit = 64;

    public SplatInstance(SplatCloud cloud, Matrix4x4? model = null)
    {
        ArgumentNullException.ThrowIfNull(cloud);
        Cloud = cloud;
        Model = model ?? Matrix4x4.Identity;
    }

    public SplatCloud Cloud { get; }

    /// <summary>Places the cloud. It draws as standing still, so temporal anti-aliasing blurs a cloud that moves.</summary>
    public Matrix4x4 Model
    {
        get;
        set
        {
            _ = SplatSource.Decompose(value);
            field = value;
        }
    }

    /// <summary>Multiplies the display color.</summary>
    public Vector3 Tint { get; set; } = Vector3.One;
    /// <summary>Fades the whole cloud, from 0 to 1.</summary>
    public float Opacity { get; set; } = 1;

    /// <summary>The colliders of the cloud in the world.</summary>
    public IEnumerable<SplatCollider> Colliders => Cloud.Colliders.Select(box => box.Placed(Model));

    /// <summary>The colliders as solids for <see cref="CharacterMotor"/>. See <see cref="SplatCollider.Solid"/>.</summary>
    public PhysicsBox[] Solids() => [.. Colliders.Select(static box => box.Solid())];

    internal void Validate()
    {
        if (!(Opacity is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(Opacity), "Expected an opacity from 0 to 1.");
        if (!(Tint.X >= 0 && Tint.Y >= 0 && Tint.Z >= 0 && float.IsFinite(Tint.X + Tint.Y + Tint.Z)))
            throw new ArgumentOutOfRangeException(nameof(Tint), "Expected a finite nonnegative tint.");
    }
}
