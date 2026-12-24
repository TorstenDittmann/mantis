using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Draws the sea and the sky of Art/storm.glsl around the camera.</summary>
internal sealed class Ocean
{
    private const int Cells = 48, Levels = 9;
    private const float Smallest = 24, Reach = 62;
    private readonly MaterialGlobals _globals;
    private readonly Mesh _whole, _quarter, _sky;
    private readonly List<Instance> _wholes = [], _quarters = [];
    /// <summary>What the ship does to the sea around it, as Swash.cs writes it.</summary>
    private readonly Atlas _swash = new(Swash.Wide, Swash.Deep, new byte[Swash.Wide * Swash.Deep * 4]);
    private static VolumeTexture? _billows;
    /// <summary>Noise for clouds and waterspouts.</summary>
    public static VolumeTexture Billows => _billows ??= Volume("clouds.png", 64, 64);

    private static VolumeTexture? _chop;
    /// <summary>Slopes of small waves over time, for the sea and for the water in the hold.</summary>
    public static VolumeTexture Chop => _chop ??= Volume("ripples.png", 128, 64);

    private static TextureMap? _foam;
    /// <summary>Lace, bubbles and streaks of foam, on the sea and on wet glass.</summary>
    public static TextureMap Foam => _foam ??= new(Picture("foam.png"), Anisotropy: 8);

