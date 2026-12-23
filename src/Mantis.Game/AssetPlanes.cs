using System.Text.Json;

namespace Mantis.Game;

/// <summary>
/// Reorders the numbers in models (.glb) and environments (.mibl) for a web export, so that deflate packs them better, and
/// puts them back. Neighbouring vertices and texels are alike, so every number becomes its difference to the one before it,
/// and the first bytes of all differences come first, then the second ones and so on. Nothing is lost and the size stays.
/// </summary>
internal static class AssetPlanes
{
    // A run of elements with a number of components, each one, two or four bytes wide.
    private readonly record struct Run(int Offset, int Count, int Components, int Width)
    {
        public int Bytes => Count * Components * Width;
    }

    /// <summary>The file in another order, or null when nothing in it would gain.</summary>
    public static byte[]? Split(string path, byte[] data) => Runs(path, data) is { Count: > 0 } runs ? Order(data, runs, split: true) : null;

    /// <summary>Undo <see cref="Split"/>.</summary>
    public static byte[] Join(string path, byte[] data) => Order(data, Runs(path, data), split: false);

    // Both directions must find the same runs, so this may only look at what stays in its place: a model's JSON.
    private static List<Run> Runs(string path, byte[] data)
    {
        if (path.EndsWith(".mibl", StringComparison.Ordinal)) return [new(0, data.Length / 8, 4, 2)];
        if (!path.EndsWith(".glb", StringComparison.Ordinal)) return [];
        try { return ModelRuns(data); }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException or FormatException
            or ArgumentException or IndexOutOfRangeException or OverflowException)
        {
            // The loader reports what is wrong with the file.
            return [];
        }
    }

    private static List<Run> ModelRuns(byte[] data)
    {
        int json = BitConverter.ToInt32(data, 12), start = checked(json + 28);
        using var document = JsonDocument.Parse(data.AsMemory(20, json));
        var root = document.RootElement;
        // Joints and weights repeat whole elements, which deflate already finds.
        var skip = new HashSet<int>();
        foreach (var mesh in root.GetProperty("meshes").EnumerateArray())
            foreach (var primitive in mesh.GetProperty("primitives").EnumerateArray())
                foreach (var attribute in primitive.GetProperty("attributes").EnumerateObject())
                    if (attribute.Name.StartsWith("JOINTS", StringComparison.Ordinal) || attribute.Name.StartsWith("WEIGHTS", StringComparison.Ordinal))
                        skip.Add(attribute.Value.GetInt32());
        var views = root.GetProperty("bufferViews");
        var uses = new Dictionary<int, Run>();
        var shared = new HashSet<int>();
        int number = 0;
        foreach (var accessor in root.GetProperty("accessors").EnumerateArray())
        {
            int own = number++;
            if (!accessor.TryGetProperty("bufferView", out var name)) continue;
            int view = name.GetInt32(), width = accessor.GetProperty("componentType").GetInt32() switch
            {
                5120 or 5121 => 1, 5122 or 5123 => 2, 5125 or 5126 => 4, _ => 0
            };
            int components = accessor.GetProperty("type").GetString() switch
            {
                "SCALAR" => 1, "VEC2" => 2, "VEC3" => 3, "VEC4" => 4, _ => 0
            };
            var place = views[view];
            int count = accessor.GetProperty("count").GetInt32(), stride = components * width;
            if (!uses.TryAdd(view, new(checked(start + Number(place, "byteOffset")), count, components, width)) || skip.Contains(own) || stride == 0 ||
                count < 0 || Number(accessor, "byteOffset") != 0 || Number(place, "buffer") != 0 ||
                place.TryGetProperty("byteStride", out var given) && given.GetInt32() != stride ||
                checked(count * stride) > place.GetProperty("byteLength").GetInt32())
                shared.Add(view);
        }
        var runs = uses.Where(u => !shared.Contains(u.Key)).Select(u => u.Value).OrderBy(r => r.Offset).ToList();
        int end = start;
        foreach (var run in runs)
        {
            if (run.Offset < end || run.Offset + run.Bytes > data.Length) return [];
            end = run.Offset + run.Bytes;
        }
        return runs;

        static int Number(JsonElement element, string name) => element.TryGetProperty(name, out var value) ? value.GetInt32() : 0;
    }

    private static byte[] Order(byte[] data, List<Run> runs, bool split)
    {
        byte[] result = data.ToArray();
        foreach (var (offset, count, components, width) in runs)
        {
            int stride = components * width, sign = 32 - 8 * width;
            for (int c = 0; c < components; c++)
            {
                int first = offset + c * width, plane = offset + c * width * count, last = 0;
                for (int i = 0; i < count; i++)
                {
                    int at = first + i * stride, value = 0;
                    if (split)
                    {
                        for (int b = 0; b < width; b++) value |= data[at + b] << 8 * b;
                        int step = value - last << sign >> sign;
                        last = value;
                        step = step << 1 ^ step >> 31;
                        for (int b = 0; b < width; b++) result[plane + b * count + i] = (byte)(step >> 8 * b);
                    }
                    else
                    {
                        for (int b = 0; b < width; b++) value |= data[plane + b * count + i] << 8 * b;
                        last += (int)((uint)value >> 1) ^ -(value & 1);
                        for (int b = 0; b < width; b++) result[at + b] = (byte)(last >> 8 * b);
                    }
                }
            }
        }
        return result;
    }
}
