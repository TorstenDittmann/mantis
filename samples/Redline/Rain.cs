using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;
namespace MantisProject;

public sealed partial class ProjectGame
{
    readonly record struct Drop(float X, float Y, float Radius, float Fall, float Phase, float Wipe);
    Drop[]? drops;
    Mesh? bead;
    DynamicInstances? beadPool;
    static Drop[] WetGlass()
    {
        // Store the sweep phase at which the blade crosses each point. This
        // lets a replay seek directly to a wet frame without storing droplets.
        Random random = new(7481);
        var rain = new Drop[2450];
        for (int i = 0; i < rain.Length; i++)
        {
            float x = random.NextSingle() * 1.53f - .765f;
            float y = random.NextSingle() * .767f + .02f;
            float wipe = -1;
            for (int side = -1; side <= 1; side += 2)
            {
                float dx = x - (side * .31f - .285f);
                float r = Sqrt(dx * dx + y * y);
                float theta = Atan2(y, dx) - .046f;
                if (r > .079f && r < .596f && theta > 0 && theta < 1.36f)
                    wipe = Acos(1 - theta / .68f);
            }
            float scale = Pow(random.NextSingle(), 3);
            rain[i] = new(x, y, .0009f + .0031f * scale, scale, random.NextSingle(), wipe);
        }
        return rain;
    }

    static Mesh Bead()
    {
        const int n = 48;
        var bytes = new byte[n * n * 4];
        for (int i = 0; i < n * n; i++)
        {
            float x = (i % n + .5f) * 2 / n - 1, y = (i / n + .5f) * 2 / n - 1;
            float r = x * x + y * y;
            float spec = Exp(-29 * ((x + .29f) * (x + .29f) + (y + .39f) * (y + .39f)));
            float rim = Exp(-41 * (r - .72f) * (r - .72f));
            float value = Math.Clamp(76 + 83 * y + 137 * rim * Max(y, 0) + 245 * spec, 14, 255);
            bytes[i * 4] = (byte)(.88f * value);
            bytes[i * 4 + 1] = (byte)(.939f * value);
            bytes[i * 4 + 2] = (byte)value;
            bytes[i * 4 + 3] = (byte)(Math.Clamp(6 * (1 - r), 0, 1) * Min(255, 43 + 139 * rim + 212 * spec));
        }
        var map = new TextureMap(new Atlas(n, n, bytes));
        return new([Glass(-1, -1, 0, 1), Glass(1, -1, 1, 1), Glass(1, 1, 1, 0), Glass(-1, 1, 0, 0)], [0, 1, 2, 0, 2, 3])
        {
            Material = new PbrMaterial(Vector4.One, 0, .35f, Emissive: new(.28f, .32f, .36f)),
            Maps = new SurfaceMaps(map, Emissive: map, Alpha: AlphaMode.Blend, DoubleSided: true),
            Uv1 = new Vector2[4]
        };
    }

    void RainOnGlass(Scene scene, Matrix4x4 glass, float t)
    {
        drops ??= WetGlass();
        var beads = beadPool ??= new DynamicInstances(drops.Length);
        int count = 0;
        float phase = t * 4.1f % Tau;
        foreach (ref readonly var drop in drops.AsSpan())
        {
            float age = (t * .36f + drop.Phase) % 1;
            float y = drop.Y;
            float amount = 1;
            if (drop.Wipe >= 0)
            {
                float elapsed = Min((phase - drop.Wipe + Tau) % Tau, (phase + drop.Wipe) % Tau) / 4.1f;
                amount = Math.Clamp((elapsed - drop.Phase * 1.12f) * 9, 0, 1);
                if (amount <= 0) continue;
            }
            else
            {
                y -= .046f * drop.Fall * age * age;
                amount = Min(1, Min(age, 1 - age) * 13);
            }
            if (y < .025f) continue;
            float size = drop.Radius * (.8f + .2f * amount);
            beads[count++] = new(CreateScale(size, size * (1.09f + .62f * drop.Fall), 1) * CreateTranslation(drop.X, y, -.004f) * glass,
                new Vector4(1, 1, 1, amount * .82f));
        }
        // Keep the upload buffer across draws, including the wiped slots.
        // The hidden tail sits under the dash at zero alpha.
        var hidden = new Instance(CreateScale(.001f) * CreateTranslation(0, -.2f, 0) * glass, Vector4.Zero);
        for (int i = count; i < beads.Count; i++) beads[i] = hidden;
        scene.Batches.Add(beads.Bind(bead ??= Bead(), RenderPass.Transparent));
    }
}
