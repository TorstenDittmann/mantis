using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed class Stage
{
    private static readonly Vector3 Key = Vector3.Normalize(new Vector3(-1, 1.4f, 1.1f));
    private readonly Matrix4x4 _shadow = Lighting.DirectionalShadow(new(0, 1.27f, 0), Key, 4);
    private readonly Scene _scene = new()
    {
        ClearColor = new(.003f, .009f, .026f, 1),
        HdrExposure = -.94f,
        Environment = new(Studio()),
        LocalLights =
        [
            LocalLight.Point(new(-2.2f, 2.65f, 1.32f), new(5.6f, 3.66f, 2.15f), 4.8f),
            LocalLight.Point(new(1.42f, 2.2f, -1.17f), new(5.7f, 10.8f, 17.3f), 4.4f),
            LocalLight.Point(new(0, 1.54f, 0), new(.95f, .37f, .09f), 1.35f)
        ]
    };
    private readonly ModelPose _pose;
    private readonly int _carrier, _fixed;
    private readonly Matrix4x4 _pivot;

    public Stage(ModelScene instrument)
    {
        _carrier = instrument.FindNode("Carrier");
        _pose = instrument.CreatePose();
        _pivot = _pose.GetLocal(_carrier);
        Instance[] atOrigin = [new(Identity, Vector4.One)];
        _scene.Batches.Add(new(Table(), atOrigin) { Passes = RenderPass.Color });
        _scene.Batches.Add(new(Horizon(), atOrigin) { Passes = RenderPass.Color });
        _scene.Batches.Add(new(Night(), atOrigin) { Passes = RenderPass.Color });
        _fixed = _scene.Batches.Count;
    }

    public Scene Draw(CameraTrack shot, float aspect)
    {
        _scene.Batches.RemoveRange(_fixed, _scene.Batches.Count - _fixed);
        // Keep the suspension eye in frame through the quarter turns.
        float aperture = .75f + .035f * Sin(shot.Phase) * Sin(shot.Phase);
        var camera = new CameraPose(shot.Eye, shot.Aim, Min(1.66f, Max(aperture, 2 * Atan(.31f / aspect))));
        _scene.ViewProjection = camera.ViewProjection(aspect, .04f, 38);
        _scene.Lighting = new(_shadow, new(shot.Eye, 0), new(Key, 1), default, default);
        _pose.SetLocal(_carrier, CreateRotationY(shot.Phase) * _pivot);
        _pose.AppendTo(_scene);
        return _scene;
    }

    // Rectangular studio lights are visible as long streaks in the polished metal.
    private static EnvironmentMap Studio()
    {
        const int w = 192, h = 96;
        var sky = new Vector3[w * h];
        for (int j = 0; j < h; j++)
        for (int i = 0; i < w; i++)
        {
            float a = ((i + .5f) / w - .5f) * Tau, b = (.5f - (j + .5f) / h) * PI;
            var rgb = b > -.14f ? new Vector3(.125f, .17f, .26f) : new Vector3(.042f, .051f, .086f);
            if (Abs(a - 2.35f) < .29f && Abs(b - .49f) < .7f) rgb = new(5.3f, 4.1f, 2.8f);
            if (Abs(a - .24f) < .135f && Abs(b - .22f) < .81f) rgb = new(4, 7, 10);
            if (Abs(a + 1.85f) < .8f && Abs(b - .58f) < .18f) rgb = new(6, 4.6f, 2.8f);
            if (b > 1.18f) rgb = new(2.1f, 2.7f, 3.3f);
            sky[j * w + i] = rgb;
        }
        return EnvironmentMap.Bake(w, h, sky, size: 24, samples: 48);
    }

    // The etched tabletop drops away to frame a view of the night sky.
    private static Mesh Table()
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        const int steps = 192;
        var gold = new Vector3(.286f, .156f, .053f);
        var navy = new Vector3(.01f, .021f, .041f);
        Band(.04f, navy * .09f);
        Band(.7f, navy * .18f);
        Band(.85f, navy);
        Band(.9f, navy);
        Band(.901f, gold);
        Band(.908f, gold);
        Band(.909f, navy);
        Band(.94f, navy);
        Band(.941f, gold);
        Band(.947f, gold);
        Band(.948f, navy);
        Band(1.18f, navy);
        Band(1.19f, gold);
        Band(1.199f, gold, -.013f);
        Band(1.2f, navy, -.025f);
        Band(1.2f, navy * .4f, -.09f);
        Band(1.198f, gold, -.10f);
        Band(1.198f, gold, -.107f);
        Band(1.191f, navy * .4f, -.116f);
        Band(1.09f, navy * .13f, -.194f);
        Band(1.08f, navy * .13f, -4f);
        return new(vertices.ToArray(), indices.ToArray())
        {
            Material = new(Vector4.One, 1, .83f)
        };

        void Band(float r, Vector3 color, float y = -.002f)
        {
            uint offset = (uint)vertices.Count;
            for (uint i = 0; i < steps; i++)
            {
                float angle = i * Tau / steps;
                var radial = new Vector3(Cos(angle), 0, Sin(angle));
                vertices.Add(new(r * radial + Vector3.UnitY * y, y < -.01f ? radial : Vector3.UnitY, new(color, 1), default));
                if (offset == 0) continue;
                uint a = offset + i, b = offset + (i + 1) % steps;
                indices.AddRange([a, a - steps, b, b, a - steps, b - steps]);
            }
        }
    }

    private static Mesh Horizon()
    {
        const int slices = 72, rows = 38;
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (int row = 0; row <= rows; row++)
        for (int i = 0; i <= slices; i++)
        {
            float angle = (i / (float)slices - .5f) * 5.2f;
            float y = row * .72f - 17;
            Vector3 normal = new(-Sin(angle), 0, Cos(angle));
            float dust = Exp(-.12f * Pow(y + 1 + 2.4f * Sin(angle * 3), 2));
            var color = new Vector3(.005f, .011f, .033f) +
                new Vector3(.013f, .071f, .145f) * dust * (.67f + .28f * Cos(3.5f * angle));
            uint k = (uint)vertices.Count;
            vertices.Add(new(-12 * normal + Vector3.UnitY * y, normal, new(color, 1), default));
            const uint stride = slices + 1;
            if (row > 0 && i > 0)
                indices.AddRange([k - stride - 1, k - stride, k, k - stride - 1, k, k - 1]);
        }
        return new(vertices.ToArray(), indices.ToArray())
        {
            Material = new(Vector4.One, 1, 1)
        };
    }

    private static Mesh Night()
    {
        var rng = new Random(1047);
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (int i = 0; i < 3300; i++)
        {
            float a = (rng.NextSingle() - .5f) * 4.25f;
            float y = rng.NextSingle() * 17 - 11;
            float r = .006f + .023f * Pow(rng.NextSingle(), 8);
            var normal = new Vector3(-Sin(a), 0, Cos(a));
            var center = -normal * (6 + 4 * rng.NextSingle()) + Vector3.UnitY * y;
            var dx = Vector3.Cross(Vector3.UnitY, normal) * r;
            var dy = Vector3.UnitY * r;
            uint k = (uint)vertices.Count;
            Vertex Point(Vector3 offset) => new(center + offset, normal, Vector4.One, default);
            vertices.AddRange([Point(-dx), Point(-dy), Point(dx), Point(dy)]);
            indices.AddRange([k, k + 1, k + 2, k, k + 2, k + 3]);
        }
        return new(vertices.ToArray(), indices.ToArray())
        {
            Material = new(new(.05f, .09f, .12f, 1), 1, 1, new(.158f, .229f, .302f))
        };
    }
}
