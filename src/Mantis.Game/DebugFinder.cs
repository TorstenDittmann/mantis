using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Mantis.Core;
using Mantis.Rendering;

namespace Mantis.Game;

/// <summary>
/// Finds what the views of <see cref="DebugDraw"/> can show in the fields of a game, so any game can be looked at
/// without code for it. It walks the game's own objects, arrays, lists and dictionaries and only reads fields.
/// Properties and methods could run game code.
/// </summary>
internal sealed class DebugFinder
{
    // Enough for a large level. Beyond it a walk would take longer than the frame is worth.
    private const int MaxValues = 200_000, MaxDepth = 24;
    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.DeclaredOnly;

    private static readonly HashSet<Type> Known =
    [
        typeof(RigidWorld), typeof(PhysicsBox), typeof(MovingBox), typeof(PhysicsBody), typeof(CharacterMotor), typeof(WalkRamp),
        typeof(NavMesh), typeof(NavCrowd), typeof(NavPath), typeof(Noise),
        typeof(World2D), typeof(CharacterMotor2D)
    ];

    private readonly DebugDraw _draw;
    private readonly HashSet<object> _seen = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<Type> _statics = [];
    private readonly HashSet<PhysicsBox> _boxes = [];
    private readonly HashSet<WalkRamp> _ramps = [];
    private readonly HashSet<Noise> _noises = [];
    private readonly HashSet<NavPath> _paths = new(ReferenceEqualityComparer.Instance);
    private readonly List<NavPath> _routes = [];
    private int _values;

    private DebugFinder(DebugDraw draw) => _draw = draw;

    public static void Draw(Game game, DebugDraw draw)
    {
        if (!draw.Shows(DebugLayers.All & ~(DebugLayers.Lights | DebugLayers.Shapes | DebugLayers.Sight))) return;
        var finder = new DebugFinder(draw);
        finder.Fields(game, 0);
        // A crowd draws the routes of its agents, so the others wait until every crowd is known.
        foreach (var path in finder._routes)
            if (finder._paths.Add(path)) draw.Way(path);
    }

    /// <summary>The listener, the loops and the sounds that start with this tick. Hosts ask for the same ones to play them.</summary>
    public static void Sounds(Game game, DebugDraw draw)
    {
        if (!draw.Shows(DebugLayers.Sounds)) return;
        var listener = game.Listener;
        draw.Point(listener.Position, new(.4f, .9f, 1, 1), 12);
        draw.Arrow(listener.Position, listener.Position + listener.Right * .5f, new(.4f, .9f, 1, 1));
        var loops = new AudioLoops();
        game.Loops(loops);
        for (int i = 0; i < loops.Count; i++)
            if (loops[i].Sound.Position is { } at) draw.Source(at, loops[i].Key);
        foreach (var item in game.Events)
            if (game.SpatialSoundFor(item)?.Position is { } from) draw.Source(from, item.Kind);
    }

    private void Visit(object? value, int depth)
    {
        if (value == null || depth > MaxDepth || ++_values > MaxValues) return;
        var type = value.GetType();
        if (!type.IsValueType && !_seen.Add(value)) return;
        switch (value)
        {
            case RigidWorld world: _draw.World(world); return;
            case PhysicsBox box: if (box.HalfSize != default && _boxes.Add(box)) _draw.Collider(box); return;
            case MovingBox lift: if (lift.Bounds.HalfSize != default) _draw.Collider(lift); return;
            case PhysicsBody body: if (body.Mass > 0) _draw.Collider(body); return;
            case World2D flat: _draw.World(flat); return;
            case CharacterMotor2D walker: _draw.Collider(walker); return;
            case CharacterMotor motor: _draw.Collider(motor); return;
            case WalkRamp ramp: if (ramp != default && _ramps.Add(ramp)) _draw.Collider(ramp); return;
            case NavMesh mesh: _draw.Surfaces(mesh); return;
            case NavCrowd crowd:
                _draw.Crowd(crowd);
                for (int id = 0; id < crowd.Capacity; id++)
                    if (crowd.Contains(id) && crowd[id].Path is { } walked) _paths.Add(walked);
                Visit(crowd.Mesh, depth + 1);
                return;
            case NavPath path: _routes.Add(path); return;
            case Noise noise: if (noise.Radius > 0 && _noises.Add(noise)) _draw.Heard(noise); return;
        }
        if (!Holds(type)) return;
        if (Collection(type))
        {
            if (value is IDictionary pairs)
            {
                foreach (var item in pairs.Values) Visit(item, depth + 1);
                return;
            }
            foreach (var item in (IEnumerable)value)
            {
                if (_values > MaxValues) return;
                Visit(item, depth + 1);
            }
        }
        else Fields(value, depth);
    }

