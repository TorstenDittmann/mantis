using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Core;

public enum StructurePieceState
{
    /// <summary>Connected to the ground. It is a static body.</summary>
    Standing,
    /// <summary>Broken off. It is a dynamic body, welded to the pieces it is still bonded to.</summary>
    Loose,
    /// <summary>Taken out of the world by the game.</summary>
    Removed,
    /// <summary>Broken into smaller pieces, which belong to <see cref="Structure.Rubble"/>.</summary>
    Shattered
}

public enum StructureEventKind { BondBroke, PieceFell, PieceSettled, PieceShattered }

/// <summary>Something that happened in the latest step. Id is a bond for BondBroke and a piece otherwise.</summary>
public readonly record struct StructureEvent(StructureEventKind Kind, int Id, Vector3 Position);

/// <summary>
/// A breakable structure in a <see cref="RigidWorld"/>. While it stands, a solver works out the load on every bond after
/// each change. Overloaded bonds break, which shifts load onto others and can bring the rest down. Pieces that lose their
/// connection to the ground turn into rigid bodies, stay welded in clusters and break up when they land hard.
/// Call <see cref="Step"/> once per tick, after the world's step. All results are deterministic.
/// </summary>
public sealed class Structure
{
    private const uint SaveMagic = 0x3154534D; // "MST1"
    // Slower contacts are pieces that lean and settle, not impacts.
    private const float ImpactSpeed = 1;
    // Impacts below this share of the breaking momentum leave no damage.
    private const float ImpactFloor = .05f;

    private readonly StructureDesign.Seam[] _seams;
    private readonly StructureSolver _solver;
    private readonly int[] _bodies, _joints, _rubble;
    private readonly StructurePieceState[] _states;
    private readonly float[] _health, _stress;
    private readonly bool[] _changed;
    private readonly int[][] _bondsOf;
    private readonly PhysicsBox[]?[] _covers;
    private readonly Dictionary<int, int> _pieceOf = [];
    private readonly List<StructureEvent> _events = [], _pending = [];
    private readonly List<Breakables.Blow> _blows = [];
    // Scratch for flood fills.
    private readonly int[] _group;
    private readonly List<int> _pieces = [], _bonds = [];
    private int _groups;
    private bool _dirty, _unloaded;

    /// <summary>
    /// Build the intact structure in a world. Check <see cref="PeakStress"/>: at one or more, the design cannot carry
    /// its own weight and breaks on the first step.
    /// </summary>
    public Structure(StructureDesign design, RigidWorld world, float friction = .6f) : this(design, world, friction, true)
    {
        for (int p = 0; p < _bodies.Length; p++) AddBody(p, RigidMotion.Static, design.Pieces[p].Position, Quaternion.Identity);
        Analyze();
        _dirty = PeakStress >= 1;
    }

    private Structure(StructureDesign design, RigidWorld world, float friction, bool intact)
    {
        ArgumentNullException.ThrowIfNull(design);
        ArgumentNullException.ThrowIfNull(world);
        if (design.Pieces.Count == 0) throw new ArgumentException("The design has no pieces.", nameof(design));
        Design = design;
        World = world;
        Friction = friction;
        _seams = design.Seams;
        _solver = new(design);
        int pieces = design.Pieces.Count;
        _bodies = new int[pieces];
        _states = new StructurePieceState[pieces];
        _covers = new PhysicsBox[]?[pieces];
        _changed = new bool[pieces];
        _group = new int[pieces];
        _rubble = new int[pieces];
        _joints = new int[_seams.Length];
        _health = new float[_seams.Length];
        _stress = new float[_seams.Length];
        Array.Fill(_bodies, -1);
        Array.Fill(_rubble, -1);
        Array.Fill(_joints, -1);
        var bonds = new List<int>[pieces];
        for (int p = 0; p < pieces; p++) bonds[p] = [];
        for (int i = 0; i < _seams.Length; i++)
        {
            if (_seams[i].A >= 0) bonds[_seams[i].A].Add(i);
            bonds[_seams[i].B].Add(i);
        }
        _bondsOf = [.. bonds.Select(b => b.ToArray())];
        if (!intact) return;
        Array.Fill(_health, 1);
        Array.Fill(_changed, true);
        _dirty = true;
    }

