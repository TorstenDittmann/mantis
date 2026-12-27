using System.Numerics;

namespace Mantis.Rendering;

/// <summary>How <see cref="Impostor.Bake"/> draws a mesh into its views.</summary>
public sealed record ImpostorOptions
{
    /// <summary>Directions around the vertical axis, from 4 to 64. Neighboring views blend.</summary>
    public int Columns { get; init; } = 16;
    /// <summary>Directions from the horizon up to <see cref="Elevation"/>, from 1 to 16. An eye below uses the lowest.</summary>
    public int Rows { get; init; } = 3;
    /// <summary>Elevation of the highest row in radians, up to 1.4.</summary>
    public float Elevation { get; init; } = 1;
    /// <summary>Texels along the longer side of a view, a power of two from 16 to 512.</summary>
    public int Size { get; init; } = 128;
    /// <summary>Samples along each side of a texel, from 1 to 8.</summary>
    public int Samples { get; init; } = 3;
    /// <summary>
    /// How far the wind of 10 units per second moves the top, its height, and the sway in radians per second at scale 1.
    /// The card then bends like windBend moves a stem by the square of the height. Zero stands still.
    /// </summary>
    public Vector3 Sway { get; init; }
    /// <summary>
    /// How much lighter the strongest gust of <see cref="Scene.Wind"/> makes the card, and a lull darker, from 0 to 1. A wave
    /// then crosses a far wood where leaves turn their pale side. A vertex function does the same up close with windGust.
    /// </summary>
    public float Gleam { get; init; }
    /// <summary>
    /// Lets the card follow <see cref="Scene.Season"/> like seasonLeaf does with the mesh. Null keeps the summer. See
    /// docs/seasons.md.
    /// </summary>
    public ImpostorSeason? Season { get; init; }
    /// <summary>
    /// Share of the white highlight that the card keeps, from 0 to 1, like <c>Surface.specular</c> in a surface function.
    /// Lower it when the surface function of the near mesh does: normals that lean up for softer light reflect the sky
    /// towards every eye on the ground, and the card would look paler and greyer than the mesh.
    /// </summary>
    public float Specular { get; init; } = 1;
    /// <summary>
    /// Changes what a sample shows before it is kept, for meshes whose look comes from a surface function: the CPU cannot
    /// run it. Views bake in parallel, so it must not write shared state. Leave out per-instance tints: cards read them.
    /// </summary>
    public ImpostorShade? Shade { get; init; }
}

/// <summary>How the leaves of an impostor follow the season.</summary>
/// <param name="Autumn">Linear RGB that a turned leaf has relative to one in summer, as passed to seasonLeaf.</param>
/// <param name="Falls">Leaves fall in autumn. The images then also hold every view without them, for twice the memory.</param>
public sealed record ImpostorSeason(Vector3 Autumn, bool Falls = true);

/// <summary>One sample of a baked mesh. Position, normal, UV and vertex color are the interpolated inputs.</summary>
public struct ImpostorSample
{
    public Vector3 Position;
    public Vector2 UV;
    public Vector4 VertexColor;
    /// <summary>Normal of the lit side in the space of the mesh.</summary>
    public Vector3 Normal;
    /// <summary>Linear base color, at first from the factors, the vertex color and the base color map.</summary>
    public Vector3 BaseColor;
    /// <summary>Share of the ambient light that arrives, at first from the occlusion map.</summary>
    public float Occlusion;
    public float Metallic, Roughness;
    /// <summary>Share of the material's translucency, 1 at first and 0 for a surface that blocks light.</summary>
    public float Thinness;
    /// <summary>
    /// Part of a leaf, which <see cref="ImpostorOptions.Season"/> colors and takes away. At first true for a mesh with a
    /// translucent material.
    /// </summary>
    public bool Leaf;
    /// <summary>
    /// Share of the snow that weather lays here, 1 at first, like <c>Surface.snow</c> in a surface function. Lower it for
    /// leaves whose normals lean up for softer light. A bake where a sample has less than 1 keeps it in
    /// <see cref="Impostor.Material"/>, which then has twice the height.
    /// </summary>
    public float Snow;
    /// <summary>Clear to leave the sample out.</summary>
    public bool Covered;
}

public delegate void ImpostorShade(Mesh mesh, ref ImpostorSample sample);

/// <summary>
/// A mesh drawn from several directions into textures, for the farthest detail level of trees and other objects with
/// many small parts. <see cref="Mesh"/> is a card of a few triangles that turns towards the eye. It blends the nearest
/// views and takes light, shadows, weather, haze, wind and motion vectors like the mesh it stands for.
/// </summary>
public sealed partial class Impostor
{
    // Strips of the card, each as wide as the views need it.
    private const int Bands = 6;
    // Room around the box, so that filtering finds empty texels at the edge.
    private const float Margin = 1.04f;

