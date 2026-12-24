using System.Buffers.Binary;
using System.Numerics;
using System.Text;

namespace Mantis.Rendering;

/// <summary>
/// The Gaussian splats of a captured scene at full precision, as a file holds them. <see cref="SplatCloud.Build"/> turns
/// them into what the renderer draws. See docs/splats.md.
/// </summary>
public sealed partial class SplatSource
{
    /// <summary>Most splats in one source.</summary>
    public const int Limit = 16_000_000;

    /// <param name="harmonics">Coefficients of degree 1 and above, all of the first splat first, or empty.</param>
    public SplatSource(Vector3[] positions, Quaternion[] rotations, Vector3[] scales, float[] opacities, Vector3[] colors,
        Vector3[]? harmonics = null)
    {
        ArgumentNullException.ThrowIfNull(positions);
        ArgumentNullException.ThrowIfNull(rotations);
        ArgumentNullException.ThrowIfNull(scales);
        ArgumentNullException.ThrowIfNull(opacities);
        ArgumentNullException.ThrowIfNull(colors);
        harmonics ??= [];
        int count = positions.Length;
        if (count is 0 or > Limit) throw new ArgumentException($"Expected 1 to {Limit} splats.");
        if (rotations.Length != count || scales.Length != count || opacities.Length != count || colors.Length != count)
            throw new ArgumentException("Every array needs one entry per splat.");
        Degree = (harmonics.Length / count) switch { 0 => 0, 3 => 1, 8 => 2, 15 => 3, _ => -1 };
        if (Degree < 0 || harmonics.Length % count != 0) throw new ArgumentException("Expected 0, 3, 8 or 15 coefficients per splat.");
        (Positions, Rotations, Scales, Opacities, Colors, Harmonics) = (positions, rotations, scales, opacities, colors, harmonics);
    }

    public int Count => Positions.Length;
    public Vector3[] Positions { get; }
    public Quaternion[] Rotations { get; }
    /// <summary>The standard deviation along each local axis.</summary>
    public Vector3[] Scales { get; }
    /// <summary>From 0 to 1.</summary>
    public float[] Opacities { get; }
    /// <summary>Display color without the part that depends on the view. Values outside 0 to 1 are valid.</summary>
    public Vector3[] Colors { get; }
    /// <summary>Coefficients of the color that depends on the view, 3, 8 or 15 per splat for degree 1, 2 or 3.</summary>
    public Vector3[] Harmonics { get; }
    public int Degree { get; }
    /// <summary>
    /// True when colors are linear light rather than sRGB. Splats blend in the color space they were trained in, so this
    /// belongs to the whole scene.
    /// </summary>
    public bool Linear { get; init; }

    /// <summary>
    /// Move, turn and resize every splat and turn its view-dependent color along. The matrix may scale only by the same
    /// positive amount in all directions.
    /// </summary>
    public SplatSource Transformed(in Matrix4x4 matrix)
    {
        if (matrix.IsIdentity) return this;
        var (scale, rotation) = Decompose(matrix);
        var turn = SplatHarmonics.Rotation(rotation, Degree);
        var positions = new Vector3[Count];
        var rotations = new Quaternion[Count];
        var scales = new Vector3[Count];
        var harmonics = (Vector3[])Harmonics.Clone();
        int each = SplatHarmonics.Count(Degree);
        for (int i = 0; i < Count; i++)
        {
            positions[i] = Vector3.Transform(Positions[i], matrix);
            rotations[i] = Quaternion.Normalize(Quaternion.Concatenate(Rotations[i], rotation));
            scales[i] = Scales[i] * scale;
            SplatHarmonics.Rotate(turn, harmonics.AsSpan(i * each, each));
        }
        return new(positions, rotations, scales, Opacities, Colors, harmonics) { Linear = Linear };
    }