    public Ocean(Assets assets)
    {
        _globals = assets.CreateGlobals();
        var sea = assets.Surface("sea").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Opaque, Fog = false, Cull = MaterialCull.None })
            .With("chop", Chop).With("foam", Foam).With("swash", new TextureMap(_swash, WrapS: 33071, WrapT: 33071, MinFilter: 9728, MagFilter: 9728));
        (_whole, _quarter) = (Grid(Cells, sea), Grid(Cells / 2, sea));
        var sky = assets.Surface("sky").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Fog = false }).With("billows", Billows);
        _sky = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = sky, Surface = Surface.Sky };
    }

    public MaterialGlobals Globals => _globals;

    private static Atlas Picture(string name)
    {
        using var stream = Models.Open(name, "water");
        return Assets.ReadPng(stream);
    }

    /// <summary>The layers of a volume lie side by side in one picture, eight to a row.</summary>
    private static VolumeTexture Volume(string name, int size, int depth)
    {
        var picture = Picture(name);
        var pixels = new byte[size * size * depth * 4];
        for (int z = 0; z < depth; z++)
            for (int y = 0; y < size; y++)
                Array.Copy(picture.Pixels, ((z / 8 * size + y) * picture.Width + z % 8 * size) * 4, pixels, (z * size + y) * size * 4, size * 4);
        return new(size, size, depth, pixels);
    }

    /// <summary>A square of one meter from the origin along X and Z, cut into cells.</summary>
    public static Mesh Grid(int cells, ShaderMaterial material)
    {
        int across = cells + 1;
        var vertices = new Vertex[across * across];
        for (int z = 0; z < across; z++)
            for (int x = 0; x < across; x++) vertices[z * across + x] = new(new((float)x / cells, 0, (float)z / cells), Vector3.UnitY, Vector4.One, default);
        var indices = new List<uint>();
        for (int z = 0; z < cells; z++)
            for (int x = 0; x < cells; x++)
            {
                int a = z * across + x, b = a + 1, c = a + across, d = c + 1;
                // Turn every other diagonal, so ridges do not lean to one side.
                int[] two = ((x + z) & 1) == 0 ? [a, c, b, b, c, d] : [a, c, d, a, d, b];
                foreach (int i in two) indices.Add((uint)i);
            }
        return new(vertices, [.. indices]) { Shading = material };
    }

    /// <summary>The water that a wave leaves on deck around the captain: in the walk beside the rail, or over the open hatches. Art/swell.glsl gives it its height.</summary>
    public void OnDeck(Scene scene, float along, float side, bool open, in Matrix4x4 ship) => scene.Batches.Add(new(_whole,
        [new((open ? Matrix4x4.CreateScale(34, 1, 27) * Matrix4x4.CreateTranslation(along - 17, Plan.Hatch, -13.5f)
            : Matrix4x4.CreateScale(56, 1, 5.2f) * Matrix4x4.CreateTranslation(along - 28, Plan.Deck, side > 0 ? 10.9f : -16.1f)) * ship, new(-1, 0, 0, 0))]) { Passes = RenderPass.Color });

    public void Append(Scene scene, Vector3 eye, in SeaState sea, Swash swash, float blend)
    {
        swash.Draw(_swash, blend);
        _globals["sea"] = Sea.Settings(sea);
        (_globals["rogue"], _globals["roguewhere"]) = (sea.First.Shape, sea.First.Where);
        (_globals["rogue2"], _globals["rogue2where"]) = (sea.Second.Shape, sea.Second.Where);
        scene.Globals = _globals;
        scene.Batches.Add(new(_sky, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        _wholes.Clear();
        _quarters.Clear();
        float largest = Smallest * (1 << (Levels - 1));
        int x = (int)MathF.Floor(eye.X / largest), z = (int)MathF.Floor(eye.Z / largest);
        var planes = new Planes(scene.ViewProjection);
        for (int i = -1; i <= 1; i++)
            for (int k = -1; k <= 1; k++) Split(new((x + i) * largest, (z + k) * largest), Levels - 1, new(eye.X, eye.Z), planes);
        Vector4 field = new(swash.Corner, 1 / Swash.Cell, 1);
        if (_wholes.Count > 0) scene.Batches.Add(new(_whole, [.. _wholes]) { Data = Same(_wholes.Count), Passes = RenderPass.Color });
        if (_quarters.Count > 0) scene.Batches.Add(new(_quarter, [.. _quarters]) { Data = Same(_quarters.Count), Passes = RenderPass.Color });

        Vector4[] Same(int count)
        {
            var all = new Vector4[count];
            Array.Fill(all, field);
            return all;
        }
    }

    private static float Range(int level) => Reach * (1 << level);
    private static bool Touches(Vector2 corner, float size, Vector2 eye, float reach) =>
        Vector2.DistanceSquared(Vector2.Clamp(eye, corner, corner + new Vector2(size)), eye) < reach * reach;

    /// <summary>Near tiles are small. A tile that only partly needs its half size draws the other quarters itself.</summary>
    private void Split(Vector2 corner, int level, Vector2 eye, in Planes planes)
    {
        float size = Smallest * (1 << level);
        if (!planes.See(corner, size)) return;
        if (level == 0 || !Touches(corner, size, eye, Range(level - 1)))
        {
            Tile(_wholes, corner, size, Cells, level);
            return;
        }
        for (int i = 0; i < 4; i++)
        {
            var child = corner + new Vector2(i & 1, i >> 1) * (size / 2);
            if (Touches(child, size / 2, eye, Range(level - 1))) Split(child, level - 1, eye, planes);
            else if (planes.See(child, size / 2)) Tile(_quarters, child, size / 2, Cells / 2, level);
        }
    }

    private static void Tile(List<Instance> into, Vector2 corner, float size, int cells, int level) =>
        into.Add(new(Matrix4x4.CreateScale(size, 1, size) * Matrix4x4.CreateTranslation(corner.X, 0, corner.Y),
            new(cells, Range(level) * .72f, Range(level) * .97f, Smallest * (1 << level) / Cells)));

    /// <summary>The sides of the view. Tiles count as boxes as high as the highest wave.</summary>
    private readonly struct Planes
    {
        private readonly Vector4 _left, _right, _bottom, _top;

        public Planes(in Matrix4x4 m)
        {
            Vector4 x = new(m.M11, m.M21, m.M31, m.M41), y = new(m.M12, m.M22, m.M32, m.M42), w = new(m.M14, m.M24, m.M34, m.M44);
            (_left, _right, _bottom, _top) = (w + x, w - x, w + y, w - y);
        }

        public bool See(Vector2 corner, float size)
        {
            const float High = 45, Wide = 25;
            Vector3 low = new(corner.X - Wide, -High, corner.Y - Wide), high = new(corner.X + size + Wide, High, corner.Y + size + Wide);
            return Ahead(_left, low, high) && Ahead(_right, low, high) && Ahead(_bottom, low, high) && Ahead(_top, low, high);
        }

        private static bool Ahead(Vector4 plane, Vector3 low, Vector3 high) =>
            plane.X * (plane.X > 0 ? high.X : low.X) + plane.Y * (plane.Y > 0 ? high.Y : low.Y) + plane.Z * (plane.Z > 0 ? high.Z : low.Z) + plane.W > 0;
    }
}
