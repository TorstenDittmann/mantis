using System.Numerics;
using System.Runtime.InteropServices;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

// What bodies do to loose ground.
public sealed partial class RigidWorld
{
    /// <summary>One shape on loose ground: the force on it, and how the shape slides over it. A tread has a width and an axle.</summary>
    internal struct LooseContact
    {
        public RigidPart Part;
        public Vector3 Point, Velocity, Slip, Axle;
        public float Load, Tread;
    }

    /// <summary>
    /// Give a round wheel a flat tread. On <see cref="LooseGround"/> it then presses a rut as wide as the tread instead of a round one, and feels only the
    /// ground below it. The axle is the X axis of the body. Zero makes it a sphere again.
    /// </summary>
    public void SetTread(int id, float width)
    {
        ref var b = ref Get(id);
        if (b.PartCount != 1 || _parts[b.FirstPart].Shape.Kind != RigidShapeKind.Sphere) throw new ArgumentException("Only a single sphere can have a tread.", nameof(id));
        if (!(width >= 0) || width > 2 * _parts[b.FirstPart].Shape.Radius) throw new ArgumentOutOfRangeException(nameof(width), "Expected a tread no wider than the wheel is high.");
        b.Tread = width;
    }

    /// <summary>Slow a body down by the work that its way through loose ground takes, but never by more than a share of its load.</summary>
    internal void Resist(int id, float work, float load, float seconds)
    {
        ref var b = ref Get(id);
        var level = b.Velocity with { Y = 0 };
        float speed = Length(level);
        if (b.InverseMass == 0 || speed < .05f) return;
        float impulse = MathF.Min(work / speed, MathF.Min(MaxLooseDrag * load * seconds, .5f * speed / b.InverseMass));
        b.Velocity -= Scale(level, impulse * b.InverseMass / speed);
    }

    private const float MaxLooseDrag = .6f;

    internal void FindLooseContacts(LooseGround loose, List<LooseContact> found, float seconds)
    {
        found.Clear();
        ulong last = 0;
        for (int i = 0; i < _manifoldCount; i++)
        {
            ref readonly var m = ref _manifolds[i];
            if ((m.Key & GroundKey) == 0 || !(m.Impulse > 0) || !ReferenceEquals(_bodies[m.A].Terrain, loose.Surface)) continue;
            ref readonly var b = ref CollectionsMarshal.AsSpan(_bodies)[m.B];
            if (b.Sleeping || b.Disabled) continue;
            float load = m.Impulse * MathF.Max(0, m.Normal.Y) / seconds;
            Vector3 arm = default;
            for (int k = m.First; k < m.First + m.Count; k++) arm += _points[k].AnchorB;
            arm = Scale(arm, 1f / m.Count);
            var slip = b.Velocity + Cross(b.AngularVelocity, arm);
            slip -= Scale(m.Normal, Dot(m.Normal, slip));
            // The manifolds of one shape follow each other.
            if (found.Count > 0 && m.Key == last)
            {
                ref var before = ref CollectionsMarshal.AsSpan(found)[^1];
                if (load > before.Load) (before.Point, before.Slip) = (b.Center + arm, slip);
                before.Load += load;
                continue;
            }
            last = m.Key;
            found.Add(new()
            {
                Part = _parts[(int)(m.Key & uint.MaxValue)], Point = b.Center + arm, Velocity = b.Velocity, Slip = slip, Load = load, Tread = b.Tread,
                Axle = Rotate(b.Rotation, Vector3.UnitX)
            });
        }
    }
}
