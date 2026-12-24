using System.Numerics;
using System.Runtime.InteropServices;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>How a solid cuts and breaks. Its pieces inherit it.</summary>
public sealed record BreakableSettings
{
    /// <summary>
    /// The impact momentum per area that breaks a piece, as in <see cref="StructureMaterial.Toughness"/>. The area is
    /// that of one side of a cube with the volume of the piece, so small pieces withstand a longer fall. Infinite by default:
    /// only cuts and calls to <see cref="Breakables.Break"/> divide the solid.
    /// </summary>
    public float Toughness { get; init; } = float.PositiveInfinity;

    /// <summary>The most shards one impact makes. A blow that is barely hard enough makes two.</summary>
    public int Shards { get; init; } = 6;

    /// <summary>No cut leaves a side with less volume than this, and a piece below twice as much does not break.</summary>
    public float Smallest { get; init; } = 1e-3f;

    public float Friction { get; init; } = .6f;
    public float Restitution { get; init; }
    public int Layer { get; init; }

    /// <summary>
    /// Points in the frame of the solid where a static one is held. A piece that contains one stays static, and the
    /// others fall. Without anchors, every piece of a static solid falls once it is cut.
    /// </summary>
    public IReadOnlyList<Vector3> Anchors { get; init; } = [];

    internal bool Valid => Toughness > 0 && Shards is >= 2 and <= 64 && float.IsFinite(Smallest) && Smallest > 0 && Anchors.All(Physics3D.Finite);
}

/// <summary>What is left of one shape of the original solid. Index counts the shapes given to <see cref="Breakables.Add"/>.</summary>
public readonly record struct BreakablePart(int Index, RigidShape Shape)
{
    internal BreakablePart With(ConvexHull hull) =>
        new(Index, RigidShape.Convex(hull, Shape.Position, density: Shape.Density).Turned(Shape.Rotation));
}

/// <summary>
/// One body of a <see cref="Breakables"/>. Its frame is the one the original solid had, so a mesh, a texture or a point of the original
/// needs no conversion: draw every part at the position and orientation of the body.
/// </summary>
public sealed class BreakablePiece
{
    internal BreakablePiece(int id, int source, int parent, int body, BreakablePart[] parts, BreakableSettings settings)
    {
        (Id, Source, Parent, Body, Parts, Settings) = (id, source, parent, body, parts, settings);
        foreach (var part in parts) Volume += Breakables.VolumeOf(part.Shape);
    }

    /// <summary>Unique among all pieces, also those that are gone.</summary>
    public int Id { get; }

    /// <summary>The solid it once belonged to: the id that <see cref="Breakables.Add"/> returned.</summary>
    public int Source { get; }

    /// <summary>The piece it was cut from, or -1 for a whole solid.</summary>
    public int Parent { get; }

    /// <summary>Its body in the world.</summary>
    public int Body { get; }

    public IReadOnlyList<BreakablePart> Parts { get; }

    /// <summary>The sum of the volumes of the parts. Where parts overlap, it counts twice.</summary>
    public float Volume { get; }

    public BreakableSettings Settings { get; }

    internal PhysicsBox[]? Cover { get; set; }
}

public enum BreakableEventKind
{
    /// <summary>A plane divided the piece.</summary>
    Cut,
    /// <summary>The piece broke into shards.</summary>
    Broke
}

/// <summary>A piece that was divided. It is gone, and the pieces it left name it as their parent.</summary>
public readonly record struct BreakableEvent(BreakableEventKind Kind, int Piece, int Source, Vector3 Point, Vector3 Normal);

/// <summary>
/// Solids in a <see cref="RigidWorld"/> that can be cut along a plane or broken into shards, and whose pieces can be cut and
/// broken again. A solid is one or more convex shapes. Pieces that no longer touch each other become separate
/// bodies. Call <see cref="Step"/> once per tick, after the world's step. All results are deterministic.
/// </summary>
public sealed class Breakables
{
    private const uint SaveMagic = 0x3142424D; // "MBB1"
    // Slower contacts are pieces that lean and settle, not impacts.
    private const float ImpactSpeed = 1;
    private const float CoverWidth = .5f;

