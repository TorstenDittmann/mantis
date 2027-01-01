using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Reef
{
    private readonly SkinPose _ray;
    private readonly int _disc;
    private readonly Mesh _crest;
    private readonly Shoal[] _fish;
    private readonly Random _rng = new(1007);
    private readonly Atlas _atlas = SurfacePatterns();
    private readonly Mesh _sky = Dome();
    private readonly Mesh _floor = Floor();
    private readonly Scene _scene = new();
    private readonly DynamicInstances _skyAt = new(1), _mantaAt = new(1), _crestAt = new(1);
    private readonly Instance[] _seabed = [new(Identity, Vector4.One)];
    private static readonly Vector3 Sun = Vector3.Normalize(new(-.88f, 1, -.26f));

    private float Range(float low, float high) => float.Lerp(low, high, _rng.NextSingle());
    private static Vector4 Color(int rgb, float alpha = 1) =>
        new((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);

    public Scene Draw(Shot shot, float aspect)
    {
        float angle = shot.Angle;
        var model = CreateFromYawPitchRoll(shot.Yaw, shot.Pitch, shot.Roll) * CreateTranslation(shot.Center);
        // Give the ray room to swim into the frame. The camera follows the long swell,
        // leaving the smaller rise and fall of each stroke visible against the reef.
        var lead = .55f * new Vector3(Sin(shot.Yaw), 0, Cos(shot.Yaw));
        var target = shot.Center + lead + Vector3.UnitY * (.1f - .135f * Cos(shot.Phase * PI / 2 + .8f));
        // Open up on the side passes so both wingtips clear the frame.
        float side = Sin(angle);
        float fov = Max(.745f + .118f * side * side, 2 * Atan(.68f / aspect));
        var camera = new CameraPose(shot.Eye, target, fov, .032f * Sin(angle * 2 + .4f));
        var scene = _scene;
        scene.Batches.Clear();
        scene.Texture = _atlas;
        scene.ViewProjection = camera.ViewProjection(aspect, .06f, 155);
        _skyAt[0] = new(CreateTranslation(shot.Eye), Vector4.One);
        scene.Batches.Add(_skyAt.Bind(_sky));
        scene.Add(_floor, _seabed);
        foreach (var colony in _garden.Values) colony.Draw(scene, shot.Eye);
        _ray.Blend("glide", shot.Phase, "stroke", shot.Phase, shot.Blend);
        // Blend already marked the CPU pose changed for this submission.
        Sunlight(_ray.Mesh, model, shot);
        _mantaAt[0] = new(model, Vector4.One);
        scene.Batches.Add(_mantaAt.Bind(_ray.Mesh));
        // The eyes, jaw and dorsal fin share the disc's rigid transform.
        _crestAt[0] = new(_ray.BoneWorld(_disc) * model, new(.95f, 1.04f, 1.1f, 1));
        scene.Batches.Add(_crestAt.Bind(_crest));
        Shoals(scene, shot);
        Water(scene, shot, camera, aspect);
        return scene;
    }

    // A refracted highlight moves over the deformed surface in world space.
    private static void Sunlight(Mesh mesh, Matrix4x4 model, Shot shot)
    {
        foreach (ref var v in mesh.Vertices.AsSpan())
        {
            var p = Vector3.Transform(v.Position, model);
            var n = Vector3.TransformNormal(v.Normal, model);
            var eye = Vector3.Normalize(shot.Eye - p);
            float rim = 1 - Abs(Vector3.Dot(n, eye));
            rim *= rim;
            float incidence = Vector3.Dot(n, Sun);
            float light = Max(0, incidence);
            float caustic = light > 0 ? Ripple(p.X + p.Y * .61f, p.Z + p.Y * .43f, shot.Angle) : 0;
            // Blue diffuse light under the wings, with a narrow grazing
            // highlight. Preserve the shoulder markings in full sun.
            var fill = Vector4.Lerp(new(.27f, .48f, .67f, 1), new(1, 1.05f, 1.09f, 1), .5f + .5f * incidence);
            // Diffuse bounce off the sand softens the shadow on the belly.
            float bounce = Max(0, -n.Y) * (.65f + .35f * Cos(p.Z * 2.2f + p.X - shot.Angle * 3));
            fill += new Vector4(.075f, .14f, .13f, 0) * bounce;
            var color = v.Color * fill +
                new Vector4(.34f, .83f, 1, 0) * (rim * rim * .48f + caustic * light * .31f);
            v = v with { Color = color with { W = 1 }, Normal = Vector3.Zero };
        }
    }

    private static float Ripple(float x, float z, float time)
    {
        float u = x * 2.3f + .64f * Sin(z * 3.14f + time * 2);
        float v = z * 2.6f + .73f * Sin(x * 2.61f - time * 3);
        float a = Sin(u + time * 3) + Sin(v + time * 5) + .73f * Cos(u - v + time * 2);
        return 1 / (1 + 34 * a * a);
    }

    private static Mesh Grid(int width, int height, Func<float, float, Vector3> xyz, Func<Vector3, Vector4> tint, Func<float,float,Vector2>? uv = null)
    {
        var vertices = new Vertex[(width + 1) * (height + 1)];
        var indices = new uint[width * height * 6];
        int index = 0;
        for (int i = 0; i <= height; i++)
            for (int j = 0; j <= width; j++)
            {
                Vector3 p = xyz(j / (float)width, i / (float)height);
                uint n = (uint)(i * (width + 1) + j);
                vertices[n] = new(p, default, tint(p), uv?.Invoke(j / (float)width, i / (float)height) ?? default);
                if (i == 0 || j == 0) continue;
                uint a = n - (uint)width - 2;
                indices[index++] = a;
                indices[index++] = a + 1;
                indices[index++] = n;
                indices[index++] = a;
                indices[index++] = n;
                indices[index++] = n - 1;
            }
        // Static parametric surfaces collapse at roots and caps.
        // The animated manta uses a separate skinned mesh.
        return Geometry.RemoveDegenerateTriangles(new(vertices, indices));
    }

    private static Mesh Dome() => Grid(110, 64, (u, v) =>
    {
        float y = (v - .5f) * PI;
        return 115 * new Vector3(Cos(y) * Cos(u * Tau), Sin(y), Cos(y) * Sin(u * Tau));
    }, p =>
    {
        Vector3 d = p / 115;
        float t = Math.Clamp((d.Y + .36f) * .938f, 0, 1);
        float sun = Max(0, Vector3.Dot(d, Sun));
        float ripple = Ripple(p.X * .018f, p.Z * .007f, 0);
        return Vector4.Lerp(Color(0x012350), Color(0x17d5d4), t)
            + new Vector4(.81f, 1, .87f, 0) * (Pow(sun, 9) * .81f + t * t * ripple * .085f);
    });

    private static float Bed(float x, float z) =>
        -.55f + .34f * Sin(x * .41f) + .31f * Cos(z * .58f + x * .16f) + .052f * Sin(x * 2.5f + z * 1.71f);

    private static Mesh Floor() => Grid(188, 188, (u, v) =>
    {
        float x = (u - .5f) * 54, z = (v - .5f) * 54;
        return new(x, Bed(x, z), z);
    }, p =>
    {
        float beam = .91f + .31f * Sin(.58f * p.X - .39f * p.Z) + .17f * Sin(p.Z * .81f);
        float edge = Math.Clamp((25 - p.Length()) / 11, 0, 1);
        float lighting = (.47f + .25f * Ripple(p.X, p.Z, 0)) * beam;
        return Vector4.Lerp(Color(0x041536), Color(0x0b4169) + new Vector4(.36f, .81f, .75f, 0) * lighting, edge);
    }, (u,v) =>
    {
        // Mirror every other tile to avoid an atlas seam.
        static float Tile(float t) => Abs(t*6 % 2 - 1);
        return new(.003f + .494f * Tile(u), .006f + .988f * Tile(v));
    });
}
