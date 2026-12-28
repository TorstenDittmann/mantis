using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;
namespace MantisProject;

public sealed partial class ProjectGame
{
    // Wiper dimensions are in the same glass-local metres as Windscreen.
    const float Tip = .596f, StrokeRate = 4.1f;
    readonly record struct Drop(float X, float Y, float Radius, float Phase, float Fall, float Crossing, bool Pool, bool Side);
    Drop[]? drops;
    Mesh? bead, rivulet;
    DynamicInstances? beadPool, runPool;
    const int EdgeDrops = 146, SideDrops = 155, Runs = 128;

    static Drop[] WetGlass()
    {
        Random random = new(7481);
        var rain = new Drop[2180];
        for (int i = 0; i < rain.Length; i++)
        {
            float x = random.NextSingle() * 1.38f - .69f;
            float y = random.NextSingle() * .702f + .027f;
            float crossing = -1;
            bool pool = i < EdgeDrops;
            bool sideGlass = i >= EdgeDrops && i < EdgeDrops + SideDrops;
            float scale = random.NextSingle();
            scale *= scale;
            float fall = random.NextSingle();
            if (pool)
            {
                // Water pushed out by the blade forms an interrupted arc,
                // heavy at the turning point. Keep it just past the blade tip.
                float theta = .16f + 1.2f * Sqrt(random.NextSingle());
                float r = Tip + .003f + .022f * fall * fall;
                x = (i % 2 == 0 ? -.595f : .025f) + r * Cos(theta + .046f);
                y = r * Sin(theta + .046f);
                crossing = Acos(1 - theta / .68f);
            }
            else if (sideGlass)
            {
                y *= .61f;
                x = (x + .69f) * (.447f - .62f * y);
            }
            else
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float dx = x - (side * .31f - .285f);
                    float r = Sqrt(dx * dx + y * y);
                    float theta = Atan2(y, dx) - .046f;
                    if (r > .076f && r < Tip && theta > 0 && theta < 1.36f)
                        crossing = Acos(1 - theta / .68f);
                }
            }
            float radius = pool ? .0014f + .0034f * scale : .0013f + .0048f * scale;
            rain[i] = new(x, y, radius, random.NextSingle(), fall, crossing, pool, sideGlass);
        }
        return rain;
    }

    static Mesh WaterLens(bool running)
    {
        // One small cap and one cap with a tapered wake. The normal map
        // catches real scene lighting. The dark lip and inverted sky glint
        // approximate refraction without copying the opaque world every frame.
        const int w = 48;
        int h = running ? 240 : w;
        var rgba = new byte[w * h * 4];
        var normals = new byte[rgba.Length];
        for (int i = 0; i < w * h; i++)
        {
            float x = (i % w + .5f) * 2 / w - 1;
            float y = (i / w + .5f - h) * 2 / w + 1;
            float tail = running ? Max(0, -y - .36f) : 0;
            float trail = Min(1, tail * 2);
            x += tail * .022f * Sin(2.4f * tail);
            x /= (1 - .72f * trail) * (1 + .107f * y + .03f * Sin(6 * y) + tail * .107f);
            y = Max(y, running ? -.81f : -1);
            float r = x * x + y * y;
            float edge = Math.Clamp((1 - r) * 8, 0, 1);
            float lip = Exp(-41 * (r - .72f) * (r - .72f));
            float glint = Exp(-31 * ((x + .27f) * (x + .27f) + (y + .53f) * (y + .53f)));
            float sky = Math.Clamp((y - .08f) * 2.6f, 0, 1) * (1 - .47f * r);
            float value = Min(255, 10 + 126 * sky + 62 * lip * Max(0, y) + 261 * glint + 40 * lip * trail);
            float opacity = Min(1, .19f + .64f * lip + .92f * glint + .11f * sky);
            int p = 4 * i;
            rgba[p] = (byte)(.91f * value);
            rgba[p + 1] = (byte)(.96f * value);
            rgba[p + 2] = (byte)value;
            rgba[p + 3] = (byte)(255 * edge * opacity * (1 - .109f * tail));
            var normal = Vector3.Normalize(new Vector3(x, y, Sqrt(Max(.05f, 1 - r))));
            normals[p] = (byte)(128 + 127 * normal.X);
            normals[p + 1] = (byte)(128 + 127 * normal.Y);
            normals[p + 2] = (byte)(128 + 127 * normal.Z);
            normals[p + 3] = 255;
        }
        var map = new TextureMap(new Atlas(w, h, rgba), WrapS: 33071, WrapT: 33071);
        var cap = map with { Image = new Atlas(w, h, normals) };
        float top = 2f * h / w - 1;
        return new([Glass(-1, -1, 0, 1), Glass(1, -1, 1, 1), Glass(1, top, 1, 0), Glass(-1, top, 0, 0)], [0, 1, 2, 0, 2, 3])
        {
            Material = new PbrMaterial(new(.14f, .16f, .17f, 1), 0, .48f, new(1.18f, 1.26f, 1.32f), NormalScale: .72f),
            Maps = new SurfaceMaps(map, cap, Emissive: map, Alpha: AlphaMode.Blend),
            Uv1 = new Vector2[4]
        };
    }

    [System.Diagnostics.CodeAnalysis.MemberNotNull(nameof(drops), nameof(bead), nameof(rivulet), nameof(beadPool), nameof(runPool))]
    void PrepareRain()
    {
        drops ??= WetGlass();
        bead ??= WaterLens(false);
        rivulet ??= WaterLens(true);
        runPool ??= new DynamicInstances(Runs);
        int budget = _detail switch { Detail.Low => 1080, Detail.Medium => 1620, _ => drops.Length };
        if (beadPool?.Count != budget) beadPool = new DynamicInstances(budget);
    }

    void RainOnGlass(Scene scene, Matrix4x4 glass, float t)
    {
        PrepareRain();
        var beads = beadPool;
        var runs = runPool;
        int small = 0, large = 0;
        float phase = t * StrokeRate % Tau;
        int cycle = (int)(t * StrokeRate / Tau);
        // Unwind the windscreen pitch to place the smaller unwiped drops
        // vertically along the driver's door, in front of the mirror.
        var sidePane = CreateRotationY(PI / 2) * CreateTranslation(-.783f, 0, .828f)
            * CreateRotationX(-.91f) * glass;
        float slipstream = Math.Clamp(car.Speed * .026f, 0, 1);
        foreach (ref readonly var drop in drops.AsSpan(0, beads.Count))
        {
            float x = drop.X, y = drop.Y;
            float amount, size = drop.Radius;
            bool running = false;
            if (drop.Crossing >= 0)
            {
                // Recover the last blade pass directly from the phase. Each
                // pass has fresh arrivals even after a seek or a slow draw.
                float elapsed;
                int pass = 2 * cycle;
                if (phase >= Tau - drop.Crossing) { elapsed = phase + drop.Crossing - Tau; pass++; }
                else if (phase >= drop.Crossing) elapsed = phase - drop.Crossing;
                else { elapsed = phase + drop.Crossing; pass--; }
                elapsed /= StrokeRate;
                if (drop.Pool)
                {
                    amount = Math.Clamp(1 - elapsed * (.4f + .7f * drop.Fall), .16f, 1);
                    size *= .7f + .65f * amount;
                }
                else
                {
                    float arrival = drop.Phase + pass * (.31f + .47f * drop.Fall);
                    float age = elapsed - .059f - (arrival - Floor(arrival)) * 1.02f;
                    if (age <= 0) continue;
                    amount = Min(1, 14 * age);
                    size *= .53f + .47f * Min(1, age * 2.4f);
                }
            }
            else
            {
                float age = (t * (.26f + .36f * drop.Fall) + drop.Phase) % 1;
                amount = Min(1, Min(age, 1 - age) * 11);
                // Limit a long wake to the glass, even under the roof seal.
                running = size > .0047f && large < Runs && drop.Y + 16 * size < (drop.Side ? .442f : .73f);
                float travel = running ? .11f : .019f;
                y -= travel * drop.Fall * age * age;
                if (y < .025f) continue;
                if (drop.Side) x = Max(.009f, x - .12f * slipstream * age * age * drop.Fall);
            }
            if (drop.Side) size *= .74f;
            var cap = CreateScale(size, size * (1.06f + .55f * drop.Fall), 1);
            cap.M21 = size * (drop.Phase - .5f) * .48f;
            if (drop.Side) cap.M21 += size * slipstream * 1.25f;
            cap.Translation = new(x, y, -.004f);
            var transform = cap * (drop.Side ? sidePane : glass);
            var water = new Instance(transform, new(1, 1, 1, amount));
            if (running) runs[large++] = water;
            else beads[small++] = water;
        }
        var hidden = new Instance(CreateScale(.001f) * CreateTranslation(0, -.2f, 0) * glass, Vector4.Zero);
        for (int i = small; i < beads.Count; i++) beads[i] = hidden;
        for (int i = large; i < runs.Count; i++) runs[i] = hidden;
        scene.Batches.Add(beads.Bind(bead, RenderPass.Transparent));
        scene.Batches.Add(runs.Bind(rivulet, RenderPass.Transparent));
    }
}
