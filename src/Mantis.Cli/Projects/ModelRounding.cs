using System.Buffers.Binary;
using System.Text.Json;

namespace Mantis.Cli;

/// <summary>
/// Rounds the numbers of a GLB to steps that nobody sees, so that a download packs to about half. Tools write 32-bit
/// floats, whose lower half is noise in a model. The file keeps its size and layout.
/// </summary>
internal static class ModelRounding
{
    /// <summary>Raise it when the same model gets other numbers, so that projects prepare it again.</summary>
    public const int Version = 1;
    // Positions get 65,536 steps for the largest coordinate, about 0.03 mm for a person.
    private const int PositionBits = 16;
    private const float Direction = 1f / 2048, Coordinate = 1f / 32768, Weight = 1f / 1024, Motion = 1f / 32768;

    public static byte[] Round(byte[] glb)
    {
        byte[] result = glb.ToArray();
        int json = BinaryPrimitives.ReadInt32LittleEndian(glb.AsSpan(12)), start = json + 28;
        using var document = JsonDocument.Parse(glb.AsMemory(20, json));
        var root = document.RootElement;
        var accessors = root.GetProperty("accessors").EnumerateArray().ToArray();
        var views = root.GetProperty("bufferViews").EnumerateArray().ToArray();
        var steps = new Dictionary<int, float>();
        var positions = new HashSet<int>();
        foreach (var mesh in List(root, "meshes"))
            foreach (var primitive in List(mesh, "primitives"))
                foreach (var set in List(primitive, "targets").Prepend(primitive.GetProperty("attributes")))
                    foreach (var attribute in set.EnumerateObject())
                    {
                        int id = attribute.Value.GetInt32();
                        string kind = attribute.Name.Split('_')[0];
                        if (kind == "POSITION") positions.Add(id);
                        else if (kind is "NORMAL" or "TANGENT") steps[id] = Direction;
                        else if (kind == "TEXCOORD") steps[id] = Coordinate;
                        else if (kind == "WEIGHTS") steps[id] = Weight;
                    }
        foreach (var animation in List(root, "animations"))
            foreach (var sampler in List(animation, "samplers")) steps[sampler.GetProperty("output").GetInt32()] = Motion;

        float extent = 0;
        foreach (int id in positions) Visit(id, (at, _) => extent = MathF.Max(extent, MathF.Abs(BitConverter.ToSingle(glb, at))));
        // A power of two, because a multiple of it ends in zero bits.
        float step = extent > 0 && float.IsFinite(extent) ? MathF.Pow(2, MathF.Ceiling(MathF.Log2(extent)) - PositionBits) : 0;
        if (step > 0) foreach (int id in positions) steps[id] = step;
        foreach (var (id, size) in steps)
        {
            bool weights = size == Weight;
            Visit(id, (at, component) =>
            {
                float value = BitConverter.ToSingle(glb, at);
                if (!float.IsFinite(value)) return;
                float rounded = MathF.Round(value / size) * size;
                // The last weight takes what rounding the others left over, so that they still add up to one.
                if (weights && component == 3)
                {
                    float before = 0, sum = 0;
                    for (int i = 3; i > 0; i--) (before, sum) = (before + BitConverter.ToSingle(glb, at - 4 * i), sum + BitConverter.ToSingle(result, at - 4 * i));
                    rounded = MathF.Max(0, MathF.Round((before + value) / size) * size - sum);
                }
                BitConverter.TryWriteBytes(result.AsSpan(at), rounded);
            });
        }
        return result;

        // Calls back with the place of every float of an accessor, also of the elements that a sparse one replaces.
        void Visit(int id, Action<int, int> number)
        {
            var accessor = accessors[id];
            if (accessor.GetProperty("componentType").GetInt32() != 5126) return;
            int components = accessor.GetProperty("type").GetString() switch { "SCALAR" => 1, "VEC2" => 2, "VEC3" => 3, "VEC4" => 4, _ => 0 };
            if (accessor.TryGetProperty("bufferView", out var view))
                Walk(view.GetInt32(), Number(accessor, "byteOffset"), accessor.GetProperty("count").GetInt32());
            if (accessor.TryGetProperty("sparse", out var sparse) && sparse.GetProperty("values") is var values)
                Walk(values.GetProperty("bufferView").GetInt32(), Number(values, "byteOffset"), sparse.GetProperty("count").GetInt32());

            void Walk(int name, int offset, int count)
            {
                var place = views[name];
                if (Number(place, "buffer") != 0) return;
                int stride = Number(place, "byteStride") is > 0 and var given ? given : components * 4, from = start + Number(place, "byteOffset") + offset;
                for (int i = 0; i < count; i++)
                    for (int c = 0; c < components; c++) number(from + i * stride + c * 4, c);
            }
        }
    }

    private static IEnumerable<JsonElement> List(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out var list) ? list.EnumerateArray() : [];

    private static int Number(JsonElement parent, string name) => parent.TryGetProperty(name, out var value) ? value.GetInt32() : 0;
}
