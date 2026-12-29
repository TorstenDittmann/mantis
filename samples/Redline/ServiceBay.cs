using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    // The preview is a live view of the complete car. Keep the light rig
    // and its reflected surroundings separate from the stage probes.
    readonly LiveReflection bayProbe = new(new(0, 1.12f, 0), new(4.2f, 2.7f, 5), .65f, 128) { Layers = 1 };
    static readonly Vector3 KeyLight = Vector3.Normalize(new(1.45f, 3.4f, -1.56f));
    static readonly LocalLight[] Softboxes =
    [
        LocalLight.Area(new(-2.6f, 3.1f, -.4f), new(2.9f, 3.7f, 4.8f), 8, new(1, -1, 0), 4.9f, .46f),
        LocalLight.Area(new(2.9f, 3.8f, .3f), new(3.2f, 3.3f, 4), 9, new(-1, -1, 0), 5.8f, .68f),
        LocalLight.Area(new(0, 2.65f, 3.9f), new(3.4f, 1.5f, 1.1f), 8, new(0, -.5f, -1), 3.8f, .37f),
        LocalLight.Area(new(0, 1.75f, -4), new(1.9f, 2.1f, 2.4f), 7, Vector3.UnitZ, 2.8f, .28f)
    ];
    Batch[]? bay;
    static Batch[] BuildBay()
    {
        List<Batch> room = [];
        var cube = Solid.Box(Vector3.One);
        static Vector4 Gray(float v) => new(v, v, v, 1);
        var steel = cube.With(new(Vector4.One, .53f, .38f));
        var flat = cube.With(new(Vector4.One, .18f, .74f));
        var ice = cube.With(new(Vector4.One, 0, .3f, new(4.8f, 5.4f, 6.1f)));
        var hot = cube.With(new(new(1, .035f, .003f, 1), 0, .42f, new(2.9f, .055f, .006f)));
        Dictionary<Mesh, List<Instance>> groups = [];
        void Part(Mesh mesh, Vector3 size, Vector3 p, Vector4 colour, float angle = 0, float tilt = 0)
        {
            if (!groups.TryGetValue(mesh, out var all)) groups.Add(mesh, all = []);
            all.Add(new(CreateScale(size) * CreateRotationZ(tilt) * CreateTranslation(p) * CreateRotationY(angle), colour));
        }
        // Low seams between the floor panels, painted pit box and alignment ticks.
        var enamel = cube.With(new(new(.023f, .029f, .039f, 1), .32f, .23f));
        Part(enamel, new(23, .12f, 23), new(0, -.073f, 0), Vector4.One);
        for (int i = -4; i <= 4; i++)
        for (int k = 0; k < 2; k++)
            Part(flat, new(.012f, .002f, 22), new(1.1f + i * 2.2f, -.012f, 0), Gray(.012f), k * PI / 2);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Part(steel, new(.042f, .002f, 6.25f), new(sign * 1.74f, -.011f, 0), Gray(.56f));
            Part(steel, new(.29f, .002f, 6.25f), new(sign * 1.99f, -.011f, 0), new(.56f, .022f, .004f, 1));
            for (int n = -14; n <= 14; n++)
                Part(steel, new(n % 5 == 0 ? .14f : .066f, .002f, .018f), new(sign * 1.56f, -.011f, n * .21f), Gray(.77f));
        }
        for (int j = 0; j < 4; j++)
        {
            float wall = j * PI / 2;
            Part(flat, new(20.1f, 9, .16f), new(0, 4.42f, -10), new(.011f, .018f, .031f, 1), wall);
            for (int i = -8; i <= 8; i++)
            {
                Part(steel, new(.085f, 8, .42f), new(i * 1.21f, 4, -9.86f), Gray(.06f), wall);
                Part(steel, new(1.17f, 2.22f, .15f), new(i * 1.21f, 1.12f, -9.74f), Gray(.014f), wall);
                Part(steel, new(.17f, .24f, 20), new(i * 1.21f, 7.1f, 0), Gray(.054f), wall);
            }
            Part(steel, new(19.4f, .22f, .2f), new(0, 2.44f, -9.62f), Gray(.08f), wall);
            Part(ice, new(18.5f, .048f, .1f), new(0, 2.44f, -9.48f), Vector4.One, wall);
            Part(hot, new(18.5f, .072f, .11f), new(0, .18f, -9.55f), Vector4.One, wall);
            for (int n = -2; n <= 2; n++)
            {
                float x = n * 3.9f;
                Part(steel, new(.7f, 7.5f, .9f), new(x, 3.7f, -8.77f), Gray(.024f), wall, -.32f);
                Part(n == 0 ? hot : ice, new(.074f, 6.2f, .07f), new(x - .54f, 3.3f, -8.3f), Vector4.One, wall, -.32f);
            }
            Part(steel, new(7.75f, .24f, .67f), new(0, 4.9f, -3.75f), Gray(.072f), wall);
            Part(ice, new(7.42f, .07f, .43f), new(0, 4.75f, -3.75f), Vector4.One, wall);
        }
        Part(flat, new(21, .12f, 21), new(0, 7.6f, 0), Gray(.068f));
        foreach (var (mesh, all) in groups)
            room.Add(new(mesh, all.ToArray()) { Passes = RenderPass.Color });
        return [.. room];
    }

    void BayLighting(Scene scene, Vector3 eye)
    {
        scene.Batches.AddRange(bay ??= BuildBay());
        scene.LocalLights = Softboxes;
        scene.Atmosphere = null;
        scene.Weather = null;
        scene.Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, KeyLight, 18), new(eye, Tick / 60f),
            new(KeyLight, .79f), default, new(.038f, .052f, .068f, .005f));
        scene.SunLight = new(1.56f, 1.56f, 1.46f);
        scene.Environment = scene.Environment is { } sky ? sky with { Intensity = .34f } : null;
        scene.Grading = NormalGrade;
        if (_detail != Detail.Low) scene.LiveReflections.Add(bayProbe);
    }

    void PreviewCamera(float aspect, float blend, out Vector3 eye, out Vector3 target, out float fov)
    {
        float elapsed = Max(0, Tick - previewChanged + blend);
        float ease = Exp(-elapsed * .13f);
        float sweep = Sin((Tick + blend) * .004f);
        float azimuth = inGarage ? inspection switch { 1 => -1.55f, 2 => -.74f, 3 => .74f, _ => -2.27f } : -.80f;
        azimuth += .088f * sweep - .045f * ease;
        Vector3 towards = new(Sin(azimuth), 0, Cos(azimuth));
        Vector3 across = new(towards.Z, 0, -towards.X);
        float zoom = Max(1, (16f / 9) / aspect);
        float pan = Min(1.08f, aspect * zoom / (16f / 9));
        target = -across * (1.34f * pan) + Vector3.UnitY * (inGarage ? .35f : .255f);
        eye = target + towards * (8.27f + .72f * ease) + Vector3.UnitY * (1.06f + .09f * sweep);
        fov = 2 * Atan((car.Model == 4 ? .314f : .292f) * zoom);
    }
}
