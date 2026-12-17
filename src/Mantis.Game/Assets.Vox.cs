using System.Numerics;
using Mantis.Rendering;

namespace Mantis.Game;

public sealed partial class Assets
{
    // MagicaVoxel 150, one model, explicit RGBA palette. Keep the source axes and
    // pivot around the center of SIZE so callers can orient and scale the mesh.
    private static Mesh ReadVox(Stream stream)
    {
        using var reader = new BinaryReader(stream, System.Text.Encoding.ASCII, leaveOpen: true);
        string Tag() => new(reader.ReadChars(4));
        if (Tag() != "VOX " || reader.ReadInt32() != 150 || Tag() != "MAIN" || reader.ReadInt32() != 0)
            throw new InvalidDataException("Expected MagicaVoxel 150 with a MAIN chunk.");
        int remaining = reader.ReadInt32();
        if (remaining is <= 0 or > 16 * 1024 * 1024)
            throw new InvalidDataException("Invalid VOX length.");

        int width = 0, height = 0, depth = 0;
        byte[]? blocks = null;
        Vector4[]? colors = null;
        while (remaining > 0)
        {
            string tag = Tag();
            int bytes = reader.ReadInt32();
            if (reader.ReadInt32() != 0 || bytes < 0 || bytes > remaining - 12)
                throw new InvalidDataException($"Invalid VOX {tag} chunk.");
            remaining -= bytes + 12;
            switch (tag)
            {
                case "SIZE" when width == 0 && bytes == 12:
                    width = reader.ReadInt32();
                    height = reader.ReadInt32();
                    depth = reader.ReadInt32();
                    if (width is < 1 or > 256 || height is < 1 or > 256 || depth is < 1 or > 256)
                        throw new InvalidDataException("Expected VOX dimensions in [1,256].");
                    break;
                case "XYZI" when blocks == null && width > 0:
                    int count = reader.ReadInt32();
                    if (count <= 0 || count > width * height * depth || bytes != count * 4 + 4)
                        throw new InvalidDataException("Invalid VOX cell count.");
                    blocks = new byte[width * height * depth];
                    for (int i = 0; i < count; i++)
                    {
                        int x = reader.ReadByte(), y = reader.ReadByte(), z = reader.ReadByte();
                        byte index = reader.ReadByte();
                        if (x >= width || y >= height || z >= depth || blocks[Cell(x, y, z)] != 0)
                            throw new InvalidDataException("Invalid or duplicate VOX cell.");
                        // Palette entry zero is transparent. Some exporters include explicit empty cells.
                        blocks[Cell(x, y, z)] = index;
                    }
                    break;
                case "RGBA" when colors == null && bytes == 1024:
                    colors = new Vector4[256];
                    for (int i = 1; i <= 256; i++)
                        colors[i % 256] = new Vector4(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte()) / 255;
                    break;
                default:
                    throw new InvalidDataException($"Unsupported VOX chunk '{tag}'. Expected one SIZE, XYZI and RGBA.");
            }
        }
        if (blocks == null || colors == null || stream.ReadByte() != -1)
            throw new InvalidDataException("Expected exactly one VOX model and an explicit palette.");

        // Sweep each oriented plane. Merge neighboring exposed faces of the same palette index.
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        int[] size = [width, height, depth], stride = [1, width, width * height];
        Vector3[] axes = [Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ];
        var pivot = new Vector3(width, height, depth) * .5f;
        byte[] mask = new byte[256 * 256];
        for (int axis = 0; axis < 3; axis++)
        {
            int u = (axis + 1) % 3, v = (axis + 2) % 3;
            int w = size[u], h = size[v];
            for (int sign = -1; sign <= 1; sign += 2)
            for (int layer = 0; layer < size[axis]; layer++)
            {
                bool edge = layer + sign < 0 || layer + sign >= size[axis];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = layer * stride[axis] + x * stride[u] + y * stride[v];
                    mask[y * w + x] = edge || blocks[i + sign * stride[axis]] == 0 ? blocks[i] : (byte)0;
                }
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    byte color = mask[i];
                    if (color == 0) continue;
                    int dx = 1, dy = 1;
                    while (x + dx < w && mask[i + dx] == color) dx++;
                    while (y + dy < h && !mask.AsSpan(i + dy * w, dx).ContainsAnyExcept(color)) dy++;
                    for (int row = 0; row < dy; row++) mask.AsSpan(i + row * w, dx).Clear();
                    var origin = axes[axis] * (layer + (sign > 0 ? 1 : 0)) + axes[u] * x + axes[v] * y - pivot;
                    var normal = axes[axis] * sign;
                    var a = axes[u] * dx;
                    var b = axes[v] * dy;
                    if (sign < 0) (a, b) = (b, a);
                    uint start = (uint)vertices.Count;
                    if (start >= 1_048_576) throw new InvalidDataException("VOX surface exceeds the vertex budget.");
                    vertices.Add(new(origin, normal, colors[color], default));
                    vertices.Add(new(origin + a, normal, colors[color], default));
                    vertices.Add(new(origin + a + b, normal, colors[color], default));
                    vertices.Add(new(origin + b, normal, colors[color], default));
                    indices.AddRange([start, start + 1, start + 2, start, start + 2, start + 3]);
                    x += dx - 1;
                }
            }
        }
        if (vertices.Count == 0) throw new InvalidDataException("VOX model is empty.");
        return new Mesh(vertices.ToArray(), indices.ToArray());

        int Cell(int x, int y, int z) => x + width * (y + height * z);
    }
}
