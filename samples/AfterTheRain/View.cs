using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Everything the picture depends on. It comes from the tick alone, so a seek draws the same frame.</summary>
/// <param name="Relit">How far the dark lantern burns again, from 0 to 1.</param>
/// <param name="Near">Z of the traveller, around whom the lanterns cast shadows.</param>
internal readonly record struct Shown(int Condition, float Seconds, int Tick, CameraPose Camera, int Shot, float Relit, float Near);

/// <summary>Lights and draws the street.</summary>
internal sealed class View
{
    public static readonly Vector3 Flame = new(1, .6f, .3f);
    public const float LampPower = 15, LampRange = 11;
    private const int Lamps = Street.Posts + Street.Ropes;

    private readonly Scene _scene = new();
    private readonly List<Batch> _fixed;
    private readonly Mesh _cage = Houses.Cage(),
        _globe = Houses.Globe(new(new(1, .8f, .5f, 1), 0, .6f, Flame * 13)),
        _out = Houses.Globe(new(new(.1f, .1f, .1f, 1), 0, .15f)),
        _drop = Houses.Globe(new(new(.02f, .02f, .02f, 1), 0, .08f, new(.1f, .085f, .07f)));
    private readonly DynamicInstances _cages = new(Lamps), _globes = new(Lamps + 2), _outs = new(1), _drips = new(Drips);
    private readonly LocalLight[] _lights = new LocalLight[Lamps * 2 + 5];
    private readonly Batch _sky;

    public View(Assets assets)
    {
        _fixed = Houses.Build(assets.Mesh("lantern"));
        _sky = new(Dome(), [new(Identity, Vector4.One)]) { Passes = RenderPass.Color, Id = "sky" };
        _scene.Environment = new(Night.Look(Street.At(0, -30, 1.4f)));
        foreach (float z in (ReadOnlySpan<float>)[-3, -21, -39, -55])
            _scene.ReflectionProbes.Add(new(Night.Look(Street.At(0, z, 1.4f)), Street.At(0, z, 4), new(Street.HalfWidth + 1, 4.4f, 11), 3));
        _scene.HdrExposure = 1;
        _scene.Grading = new(-.04f, 0, 1.08f, 1.02f);
        _scene.AmbientOcclusion = new(.5f, 1.1f, 6);
        _scene.Reflections = new ScreenReflections(1, 22, 0, MaxRoughness: .5f);
        _scene.Bloom = new(1.4f, .3f, .7f);
        _scene.Temporal = new(.9f);
        _scene.ClearColor = new(.01f, .012f, .02f, 1);
    }

    private static Mesh Dome()
    {
        const int width = 48, height = 16, wide = 1024, tall = 256;
        const float low = .56f, peak = 1.2f;
        var vertices = new List<Vertex>();
        var uv = new List<Vector2>();
        var indices = new List<uint>();
        for (int j = 0; j <= height; j++)
        for (int i = 0; i <= width; i++)
        {
            var at = new Vector2(i / (float)width, j / (float)height);
            var n = Night.Toward(at.X, at.Y * low);
            vertices.Add(new(n * 180, -n, Vector4.One, at));
            uv.Add(at);
            if (i == 0 || j == 0) continue;
            uint k = (uint)(j * (width + 1) + i), up = k - width - 1;
            indices.AddRange([up - 1, k - 1, k, up - 1, k, up]);
        }
        var pixels = new byte[wide * tall * 4];
        Parallel.For(0, tall, v =>
        {
            for (int u = 0; u < wide; u++)
            {
                var light = Night.Sky(Night.Toward((u + .5f) / wide, (v + .5f) / tall * low)) / peak;
                // A dark sky bands in eight bits without a little noise.
                float grain = (Houses.Noise(u * 1.7f, v * 1.3f) - .5f) * 1.2f;
                for (int i = 0; i < 3; i++)
                {
                    float x = Math.Clamp(light[i], 0, 1);
                    x = x <= .0031308f ? 12.92f * x : 1.055f * Pow(x, 1 / 2.4f) - .055f;
                    pixels[(v * wide + u) * 4 + i] = (byte)Math.Clamp(255 * x + grain + .5f, 0, 255);
                }
                pixels[(v * wide + u) * 4 + 3] = 255;
            }
        });
        return new([.. vertices], [.. indices])
        {
            Uv1 = [.. uv], Material = new(new(0, 0, 0, 1), 0, 1, new(peak)),
            Maps = new(Emissive: new(new Atlas(wide, tall, pixels), MinFilter: 9729), DoubleSided: true)
        };
    }

    public Scene Draw(in Shown now, float aspect)
    {
        var night = Night.All[now.Condition];
        var camera = now.Camera;
        _scene.Batches.Clear();
        _scene.Batches.Add(_sky);
        _scene.Batches.AddRange(_fixed);
        _scene.ViewProjection = camera.ViewProjection(aspect, .05f, 400);
        _scene.CameraShot = now.Shot;
        // No sun and no moonlight: the houses stand too close for either to reach the street.
        _scene.Lighting = new(Identity, new(camera.Eye, now.Seconds), new(0, 0, 0, 1), default, default);
        _scene.Atmosphere = new()
        {
            Density = night.Fog, Falloff = .1f, Ambient = new(.007f, .009f, .014f), SunIntensity = 0, Distance = 60, Anisotropy = .35f, Steps = 24
        };
        // The eaves go on dripping after the rain, and the puddles below them show it.
        _scene.Weather = night.Weather?.Render(now.Tick + Night.Soak, Street.Shelters) is { } w
            ? w with { DropColor = new(1.6f), Ripples = MathF.Max(w.Rain, .12f), PuddleSize = 2.6f } : null;

        Lanterns(now);
        if (night.Weather != null) Drip(now.Seconds);
        return _scene;
    }