    /// <summary>Only the splats whose center lies in the box.</summary>
    public SplatSource Cropped(BatchBounds box) => Where(i =>
    {
        var p = Positions[i];
        return p.X >= box.Min.X && p.Y >= box.Min.Y && p.Z >= box.Min.Z && p.X <= box.Max.X && p.Y <= box.Max.Y && p.Z <= box.Max.Z;
    }) ?? throw new InvalidDataException("No splat lies inside the crop box.");

    /// <summary>The splats that pass a test, or null when none does.</summary>
    internal SplatSource? Where(Func<int, bool> keep)
    {
        var kept = new List<int>();
        for (int i = 0; i < Count; i++) if (keep(i)) kept.Add(i);
        if (kept.Count == Count) return this;
        return kept.Count == 0 ? null : Ordered([.. kept]);
    }

    internal SplatSource Ordered(int[] order)
    {
        T[] Take<T>(T[] from) => Array.ConvertAll(order, i => from[i]);
        int each = SplatHarmonics.Count(Degree);
        var harmonics = new Vector3[order.Length * each];
        for (int i = 0; i < order.Length && each > 0; i++) Harmonics.AsSpan(order[i] * each, each).CopyTo(harmonics.AsSpan(i * each));
        return new(Take(Positions), Take(Rotations), Take(Scales), Take(Opacities), Take(Colors), harmonics) { Linear = Linear };
    }

    internal static SplatSource Joined(IReadOnlyList<SplatSource> parts)
    {
        if (parts.Count == 1) return parts[0];
        if (parts.Any(p => p.Linear != parts[0].Linear)) throw new InvalidDataException("All splats of a file must use one color space.");
        // Parts with fewer coefficients continue with zeros.
        int degree = parts.Max(static p => p.Degree), each = SplatHarmonics.Count(degree), at = 0;
        var harmonics = new Vector3[parts.Sum(static p => p.Count) * each];
        foreach (var part in parts)
        {
            int own = SplatHarmonics.Count(part.Degree);
            for (int i = 0; i < part.Count; i++, at += each) part.Harmonics.AsSpan(i * own, own).CopyTo(harmonics.AsSpan(at));
        }
        return new([.. parts.SelectMany(static p => p.Positions)], [.. parts.SelectMany(static p => p.Rotations)],
            [.. parts.SelectMany(static p => p.Scales)], [.. parts.SelectMany(static p => p.Opacities)],
            [.. parts.SelectMany(static p => p.Colors)], harmonics) { Linear = parts[0].Linear };
    }

