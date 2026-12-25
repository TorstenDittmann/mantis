using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A box to stand on, to bump into or to climb. Slope raises its far end (-Z): the rise for each unit of length.</summary>
internal readonly record struct Block(Vector3 Center, Vector3 Size, float Slope = 0)
{
    // Made without sine and cosine, so every machine gets the same bits.
    public Quaternion Turn => Slope == 0 ? Quaternion.Identity : Quaternion.Normalize(new(MathF.Sqrt(1 + Slope * Slope) - 1, 0, 0, Slope));
}

/// <summary>
/// A plain place to try things in: a floor with a grid of one meter, some boxes, a ramp, the sun and the sky.
/// Replace it with your own level. What you see and what you touch both come from <see cref="Blocks"/>.
/// </summary>
internal sealed class Ground
{
    public const float Half = 30;

    public static readonly Block[] Blocks =
    [
        // Steps, each a jump high, and a ramp up to a platform.
        new(new(-6, .5f, -4), new(3, 1, 3)), new(new(-6, 1, -7), new(3, 2, 3)), new(new(-6, 1.5f, -10), new(3, 3, 3)),
        new(new(6, .9f, -5), new(4, .2f, 6.3f), .333f), new(new(6, 1, -10), new(6, 2, 4)),
        // A wall, and pillars to walk around.
        new(new(0, 1.5f, -15), new(10, 3, .5f)), new(new(-4, 1.5f, 6), new(.8f, 3, .8f)), new(new(0, 1.5f, 6), new(.8f, 3, .8f)), new(new(4, 1.5f, 6), new(.8f, 3, .8f))
    ];

    /// <summary>Put the floor and the blocks into the physics.</summary>
    public static void AddTo(RigidWorld world)
    {
        world.Add(RigidMotion.Static, [RigidShape.Box(new(Half, .5f, Half))], new(0, -.5f, 0), friction: .8f);
        foreach (var block in Blocks) world.Add(RigidMotion.Static, [RigidShape.Box(block.Size / 2)], block.Center, block.Turn, friction: .8f);
    }

    // ---------------------------------------------------------------- the picture

    /// <summary>The hour of the day. Try 7 or 18.</summary>
    private const double Hour = 15;

    private readonly Scene _scene = new()
    {
        SunShadows = new SunShadows { Distance = 60 }, AmbientOcclusion = new AmbientOcclusion(.6f, 1), Temporal = new TemporalAntialiasing(), Bloom = new Bloom(1.2f, .2f)
    };
    private readonly DaySky.Frame _sky = new DaySky().At(Hour);
    private readonly Batch _floor = new(Grid(), [new(Matrix4x4.Identity, Vector4.One)]) { StaticTransforms = true };
    private readonly Batch _blocks = new(Box(new(1)), [.. Blocks.Select(b => new Instance(Matrix4x4.CreateScale(b.Size) * Matrix4x4.CreateFromQuaternion(b.Turn) * Matrix4x4.CreateTranslation(b.Center), new(.75f, .5f, .28f, 1)))]) { StaticTransforms = true };

    /// <summary>Shapes of plain material. An instance gives it its place and its color.</summary>
    public static Mesh Box(Vector3 size) => Solid.Box(size).With(Plain);
    public static Mesh Capsule(float radius, float height) => Solid.Capsule(radius, height).With(Plain);
    public static Mesh Cylinder(float radius, float height) => Solid.Cylinder(radius, height).With(Plain);
    private static readonly PbrMaterial Plain = new(Vector4.One, 0, .8f);

    /// <summary>The ground and the sky from a camera, and then what moves. Raise shot when the camera jumps.</summary>
    public Scene Draw(CameraPose camera, int shot, float aspect, float seconds, params ReadOnlySpan<Batch> moving)
    {
        _scene.ViewProjection = camera.ViewProjection(aspect, .05f, 300);
        _scene.CameraShot = shot;
        _scene.Lighting = new(Lighting.DirectionalShadow(default, _sky.LightDirection, Half), new(camera.Eye, seconds), new(Vector3.UnitY, 1), default, default);
        _scene.Batches.Clear();
        _sky.Apply(_scene, stops: -.6f);
        _scene.Batches.Add(_floor);
        _scene.Batches.Add(_blocks);
        foreach (var batch in moving) _scene.Batches.Add(batch);
        return _scene;
    }

    private static Mesh Grid()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (float x = -Half; x < Half; x++)
            for (float z = -Half; z < Half; z++)
            {
                var color = ((int)(x + z) & 1) == 0 ? new Vector4(.30f, .32f, .35f, 1) : new Vector4(.36f, .38f, .41f, 1);
                uint first = (uint)vertices.Count;
                foreach (var (dx, dz) in ((int, int)[])[(0, 0), (0, 1), (1, 1), (1, 0)]) vertices.Add(new(new(x + dx, 0, z + dz), Vector3.UnitY, color, default));
                indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
            }
        return new([.. vertices], [.. indices]) { Material = Plain };
    }
}
