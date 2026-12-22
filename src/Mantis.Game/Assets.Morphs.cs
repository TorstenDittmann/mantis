using System.Numerics;
using System.Text.Json;
using Mantis.Rendering;

namespace Mantis.Game;

public sealed partial class Assets
{
    private sealed partial class Glb
    {
        private const int MaxShapes = 1024;
        // Offsets are read in full before the vertices a shape leaves alone are dropped.
        private int _remainingOffsets = 16_000_000;

        // The shapes of one mesh while its primitives are read. Offsets run parallel to the part's vertices.
        private sealed class ShapeReader(string[] names, float[] defaults)
        {
            public readonly string[] Names = names;
            public readonly float[] Defaults = defaults;
            public readonly List<Vector3>[] Positions = [.. names.Select(_ => new List<Vector3>())];
            public readonly List<Vector3>[] Normals = [.. names.Select(_ => new List<Vector3>())];

            public MorphTarget[] Build()
            {
                var targets = new MorphTarget[Names.Length];
                for (int t = 0; t < targets.Length; t++)
                    // A shape needs normals on every primitive to keep its own.
                    targets[t] = new(Names[t], [.. Positions[t]], Normals[t].Count == Positions[t].Count ? [.. Normals[t]] : null)
                        { Default = Defaults[t] };
                return targets;
            }
        }

        // Exporters name shapes in extras.targetNames, a convention outside the glTF specification.
        private ShapeReader? Shapes(int node, int mesh)
        {
            var source = _meshes[mesh];
            int count = 0, primitives = 0;
            foreach (var primitive in source.GetProperty("primitives").EnumerateArray())
            {
                int targets = primitive.TryGetProperty("targets", out var list) ? list.GetArrayLength() : 0;
                if (primitives++ > 0 && targets != count)
                    throw new InvalidDataException("The primitives of a GLB mesh need the same number of morph targets.");
                count = targets;
            }
            if (count > MaxShapes) throw new InvalidDataException($"Expected up to {MaxShapes} morph targets in a GLB mesh.");
            var defaults = new float[count];
            foreach (var owner in (ReadOnlySpan<JsonElement>)[source, _nodes[node]])
                if (owner.TryGetProperty("weights", out var weights)) defaults = Values(weights, count);
            if (count == 0) return null;

            JsonElement given = default;
            bool named = source.TryGetProperty("extras", out var extras) && extras.ValueKind == JsonValueKind.Object &&
                extras.TryGetProperty("targetNames", out given) && given.ValueKind == JsonValueKind.Array && given.GetArrayLength() == count;
            string fallback = Name(source, $"mesh-{mesh}");
            var names = new string[count];
            var used = new HashSet<string>(StringComparer.Ordinal);
            for (int t = 0; t < count; t++)
            {
                string? name = named && given[t].ValueKind == JsonValueKind.String ? given[t].GetString() : null;
                if (string.IsNullOrWhiteSpace(name)) name = $"{fallback}-shape-{t}";
                while (!used.Add(name)) name = $"{name}-{t}";
                names[t] = name;
            }
            return new(names, defaults);
        }

        private void AppendShapes(JsonElement primitive, int vertices, ShapeReader shapes)
        {
            int t = 0;
            foreach (var target in primitive.GetProperty("targets").EnumerateArray())
            {
                if (target.TryGetProperty("POSITION", out var positions)) shapes.Positions[t].AddRange(Offsets(positions, vertices));
                else shapes.Positions[t].AddRange(new Vector3[vertices]);
                if (target.TryGetProperty("NORMAL", out var normals)) shapes.Normals[t].AddRange(Offsets(normals, vertices));
                t++;
            }
        }

        // Shapes may be sparse: zero or a base accessor, with some vertices replaced.
        private Vector3[] Offsets(JsonElement index, int expected)
        {
            _remainingOffsets -= expected;
            if (_remainingOffsets < 0) throw new InvalidDataException("More than sixteen million GLB morph target offsets.");
            var accessor = _accessors[index.GetInt32()];
            if (accessor.GetProperty("count").GetInt32() != expected || accessor.GetProperty("type").GetString() != "VEC3" ||
                accessor.GetProperty("componentType").GetInt32() != 5126)
                throw new InvalidDataException("Invalid GLB morph target format or count.");
            var result = new Vector3[expected];
            if (accessor.TryGetProperty("bufferView", out var view))
            {
                var dense = Range(view, Number(accessor, "byteOffset"), expected, 5126, 3, "morph target");
                for (int i = 0; i < expected; i++) result[i] = dense.Vector(i);
            }
            if (!accessor.TryGetProperty("sparse", out var sparse)) return result;
            int count = sparse.GetProperty("count").GetInt32();
            if (count <= 0 || count > expected) throw new InvalidDataException("Invalid sparse GLB morph target count.");
            JsonElement at = sparse.GetProperty("indices"), to = sparse.GetProperty("values");
            int type = at.GetProperty("componentType").GetInt32();
            if (type is not (5121 or 5123 or 5125)) throw new InvalidDataException("Invalid sparse GLB morph target indices.");
            var places = Range(at.GetProperty("bufferView"), Number(at, "byteOffset"), count, type, 1, "morph target index");
            var values = Range(to.GetProperty("bufferView"), Number(to, "byteOffset"), count, 5126, 3, "morph target");
            long last = -1;
            for (int i = 0; i < count; i++)
            {
                uint place = places.UInt(i);
                if (place <= last || place >= expected) throw new InvalidDataException("Sparse GLB morph target indices must increase and stay in range.");
                result[place] = values.Vector(i);
                last = place;
            }
            return result;
        }
    }
}
