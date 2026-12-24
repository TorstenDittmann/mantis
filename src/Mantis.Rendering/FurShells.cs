using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Grows short fur on a mesh: copies of its surface, one above the other, with holes between the hairs. All copies are
/// one mesh and one draw, and the holes are alpha cutouts, so fur casts shadows, needs no sorting and follows a skeleton
/// or a vertex function. See docs/hair-fur-skin.md.
/// </summary>
public static class FurShells
{
    // A texel stores 4^(height - 1) and a vertex 4^-level, so their product passes the cutoff of 1/4 where the hair is
    // at least as tall as its shell. Eight bits then separate about a hundred levels.
    private const float Cutoff = .25f;

    /// <summary>
    /// A tileable picture of hairs seen from above, for <see cref="Build"/>. Its color varies the brightness of single
    /// hairs, and its alpha holds their height.
    /// </summary>
    /// <param name="size">Texels per side.</param>
    /// <param name="hairs">Hairs per side. Four texels or more for each hair keep them round.</param>
    /// <param name="variation">How much hairs differ in length and brightness, from 0 to 1.</param>
    public static Atlas Map(int size = 256, int hairs = 48, float variation = .5f, int seed = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 16);
        if (hairs < 1 || hairs * 2 > size) throw new ArgumentOutOfRangeException(nameof(hairs), "Expected at least two texels for each hair.");
        if (!(variation is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(variation));
        var random = new Random(seed);
        var cells = new (float X, float Y, float Height, float Tone)[hairs * hairs];
        for (int i = 0; i < cells.Length; i++)
            cells[i] = (random.NextSingle(), random.NextSingle(), 1 - variation * random.NextSingle(), 1 - .6f * variation * random.NextSingle());
        var pixels = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = (x + .5f) / size * hairs, py = (y + .5f) / size * hairs, height = 0, tone = 1, nearest = float.MaxValue;
                int cx = (int)px, cy = (int)py;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var hair = cells[(cy + dy + hairs) % hairs * hairs + (cx + dx + hairs) % hairs];
                        float distance = Vector2.Distance(new(px, py), new(cx + dx + hair.X, cy + dy + hair.Y));
                        // A hair is a cone that stays thick for most of its length.
                        height = MathF.Max(height, hair.Height * MathF.Sqrt(MathF.Max(0, 1 - distance / .75f)));
                        if (distance < nearest) (nearest, tone) = (distance, hair.Tone);
                    }
                int at = (y * size + x) * 4;
                pixels[at] = pixels[at + 1] = pixels[at + 2] = (byte)MathF.Round(255 * tone);
                pixels[at + 3] = (byte)MathF.Round(255 * MathF.Pow(4, height - 1));
            }
        return new(size, size, pixels);
    }

    /// <summary>
    /// Build fur over a mesh. Shell k repeats the source's vertices in order from k times their count, so joints and
    /// weights of a skinned part repeat in the same way.
    /// </summary>
    /// <param name="skin">The surface the fur grows on, with texture coordinates. The first shell covers it.</param>
    /// <param name="material">Shades the fur. Its <see cref="PbrMaterial.Hair"/> becomes upright.</param>
    /// <param name="map">Hairs from <see cref="Map"/>.</param>
    /// <param name="length">World units from skin to tip.</param>
    /// <param name="tiling">Repeats of the map over the source's texture coordinates.</param>
    /// <param name="shells">Layers above the skin. Use 16 to 32 up close and as few as 4 far away.</param>
    /// <param name="comb">Direction the tips lean at a vertex, in lengths of the fur. Null stands straight.</param>
    /// <param name="cover">Share of the length at a vertex, from 0 to 1. Fur leaves out triangles where it is 0. Null is 1 everywhere.</param>
    public static Mesh Build(Mesh skin, PbrMaterial material, Atlas map, float length, float tiling = 1, int shells = 24,
        Func<Vertex, Vector3>? comb = null, Func<Vertex, float>? cover = null)
    {
        ArgumentNullException.ThrowIfNull(skin);
        ArgumentNullException.ThrowIfNull(map);
        if (!(length > 0 && float.IsFinite(length))) throw new ArgumentOutOfRangeException(nameof(length));
        if (!(tiling > 0 && float.IsFinite(tiling))) throw new ArgumentOutOfRangeException(nameof(tiling));
        if (shells is < 1 or > 128) throw new ArgumentOutOfRangeException(nameof(shells), "Expected 1 to 128 shells.");
        var source = skin.Vertices;
        var vertices = new Vertex[checked(source.Length * (shells + 1))];
        var uv1 = new Vector2[vertices.Length];
        // Where no hair grows, all shells would lie in the skin itself.
        var share = new float[source.Length];
        for (int j = 0; j < share.Length; j++)
            if (!((share[j] = cover?.Invoke(source[j]) ?? 1) is >= 0 and <= 1))
                throw new ArgumentOutOfRangeException(nameof(cover), "Expected a share from 0 to 1.");
        var triangles = new List<uint>(skin.Indices.Length);
        for (int i = 0; i + 2 < skin.Indices.Length; i += 3)
        {
            uint a = skin.Indices[i], b = skin.Indices[i + 1], c = skin.Indices[i + 2];
            if (share[a] + share[b] + share[c] > 0) triangles.AddRange([a, b, c]);
        }
        var indices = new uint[checked(triangles.Count * (shells + 1))];
        for (int j = 0; j < source.Length; j++)
        {
            var v = source[j];
            var normal = HairStrands.Unit(v.Normal, Vector3.UnitY);
            var lean = comb?.Invoke(v) ?? default;
            for (int k = 0; k <= shells; k++)
            {
                float level = (float)k / shells;
                // The hair bends over with height. Its direction there is the shell's normal.
                var direction = HairStrands.Unit(normal + 2 * level * lean, normal);
                // Little light reaches the roots.
                float light = .35f + .65f * level;
                vertices[k * source.Length + j] = new(v.Position + length * share[j] * (normal * level + lean * (level * level)), direction,
                    new(v.Color.X * light, v.Color.Y * light, v.Color.Z * light, MathF.Pow(4, -level)), v.UV * tiling);
            }
        }
        // Draw the outermost shell first, so that hidden ones fail the depth test early.
        for (int k = 0; k <= shells; k++)
            for (int i = 0; i < triangles.Count; i++)
                indices[k * triangles.Count + i] = (uint)((shells - k) * source.Length) + triangles[i];
        return new(vertices, indices)
        {
            Material = material with { Hair = (material.Hair ?? new HairShading()) with { Upright = true } },
            Maps = new(new TextureMap(map, Anisotropy: 4), Alpha: AlphaMode.Mask, Cutoff: Cutoff, DoubleSided: true),
            Uv1 = uv1
        };
    }
}