    public StructureDesign Design { get; }
    public RigidWorld World { get; }
    public float Friction { get; }

    /// <summary>
    /// Where pieces go that are hit hard enough to break into smaller ones, or null to keep every piece whole. A piece breaks at
    /// the <see cref="StructureMaterial.Toughness"/> of its material, and so do its shards. The number of shards and
    /// the smallest size come from <see cref="Breakables.Defaults"/>. It must be in the same world. Step it after the structure.
    /// </summary>
    public Breakables? Rubble
    {
        get;
        set
        {
            if (value is not null && !ReferenceEquals(value.World, World)) throw new ArgumentException("The rubble must be in the world of the structure.");
            field = value;
        }
    }

    /// <summary>
    /// The solid in <see cref="Rubble"/> that a shattered piece became, or -1. Its shards have this id as their
    /// <see cref="BreakablePiece.Source"/>, which tells what they are made of.
    /// </summary>
    public int RubbleOf(int piece) => _rubble[piece];

    /// <summary>What the latest step broke, dropped and brought to rest, in a fixed order. Use it for effects and sound.</summary>
    public IReadOnlyList<StructureEvent> Events => _events;

    /// <summary>Increases whenever the boxes of any piece change.</summary>
    public int Version { get; private set; }

    /// <summary>Whether a loose piece is still moving.</summary>
    public bool Moving { get; private set; }

    /// <summary>The highest load on any standing bond as a share of what it can carry.</summary>
    public float PeakStress
    {
        get
        {
            float peak = 0;
            for (int i = 0; i < _seams.Length; i++)
                if (Intact(i) && _states[_seams[i].B] == StructurePieceState.Standing) peak = MathF.Max(peak, _stress[i]);
            return peak;
        }
    }

    public StructurePieceState State(int piece) => _states[piece];

    /// <summary>The piece's rigid body, or -1 once it is removed or shattered.</summary>
    public int Body(int piece) => _bodies[piece];

    /// <summary>The pose of a standing or loose piece. Draw its hull with it.</summary>
    public (Vector3 Position, Quaternion Orientation) Pose(int piece)
    {
        var body = World[_bodies[piece]];
        return (body.CenterOfMass, body.Orientation);
    }

    /// <summary>What is left of a bond's strength, from one when it is sound to zero when it is broken.</summary>
    public float Health(int bond) => _health[bond];

    /// <summary>The load on a standing piece's worst bond as a share of what it can carry.</summary>
    public float Stress(int piece)
    {
        float peak = 0;
        if (_states[piece] == StructurePieceState.Standing)
            foreach (int i in _bondsOf[piece])
                if (Intact(i)) peak = MathF.Max(peak, _stress[i]);
        return peak;
    }

    /// <summary>
    /// The upright boxes that enclose a piece while it stands or rests. Empty while it moves. They suit
    /// <see cref="CharacterMotor"/>, and <see cref="StructureObstacles"/> passes them to a <see cref="NavMesh"/>.
    /// </summary>
    public IReadOnlyList<PhysicsBox> Boxes(int piece) => _covers[piece] ?? [];

