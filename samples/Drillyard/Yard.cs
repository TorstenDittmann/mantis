using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>A tiled training yard. Foot prints mark recent contacts, so a sliding foot leaves a smear.</summary>
internal sealed class Yard
{
    private static readonly Vector3 Sun = Vector3.Normalize(new Vector3(-.45f, .85f, .4f));
    private const float Half = 24;
    private readonly SkinPose _pose;
    private readonly Scene _scene = new() { ClearColor = new(.52f, .63f, .74f, 1) };
    private readonly Mesh _print = Quad(.06f, .06f);
    private readonly Instance[] _prints = new Instance[180];
    private readonly int _fixed;

    public Yard(SkinnedModel rig)
    {
        _pose = rig.CreatePose();
        _scene.Batches.Add(new(Ground(), [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        _fixed = _scene.Batches.Count;
    }

    public Scene Draw(Bone[] before, Bone[] now, float blend, Matrix4x4 placement, Vector3 position, float seconds, float aspect,
        ReadOnlySpan<Vector3> prints)
    {
        _scene.Batches.RemoveRange(_fixed, _scene.Batches.Count - _fixed);
        var focus = new Vector3(position.X, .95f + .5f * position.Y, position.Z);
        // A slow orbit shows the turns from the front, the side and behind.
        float azimuth = .6f + .11f * seconds + .35f * Sin(.23f * seconds);
        var eye = focus + new Vector3(4.4f * Sin(azimuth), 1.15f + .25f * Cos(.17f * seconds), 4.4f * Cos(azimuth));
        var camera = new CameraPose(eye, focus, .78f);
        _scene.ViewProjection = camera.ViewProjection(aspect, .05f, 80);
        _scene.Lighting = new(Lighting.DirectionalShadow(focus with { Y = .6f }, Sun, 4), new(eye, seconds), new(Sun, 1),
            default, default);
        _pose.Blend(before, now, blend);
        _pose.AddTo(_scene, placement, Vector4.One);
        for (int i = 0; i < prints.Length; i++)
            _prints[i] = new(Matrix4x4.CreateTranslation(prints[i] with { Y = .003f }), new(.12f, .09f, .07f, 1));
        if (prints.Length > 0) _scene.Batches.Add(new(_print, _prints[..prints.Length]) { Passes = RenderPass.Color });
        return _scene;
    }

    private static Mesh Quad(float x, float z) => new(
        [
            new(new(-x, 0, -z), Vector3.UnitY, Vector4.One, default), new(new(x, 0, -z), Vector3.UnitY, Vector4.One, default),
            new(new(x, 0, z), Vector3.UnitY, Vector4.One, default), new(new(-x, 0, z), Vector3.UnitY, Vector4.One, default)
        ], [0, 2, 1, 0, 3, 2]) { Material = new(Vector4.One, 0, .9f) };

    // One-metre tiles with a darker line every five metres, centred on the drill.
    private static Mesh Ground()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = -(int)Half; i < Half; i++)
        for (int j = -(int)Half; j < Half; j++)
        {
            bool dark = ((i + j) & 1) == 0;
            bool line = i % 5 == 0 || j % 5 == 0;
            var color = dark ? new Vector4(.47f, .45f, .41f, 1) : new Vector4(.55f, .53f, .48f, 1);
            if (line) color *= new Vector4(.82f, .84f, .88f, 1);
            uint k = (uint)vertices.Count;
            foreach (var (a, b) in new[] { (0, 0), (1, 0), (1, 1), (0, 1) })
                vertices.Add(new(new(i + a, 0, j + b), Vector3.UnitY, color, default));
            indices.AddRange([k, k + 2, k + 1, k, k + 3, k + 2]);
        }
        return new([.. vertices], [.. indices]) { Material = new(Vector4.One, 0, .85f) };
    }
}
