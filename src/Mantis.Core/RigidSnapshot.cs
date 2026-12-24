using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Core;

public sealed partial class RigidWorld
{
    // Version 1 had no removed slots and kept each body's motion in the signature. Version 2 had no ball joints,
    // drives, disabled bodies and ignored pairs. Version 3 had no terrain. Version 4 had no wheels. Version 5 had no
    // layers, triggers and motors.
    private const uint FirstSaveMagic = 0x3157524D, SecondSaveMagic = 0x3257524D, ThirdSaveMagic = 0x3357524D, FourthSaveMagic = 0x3457524D,
        FifthSaveMagic = 0x3557524D, SaveMagic = 0x3657524D; // "MRW1" to "MRW6"
    private const int SaveVersion = 6;

    /// <summary>
    /// Save everything that changes over time: poses, velocities, motion types, removed and disabled bodies, ignored
    /// pairs, sleep, layers, who is inside each trigger, gravity, the tick, contact impulses and every joint with its definition, drive, load and breakage. Shapes, terrain and sculpted ground are not included. The
    /// bytes are identical on every runtime.
    /// </summary>
    public byte[] Save()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        var codec = new Codec(writer, null);
        codec.Value(SaveMagic);
        codec.Value(_bodies.Count);
        codec.Value(Signature(_bodies.Count, false));
        Transfer(codec, CollectionsMarshal.AsSpan(_bodies), CollectionsMarshal.AsSpan(_joints), this);
        writer.Write(Hash(stream.GetBuffer().AsSpan(0, (int)stream.Length)));
        return stream.ToArray();
    }

    /// <summary>
    /// Return to a saved state and continue bit for bit as the original would have. The world must have the
    /// same settings and hold the same bodies in the same order, such as a level built again from its
    /// data. Bodies added after the save are removed. Joints come from the save, so do not add them first.
    /// Invalid data throws and leaves the world unchanged.
    /// </summary>
    public void Restore(ReadOnlySpan<byte> save)
    {
        if (save.Length < 24 || Hash(save[..^8]) != MemoryMarshal.Read<ulong>(save[^8..]))
            throw new InvalidDataException("The rigid-body save is damaged.");
        using var reader = new BinaryReader(new MemoryStream(save[..^8].ToArray()));
        int version = reader.ReadUInt32() switch
        {
            FirstSaveMagic => 1,
            SecondSaveMagic => 2,
            ThirdSaveMagic => 3,
            FourthSaveMagic => 4,
            FifthSaveMagic => 5,
            SaveMagic => SaveVersion,
            _ => throw new InvalidDataException("This is not a supported rigid-body save.")
        };
        int count = reader.ReadInt32();
        if (count < 0 || count > _bodies.Count || reader.ReadUInt64() != Signature(count, version == 1))
            throw new InvalidDataException("The save belongs to a world with other bodies or settings.");

        ClearForces(CollectionsMarshal.AsSpan(_bodies));
        if (count < _bodies.Count)
        {
            int parts = _bodies[count].FirstPart;
            _bodies.RemoveRange(count, _bodies.Count - count);
            _parts.RemoveRange(parts, _parts.Count - parts);
            _grounds.RemoveAll(id => id >= count);
            _caves.RemoveAll(id => id >= count);
            _triggers.RemoveAll(id => id >= count);
        }
        var codec = new Codec(null, reader, version);
        Transfer(codec, CollectionsMarshal.AsSpan(_bodies), default, this);
        ListParts();
        Relink();
        _groundSeen = -1;
    }

    private static ulong Hash(ReadOnlySpan<byte> data)
    {
        ulong hash = 14695981039346656037;
        foreach (byte b in data) hash = (hash ^ b) * 1099511628211;
        return hash;
    }

    // Identifies the settings and the first bodies with their shapes.
    private ulong Signature(int count, bool motion)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        var codec = new Codec(writer, null);
        codec.Value(Substeps);
        foreach (float setting in (ReadOnlySpan<float>)[ContactHertz, ContactDampingRatio, MaxPushVelocity, RestitutionThreshold,
            SleepVelocity, SleepSeconds, LinearDamping, AngularDamping, RollingResistance, JointHertz, JointDampingRatio, MaxJointCorrection])
            codec.Value(setting);
        for (int i = 0; i < count; i++)
        {
            var b = _bodies[i];
            if (motion) codec.Value((int)b.Motion);
            codec.Value(b.Friction);
            codec.Value(b.Restitution);
            codec.Value(b.PartCount);
            if (b.Terrain is not null) codec.Value(b.Terrain.CellSize);
            if (b.Sculpted is not null) codec.Value(-b.Sculpted.CellSize);
            for (int p = b.FirstPart; p < b.FirstPart + b.PartCount; p++)
            {
                var shape = _parts[p].Shape;
                codec.Value(shape.Position);
                codec.Value(shape.Rotation);
                codec.Value(shape.Radius);
                codec.Value(shape.Density);
                codec.Value(shape.Hull?.Vertices.Length ?? 0);
                if (shape.Hull is not null)
                    foreach (var v in shape.Hull.Vertices) codec.Value(v);
                // The rest leaves the signatures of older worlds alone.
                if (shape.HalfLength > 0) codec.Value(shape.HalfLength);
                if (shape.Mesh is not null) codec.Value(shape.Mesh.Hash);
            }
            if (b.Trigger) codec.Value(b.Trigger);
        }
        return Hash(stream.GetBuffer().AsSpan(0, (int)stream.Length));
    }

    // One field list for both directions, so a save and its restore cannot disagree. Values that the
    // next tick derives again, such as effective masses, are left out.
    private static void Transfer(Codec codec, Span<Body> bodies, Span<JointData> joints, RigidWorld world)
    {
        world.Tick = codec.Value(world.Tick);
        world.Gravity = codec.Value(world.Gravity);
        var s = world.Stats;
        world.Stats = new(codec.Value(s.Pairs), codec.Value(s.Manifolds), codec.Value(s.Points), codec.Value(s.Awake),
            codec.Value(s.Sleeping), codec.Value(s.MaxPenetration), codec.Value(s.DeepPoints));
        foreach (ref var b in bodies)
        {
            if (codec.Version < 2) b.Removed = false;
            else
            {
                b.Removed = codec.Value(b.Removed);
                var motion = (RigidMotion)codec.Value((int)b.Motion);
                if (codec.Reading) SetMass(ref b, motion);
            }
            b.Center = codec.Value(b.Center);
            b.Rotation = codec.Value(b.Rotation);
            b.Velocity = codec.Value(b.Velocity);
            b.AngularVelocity = codec.Value(b.AngularVelocity);
            b.Sleeping = codec.Value(b.Sleeping);
            b.SleepTime = codec.Value(b.SleepTime);
            b.Disabled = codec.Version >= 3 && codec.Value(b.Disabled);
            b.Ground = codec.Version >= 4 ? codec.Value(b.Ground) : 0;
            // A world that starts from an older save keeps the layers it was built with.
            if (codec.Version >= 6) b.Layer = codec.Value(b.Layer);
        }

        int jointCount = codec.Value(joints.Length);
        if (codec.Reading)
        {
            CollectionsMarshal.SetCount(world._joints, jointCount);
            joints = CollectionsMarshal.AsSpan(world._joints);
            joints.Clear();
        }
        foreach (ref var j in joints)
        {
            j.Kind = (RigidJointKind)codec.Value((int)j.Kind);
            j.A = codec.Value(j.A);
            j.B = codec.Value(j.B);
            j.LocalAnchorA = codec.Value(j.LocalAnchorA);
            j.LocalAnchorB = codec.Value(j.LocalAnchorB);
            j.LocalAxisA = codec.Value(j.LocalAxisA);
            j.LocalAxisB = codec.Value(j.LocalAxisB);
            j.LocalReferenceA = codec.Value(j.LocalReferenceA);
            j.LocalReferenceB = codec.Value(j.LocalReferenceB);
            j.Lower = codec.Value(j.Lower);
            j.Upper = codec.Value(j.Upper);
            j.RestLength = codec.Value(j.RestLength);
            j.Hertz = codec.Value(j.Hertz);
            j.DampingRatio = codec.Value(j.DampingRatio);
            j.Friction = codec.Value(j.Friction);
            j.BreakForce = codec.Value(j.BreakForce);
            j.BreakTorque = codec.Value(j.BreakTorque);
            j.Collide = codec.Value(j.Collide);
            j.BrokenTick = codec.Value(j.BrokenTick);
            j.Reseating = codec.Value(j.Reseating);
            j.PointImpulse = codec.Value(j.PointImpulse);
            j.AngularImpulse = codec.Value(j.AngularImpulse);
            j.SpringImpulse = codec.Value(j.SpringImpulse);
            j.LowerImpulse = codec.Value(j.LowerImpulse);
            j.UpperImpulse = codec.Value(j.UpperImpulse);
            j.FrictionImpulse = codec.Value(j.FrictionImpulse);
            j.Angle = codec.Value(j.Angle);
            j.Force = codec.Value(j.Force);
            j.Torque = codec.Value(j.Torque);
            if (codec.Version >= 2) j.Removed = codec.Value(j.Removed);
            if (codec.Version < 3) continue;
            j.LocalCone = codec.Value(j.LocalCone);
            j.Swing = codec.Value(j.Swing);
            j.DriveRotation = codec.Value(j.DriveRotation);
            j.DriveAngle = codec.Value(j.DriveAngle);
            j.DriveHertz = codec.Value(j.DriveHertz);
            j.DriveDamping = codec.Value(j.DriveDamping);
            j.DriveTorque = codec.Value(j.DriveTorque);
            j.DriveImpulse = codec.Value(j.DriveImpulse);
            if (codec.Version < 5) continue;
            j.Stiffness = codec.Value(j.Stiffness);
            j.Damping = codec.Value(j.Damping);
            j.Preload = codec.Value(j.Preload);
            j.MotorSpeed = codec.Value(j.MotorSpeed);
            if (codec.Version < 6) continue;
            j.Motor = codec.Value(j.Motor);
            j.MaxForce = codec.Value(j.MaxForce);
        }

        int ignored = codec.Version < 3 ? 0 : codec.Value(world._ignored.Count);
        if (codec.Reading) CollectionsMarshal.SetCount(world._ignored, ignored);
        foreach (ref ulong pair in CollectionsMarshal.AsSpan(world._ignored)) pair = codec.Value(pair);

        world.TransferTriggers(codec);

        // The latest contacts supply the next tick's warm start, and resting pairs reuse them whole.
        world._manifoldCount = codec.Value(world._manifoldCount);
        world._pointCount = codec.Value(world._pointCount);
        if (codec.Reading)
        {
            if (world._manifolds.Length < world._manifoldCount) world._manifolds = new Manifold[world._manifoldCount];
            if (world._points.Length < world._pointCount) world._points = new Point[world._pointCount];
            Array.Clear(world._manifolds);
            Array.Clear(world._points);
        }
        foreach (ref var m in world._manifolds.AsSpan(0, world._manifoldCount))
        {
            m.Key = codec.Value(m.Key);
            m.A = codec.Value(m.A);
            m.B = codec.Value(m.B);
            m.First = codec.Value(m.First);
            m.Count = codec.Value(m.Count);
            m.Normal = codec.Value(m.Normal);
            m.Tangent1 = codec.Value(m.Tangent1);
            m.Tangent2 = codec.Value(m.Tangent2);
            m.Friction = codec.Value(m.Friction);
            m.Restitution = codec.Value(m.Restitution);
            m.Rolling = codec.Value(m.Rolling);
            if (codec.Version < 2) continue;
            m.Impulse = codec.Value(m.Impulse);
            m.Speed = codec.Value(m.Speed);
            if (codec.Version >= 5) m.Drag = codec.Value(m.Drag);
        }
        foreach (ref var p in world._points.AsSpan(0, world._pointCount))
        {
            p.Id = codec.Value(p.Id);
            p.AnchorA = codec.Value(p.AnchorA);
            p.AnchorB = codec.Value(p.AnchorB);
            p.Separation = codec.Value(p.Separation);
            p.NormalImpulse = codec.Value(p.NormalImpulse);
            p.TangentImpulse1 = codec.Value(p.TangentImpulse1);
            p.TangentImpulse2 = codec.Value(p.TangentImpulse2);
        }
    }

    // Writes each value, or reads its replacement. BinaryWriter is little-endian everywhere.
    private readonly struct Codec(BinaryWriter? writer, BinaryReader? reader, int version = SaveVersion)
    {
        /// <summary>The version whose layout the data has.</summary>
        public int Version => version;

        public bool Reading => reader is not null;

        public int Value(int v)
        {
            if (reader is not null) return reader.ReadInt32();
            writer!.Write(v);
            return v;
        }

        public uint Value(uint v)
        {
            if (reader is not null) return reader.ReadUInt32();
            writer!.Write(v);
            return v;
        }

        public long Value(long v)
        {
            if (reader is not null) return reader.ReadInt64();
            writer!.Write(v);
            return v;
        }

        public ulong Value(ulong v)
        {
            if (reader is not null) return reader.ReadUInt64();
            writer!.Write(v);
            return v;
        }

        public float Value(float v)
        {
            if (reader is not null) return reader.ReadSingle();
            writer!.Write(v);
            return v;
        }

        public bool Value(bool v)
        {
            if (reader is not null) return reader.ReadBoolean();
            writer!.Write(v);
            return v;
        }

        public Vector3 Value(Vector3 v) => new(Value(v.X), Value(v.Y), Value(v.Z));

        public Quaternion Value(Quaternion v) => new(Value(v.X), Value(v.Y), Value(v.Z), Value(v.W));
    }
}