    /// <summary>The first of the four posts that cast shadows: the two that the traveller passed last, then the next two.</summary>
    public static int ShadowsFrom(float z)
    {
        int next = 0;
        while (next < Street.Posts && Street.PostZ(next) > z) next++;
        return Math.Clamp(next - 2, 0, Street.Posts - LocalLight.ShadowLimit);
    }

    private void Lanterns(in Shown now)
    {
        int first = ShadowsFrom(now.Near), n = 0;
        for (int i = 0; i < Lamps; i++)
        {
            bool post = i < Street.Posts, dark = i == Street.Dark;
            var place = post ? CreateRotationY(i * 1.3f) * CreateTranslation(Street.Flame(i)) : Street.Swinging(i - Street.Posts, now.Seconds);
            var at = place.Translation;
            float power = Flicker(now.Seconds, i) * (dark ? now.Relit : 1);
            _cages[i] = new(place, Vector4.One);
            _globes[i] = new(CreateScale(dark && now.Relit <= 0 ? .001f : 1) * place, Vector4.One);
            if (dark) _outs[0] = new(CreateScale(now.Relit > 0 ? .001f : 1) * place, Vector4.One);
            var color = Flame * LampPower * power * (post ? 1 : .8f);
            // Downward the light is a spot, whose one shadow view costs a sixth of a point light's.
            var down = post ? -Vector3.UnitY : -Vector3.TransformNormal(Vector3.UnitY, place);
            _lights[n++] = LocalLight.Spot(at, color, LampRange, down, .75f, 1.25f, shadows: post && i >= first && i < first + LocalLight.ShadowLimit) with { Specular = .6f };
            // Wet stone already mirrors the globe and the spot. A third highlight from the fill would only add glitter.
            _lights[n++] = LocalLight.Point(at, color * .3f, LampRange * .8f) with { Specular = 0 };
        }
        for (int i = 0; i < Houses.WallLamps.Length; i++)
        {
            var at = Vector3.Transform(new Vector3(0, .02f, -.02f), Houses.WallLamps[i]);
            _globes[Lamps + i] = new(CreateScale(.7f) * CreateTranslation(at), Vector4.One);
            _lights[n++] = LocalLight.Point(at, Flame * 7 * Flicker(now.Seconds, 20 + i), 8);
        }
        // The baker's window spills across the lane.
        var shop = Street.At(-Street.HalfWidth + .25f, Street.ShopZ, 2.3f);
        _lights[n++] = LocalLight.Spot(shop, new Vector3(1, .7f, .4f) * 16, 9, Vector3.Normalize(new(1, -.42f, 0)), .7f, 1.2f) with { Scatter = .3f, Specular = .4f };
        foreach (float z in (ReadOnlySpan<float>)[-1.1f, 1.1f]) _lights[n++] = LocalLight.Point(shop + new Vector3(-.7f, 0, z), new Vector3(1, .7f, .4f) * .7f, 2.6f) with { Scatter = .05f, Specular = 0 };
        _scene.LocalLights = _lights;
        // A cage as close to its flame as this one would fill the whole shadow view, so it casts none.
        _scene.Batches.Add(_cages.Bind(_cage, RenderPass.Color) with { Id = "lanterns" });
        _scene.Batches.Add(_globes.Bind(_globe, RenderPass.Color) with { Id = "flames" });
        _scene.Batches.Add(_outs.Bind(_out, RenderPass.Color) with { Id = "dark-lantern" });
    }

    private static float Flicker(float t, int i) => .95f + .05f * Sin(t * 7.3f + i * 1.9f) * Sin(t * 3.1f + i);

    // Water runs out of the gutters. Each drop's place follows from the time alone.
    private const int Drips = 56;
    private void Drip(float seconds)
    {
        for (int i = 0; i < Drips; i++)
        {
            float period = 1.1f + 1.7f * Houses.Noise(i * 3.7f, 1.5f), t = (seconds / period + i * .618f) % 1 * period;
            int side = i % 2 == 0 ? -1 : 1;
            float y = 7.1f - 4.905f * t * t, stretch = MathF.Min(1, 9.81f * t * .12f);
            _drips[i] = new(CreateScale(y > 0 ? .055f : .001f, (.07f + .5f * stretch) * (y > 0 ? 1 : .001f), y > 0 ? .055f : .001f) *
                CreateTranslation(Street.At(side * (Street.HalfWidth - .48f), -60 + i * 1.18f, MathF.Max(y, 0))), Vector4.One);
        }
        _scene.Batches.Add(_drips.Bind(_drop, RenderPass.Color) with { Id = "drips" });
    }
}
