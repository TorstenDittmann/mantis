using System.Globalization;
using System.Numerics;
using Mantis.Rendering;

namespace Mantis.Game;

public sealed partial class Assets
{
    private static Mesh ReadObj(Stream stream)
    {
        var positions = new List<Vector3>();
        var uvs = new List<Vector2>();
        var normals = new List<Vector3>();
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        var shared = new Dictionary<Vertex, uint>();
        Span<Range> parts = stackalloc Range[6];
        Span<Vertex> face = stackalloc Vertex[4];
        int lineNumber = 0;
        using var reader = new StreamReader(stream, leaveOpen: true);
        while (reader.ReadLine() is string line)
        {
            lineNumber++;
            int comment = line.IndexOf('#');
            var text = line.AsSpan(0, comment < 0 ? line.Length : comment);
            int count = text.SplitAny(parts, " \t", StringSplitOptions.RemoveEmptyEntries);
            if (count == 0)
                continue;
            switch (text[parts[0]])
            {
                case "v" when count == 4:
                    positions.Add(new(Number(text[parts[1]]), Number(text[parts[2]]), Number(text[parts[3]])));
                    break;
                case "vt" when count == 3:
                    // OBJ starts at the bottom left and Mantis atlases start at the top left.
                    uvs.Add(new(Number(text[parts[1]]), 1 - Number(text[parts[2]])));
                    break;
                case "vn" when count == 4:
                    normals.Add(Unit(new(Number(text[parts[1]]), Number(text[parts[2]]), Number(text[parts[3]]))));
                    break;
                case "f" when count is 4 or 5:
                    for (int i = 1; i < count; i++)
                        face[i - 1] = Corner(text[parts[i]]);
                    Triangle(face[0], face[1], face[2]);
                    if (count == 5)
                        Triangle(face[0], face[2], face[3]);
                    break;
                case "o" or "g" or "s":
                    // Group boundaries are flattened. Export normals to preserve smoothing.
                    break;
                default:
                    throw Error($"Unsupported directive or argument count for '{text[parts[0]]}'. " +
                        "Export triangles or convex quads without material libraries.");
            }
        }
        if (indices.Count == 0)
            throw Error("No faces.");
        return new Mesh(vertices.ToArray(), indices.ToArray());

        InvalidDataException Error(string message) => new($"OBJ line {lineNumber}. {message}");

        float Number(ReadOnlySpan<char> token) =>
            float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out float n) && float.IsFinite(n)
                ? n : throw Error($"Expected a finite number, got '{token}'.");

        Vector3 Unit(Vector3 vector)
        {
            float length = vector.Length();
            if (length == 0 || !float.IsFinite(length))
                throw Error("Degenerate face or invalid normal.");
            return vector / length;
        }

        int Index(ReadOnlySpan<char> token, int length)
        {
            if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ||
                n == 0 || n > length || n < -length)
                throw Error($"Invalid face index '{token}'.");
            return n > 0 ? n - 1 : length + n;
        }

        Vertex Corner(ReadOnlySpan<char> token)
        {
            Span<Range> fields = stackalloc Range[4];
            int count = token.Split(fields, '/');
            if (count > 3 || token[fields[count - 1]].IsEmpty)
                throw Error($"Invalid face corner '{token}'.");
            var position = positions[Index(token[fields[0]], positions.Count)];
            var uv = count > 1 && !token[fields[1]].IsEmpty
                ? uvs[Index(token[fields[1]], uvs.Count)] : Vector2.Zero;
            var normal = count == 3 ? normals[Index(token[fields[2]], normals.Count)] : Vector3.Zero;
            return new Vertex(position, normal, Vector4.One, uv);
        }

        void Triangle(Vertex a, Vertex b, Vertex c)
        {
            var normal = Unit(Vector3.Cross(b.Position - a.Position, c.Position - a.Position));
            Add(a, normal);
            Add(b, normal);
            Add(c, normal);
        }

        void Add(Vertex vertex, Vector3 fallback)
        {
            if (vertex.Normal == Vector3.Zero)
                vertex = vertex with { Normal = fallback };
            if (!shared.TryGetValue(vertex, out uint index))
            {
                index = (uint)vertices.Count;
                shared.Add(vertex, index);
                vertices.Add(vertex);
            }
            indices.Add(index);
        }
    }
}
