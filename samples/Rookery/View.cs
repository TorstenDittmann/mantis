using System.Diagnostics;
using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace Rookery;

/// <summary>What the town submitted on one frame and how long the game spent choosing it.</summary>
public readonly record struct Submitted(double VisibilityMs, int Groups, int CameraDraws, int Occluded, int Distant, int Skipped,
    int Proxies, int ShadowDraws, OcclusionStats Occlusion);

/// <summary>Draws the town at dusk from the route's camera.</summary>
public sealed class View(Town town, int lights, bool occlusion, bool effects, bool temporal)
{
    private readonly Scene _scene = new() { ClearColor = new(.16f, .18f, .3f, 1) };
    private readonly LocalLight[] _lights = town.Lights.Take(lights).ToArray();
    private EnvironmentMap? _sky;
    static readonly Vector3 Sun = Vector3.Normalize(new(-.55f, .3f, -.8f));

    public Scene Draw(float frame, float aspect, out Submitted submitted)
    {
        var camera = Route.Camera(frame, town.Half);
        var s = _scene;
        s.ViewProjection = camera.ViewProjection(aspect, .25f, 700);
        s.Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, Sun, 2 * town.Half), new(camera.Eye, frame / 60),
            new(Sun, .55f), default, new(.3f, .28f, .36f, .0016f));
        s.SunShadows = new() { Cascades = 4, Distance = 90, Resolution = 2048 };
        s.Environment = new(_sky ??= Sky(), Intensity: .25f);
        s.LocalLights = _lights;
        s.HdrExposure = effects ? .3f : null;
        s.Bloom = effects ? new Bloom(1.2f, .3f, .7f, .5f) : null;
        s.AmbientOcclusion = effects ? new AmbientOcclusion(.6f, 1.2f) : null;
        // Temporal antialiasing settles thin frames, roof courses and the ambient occlusion's noise. Each shot starts a new history.
        s.Temporal = temporal ? new TemporalAntialiasing() : null;
        s.CameraShot = Array.IndexOf(Route.Shots, Route.ShotAt(frame));

        long start = Stopwatch.GetTimestamp();
        s.Batches.Clear();
        IOccluder? occluders = occlusion ? town.Occluders : null;
        int groups = 0, draws = 0, occluded = 0, distant = 0, skipped = 0, proxies = 0, shadows = 0;
        float propDistance = town.Options.PropDistance, proxyDistance = town.Options.ProxyDistance;
        foreach (var block in town.Blocks)
        {
            float far = Vector3.Distance(camera.Eye, Vector3.Clamp(camera.Eye, block.Min, block.Max));
            if (block.Proxy is { } proxy && far >= proxyDistance)
            {
                // The merged proxy stands in for every house of the block. Beyond this distance the sun
                // cascades end, so the props and their shadows go with it.
                if (Geometry.Visible(block.Min, block.Max, s.ViewProjection) &&
                    !(occluders?.Occludes(s, camera.Eye, block.Min, block.Max) ?? false))
                {
                    s.Batches.Add(proxy);
                    proxies++;
                }
                continue;
            }
            foreach (var (group, small) in block.Groups)
            {
                groups++;
                if (small && Vector3.Distance(camera.Eye, Vector3.Clamp(camera.Eye, group.Min, group.Max)) >= propDistance)
                {
                    skipped++;
                    continue;
                }
                var decision = group.AppendVisible(s, camera.Eye, occluders);
                if ((decision.Passes & RenderPass.Color) != 0) draws++;
                if ((decision.Passes & RenderPass.Shadow) != 0) shadows++;
                if (decision.Occluded) occluded++;
                if (decision.Distant) distant++;
            }
        }
        s.Batches.AddRange(town.Casters);
        town.Ground.AppendVisible(s, camera.Eye, occluders);
        town.Glass.AppendVisible(s, camera.Eye, occluders);
        double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        submitted = new(ms, groups, draws, occluded, distant, skipped, proxies, shadows, town.Occluders.Stats);
        return s;
    }

    // A dusk sky: warm at the horizon toward the sun, deep blue overhead, dark ground below.
    static EnvironmentMap Sky()
    {
        const int width = 128, height = 64;
        var sky = new Vector3[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float up = Cos(PI * (y + .5f) / height), az = Tau * (x + .5f) / width;
            var dir = new Vector3(Sin(PI * (y + .5f) / height) * Cos(az), up, Sin(PI * (y + .5f) / height) * Sin(az));
            float glow = Max(0, Vector3.Dot(dir, Sun));
            sky[y * width + x] = up < 0 ? new Vector3(.08f, .07f, .06f)
                : Vector3.Lerp(new(.9f, .6f, .45f), new(.25f, .35f, .6f), Sqrt(up)) + new Vector3(1, .55f, .3f) * glow * glow * .8f;
        }
        return EnvironmentMap.Bake(width, height, sky, size: 32, samples: 64);
    }
}
