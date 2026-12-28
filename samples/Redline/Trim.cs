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
        const int sections = 160, ring = 20;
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
        const int count = 28, rings = 35;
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
                vertices.Add(new(Cloth(a, t), normal, new(shade, shade, shade, 1), new(j * 8f / count, t * 8)));
                if (i * j != 0) indices.AddRange([k - count - 2, k - 1, k, k - count - 2, k, k - count - 1]);
            }
        return new([.. vertices], [.. indices]) { Material = new PbrMaterial(Vector4.One, 0, .81f, NormalScale: .31f), Maps = fabric, Uv1 = [.. vertices.Select(v => v.UV)] };
    }

    readonly Mesh wiper = Solid.Turned([new(.002f,-.26f),new(.004f,-.244f),new(.006f,-.069f),
        new(.006f,.069f),new(.004f,.244f),new(.002f,.26f)], 8).With(new(Carbon, .2f, .54f));
    readonly Mesh wipeArm = Solid.Turned([new(.008f,-.17f), new(.008f,-.141f), new(.004f,.162f),
        new(.004f,.17f)], 8).With(new(Coal, .34f, .42f));
    // Match the transparent glass pipeline already used by the windows.
    // Compiling a different lit shader on the first hard impact can hold a frame for seconds.
    readonly Mesh glassLine = FractureGlass();
    static Mesh FractureGlass()
    {
        var line = Solid.Cylinder(1, 1, 6).Mesh;
        return new(line.Vertices, line.Indices)
        {
            Material = new PbrMaterial(new(.44f, .56f, .68f, .52f), .14f, .18f),
            Maps = new SurfaceMaps(Alpha: AlphaMode.Blend),
            Uv1 = new Vector2[line.Vertices.Length]
        };
    }
    Matrix4x4[] fracture = [];
    DynamicInstances? cracks;
    (float Center, float Radius) lastFracture;

    void Windscreen(Scene scene, Matrix4x4 frame, float t)
    {
        float stroke = car.Stage == 2 ? .68f * (1 - Cos(t * StrokeRate)) : 0;
        var glass = CreateRotationX(.91f) * CreateTranslation(0, 1.002f, -.976f) * frame;
        for (int side = -1; side <= 1; side += 2)
        {
            var pivot = CreateRotationZ(.046f + stroke) * CreateTranslation(side * .31f - .285f, 0, 0) * glass;
            pieces.Add(boss, CreateScale(.014f, .037f, .014f) * CreateRotationX(PI / 2)
                * CreateTranslation(0, 0, -.015f) * pivot, Coal);
            pieces.Add(wiper, CreateRotationZ(-PI / 2) * CreateTranslation(.336f, 0, 0) * pivot, Vector4.One);
            pieces.Add(wipeArm, CreateRotationZ(-PI / 2) * CreateRotationY(-.04f) * CreateTranslation(.168f, 0, -.018f) * pivot, Vector4.One);
            pieces.Add(trim, CreateScale(.035f, .014f, .019f) * CreateTranslation(.336f, 0, -.008f) * pivot, Coal);
            for (int j = -1; j <= 1; j += 2)
                pieces.Add(trim, CreateScale(.13f, .005f, .007f) * CreateRotationY(-.07f * j)
                    * CreateTranslation(.336f + j * .064f, 0, -.008f) * pivot, Coal);
        }
        if (car.Stage == 2) RainOnGlass(scene, glass, t);
        if (car.Damage < 19) return;
        float cx = car.ContactPoint.X < 0 ? -.62f : .298f;
        float radius = Min(.26f, .064f + car.Damage * .002f);
        if (cracks == null || lastFracture != (cx, radius))
        {
            lastFracture = (cx, radius);
            fracture = CrackLines(cx, radius);
            cracks = new DynamicInstances(fracture.Length);
        }
        for (int i = 0; i < fracture.Length; i++)
            cracks[i] = new(fracture[i] * glass, Vector4.One);
        scene.Batches.Add(cracks.Bind(glassLine, RenderPass.Transparent));
    }

    static Matrix4x4[] CrackLines(float cx, float radius)
    {
        List<Matrix4x4> lines = [];
        for (int i = 0; i < 10; i++)
        {
            Vector2 prev = new(cx, .312f);
            for (int j = 0; j < 6; j++)
            {
                float a = i * 2.407f + .4f * Sin(31 * i + 5 * j);
                var d = new Vector2(Cos(a), Sin(a)) * (radius * (.09f + .074f * Abs(Sin(i * 3.2f))));
                var next = prev + d;
                if (Abs(next.X) > .732f) break;
                lines.Add(CreateScale(.00073f, d.Length(), .00073f) * CreateRotationZ(a - PI / 2)
                    * CreateTranslation(new Vector3(prev + d * .5f, .022f)));
                prev = next;
            }
        }
        return [.. lines];
    }
}