    private void Fields(object owner, int depth)
    {
        for (var type = owner.GetType(); type != null && type != typeof(Game) && type != typeof(CommandGame) && type != typeof(object); type = type.BaseType)
        {
            // Static fields belong to the type, not to each of its objects.
            bool statics = _statics.Add(type);
            foreach (var field in FieldsOf(type))
                if (!field.IsStatic) Visit(field.GetValue(owner), depth + 1);
                else if (statics) Visit(field.GetValue(null), depth + 1);
        }
    }

    // ---- What is worth a look, by type. The types of a game never change, so the answers are kept.

    private static readonly Dictionary<Type, FieldInfo[]> Kept = [];
    private static readonly Dictionary<Type, bool> Holding = [];

    // A trimmed build keeps the fields that its code uses, and only those can hold anything.
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Fields that were trimmed hold nothing to show.")]
    private static FieldInfo[] FieldsOf(Type type)
    {
        lock (Kept)
        {
            if (!Kept.TryGetValue(type, out var fields))
                Kept[type] = fields = [.. type.GetFields(Declared).Where(f => !f.IsLiteral && Holds(f.FieldType))];
            return fields;
        }
    }

    // Whether a value of this declared type can lead to something known.
    private static bool Holds(Type type)
    {
        if (Known.Contains(type) || type == typeof(object)) return true;
        if (type.IsPrimitive || type.IsEnum || type.IsPointer || type.IsByRefLike || type == typeof(string)
            || typeof(Delegate).IsAssignableFrom(type)) return false;
        lock (Holding)
        {
            if (Holding.TryGetValue(type, out bool holds)) return holds;
            // Stops at a type that contains itself.
            Holding[type] = true;
            if (type.IsArray) holds = Holds(type.GetElementType()!);
            else if (type.IsGenericType && type.Namespace?.StartsWith("System", StringComparison.Ordinal) == true)
                holds = (Collection(type) || type.IsInterface || type.Name.StartsWith("ValueTuple", StringComparison.Ordinal)
                    || type.Name.StartsWith("Nullable", StringComparison.Ordinal)) && type.GetGenericArguments().Any(Holds);
            else holds = !Engine(type.Assembly);
            return Holding[type] = holds;
        }
    }

    // Collections that hold their items. Other enumerables may compute them.
    private static bool Collection(Type type) => type.IsArray || type.IsGenericType && type.Namespace == "System.Collections.Generic"
        && !type.IsInterface && typeof(ICollection).IsAssignableFrom(type)
        || type.IsGenericType && type.GetGenericTypeDefinition() is var open && (open == typeof(HashSet<>) || open == typeof(SortedSet<>));

    private static bool Engine(Assembly assembly) => assembly.GetName().Name is not { } name
        || name.StartsWith("System", StringComparison.Ordinal) || name.StartsWith("Microsoft", StringComparison.Ordinal)
        || name is "Mantis.Core" or "Mantis.Game" or "Mantis.Rendering" or "Mantis.Graphics" or "Mantis.Gpu" or "Mantis.Native"
            or "Mantis.Platform" or "Mantis.Transport";
}