    private readonly List<BreakablePiece> _pieces = [];
    private readonly Dictionary<int, BreakablePiece> _byId = [], _byBody = [];
    private readonly List<BreakableEvent> _events = [], _pending = [];
    private readonly List<Blow> _blows = [];
    private int _next;

    /// <summary>The limit is the most pieces that exist at once, whole solids included. A cut that would exceed it does nothing.</summary>
    public Breakables(RigidWorld world, int limit = 256)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        (World, Limit) = (world, limit);
    }

    public RigidWorld World { get; }
    public int Limit { get; }

    /// <summary>The settings of solids that are added without their own.</summary>
    public BreakableSettings Defaults { get; init; } = new();

    /// <summary>Every piece, oldest first.</summary>
    public IReadOnlyList<BreakablePiece> Pieces => _pieces;

    /// <summary>What was cut and what broke since the step before, in a fixed order. Use it for effects and sound.</summary>
    public IReadOnlyList<BreakableEvent> Events => _events;

    /// <summary>Increases whenever the boxes of any piece change.</summary>
    public int Version { get; private set; }

    /// <summary>Whether a piece was awake after the latest step.</summary>
    public bool Moving { get; private set; }

    public bool Contains(int piece) => _byId.ContainsKey(piece);

    public BreakablePiece this[int piece] =>
        _byId.TryGetValue(piece, out var found) ? found : throw new ArgumentOutOfRangeException(nameof(piece), "There is no such piece.");

    /// <summary>The piece a body belongs to, or null for any other body.</summary>
    public BreakablePiece? Of(int body) => _byBody.GetValueOrDefault(body);

    /// <summary>
    /// The upright boxes that enclose a piece while it is static or rests. Empty while it moves. They suit
    /// <see cref="CharacterMotor"/>, and <see cref="BreakableObstacles"/> passes them to a <see cref="NavMesh"/>.
    /// </summary>
    public IReadOnlyList<PhysicsBox> Boxes(int piece) => this[piece].Cover ?? [];

    /// <summary>
    /// Add a solid as one body and return its piece. A ball or a capsule stays round until it is cut, and then
    /// continues as a hull of the same volume.
    /// </summary>
    public int Add(RigidMotion motion, ReadOnlySpan<RigidShape> shapes, Vector3 position, Quaternion? orientation = null, BreakableSettings? settings = null)
    {
        settings ??= Defaults;
        if (motion == RigidMotion.Kinematic) throw new ArgumentException("A breakable solid is static or dynamic.", nameof(motion));
        if (!settings.Valid) throw new ArgumentOutOfRangeException(nameof(settings));
        if (_pieces.Count >= Limit) throw new InvalidOperationException($"There are already {Limit} pieces.");
        var parts = new BreakablePart[shapes.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            if (shapes[i].Kind == RigidShapeKind.Mesh) throw new ArgumentException("A triangle mesh has no inside to cut.", nameof(shapes));
            parts[i] = new(i, shapes[i]);
        }
        int body = World.Add(motion, shapes, position, orientation, settings.Friction, settings.Restitution, settings.Layer);
        return Insert(new(_next++, _next - 1, -1, body, parts, settings)).Id;
    }

    /// <summary>
    /// Cut a piece along a plane. Returns the new pieces, or nothing when the plane misses, a side would be too
    /// small or the limit is reached. The piece is then unchanged. Joints of the piece are gone after a cut.
    /// </summary>
    /// <param name="push">The speed at which the two sides part.</param>
    public IReadOnlyList<int> Cut(int piece, Vector3 point, Vector3 normal, float push = 0)
    {
        var whole = this[piece];
        normal = Fracture.Direction(point, normal);
        if (!float.IsFinite(push) || push < 0) throw new ArgumentOutOfRangeException(nameof(push));
        var body = World[whole.Body];
        var n = Rotate(Conjugate(body.Orientation), normal);
        float offset = Dot(n, Rotate(Conjugate(body.Orientation), point - body.Position));
        List<BreakablePart> behind = [], front = [];
        foreach (var part in Hulls(whole))
        {
            var (local, d) = Fracture.Local(part.Shape, n, offset);
            var (b, f) = Fracture.Split(part.Shape.Hull!, local, d);
            if (b is not null) behind.Add(part.With(b));
            if (f is not null) front.Add(part.With(f));
        }
        float below = Total(behind), above = Total(front);
        if (below < whole.Settings.Smallest || above < whole.Settings.Smallest) return [];
        List<List<BreakablePart>> groups = Fracture.Groups(behind);
        int split = groups.Count;
        groups.AddRange(Fracture.Groups(front));
        if (groups.Count > Limit - _pieces.Count + 1) return [];
        var made = Replace(whole, groups);
        if (push > 0)
        {
            // The lighter side gets more of the speed.
            float share = above / (below + above);
            for (int i = 0; i < made.Count; i++)
                Hurry(made[i], Scale(normal, i < split ? -push * share : push * (1 - share)));
        }
        _pending.Add(new(BreakableEventKind.Cut, piece, whole.Source, point, normal));
        return [.. made.Select(p => p.Id)];
    }

    /// <summary>
    /// Break a piece into shards. Returns the new pieces, or nothing when the piece is too small or the limit is reached.
    /// Near the limit it makes fewer shards. The same seed gives the same shards.
    /// </summary>
    /// <param name="at">Where the blow lands, in the world. Shards get smaller toward it. By default they are even.</param>
    /// <param name="push">The speed at which the shards fly away from the blow, or from the center.</param>
    public IReadOnlyList<int> Break(int piece, int shards, uint seed, Vector3? at = null, float push = 0)
    {
        if (shards is < 2 or > 256) throw new ArgumentOutOfRangeException(nameof(shards));
        if (at is { } p && !Physics3D.Finite(p)) throw new ArgumentOutOfRangeException(nameof(at));
        if (!float.IsFinite(push) || push < 0) throw new ArgumentOutOfRangeException(nameof(push));
        return Break(this[piece], shards, seed, at, push, default);
    }

    private IReadOnlyList<int> Break(BreakablePiece whole, int shards, uint seed, Vector3? at, float push, Vector3 momentum)
    {
        int room = Limit - _pieces.Count + 1;
        shards = Math.Min(shards, (int)MathF.Min(room, whole.Volume / (2 * whole.Settings.Smallest) + 1));
        if (shards < 2) return [];
        var body = World[whole.Body];
        var near = at is { } hit ? Rotate(Conjugate(body.Orientation), hit - body.Position) : (Vector3?)null;
        var groups = new List<List<BreakablePart>>();
        foreach (var cell in Fracture.Cells(Hulls(whole), shards, seed, near)) groups.AddRange(Fracture.Groups(cell));
        if (groups.Count < 2 || groups.Count > room) return [];
        var from = at ?? body.CenterOfMass;
        foreach (var made in Replace(whole, groups))
        {
            var away = World[made.Body].CenterOfMass - from;
            Hurry(made, Scale(momentum, 1 / body.Mass) + Scale(Normalize(away), push));
        }
        _pending.Add(new(BreakableEventKind.Broke, whole.Id, whole.Source, from, momentum == default ? Vector3.UnitY : Normalize(momentum)));
        return [.. _pieces.Skip(_pieces.Count - groups.Count).Select(p => p.Id)];
    }

    /// <summary>Take a piece out of the world, such as crumbs that have been lying around for a while.</summary>
    public void Remove(int piece)
    {
        var gone = this[piece];
        World.Remove(gone.Body);
        Forget(gone);
    }

    /// <summary>Read the tick's impacts and break what was hit too hard.</summary>
    public void Step()
    {
        _events.Clear();
        ReadImpacts();
        _events.AddRange(_pending);
        _pending.Clear();
        Moving = false;
        foreach (var piece in _pieces)
        {
            var body = World[piece.Body];
            if (body.Motion == RigidMotion.Static || body.Sleeping) Shelter(piece);
            else
            {
                Moving = true;
                if (piece.Cover is null) continue;
                piece.Cover = null;
                Version++;
            }
        }
    }

    /// <summary>
    /// Every piece with its shape, pose and motion. The bytes are the same on every runtime and need nothing else to
    /// load. Do not combine it with <see cref="RigidWorld.Restore"/>, which would not bring back the bodies.
    /// </summary>
    public byte[] Save()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(SaveMagic);
        writer.Write(_next);
        writer.Write(_pieces.Count);
        foreach (var piece in _pieces)
        {
            writer.Write(piece.Id);
            writer.Write(piece.Source);
            writer.Write(piece.Parent);
            var s = piece.Settings;
            writer.Write(s.Toughness);
            writer.Write(s.Shards);
            writer.Write(s.Smallest);
            writer.Write(s.Friction);
            writer.Write(s.Restitution);
            writer.Write(s.Layer);
            writer.Write(s.Anchors.Count);
            foreach (var anchor in s.Anchors) Put(anchor);
            writer.Write(piece.Parts.Count);
            foreach (var (index, shape) in piece.Parts)
            {
                writer.Write(index);
                writer.Write((byte)shape.Kind);
                Put(shape.Position);
                Turn(shape.Rotation);
                writer.Write(shape.Density);
                if (shape.Hull is { } hull) hull.Write(writer);
                else
                {
                    writer.Write(shape.Radius);
                    writer.Write(shape.HalfLength);
                }
            }
            var body = World[piece.Body];
            writer.Write(body.Motion == RigidMotion.Static);
            Put(body.CenterOfMass);
            Turn(body.Orientation);
            Put(body.Velocity);
            Put(body.AngularVelocity);
            writer.Write(body.Sleeping);
        }
        writer.Write(Hash(stream.GetBuffer().AsSpan(0, (int)stream.Length)));
        return stream.ToArray();

        void Put(Vector3 v)
        {
            writer.Write(v.X);
            writer.Write(v.Y);
            writer.Write(v.Z);
        }
        void Turn(Quaternion q)
        {
            writer.Write(q.X);
            writer.Write(q.Y);
            writer.Write(q.Z);
            writer.Write(q.W);
        }
    }

    /// <summary>A hash of everything that <see cref="Save"/> writes.</summary>
    public ulong Digest() => MemoryMarshal.Read<ulong>(Save().AsSpan()[^8..]);

    /// <summary>
    /// Bring saved pieces back into a world. Ids, shapes and poses return bit for bit. Damaged data, or more pieces than
    /// the limit, throws <see cref="InvalidDataException"/> and leaves the world unchanged.
    /// </summary>
    public static Breakables Load(RigidWorld world, ReadOnlySpan<byte> save, int limit = 256, BreakableSettings? defaults = null)
    {
        var result = new Breakables(world, limit) { Defaults = defaults ?? new() };
        if (save.Length < 20 || Hash(save[..^8]) != MemoryMarshal.Read<ulong>(save[^8..])) throw new InvalidDataException("The save of the breakables is damaged.");
        using var reader = new BinaryReader(new MemoryStream(save.ToArray()));
        if (reader.ReadUInt32() != SaveMagic) throw new InvalidDataException("This is not a supported save of breakables.");
        result._next = reader.ReadInt32();
        int count = reader.ReadInt32();
        if (count > limit) throw new InvalidDataException($"The save holds {count} pieces, more than the limit of {limit}.");
        for (int i = 0; i < count; i++) result.Read(reader);
        foreach (var piece in result._pieces)
            if (world[piece.Body] is { } body && (body.Motion == RigidMotion.Static || body.Sleeping)) result.Shelter(piece);
            else result.Moving = true;
        return result;
    }

    private void Read(BinaryReader reader)
    {
        Vector3 Vector() => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        Quaternion Turn() => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        int id = reader.ReadInt32(), source = reader.ReadInt32(), parent = reader.ReadInt32();
        var settings = new BreakableSettings
        {
            Toughness = reader.ReadSingle(), Shards = reader.ReadInt32(), Smallest = reader.ReadSingle(),
            Friction = reader.ReadSingle(), Restitution = reader.ReadSingle(), Layer = reader.ReadInt32()
        };
        var anchors = new Vector3[reader.ReadInt32()];
        for (int i = 0; i < anchors.Length; i++) anchors[i] = Vector();
        var parts = new BreakablePart[reader.ReadInt32()];
        for (int i = 0; i < parts.Length; i++)
        {
            int index = reader.ReadInt32();
            var kind = (RigidShapeKind)reader.ReadByte();
            Vector3 at = Vector();
            Quaternion turn = Turn();
            float density = reader.ReadSingle();
            RigidShape shape;
            if (kind == RigidShapeKind.Hull) shape = RigidShape.Convex(ConvexHull.Read(reader), at, density: density);
            else
            {
                float radius = reader.ReadSingle(), half = reader.ReadSingle();
                shape = kind == RigidShapeKind.Sphere ? RigidShape.Sphere(radius, at, density) : RigidShape.Capsule(half, radius, at, density: density);
            }
            parts[i] = new(index, shape.Turned(turn));
        }
        bool still = reader.ReadBoolean();
        Vector3 center = Vector();
        Quaternion orientation = Turn();
        Vector3 velocity = Vector(), spin = Vector();
        bool asleep = reader.ReadBoolean();
        int body = World.Add(still ? RigidMotion.Static : RigidMotion.Dynamic, [.. parts.Select(p => p.Shape)], center, orientation,
            settings.Friction, settings.Restitution, settings.Layer);
        World.SetCenter(body, center, orientation);
        World.SetVelocity(body, velocity, spin);
        if (asleep) World.Sleep(body);
        Insert(new(id, source, parent, body, parts, settings with { Anchors = anchors }));
    }

    private static ulong Hash(ReadOnlySpan<byte> bytes)
    {
        ulong hash = 14695981039346656037;
        foreach (byte b in bytes) hash = (hash ^ b) * 1099511628211;
        return hash;
    }

    internal static float VolumeOf(in RigidShape shape) => shape.MassProperties().Mass / shape.Density;

    private static float Total(List<BreakablePart> parts)
    {
        float volume = 0;
        foreach (var part in parts) volume += part.Shape.Hull!.Volume;
        return volume;
    }

    private static List<BreakablePart> Hulls(BreakablePiece piece) => [.. piece.Parts.Select(part => part.Shape.Kind switch
    {
        RigidShapeKind.Sphere => part.With(ConvexHull.Ellipsoid(new(part.Shape.Radius))),
        RigidShapeKind.Capsule => part.With(ConvexHull.Capsule(part.Shape.HalfLength, part.Shape.Radius)),
        _ => part
    })];

    private BreakablePiece Insert(BreakablePiece piece)
    {
        _pieces.Add(piece);
        _byId.Add(piece.Id, piece);
        _byBody.Add(piece.Body, piece);
        return piece;
    }

    private void Forget(BreakablePiece piece)
    {
        _pieces.Remove(piece);
        _byId.Remove(piece.Id);
        _byBody.Remove(piece.Body);
        if (piece.Cover is not null) Version++;
    }

    private void Shelter(BreakablePiece piece)
    {
        if (piece.Cover is not null) return;
        var body = World[piece.Body];
        piece.Cover = [.. Hulls(piece).SelectMany(part => Fracture.Cover(part.Shape.Hull!,
            body.Position + Rotate(body.Orientation, part.Shape.Position), Normalize(Multiply(body.Orientation, part.Shape.Rotation)), CoverWidth))];
        Version++;
    }

    // Put pieces where the whole was. Each moves the way its place in the whole did.
    private List<BreakablePiece> Replace(BreakablePiece whole, List<List<BreakablePart>> groups)
    {
        var body = World[whole.Body];
        World.Remove(whole.Body);
        Forget(whole);
        var made = new List<BreakablePiece>(groups.Count);
        foreach (var group in groups)
        {
            bool held = body.Motion == RigidMotion.Static && whole.Settings.Anchors.Any(a => Fracture.Within(group, a, .01f));
            int id = World.Add(held ? RigidMotion.Static : RigidMotion.Dynamic, [.. group.Select(p => p.Shape)], body.Position, body.Orientation,
                whole.Settings.Friction, whole.Settings.Restitution, whole.Settings.Layer);
            World.SetVelocity(id, body.Velocity + Cross(body.AngularVelocity, World[id].CenterOfMass - body.CenterOfMass), body.AngularVelocity);
            made.Add(Insert(new(_next++, whole.Source, whole.Id, id, [.. group], whole.Settings)));
        }
        return made;
    }

    private void Hurry(BreakablePiece piece, Vector3 velocity)
    {
        var body = World[piece.Body];
        if (body.Motion == RigidMotion.Dynamic) World.SetVelocity(piece.Body, body.Velocity + velocity, body.AngularVelocity);
    }

    // The momentum a body got from impacts within one tick.
    internal struct Blow
    {
        public int Body;
        public float Impulse, Hardest;
        public Vector3 Point, Momentum;

        // Doubles with every extra shard. The cube avoids a root.
        public readonly int Shards(float volume, float toughness, int most)
        {
            float share = Impulse / toughness, cube = share * share * share / (volume * volume);
            if (!(cube >= 1)) return 0;
            int shards = 2;
            for (; cube >= 2 && shards < most; cube *= .5f) shards++;
            return shards;
        }
    }

    /// <summary>Add up the impacts of the latest tick per body, in the order of the contacts.</summary>
    internal static void Collect(RigidWorld world, Func<int, int, bool> counts, List<Blow> blows)
    {
        blows.Clear();
        for (int c = 0; c < world.ContactCount; c++)
        {
            var contact = world.Contact(c);
            if (contact.Speed < ImpactSpeed || contact.Impulse <= 0) continue;
            Hit(contact.BodyA, contact.BodyB, -1);
            Hit(contact.BodyB, contact.BodyA, 1);

            void Hit(int body, int other, float way)
            {
                if (!counts(body, other)) return;
                int i = blows.FindIndex(b => b.Body == body);
                if (i < 0)
                {
                    i = blows.Count;
                    blows.Add(new() { Body = body });
                }
                ref var blow = ref CollectionsMarshal.AsSpan(blows)[i];
                blow.Impulse += contact.Impulse;
                blow.Momentum += Scale(contact.Normal, way * contact.Impulse);
                if (contact.Impulse <= blow.Hardest) return;
                (blow.Hardest, blow.Point) = (contact.Impulse, contact.Point);
            }
        }
    }

    // Shards that part from each other are not breaking each other.
    private bool Counts(int body, int other) => _byBody.TryGetValue(body, out var piece) && float.IsFinite(piece.Settings.Toughness)
        && !(piece.Parent >= 0 && _byBody.TryGetValue(other, out var next) && next.Parent == piece.Parent);

    private void ReadImpacts()
    {
        Collect(World, Counts, _blows);
        foreach (var blow in _blows)
        {
            var piece = _byBody[blow.Body];
            int shards = blow.Shards(piece.Volume, piece.Settings.Toughness, piece.Settings.Shards);
            if (shards > 0) Strike(piece, shards, blow);
        }
    }

    // A dynamic body already moves as the blow left it. A static one took the momentum without moving.
    internal void Strike(BreakablePiece piece, int shards, in Blow blow) =>
        Break(piece, shards, (uint)piece.Id * 0x9E3779B9 ^ (uint)World.Tick, blow.Point, ShardSpeed,
            World[piece.Body].Motion == RigidMotion.Static ? blow.Momentum : default);

    private const float ShardSpeed = .5f;
}