    private Impostor(ImpostorOptions options, Vector3 center, float radius, float half)
    {
        (Options, Center, Radius, Half) = (options, center, radius, half);
        // Tall trees need fewer texels across, wide bushes fewer upwards.
        TileWidth = radius <= half * .6f ? options.Size / 2 : options.Size;
        TileHeight = half <= radius * .6f ? options.Size / 2 : options.Size;
    }

    public ImpostorOptions Options { get; }
    /// <summary>The card. Draw it with <see cref="RenderPass.Color"/> and use <see cref="Shadow"/> as its caster.</summary>
    public Mesh Mesh { get; private set; } = null!;
    /// <summary>
    /// The same card with four triangles in place of twelve. Use it in place of <see cref="Mesh"/>, or as one more detail level
    /// behind it, for woods where thousands of cards are only a few pixels high. It covers a little more empty space.
    /// </summary>
    public Mesh Distant => field ??= Coarse();
    /// <summary>A closed hull with the average outline of the views, as a cheap caster for far shadows.</summary>
    public Mesh Shadow { get; private set; } = null!;
    /// <summary>
    /// Size of a texel in world units at scale 1. As the error of a detail level it switches to the card where a texel
    /// becomes smaller than <see cref="Scene.LodPixelError"/> pixels.
    /// </summary>
    public float Error => MathF.Max(2 * Radius / TileWidth, 2 * Half / TileHeight);
    /// <summary>Linear color as sRGB with coverage in alpha.</summary>
    public Atlas Color { get; private set; } = null!;
    /// <summary>Normal across the view in RG, depth in B and the share of the translucency in A.</summary>
    public Atlas Surface { get; private set; } = null!;
    /// <summary>Occlusion, roughness and metallic in RGB, at half the size. With a season, alpha is the share of leaves. Below it can follow the share of the snow.</summary>
    public Atlas Material { get; private set; } = null!;
    public int TileWidth { get; }
    public int TileHeight { get; }

    internal Vector3 Center { get; }
    internal float Radius { get; }
    internal float Half { get; }
    internal TextureMap ColorMap { get; private set; } = null!;
    internal TextureMap SurfaceMap { get; private set; } = null!;
    internal TextureMap MaterialMap { get; private set; } = null!;
    // How many leaves lie behind each other on average, at least 1. Where one falls, the next one shows.
    internal float Layers { get; private set; } = 1;
    // Rows of the images. The views without leaves follow the others.
    private int Images => Options.Season is { Falls: true } ? 2 * Options.Rows : Options.Rows;
    // Coarser levels would mix neighboring views.
    internal int Levels => BitOperations.Log2((uint)Math.Min(TileWidth, TileHeight)) - 2;
    internal ImpostorUniforms Uniforms => new(new(Center, Radius), new(Half, Options.Columns, Options.Rows, Options.Elevation),
        // The last number holds the highlight that the card lacks, two where the materials bring a share of the snow, and four
        // for each of 255 steps of the gleam. It lacks a little less than all, because a whole one would be read as the next part.
        new(TileWidth, TileHeight, Levels, Options.Season is { Falls: true } ? 1 : 0), new(Options.Sway,
            4 * MathF.Round(255 * Options.Gleam) + (Material.Height == Color.Height ? 2 : 0) + MathF.Min(1 - Options.Specular, .999f)),
        Options.Season is { } season ? new(season.Autumn, Layers) : default);