    /// <summary>Scale and rotation of a matrix that keeps shapes, or an error that says why it does not.</summary>
    internal static (float Scale, Quaternion Rotation) Decompose(in Matrix4x4 m)
    {
        Vector3 x = new(m.M11, m.M12, m.M13), y = new(m.M21, m.M22, m.M23), z = new(m.M31, m.M32, m.M33);
        float scale = MathF.Cbrt(m.GetDeterminant());
        if (!(scale > 0) || !float.IsFinite(scale) || !float.IsFinite(m.M41 + m.M42 + m.M43) || m.M14 != 0 || m.M24 != 0 || m.M34 != 0 || m.M44 != 1 ||
            MathF.Abs(x.Length() / scale - 1) > .002f || MathF.Abs(y.Length() / scale - 1) > .002f || MathF.Abs(z.Length() / scale - 1) > .002f ||
            MathF.Abs(Vector3.Dot(x, y)) > .002f * scale * scale || MathF.Abs(Vector3.Dot(x, z)) > .002f * scale * scale ||
            MathF.Abs(Vector3.Dot(y, z)) > .002f * scale * scale)
            throw new ArgumentException("Splats can be moved, turned and scaled by one positive number for all axes. This matrix mirrors, shears or stretches.");
        var turn = Matrix4x4.CreateScale(1 / scale);
        turn = m * turn;
        turn.Translation = default;
        return (scale, Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(turn)));
    }

    // Name what is wrong before anything downstream turns it into a picture with holes.
    internal static SplatSource Checked(SplatSource source)
    {
        for (int i = 0; i < source.Count; i++)
        {
            var (p, q, s, c) = (source.Positions[i], source.Rotations[i], source.Scales[i], source.Colors[i]);
            if (!float.IsFinite(p.X + p.Y + p.Z) || !float.IsFinite(c.X + c.Y + c.Z)) throw new InvalidDataException($"Splat {i} has a value that is not finite.");
            if (!(MathF.Abs(q.LengthSquared() - 1) < .01f)) throw new InvalidDataException($"Splat {i} has no unit rotation.");
            if (!(s.X >= 0 && s.Y >= 0 && s.Z >= 0 && float.IsFinite(s.X + s.Y + s.Z))) throw new InvalidDataException($"Splat {i} has an invalid scale.");
            if (!(source.Opacities[i] is >= 0 and <= 1)) throw new InvalidDataException($"Splat {i} has an opacity outside 0 to 1.");
        }
        foreach (var h in source.Harmonics)
            if (!float.IsFinite(h.X + h.Y + h.Z)) throw new InvalidDataException("A view-dependent color is not finite.");
        return source;
    }

    /// <summary>
    /// Read the .ply that 3D Gaussian splatting tools write: binary little endian, with logarithmic scales and opacities
    /// before the sigmoid. Extra properties are skipped. The caller owns the stream.
    /// </summary>
    public static SplatSource ReadPly(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var header = new List<string>();
        var line = new StringBuilder();
        for (int size = 0; ; size++)
        {
            int b = stream.ReadByte();
            if (b < 0 || size > 65536) throw new InvalidDataException("Expected a PLY header.");
            if (b != '\n')
            {
                if (b != '\r') line.Append((char)b);
                continue;
            }
            header.Add(line.ToString());
            line.Clear();
            if (header[0] != "ply") throw new InvalidDataException("Expected a PLY file.");
            if (header[^1] == "end_header") break;
        }
        if (!header.Any(static h => h.StartsWith("format binary_little_endian", StringComparison.Ordinal)))
            throw new InvalidDataException("Expected a binary little endian PLY file.");
        int count = 0, stride = 0;
        string? element = null;
        var fields = new Dictionary<string, (int At, string Type)>(StringComparer.Ordinal);
        foreach (string text in header)
        {
            var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words is ["element", var name, var number])
            {
                if (name == "chunk") throw new InvalidDataException("This is a compressed SuperSplat PLY. Export the scene as an uncompressed PLY or as glTF.");
                // Splats come first. What follows them, such as a camera, is left unread.
                if (element == "vertex") { element = name; continue; }
                element = name;
                if (name != "vertex") throw new InvalidDataException($"Expected splats before '{name}' in the PLY file.");
                if (!int.TryParse(number, out count) || count is < 1 or > Limit) throw new InvalidDataException($"Expected 1 to {Limit} splats.");
            }
            else if (words is ["property", ..] && element == "vertex")
            {
                if (words.Length != 3) throw new InvalidDataException("A splat cannot have list properties.");
                int size = words[1] switch
                {
                    "char" or "uchar" or "int8" or "uint8" => 1, "short" or "ushort" or "int16" or "uint16" => 2,
                    "int" or "uint" or "float" or "int32" or "uint32" or "float32" => 4, "double" or "float64" => 8,
                    _ => throw new InvalidDataException($"Unknown PLY type '{words[1]}'.")
                };
                if (!fields.TryAdd(words[2], (stride, words[1]))) throw new InvalidDataException($"The PLY file repeats '{words[2]}'.");
                stride += size;
            }
        }
        int Field(string name)
        {
            if (!fields.TryGetValue(name, out var field))
                throw new InvalidDataException(name == "scale_0" ? "This PLY file holds points or a mesh, not Gaussian splats." : $"The PLY file has no '{name}'.");
            return field.Type is "float" or "float32" ? field.At : throw new InvalidDataException($"Expected 32-bit floats for '{name}'.");
        }
        int sx = Field("scale_0"), sy = Field("scale_1"), sz = Field("scale_2"), px = Field("x"), py = Field("y"), pz = Field("z"),
            cr = Field("f_dc_0"), cg = Field("f_dc_1"), cb = Field("f_dc_2"), alpha = Field("opacity"),
            rw = Field("rot_0"), rx = Field("rot_1"), ry = Field("rot_2"), rz = Field("rot_3");
        int rest = 0;
        while (fields.ContainsKey($"f_rest_{rest}")) rest++;
        if (rest is not (0 or 9 or 24 or 45)) throw new InvalidDataException($"Expected 0, 9, 24 or 45 values 'f_rest', but the file has {rest}.");
        int each = rest / 3;
        var harmonicsAt = Enumerable.Range(0, rest).Select(i => Field($"f_rest_{i}")).ToArray();

        var positions = new Vector3[count];
        var rotations = new Quaternion[count];
        var scales = new Vector3[count];
        var opacities = new float[count];
        var colors = new Vector3[count];
        var harmonics = new Vector3[checked(count * each)];
        var row = new byte[stride];
        for (int i = 0; i < count; i++)
        {
            stream.ReadExactly(row);
            float At(int offset) => BinaryPrimitives.ReadSingleLittleEndian(row.AsSpan(offset));
            positions[i] = new(At(px), At(py), At(pz));
            var q = new Quaternion(At(rx), At(ry), At(rz), At(rw));
            rotations[i] = q.LengthSquared() > 1e-12f ? Quaternion.Normalize(q) : Quaternion.Identity;
            scales[i] = new(MathF.Exp(At(sx)), MathF.Exp(At(sy)), MathF.Exp(At(sz)));
            opacities[i] = 1 / (1 + MathF.Exp(-At(alpha)));
            colors[i] = new Vector3(.5f) + SplatHarmonics.Zero * new Vector3(At(cr), At(cg), At(cb));
            // All red coefficients come first, then all green ones, then all blue ones.
            for (int k = 0; k < each; k++)
                harmonics[i * each + k] = new(At(harmonicsAt[k]), At(harmonicsAt[each + k]), At(harmonicsAt[2 * each + k]));
        }
        return Checked(new(positions, rotations, scales, opacities, colors, harmonics));
    }

    /// <summary>Write the .ply that other splatting tools read. The caller owns the stream.</summary>
    public void WritePly(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (Linear) throw new InvalidOperationException("A PLY file cannot say that its colors are linear.");
        int each = SplatHarmonics.Count(Degree);
        var header = new StringBuilder($"ply\nformat binary_little_endian 1.0\nelement vertex {Count}\n");
        string[] names = ["x", "y", "z", "f_dc_0", "f_dc_1", "f_dc_2", .. Enumerable.Range(0, 3 * each).Select(static i => $"f_rest_{i}"),
            "opacity", "scale_0", "scale_1", "scale_2", "rot_0", "rot_1", "rot_2", "rot_3"];
        foreach (string name in names) header.Append($"property float {name}\n");
        stream.Write(Encoding.ASCII.GetBytes(header.Append("end_header\n").ToString()));
        var row = new byte[names.Length * 4];
        for (int i = 0; i < Count; i++)
        {
            int at = 0;
            void Put(float value) { BinaryPrimitives.WriteSingleLittleEndian(row.AsSpan(at), value); at += 4; }
            void Put3(Vector3 v) { Put(v.X); Put(v.Y); Put(v.Z); }
            Put3(Positions[i]);
            Put3((Colors[i] - new Vector3(.5f)) / SplatHarmonics.Zero);
            for (int channel = 0; channel < 3; channel++)
                for (int k = 0; k < each; k++) Put(Harmonics[i * each + k][channel]);
            float a = Math.Clamp(Opacities[i], 1e-6f, 1 - 1e-6f);
            Put(MathF.Log(a / (1 - a)));
            var s = Vector3.Max(Scales[i], new(1e-9f));
            Put3(new(MathF.Log(s.X), MathF.Log(s.Y), MathF.Log(s.Z)));
            var q = Rotations[i];
            Put(q.W); Put(q.X); Put(q.Y); Put(q.Z);
            stream.Write(row);
        }
    }
}