/// <summary>
/// Keeps the boxes of static and resting pieces on a <see cref="NavMesh"/>, as <see cref="StructureObstacles"/> does for a
/// structure. Moving pieces are absent until they rest.
/// </summary>
public sealed class BreakableObstacles(NavMesh mesh)
{
    private readonly SortedDictionary<int, (IReadOnlyList<PhysicsBox> Boxes, int[] Ids)> _seen = [];
    private Breakables? _breakables;
    private int _version;

    /// <summary>Apply what changed since the last call. Call it once per tick, before the agents plan. Null removes everything.</summary>
    public void Sync(Breakables? breakables)
    {
        if (breakables is not null && ReferenceEquals(breakables, _breakables) && breakables.Version == _version) return;
        foreach (var (piece, (boxes, ids)) in _seen.ToArray())
        {
            if (breakables is not null && breakables.Contains(piece) && ReferenceEquals(breakables.Boxes(piece), boxes)) continue;
            foreach (int id in ids) mesh.RemoveObstacle(id);
            _seen.Remove(piece);
        }
        foreach (var piece in breakables?.Pieces ?? [])
            if (piece.Cover is { } boxes && !_seen.ContainsKey(piece.Id)) _seen[piece.Id] = (boxes, [.. boxes.Select(mesh.AddObstacle)]);
        (_breakables, _version) = (breakables, breakables?.Version ?? 0);
    }
}