    /// <summary>
    /// Weaken every bond near a point, such as with an explosive charge. The amount is the share of a sound bond's strength
    /// lost at the center, and it falls to zero at the radius. Loose pieces within the radius are thrown outward
    /// at up to the given speed. Bonds that survive may fail under load on the next step.
    /// </summary>
    public void Damage(Vector3 point, float radius, float amount, float speed = 0)
    {
        Check();
        if (!Physics3D.Finite(point)) throw new ArgumentOutOfRangeException(nameof(point));
        if (!float.IsFinite(radius) || radius <= 0) throw new ArgumentOutOfRangeException(nameof(radius));
        if (!float.IsFinite(amount) || amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (!float.IsFinite(speed) || speed < 0) throw new ArgumentOutOfRangeException(nameof(speed));
        for (int i = 0; i < _seams.Length; i++)
        {
            if (!Intact(i)) continue;
            float distance = RigidMath.Length(Place(i) - point);
            if (distance < radius) Weaken(i, amount * (1 - distance / radius));
        }
        Loosen();
        if (speed == 0) return;
        for (int p = 0; p < _bodies.Length; p++)
        {
            if (_states[p] != StructurePieceState.Loose) continue;
            var body = World[_bodies[p]];
            var away = body.CenterOfMass - point;
            float distance = RigidMath.Length(away);
            if (distance >= radius) continue;
            var direction = distance > 1e-4f ? RigidMath.Scale(away, 1 / distance) : Vector3.UnitY;
            World.ApplyImpulse(_bodies[p], RigidMath.Scale(direction, body.Mass * speed * (1 - distance / radius)));
        }
    }

    /// <summary>Break every bond of a piece. It falls, and whatever it held up must find another way to the ground.</summary>
    public void Break(int piece)
    {
        Check(piece);
        foreach (int i in _bondsOf[piece])
            if (Intact(i)) Weaken(i, float.PositiveInfinity);
        Loosen();
    }

    /// <summary>Take a piece out of the world, such as rubble that has been cleared.</summary>
    public void Remove(int piece)
    {
        Check(piece);
        TakeOut(piece, StructurePieceState.Removed);
        Loosen();
    }

    private void TakeOut(int piece, StructurePieceState state)
    {
        foreach (int i in _bondsOf[piece])
            if (Intact(i)) Weaken(i, float.PositiveInfinity);
        World.Remove(_bodies[piece]);
        _pieceOf.Remove(_bodies[piece]);
        _bodies[piece] = -1;
        _states[piece] = state;
        SetCover(piece, null);
    }

    /// <summary>
    /// Read the tick's impacts, find the loads after a change, break what is overloaded and let go of what no longer
    /// stands. One round of breaking runs per tick, so a collapse spreads over time.
    /// </summary>
    public void Step()
    {
        Check();
        _events.Clear();
        _events.AddRange(_pending);
        _pending.Clear();
        ReadWelds();
        // Before the impacts wear out bonds, which moves welds, and while the contacts are as the world left them.
        if (Rubble is not null) Breakables.Collect(World, (body, _) => _pieceOf.ContainsKey(body), _blows);
        ReadImpacts();
        Shatter();
        Loosen();
        if (_dirty)
        {
            // Loads from the constructor or the previous round are current. Break first, then follow the load.
            Analyze();
            float peak = 0;
            foreach (int i in Standing()) peak = MathF.Max(peak, _stress[i]);
            // The worst bonds go first. The others may be relieved once the load has moved.
            if (peak >= 1)
                foreach (int i in Standing())
                    if (_stress[i] >= MathF.Max(1, .7f * peak)) Weaken(i, float.PositiveInfinity);
            Loosen();
        }
        Settle();
        _events.AddRange(_pending);
        _pending.Clear();
    }

    /// <summary>
    /// Everything that differs from the design: the health of the bonds and the pose and motion of loose
    /// pieces. The bytes are the same on every runtime. <see cref="Rubble"/> has a save of its own.
    /// </summary>
    public byte[] Save()
    {
        Check();
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(SaveMagic);
        writer.Write(Design.Signature());
        for (int i = 0; i < _seams.Length; i++)
        {
            writer.Write(_health[i]);
            writer.Write(_stress[i]);
        }
        for (int p = 0; p < _bodies.Length; p++)
        {
            writer.Write((byte)_states[p]);
            writer.Write(_changed[p]);
            if (_states[p] == StructurePieceState.Shattered) writer.Write(_rubble[p]);
            if (_states[p] != StructurePieceState.Loose) continue;
            var body = World[_bodies[p]];
            foreach (var v in (ReadOnlySpan<Vector3>)[body.CenterOfMass, body.Velocity, body.AngularVelocity])
            {
                writer.Write(v.X);
                writer.Write(v.Y);
                writer.Write(v.Z);
            }
            writer.Write(body.Orientation.X);
            writer.Write(body.Orientation.Y);
            writer.Write(body.Orientation.Z);
            writer.Write(body.Orientation.W);
            writer.Write(body.Sleeping);
        }
        ulong hash = 14695981039346656037;
        foreach (byte b in stream.GetBuffer().AsSpan(0, (int)stream.Length)) hash = (hash ^ b) * 1099511628211;
        writer.Write(hash);
        return stream.ToArray();
    }

    /// <summary>
    /// Bring a saved structure back into a world, such as when its area streams in again. Standing pieces, resting debris
    /// and damaged bonds return as they were. Pieces that were still falling continue. Damaged data or
    /// another design throws <see cref="InvalidDataException"/> and leaves the world unchanged.
    /// </summary>
    public static Structure Load(StructureDesign design, RigidWorld world, ReadOnlySpan<byte> save, float friction = .6f)
    {
        var structure = new Structure(design, world, friction, false);
        ulong hash = 14695981039346656037;
        foreach (byte b in save[..Math.Max(save.Length - 8, 0)]) hash = (hash ^ b) * 1099511628211;
        if (save.Length < 20 || hash != MemoryMarshal.Read<ulong>(save[^8..])) throw new InvalidDataException("The structure save is damaged.");
        using var reader = new BinaryReader(new MemoryStream(save.ToArray()));
        if (reader.ReadUInt32() != SaveMagic) throw new InvalidDataException("This is not a supported structure save.");
        if (reader.ReadUInt64() != design.Signature()) throw new InvalidDataException("The save belongs to another structure.");
        structure.Read(reader);
        return structure;
    }

    /// <summary>
    /// Take the whole structure out of the world, such as when its area streams out. Save it first. It cannot
    /// be used afterwards.
    /// </summary>
    public void Unload()
    {
        Check();
        foreach (int body in _bodies)
            if (body >= 0) World.Remove(body);
        Array.Fill(_bodies, -1);
        Array.Clear(_covers);
        _pieceOf.Clear();
        _unloaded = true;
        Version++;
    }

    private void Read(BinaryReader reader)
    {
        for (int i = 0; i < _seams.Length; i++)
        {
            _health[i] = reader.ReadSingle();
            _stress[i] = reader.ReadSingle();
        }
        Vector3 Vector() => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        var asleep = new List<int>();
        for (int p = 0; p < _bodies.Length; p++)
        {
            var state = (StructurePieceState)reader.ReadByte();
            _changed[p] = reader.ReadBoolean();
            _dirty |= _changed[p];
            if (state == StructurePieceState.Shattered) _rubble[p] = reader.ReadInt32();
            if (state == StructurePieceState.Standing) AddBody(p, RigidMotion.Static, Design.Pieces[p].Position, Quaternion.Identity);
            else if (state == StructurePieceState.Loose)
            {
                Vector3 position = Vector(), velocity = Vector(), spin = Vector();
                var orientation = new Quaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                AddBody(p, RigidMotion.Dynamic, position, orientation);
                World.SetCenter(_bodies[p], position, orientation);
                World.SetVelocity(_bodies[p], velocity, spin);
                if (reader.ReadBoolean()) asleep.Add(p);
                else Moving = true;
            }
            _states[p] = state;
        }
        for (int i = 0; i < _seams.Length; i++)
            if (Intact(i) && _states[_seams[i].B] == StructurePieceState.Loose) Weld(i);
        _dirty |= PeakStress >= 1;
        // Welding wakes both sides, so rest comes last.
        foreach (int p in asleep)
        {
            World.Sleep(_bodies[p]);
            CoverLoose(p);
        }
    }

    private void Check()
    {
        if (_unloaded) throw new InvalidOperationException("The structure has been unloaded.");
    }

    private void Check(int piece)
    {
        Check();
        if ((uint)piece >= (uint)_bodies.Length || _bodies[piece] < 0) throw new ArgumentOutOfRangeException(nameof(piece));
    }

    private bool Intact(int bond) => _health[bond] > 0;

    private IEnumerable<int> Standing()
    {
        for (int i = 0; i < _seams.Length; i++)
            if (Intact(i) && _states[_seams[i].B] == StructurePieceState.Standing) yield return i;
    }

    private void AddBody(int piece, RigidMotion motion, Vector3 position, Quaternion orientation)
    {
        var plan = Design.Pieces[piece];
        _bodies[piece] = World.Add(motion, [RigidShape.Convex(plan.Hull, density: plan.Material.Density)], position, orientation, Friction);
        _pieceOf[_bodies[piece]] = piece;
        if (motion == RigidMotion.Static) SetCover(piece, Fracture.Cover(plan.Hull, position, orientation, CoverWidth));
    }

    private const float CoverWidth = .5f;

    private void SetCover(int piece, PhysicsBox[]? boxes)
    {
        if (_covers[piece] is null && boxes is null) return;
        _covers[piece] = boxes;
        Version++;
    }

    private void CoverLoose(int piece)
    {
        var (position, orientation) = Pose(piece);
        SetCover(piece, Fracture.Cover(Design.Pieces[piece].Hull, position, orientation, CoverWidth));
    }

    // Where a bond is now. A loose one moves with its pieces.
    private Vector3 Place(int bond)
    {
        ref readonly var seam = ref _seams[bond];
        if (_states[seam.B] != StructurePieceState.Loose) return seam.Shape.Point;
        var (position, orientation) = Pose(seam.B);
        return position + RigidMath.Rotate(orientation, seam.Shape.Point - Design.Pieces[seam.B].Position);
    }

    private void Weaken(int bond, float amount)
    {
        if (!(amount > 0)) return;
        ref readonly var seam = ref _seams[bond];
        float before = _health[bond];
        _health[bond] = before - amount;
        if (seam.A >= 0) _changed[seam.A] = true;
        _changed[seam.B] = true;
        _dirty = true;
        if (_health[bond] > 1e-3f)
        {
            if (_joints[bond] < 0) return;
            World.RemoveJoint(_joints[bond]);
            Weld(bond);
            return;
        }
        _pending.Add(new(StructureEventKind.BondBroke, bond, Place(bond)));
        _health[bond] = _stress[bond] = 0;
        if (_joints[bond] < 0) return;
        World.RemoveJoint(_joints[bond]);
        _joints[bond] = -1;
    }

    // Welds between loose pieces break inside the rigid-body solver.
    private void ReadWelds()
    {
        for (int i = 0; i < _joints.Length; i++)
            if (_joints[i] >= 0 && World.Joint(_joints[i]).Broken) Weaken(i, float.PositiveInfinity);
    }

    private void ReadImpacts()
    {
        for (int c = 0; c < World.ContactCount; c++)
        {
            var contact = World.Contact(c);
            if (contact.Speed < ImpactSpeed || contact.Impulse <= 0) continue;
            Hit(contact.BodyA);
            Hit(contact.BodyB);

            void Hit(int body)
            {
                if (!_pieceOf.TryGetValue(body, out int piece) || _states[piece] != StructurePieceState.Standing) return;
                float strength = 0;
                foreach (int i in _bondsOf[piece])
                    if (Intact(i)) strength += _seams[i].Shape.Area * _seams[i].Toughness;
                float damage = contact.Impulse / strength;
                if (!(damage > ImpactFloor)) return;
                foreach (int i in _bondsOf[piece])
                    if (Intact(i)) Weaken(i, damage);
            }
        }
    }

    // Hand the pieces that were hit harder than they can bear to the rubble, in shards.
    private void Shatter()
    {
        if (Rubble is not { } rubble) return;
        foreach (var blow in _blows)
        {
            int piece = _pieceOf[blow.Body];
            var plan = Design.Pieces[piece];
            var settings = rubble.Defaults with { Toughness = plan.Material.Toughness, Friction = Friction, Anchors = [] };
            int shards = blow.Shards(plan.Hull.Volume, settings.Toughness, settings.Shards);
            if (shards == 0 || plan.Hull.Volume < 2 * settings.Smallest || rubble.Pieces.Count + 2 > rubble.Limit) continue;
            var body = World[_bodies[piece]];
            _pending.Add(new(StructureEventKind.PieceShattered, piece, body.CenterOfMass));
            TakeOut(piece, StructurePieceState.Shattered);
            _rubble[piece] = rubble.Add(body.Motion, [RigidShape.Convex(plan.Hull, density: plan.Material.Density)], body.CenterOfMass, body.Orientation, settings);
            var whole = rubble[_rubble[piece]];
            World.SetVelocity(whole.Body, body.Velocity, body.AngularVelocity);
            rubble.Strike(whole, shards, blow);
            // A piece too narrow to divide falls whole.
            if (rubble.Contains(whole.Id)) World.SetMotion(whole.Body, RigidMotion.Dynamic);
        }
    }

    // Collect the standing pieces connected to one of them, and their bonds. The ground does not connect.
    private bool Flood(int start, int group)
    {
        _pieces.Clear();
        _bonds.Clear();
        _pieces.Add(start);
        _group[start] = group;
        bool grounded = false;
        for (int next = 0; next < _pieces.Count; next++)
        {
            int p = _pieces[next];
            foreach (int i in _bondsOf[p])
            {
                if (!Intact(i)) continue;
                ref readonly var seam = ref _seams[i];
                if (seam.A < 0) grounded = true;
                // List each bond once, from its B side.
                if (seam.B == p) _bonds.Add(i);
                int other = seam.A == p ? seam.B : seam.A;
                if (other < 0 || _group[other] == group) continue;
                _group[other] = group;
                _pieces.Add(other);
            }
        }
        return grounded;
    }

    // Let go of the groups around a change that no longer reach the ground.
    private void Loosen()
    {
        if (!_dirty) return;
        int before = _groups;
        for (int p = 0; p < _bodies.Length; p++)
        {
            if (!_changed[p] || _states[p] != StructurePieceState.Standing || _group[p] > before) continue;
            if (Flood(p, ++_groups)) continue;
            foreach (int q in _pieces)
            {
                _states[q] = StructurePieceState.Loose;
                _changed[q] = false;
                World.SetMotion(_bodies[q], RigidMotion.Dynamic);
                SetCover(q, null);
                _pending.Add(new(StructureEventKind.PieceFell, q, Design.Pieces[q].Position));
            }
            foreach (int i in _bonds)
            {
                _stress[i] = 0;
                Weld(i);
            }
            Moving = true;
        }
    }

    private void Weld(int bond)
    {
        ref readonly var seam = ref _seams[bond];
        // An immovable hinge. It gives way at the bond's pull and bending strength.
        float hold = seam.Tension * _health[bond];
        float section = MathF.Min(seam.Shape.Inertia1 / seam.Shape.Reach1, seam.Shape.Inertia2 / seam.Shape.Reach2);
        var (position, orientation) = Pose(seam.B);
        var home = Design.Pieces[seam.B].Position;
        _joints[bond] = World.AddHinge(_bodies[seam.A], _bodies[seam.B], position + RigidMath.Rotate(orientation, seam.Shape.Point - home),
            RigidMath.Rotate(orientation, seam.Shape.Normal), 0, 0, breakForce: hold * seam.Shape.Area, breakTorque: hold * section);
    }

    // Find the loads of every standing group that changed.
    private void Analyze()
    {
        int before = _groups;
        for (int p = 0; p < _bodies.Length; p++)
        {
            if (!_changed[p]) continue;
            if (_states[p] == StructurePieceState.Standing && _group[p] <= before && Flood(p, ++_groups))
                _solver.Solve(_pieces, _bonds, World.Gravity, _health, _stress);
        }
        Array.Clear(_changed);
        _dirty = false;
    }

    private void Settle()
    {
        Moving = false;
        for (int p = 0; p < _bodies.Length; p++)
        {
            if (_states[p] != StructurePieceState.Loose) continue;
            if (!World[_bodies[p]].Sleeping)
            {
                Moving = true;
                SetCover(p, null);
            }
            else if (_covers[p] is null)
            {
                CoverLoose(p);
                _pending.Add(new(StructureEventKind.PieceSettled, p, Pose(p).Position));
            }
        }
    }
}