    /// <summary>
    /// Draw meshes that stand on the origin with Y up, such as a trunk and its crown. The result depends only on the
    /// inputs. Emission and normal maps are left out.
    /// </summary>
    public static Impostor Bake(IReadOnlyList<Mesh> meshes, ImpostorOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(meshes);
        options ??= new();
        if (options.Columns is < 4 or > 64 || options.Rows is < 1 or > 16 || !(options.Elevation is >= 0 and <= 1.4f) ||
            options.Rows > 1 && options.Elevation == 0 || options.Size is < 16 or > 512 || !BitOperations.IsPow2(options.Size) ||
            options.Samples is < 1 or > 8 || options.Columns * options.Size > PreparedTexture.MaxSize)
            throw new ArgumentOutOfRangeException(nameof(options), "Expected 4 to 64 columns, 1 to 16 rows up to an elevation of 1.4, " +
                "a power of two from 16 to 512 texels and 1 to 8 samples, together at most 8192 texels wide.");
        var sway = options.Sway;
        if (!float.IsFinite(sway.X + sway.Y + sway.Z) || sway.X != 0 && !(sway.Y > 0 && sway.Z >= 0))
            throw new ArgumentOutOfRangeException(nameof(options), "Expected a finite sway with a positive height.");
        if (!(options.Gleam is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(options), "Expected a gleam from 0 to 1.");
        if (!(options.Specular is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(options), "Expected a share of the highlight from 0 to 1.");
        if (options.Season is { Autumn: var autumn } && !(float.IsFinite(autumn.X + autumn.Y + autumn.Z) && autumn.X >= 0 && autumn.Y >= 0 && autumn.Z >= 0))
            throw new ArgumentOutOfRangeException(nameof(options), "Expected a finite autumn color without negative parts.");
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var mesh in meshes)
        {
            if (mesh is not { Material: { Region: null }, Skin: null, Impostor: null } || mesh.Maps is { Translucent: true })
                throw new ArgumentException("Expected opaque or masked meshes with a PBR material and without a skin or packed maps.", nameof(meshes));
        }
        // Reading them again could expand a compressed copy each time.
        var geometry = meshes.Select(static m => (m.Vertices, m.Indices)).ToArray();
        foreach (var (vertices, indices) in geometry)
            foreach (uint index in indices)
                (min, max) = (Vector3.Min(min, vertices[index].Position), Vector3.Max(max, vertices[index].Position));
        var size = max - min;
        if (!(float.IsFinite(size.X + size.Y + size.Z) && size.X + size.Y + size.Z > 0))
            throw new ArgumentException("Expected finite triangles.", nameof(meshes));
        var center = (min + max) / 2;
        float radius = 0;
        foreach (var (vertices, indices) in geometry)
            foreach (uint index in indices)
            {
                var p = vertices[index].Position - center;
                radius = MathF.Max(radius, MathF.Sqrt(p.X * p.X + p.Z * p.Z));
            }
        float least = .01f * size.Length();
        var impostor = new Impostor(options, center, MathF.Max(radius, least) * Margin, MathF.Max(size.Y / 2, least) * Margin);
        var thin = Vector3.Zero;
        float reach = 0;
        foreach (var mesh in meshes)
        {
            thin = Vector3.Max(thin, mesh.Material!.Value.Translucency);
            reach = MathF.Max(reach, mesh.Material!.Value.TranslucencyDepth);
        }
        var images = meshes.Select(m => (Texels.Of(m.Maps?.BaseColor, true), Texels.Of(m.Maps?.Occlusion, false))).ToArray();

        int columns = options.Columns, rows = impostor.Images, tw = impostor.TileWidth, th = impostor.TileHeight, width = columns * tw, height = rows * th;
        if (height > PreparedTexture.MaxSize)
            throw new ArgumentOutOfRangeException(nameof(options), "Expected views of at most 8192 texels in height, twice that of the rows if leaves fall.");
        var texels = new Texel[width * height];
        var leaves = new long[columns * rows];
        Parallel.For(0, columns * rows, view => leaves[view] = impostor.Draw(meshes, geometry, images, thin, view % columns, view / columns, texels));
        if (options.Season is { Falls: true } && leaves.AsSpan(0, columns * options.Rows).ToArray().Sum() is > 0 and var shown)
            impostor.Layers = MathF.Max(1, (float)((double)leaves.AsSpan(columns * options.Rows).ToArray().Sum() / shown));
        if (!texels.Any(static t => t.Alpha > 0)) throw new ArgumentException("No view shows the meshes.", nameof(meshes));

        bool snow = texels.Any(static t => t.NoSnow > 0);
        var (color, surface, rough) = Encode(texels, columns, rows, tw, th, options.Season != null, snow);
        impostor.SetImages(Image(width, height, TextureRole.Color, color), Image(width, height, TextureRole.Data, surface),
            Image(width / 2, snow ? height : height / 2, TextureRole.Data, rough));
        impostor.Mesh = impostor.Card(texels, min, max, new PbrMaterial(Vector4.One, 1, 1) { Translucency = thin, TranslucencyDepth = reach });
        impostor.Shadow = impostor.Hull(texels, min.Y, max.Y);
        return impostor;
    }

    private static Atlas Image(int width, int height, TextureRole role, byte[] data) =>
        new(new PreparedTexture(width, height, role, 1, [new TextureChain(TextureFormat.Rgba8, width, height, data)]));

    private void SetImages(Atlas color, Atlas surface, Atlas material)
    {
        (Color, Surface, Material) = (color, surface, material);
        ColorMap = new(color, 0, 33071, 33071);
        SurfaceMap = new(surface, 0, 33071, 33071);
        MaterialMap = new(material, 0, 33071, 33071);
    }

    // The right, up and towards-the-eye axes of a view, then its half height and half depth. Matches impostor.glsl.
    private (Vector3 Right, Vector3 Up, Vector3 Toward, float Tall, float Deep) View(int column, int row)
    {
        var (sa, ca) = ((float, float))Math.SinCos(Math.Tau * column / Options.Columns);
        var (se, ce) = ((float, float))Math.SinCos(Options.Rows > 1 ? (double)Options.Elevation * row / (Options.Rows - 1) : 0);
        Vector3 right = new(ca, 0, -sa), toward = new(sa * ce, se, ca * ce);
        return (right, Vector3.Cross(toward, right), toward, Half * ce + Radius * se, Radius * ce + Half * se);
    }

    // Everything is weighted by coverage.
    private struct Texel
    {
        public Vector3 Color;
        // Normal, depth and thinness.
        public Vector4 Shape;
        // Occlusion, roughness, metallic and leaf.
        public Vector4 Material;
        public float Alpha;
        public float NoSnow;

        public static Texel operator +(in Texel a, in Texel b) => new()
        {
            Color = a.Color + b.Color, Shape = a.Shape + b.Shape, Material = a.Material + b.Material, Alpha = a.Alpha + b.Alpha, NoSnow = a.NoSnow + b.NoSnow
        };
        public static Texel operator *(in Texel a, float b) =>
            new() { Color = a.Color * b, Shape = a.Shape * b, Material = a.Material * b, Alpha = a.Alpha * b, NoSnow = a.NoSnow * b };
    }

    // Returns how many samples show a leaf or, in a view without leaves, how many leaves the samples left out.
    private long Draw(IReadOnlyList<Mesh> meshes, (Vertex[] Vertices, uint[] Indices)[] geometry, (Texels? Base, Texels? Occlusion)[] images, Vector3 thin,
        int column, int image, Texel[] texels)
    {
        bool bare = image >= Options.Rows;
        long leaves = 0;
        int row = image % Options.Rows;
        int s = Options.Samples, w = TileWidth * s, h = TileHeight * s;
        var (right, up, toward, tall, deep) = View(column, row);
        var depths = new float[w * h];
        depths.AsSpan().Fill(float.NegativeInfinity);
        var samples = new Texel[w * h];
        for (int m = 0; m < meshes.Count; m++)
        {
            var mesh = meshes[m];
            var material = mesh.Material!.Value;
            var maps = mesh.Maps;
            var (vertices, indices) = geometry[m];
            var (baseImage, occlusionImage) = images[m];
            var points = new Vector3[vertices.Length];
            for (int i = 0; i < points.Length; i++)
            {
                var p = vertices[i].Position - Center;
                points[i] = new((Vector3.Dot(p, right) / Radius * .5f + .5f) * w, (.5f - Vector3.Dot(p, up) / tall * .5f) * h, Vector3.Dot(p, toward));
            }
            // The card's material holds the largest translucency of the meshes.
            var own = material.Translucency;
            float thinness = thin == Vector3.Zero ? 0 : (own.X + own.Y + own.Z) / (thin.X + thin.Y + thin.Z);
            for (int t = 0; t + 2 < indices.Length; t += 3)
            {
                uint ia = indices[t], ib = indices[t + 1], ic = indices[t + 2];
                Vector3 a = points[ia], b = points[ib], c = points[ic];
                float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
                if (area == 0 || !float.IsFinite(area)) continue;
                // Counterclockwise triangles turn clockwise here, because the rows run down.
                bool back = area > 0;
                if (back && maps is { DoubleSided: false }) continue;
                int x0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.X, MathF.Min(b.X, c.X)))), x1 = Math.Min(w - 1, (int)MathF.Max(a.X, MathF.Max(b.X, c.X)));
                int y0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, c.Y)))), y1 = Math.Min(h - 1, (int)MathF.Max(a.Y, MathF.Max(b.Y, c.Y)));
                if (x0 > x1 || y0 > y1) continue;
                ref readonly var va = ref vertices[ia];
                ref readonly var vb = ref vertices[ib];
                ref readonly var vc = ref vertices[ic];
                Vector2 ta = Uv(maps?.BaseColor, ia), tb = Uv(maps?.BaseColor, ib), tc = Uv(maps?.BaseColor, ic);
                Vector2 oa = Uv(maps?.Occlusion, ia), ob = Uv(maps?.Occlusion, ib), oc = Uv(maps?.Occlusion, ic);
                int baseLevel = baseImage?.Level(ta, tb, tc, area) ?? 0, occlusionLevel = occlusionImage?.Level(oa, ob, oc, area) ?? 0;
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = x + .5f, py = y + .5f;
                        float wb = ((px - a.X) * (c.Y - a.Y) - (py - a.Y) * (c.X - a.X)) / area;
                        float wc = ((b.X - a.X) * (py - a.Y) - (b.Y - a.Y) * (px - a.X)) / area, wa = 1 - wb - wc;
                        if (wa < 0 || wb < 0 || wc < 0) continue;
                        int at = y * w + x;
                        float depth = wa * a.Z + wb * b.Z + wc * c.Z;
                        if (depth <= depths[at]) continue;
                        var tint = wa * va.Color + wb * vb.Color + wc * vc.Color;
                        var look = material.BaseColor * tint;
                        if (baseImage != null) look *= baseImage.Sample(wa * ta + wb * tb + wc * tc, baseLevel);
                        if (maps is { Alpha: AlphaMode.Mask } && look.W < maps.Cutoff) continue;
                        var normal = wa * va.Normal + wb * vb.Normal + wc * vc.Normal;
                        if (back && maps != null) normal = -normal;
                        var sample = new ImpostorSample
                        {
                            Position = wa * va.Position + wb * vb.Position + wc * vc.Position, UV = wa * va.UV + wb * vb.UV + wc * vc.UV,
                            VertexColor = tint, Normal = normal, BaseColor = look.AsVector3(), Covered = true,
                            Metallic = material.Metallic, Roughness = material.Roughness, Thinness = 1, Snow = 1, Leaf = own != Vector3.Zero,
                            Occlusion = occlusionImage == null ? 1 :
                                1 + material.OcclusionStrength * (occlusionImage.Sample(wa * oa + wb * ob + wc * oc, occlusionLevel).X - 1),
                        };
                        Options.Shade?.Invoke(mesh, ref sample);
                        if (!sample.Covered) continue;
                        if (bare && sample.Leaf)
                        {
                            leaves++;
                            continue;
                        }
                        depths[at] = depth;
                        normal = sample.Normal.LengthSquared() > 1e-12f ? Vector3.Normalize(sample.Normal) : toward;
                        samples[at] = new()
                        {
                            Color = Vector3.Clamp(sample.BaseColor, Vector3.Zero, Vector3.One), Alpha = 1,
                            Shape = new(Across(normal, right, up, toward), depth / deep, sample.Thinness * thinness),
                            Material = new(sample.Occlusion, sample.Roughness, sample.Metallic, sample.Leaf ? 1 : 0),
                            NoSnow = 1 - Math.Clamp(sample.Snow, 0, 1),
                        };
                    }
            }

            Vector2 Uv(TextureMap? map, uint vertex) =>
                map == null ? default : map.TexCoord == 1 && mesh.Uv1 != null ? mesh.Uv1[vertex] : vertices[vertex].UV;
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int at = y * w + x;
                if (samples[at].Alpha == 0) continue;
                if (!bare && samples[at].Material.W > 0) leaves++;
                ref var texel = ref texels[(image * TileHeight + y / s) * Options.Columns * TileWidth + column * TileWidth + x / s];
                texel += samples[at] * (1f / (s * s));
            }
        return leaves;
    }

    // The part of a normal across the view. One that points away turns to the edge, as a smooth normal may do.
    private static Vector2 Across(Vector3 normal, Vector3 right, Vector3 up, Vector3 toward)
    {
        var flat = new Vector2(Vector3.Dot(normal, right), Vector3.Dot(normal, up));
        if (Vector3.Dot(normal, toward) < 0 && flat != Vector2.Zero) flat = Vector2.Normalize(flat);
        return flat;
    }

    private static (byte[] Color, byte[] Surface, byte[] Material) Encode(Texel[] texels, int columns, int rows, int tileWidth, int tileHeight, bool seasons, bool snow)
    {
        int width = columns * tileWidth, height = rows * tileHeight, count = PreparedTexture.LevelCount(width, height);
        var levels = new Texel[count][];
        levels[0] = texels;
        for (int level = 1; level < count; level++)
        {
            int w = Math.Max(1, width >> level), h = Math.Max(1, height >> level), pw = Math.Max(1, width >> (level - 1)), ph = Math.Max(1, height >> (level - 1));
            var (from, to) = (levels[level - 1], levels[level] = new Texel[w * h]);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int xa = Math.Min(2 * x, pw - 1), xb = Math.Min(2 * x + 1, pw - 1), ya = Math.Min(2 * y, ph - 1) * pw, yb = Math.Min(2 * y + 1, ph - 1) * pw;
                    to[y * w + x] = (from[ya + xa] + from[ya + xb] + from[yb + xa] + from[yb + xb]) * .25f;
                }
        }
        // Averages cover less than half of most texels in an open crown, so far trees would lose their leaves. Scale the
        // coverage of every view until as many texels pass as in the first level.
        var scales = new float[count][];
        for (int level = 0; level < count; level++)
        {
            scales[level] = new float[columns * rows];
            scales[level].AsSpan().Fill(1);
            int tw = tileWidth >> level, th = tileHeight >> level;
            if (level == 0 || tw == 0 || th == 0) continue;
            var alphas = new float[tw * th];
            for (int view = 0; view < columns * rows; view++)
            {
                int passed = 0;
                for (int y = 0; y < tileHeight; y++)
                    for (int x = 0; x < tileWidth; x++)
                        if (texels[(view / columns * tileHeight + y) * width + view % columns * tileWidth + x].Alpha >= .5f) passed++;
                for (int y = 0; y < th; y++)
                    for (int x = 0; x < tw; x++)
                        alphas[y * tw + x] = levels[level][(view / columns * th + y) * columns * tw + view % columns * tw + x].Alpha;
                Array.Sort(alphas);
                int keep = Math.Clamp((int)Math.Round((double)passed / (tileWidth * tileHeight) * alphas.Length), 1, alphas.Length);
                scales[level][view] = Math.Clamp(.5f / Math.Max(alphas[^keep], .001f), .5f, 4);
            }
        }
        int bytes = 0;
        for (int level = 0; level < count; level++) bytes += 4 * Math.Max(1, width >> level) * Math.Max(1, height >> level);
        byte[] color = new byte[bytes], surface = new byte[bytes], rough = new byte[bytes - 4 * width * height], bare = snow ? new byte[rough.Length] : [];
        // From the coarsest level up, texels that show nothing take the average around them, so filtering at an edge
        // finds the color and the depth of the leaves.
        Texel[]? filled = null;
        int offset = bytes;
        for (int level = count - 1; level >= 0; level--)
        {
            int w = Math.Max(1, width >> level), h = Math.Max(1, height >> level), cw = Math.Max(1, w >> 1), ch = Math.Max(1, h >> 1);
            var full = new Texel[w * h];
            offset -= 4 * w * h;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int at = y * w + x, to = offset + 4 * at;
                    var texel = levels[level][at];
                    float alpha = texel.Alpha;
                    texel = alpha > .001f ? texel * (1 / alpha) : filled == null ? default : filled[Math.Min(y >> 1, ch - 1) * cw + Math.Min(x >> 1, cw - 1)];
                    full[at] = texel;
                    int view = Math.Min(y * rows / h, rows - 1) * columns + Math.Min(x * columns / w, columns - 1);
                    (color[to], color[to + 1], color[to + 2]) = (Srgb(texel.Color.X), Srgb(texel.Color.Y), Srgb(texel.Color.Z));
                    color[to + 3] = Byte(alpha * scales[level][view]);
                    (surface[to], surface[to + 1], surface[to + 2]) = (Signed(texel.Shape.X), Signed(texel.Shape.Y), Signed(texel.Shape.Z));
                    surface[to + 3] = Byte(texel.Shape.W);
                    if (level == 0) continue;
                    to -= 4 * width * height;
                    (rough[to], rough[to + 1], rough[to + 2], rough[to + 3]) =
                        (Byte(texel.Material.X), Byte(texel.Material.Y), Byte(texel.Material.Z), seasons ? Byte(texel.Material.W) : (byte)255);
                    if (snow) (bare[to], bare[to + 3]) = (Byte(1 - texel.NoSnow), 255);
                }
            filled = full;
        }
        return (color, surface, snow ? Stack(rough, bare, width / 2, height / 2) : rough);

        static byte Byte(float value) => (byte)Math.Clamp((int)MathF.Round(value * 255), 0, 255);
        static byte Signed(float value) => Byte(value * .5f + .5f);
        static byte Srgb(float value) => Byte(value <= .0031308f ? value * 12.92f : 1.055f * (float)Math.Pow(value, 1 / 2.4) - .055f);
    }

    // Two images with their levels, one above the other. The last level can hold only the upper one, and none is read there.
    private static byte[] Stack(byte[] upper, byte[] lower, int width, int height)
    {
        var both = new byte[PreparedTexture.ChainBytes(TextureFormat.Rgba8, width, 2 * height)];
        for (int level = 0, from = 0, to = 0; to < both.Length; level++)
        {
            int bytes = 4 * Math.Max(1, width >> level) * Math.Max(1, height >> level), left = both.Length - to;
            if (from + bytes > upper.Length) from = upper.Length - bytes;
            upper.AsSpan(from, Math.Min(bytes, left)).CopyTo(both.AsSpan(to));
            if (2 * height >> level > 1) lower.AsSpan(from, bytes).CopyTo(both.AsSpan(to + bytes));
            to += 4 * Math.Max(1, width >> level) * Math.Max(1, 2 * height >> level);
            from += bytes;
        }
        return both;
    }

    // The vertex program places the corners by their UVs. The positions only tell culling where the mesh is.
    private Mesh Card(Texel[] texels, Vector3 min, Vector3 max, PbrMaterial material)
    {
        // The most that any view covers in each strip. Views between them and the depth of the mesh need a little more.
        Span<float> widths = stackalloc float[Bands];
        int width = Options.Columns * TileWidth;
        for (int at = 0; at < texels.Length; at++)
        {
            if (texels[at].Alpha == 0) continue;
            ref float strip = ref widths[at / width % TileHeight * Bands / TileHeight];
            strip = MathF.Max(strip, MathF.Abs(2f * (at % width % TileWidth + .5f) / TileWidth - 1));
        }
        var vertices = new Vertex[2 * (Bands + 1)];
        for (int i = 0; i < vertices.Length; i++)
        {
            int row = i / 2;
            float half = MathF.Min(1, MathF.Max(widths[Math.Max(row - 1, 0)], widths[Math.Min(row, Bands - 1)]) + .08f);
            vertices[i] = new(new((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z),
                Vector3.UnitY, Vector4.One, new(.5f + ((i & 1) == 0 ? -.5f : .5f) * half, (float)row / Bands));
        }
        var indices = new uint[6 * Bands];
        for (uint i = 0; i < Bands; i++)
            new uint[] { 2 * i, 2 * i + 3, 2 * i + 1, 2 * i, 2 * i + 2, 2 * i + 3 }.CopyTo(indices, 6 * i);
        return new(vertices, indices) { Material = material, Impostor = this };
    }

    // Two strips that cover all that the strips of the full card cover.
    private Mesh Coarse()
    {
        const int Middle = Bands / 2;
        var fine = Mesh.Vertices;
        float Half(int row) => fine[2 * row + 1].UV.X - .5f;
        float top = Half(0), middle = Half(Middle), bottom = Half(Bands);
        for (int k = 1; k < Middle; k++)
        {
            float part = (float)k / Middle;
            middle = MathF.Max(middle, MathF.Max(top + (Half(k) - top) / part, bottom + (Half(Bands - k) - bottom) / part));
        }
        // Wider than the view the card would show the next one, so the ends take what is missing.
        middle = MathF.Min(middle, .5f);
        for (int k = 1; k < Middle; k++)
        {
            float part = (float)k / Middle;
            top = MathF.Max(top, (Half(k) - middle * part) / (1 - part));
            bottom = MathF.Max(bottom, (Half(Bands - k) - middle * part) / (1 - part));
        }
        ReadOnlySpan<float> halves = [top, middle, bottom];
        var vertices = new Vertex[6];
        for (int i = 0; i < vertices.Length; i++)
            vertices[i] = fine[i] with { UV = new(.5f + ((i & 1) == 0 ? -.5f : .5f) * 2 * MathF.Min(halves[i / 2], .5f), i / 2 * .5f) };
        return new(vertices, [0, 3, 1, 0, 2, 3, 2, 5, 3, 2, 4, 5]) { Material = Mesh.Material, Impostor = this };
    }

    // Rings as wide as the lowest row of views shows the mesh on average. A little narrower than the leaves, so that
    // the hull does not shade the card's lit side.
    private Mesh Hull(Texel[] texels, float bottom, float top)
    {
        const int sides = 6;
        const float shrink = .92f;
        var radii = new List<Vector2>();
        int width = Options.Columns * TileWidth, bands = 16;
        for (int band = 0; band < bands; band++)
        {
            float covered = 0;
            int first = band * TileHeight / bands, last = (band + 1) * TileHeight / bands;
            for (int y = first; y < last; y++)
                for (int x = 0; x < width; x++) covered += texels[y * width + x].Alpha;
            float half = covered / ((last - first) * Options.Columns) / TileWidth * Radius;
            float height = Center.Y + Half * (1 - 2 * (band + .5f) / bands);
            radii.Add(new(half * shrink, Math.Clamp(height, bottom, top)));
        }
        radii.RemoveAll(static r => r.X <= 0);
        if (radii.Count == 0) radii.Add(new(Radius * .1f, Center.Y));
        // Close the hull at the ends of the mesh, then drop rings on a nearly straight line.
        radii.Insert(0, new(0, top));
        radii.Add(new(radii[^1].X, bottom));
        for (int i = 1; i < radii.Count - 1;)
        {
            Vector2 a = radii[i - 1], b = radii[i], c = radii[i + 1];
            float part = a.Y == c.Y ? 0 : (a.Y - b.Y) / (a.Y - c.Y);
            if (MathF.Abs(a.X + (c.X - a.X) * part - b.X) < .06f * Radius) radii.RemoveAt(i);
            else i++;
        }
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        foreach (var ring in radii)
            for (int i = 0; i < sides; i++)
            {
                var (sin, cos) = ((float, float))Math.SinCos(Math.Tau * i / sides);
                vertices.Add(new(new(Center.X + ring.X * cos, ring.Y, Center.Z - ring.X * sin), new(cos, 0, -sin), Vector4.One, default));
            }
        for (int r = 0; r + 1 < radii.Count; r++)
            for (int i = 0; i < sides; i++)
            {
                uint a = (uint)(r * sides + i), b = (uint)(r * sides + (i + 1) % sides), c = a + sides, d = b + sides;
                if (radii[r].X > 0) indices.AddRange([a, c, b]);
                indices.AddRange([b, c, d]);
            }
        uint end = (uint)((radii.Count - 1) * sides);
        for (uint i = 1; i + 1 < sides; i++) indices.AddRange([end, end + i + 1, end + i]);
        return new([.. vertices], [.. indices]) { Material = new PbrMaterial(Vector4.One, 0, 1) };
    }

    // An image with its mip levels as linear RGBA.
    private sealed class Texels(TextureMap map, List<(int Width, int Height, Vector4[] Data)> levels)
    {
        public static Texels? Of(TextureMap? map, bool srgb)
        {
            if (map == null) return null;
            if (map.Image.Feed != null) throw new ArgumentException("A render texture has no pixels to bake.");
            var curve = new float[256];
            for (int i = 0; i < 256; i++)
            {
                double c = i / 255.0;
                curve[i] = (float)(!srgb ? c : c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4));
            }
            var levels = new List<(int, int, Vector4[])>();
            int w = map.Image.Width, h = map.Image.Height;
            var prepared = map.Image.Prepared?.Fallback;
            var data = Decode(prepared == null ? map.Image.Pixels : prepared.Level(0));
            levels.Add((w, h, data));
            for (int level = 1; w > 1 || h > 1; level++)
            {
                int pw = w, ph = h;
                (w, h) = (Math.Max(1, w >> 1), Math.Max(1, h >> 1));
                if (prepared != null) data = Decode(prepared.Level(level));
                else
                {
                    var next = new Vector4[w * h];
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            int xb = Math.Min(2 * x + 1, pw - 1), yb = Math.Min(2 * y + 1, ph - 1);
                            next[y * w + x] = (data[Math.Min(2 * y, ph - 1) * pw + Math.Min(2 * x, pw - 1)] + data[Math.Min(2 * y, ph - 1) * pw + xb]
                                + data[yb * pw + Math.Min(2 * x, pw - 1)] + data[yb * pw + xb]) / 4;
                        }
                    data = next;
                }
                levels.Add((w, h, data));
            }
            return new(map, levels);

            Vector4[] Decode(ReadOnlySpan<byte> bytes)
            {
                var pixels = new Vector4[bytes.Length / 4];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new(curve[bytes[4 * i]], curve[bytes[4 * i + 1]], curve[bytes[4 * i + 2]], bytes[4 * i + 3] / 255f);
                return pixels;
            }
        }

        /// <summary>The level with about one texel per sample over a triangle that covers half of area samples.</summary>
        public int Level(Vector2 a, Vector2 b, Vector2 c, float area)
        {
            var (width, height, _) = levels[0];
            Vector2 u = b - a, v = c - a;
            float texels = MathF.Abs(u.X * v.Y - u.Y * v.X) * width * height / MathF.Abs(area);
            return texels <= 1 ? 0 : Math.Min((int)(.5f * MathF.Log2(texels)), levels.Count - 1);
        }

        public Vector4 Sample(Vector2 uv, int level)
        {
            var (width, height, data) = levels[level];
            float x = uv.X * width - .5f, y = uv.Y * height - .5f;
            int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
            return Vector4.Lerp(Vector4.Lerp(At(x0, y0), At(x0 + 1, y0), x - x0), Vector4.Lerp(At(x0, y0 + 1), At(x0 + 1, y0 + 1), x - x0), y - y0);

            Vector4 At(int i, int j) => data[Wrap(j, height, map.WrapT) * width + Wrap(i, width, map.WrapS)];
            static int Wrap(int i, int n, int mode)
            {
                if (mode == 33071) return Math.Clamp(i, 0, n - 1);
                if (mode != 33648) return ((i % n) + n) % n;
                i = ((i % (2 * n)) + 2 * n) % (2 * n);
                return i < n ? i : 2 * n - 1 - i;
            }
        }
    }
}

/// <summary>The end of the draw blocks in impostor.vert, lit.frag and cover.frag.</summary>
internal readonly record struct ImpostorUniforms(Vector4 Center, Vector4 Shape, Vector4 Tile, Vector4 Sway, Vector4 Season);
