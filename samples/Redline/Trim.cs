using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;
namespace MantisProject;

public sealed partial class ProjectGame
{
    // A continuously swept grip, with a flattened base, palm swells,
    // scallops on the back, and a yellow leather centre marker.
    static Mesh SteeringRim(SurfaceMaps? leather)
    {
        const int sections = 192, ring = 32;
        List<Vertex> v = [];
        List<uint> f = [];
        Vector3 Point(float a, float b)
        {
            float x = Sin(a), y = Cos(a);
            float swell = Exp(-18 * (y - .32f) * (y - .32f));
            float grip = .0184f + .007f * swell + .003f * Pow(Abs(x), 8);
            float knuckle = .0023f * Cos(42 * a) * Max(0, -Sin(b)) * Pow(Abs(x), 4);
            float r = .164f + grip * Cos(b) - swell * .003f;
            return new(x * r, y * r + .012f * Pow(Max(0, -y), 12), Sin(b) * (grip + knuckle));
        }
        for (int i = 0; i <= sections; i++)
            for (int j = 0; j <= ring; j++)
            {
                float a = i * Tau / sections, b = j * Tau / ring;
                Vector3 da = Point(a + .001f, b) - Point(a - .001f, b);
                Vector3 db = Point(a, b + .001f) - Point(a, b - .001f);
                var normal = Vector3.Normalize(Vector3.Cross(db, da));
                uint n = (uint)v.Count;
                bool stripe = i <= 2 || i >= sections - 2;
                v.Add(new(Point(a, b), normal, stripe ? Amber : Abs(Sin(a)) > .77f ? new(.032f, .035f, .041f, 1) : Carbon, new(i * 2f / sections, j * .24f / ring)));
                if (i > 0 && j > 0) f.AddRange([n - ring - 2, n - ring - 1, n, n - ring - 2, n, n - 1]);
            }
        return new([.. v], [.. f])
        {
            Material = new PbrMaterial(Vector4.One, .045f, .69f, NormalScale: .22f),
            Maps = leather,
            Uv1 = [.. v.Select(a => a.UV)]
        };
    }

    static Mesh Sleeve(SurfaceMaps? fabric)
    {
        const int count = 52, rings = 48;
        List<Vertex> vertices = [];
        List<uint> indices = [];
        Vector3 Cloth(float a, float t)
        {
            // Soft gathers where the wrist strap compresses the race suit.
            float fold = Sin(43 * t + 2.3f * Sin(2 * a) + .57f * Cos(3 * a + 17 * t));
            float seam = Pow(Abs(Cos(a)), 48);
            float r = .812f + .24f * t + .072f * fold + .028f * seam + .048f * Sin(4 * a + 19 * t);
            return new(r * Cos(a), t - .5f, .92f * r * Sin(a));
        }
        for (int i = 0; i <= rings; i++)
            for (int j = 0; j <= count; j++)
            {
                float t = (float)i / rings, a = Tau * j / count;
                Vector3 normal = Vector3.Normalize(Vector3.Cross(Cloth(a, t + .001f) - Cloth(a, t - .001f), Cloth(a + .001f, t) - Cloth(a - .001f, t)));
                float shade = .87f + .116f * Sin(43 * t + 2.3f * Sin(2 * a)) + .19f * Pow(Abs(Cos(a)), 48);
                uint k = (uint)vertices.Count;
                vertices.Add(new(Cloth(a, t), normal, new(shade, shade, shade, 1), new(j * 2f / count, t * 2)));
                if (i * j != 0) indices.AddRange([k - count - 2, k - 1, k, k - count - 2, k, k - count - 1]);
            }
        return new([.. vertices], [.. indices]) { Material = new PbrMaterial(Vector4.One, 0, .81f, NormalScale: .31f), Maps = fabric, Uv1 = [.. vertices.Select(v => v.UV)] };
    }

    readonly Mesh wiper = Solid.RoundedBox(new(.52f, .013f, .017f), .005f, 6).With(new(Carbon, .2f, .54f));
    readonly Mesh wipeArm = Solid.RoundedBox(new(.34f, .011f, .022f), .004f, 6).With(new(Coal, .34f, .42f));
    readonly Mesh glassLine = Solid.Cylinder(1, 1, 6).With(new(new(.44f, .56f, .68f, .52f), .14f, .18f));

    void Windscreen(Scene scene, Matrix4x4 frame)
    {
        float t = Tick / 60f;
        float stroke = car.Stage == 2 ? .68f * (1 - Cos(t * 4.1f)) : 0;
        var glass = CreateRotationX(.91f) * CreateTranslation(0, 1.002f, -.976f) * frame;
        foreach (int side in new[] { -1, 1 })
        {
            var pivot = CreateRotationZ(.046f + stroke) * CreateTranslation(side * .31f - .285f, 0, 0) * glass;
            scene.Add(wiper, CreateTranslation(.336f, .023f, 0) * pivot, Vector4.One);
            scene.Add(wipeArm, CreateTranslation(.166f, .006f, .01f) * pivot, Vector4.One);
        }
        if (car.Stage == 2) RainOnGlass(scene, glass, t);
        if (car.Damage < 19) return;
        List<Instance> lines = [];
        float cx = car.ContactPoint.X < 0 ? -.62f : .298f;
        float radius = Min(.26f, .064f + car.Damage * .002f);
        for (int i = 0; i < 10; i++)
        {
            Vector2 prev = new(cx, .312f);
            for (int j = 0; j < 6; j++)
            {
                float a = i * 2.407f + .4f * Sin(31 * i + 5 * j);
                var d = new Vector2(Cos(a), Sin(a)) * (radius * (.09f + .074f * Abs(Sin(i * 3.2f))));
                var next = prev + d;
                if (Abs(next.X) > .732f) break;
                lines.Add(new(CreateScale(.00073f, d.Length(), .00073f) * CreateRotationZ(a - PI / 2) * CreateTranslation(new Vector3(prev + d * .5f, .022f)) * glass, Vector4.One));
                prev = next;
            }
        }
        scene.Batches.Add(new(glassLine, [.. lines]) { Passes = RenderPass.Transparent });
    }
}
