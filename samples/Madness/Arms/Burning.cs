using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What flies and burns in a fight: the red star of the flare pistol and its light over the whole storm, flares on the ground, and thrown blocks of ice.</summary>
internal sealed class Burning
{
    private static readonly Mesh Core = Round(new PbrMaterial(Vector4.One, 0, .8f, Emissive: new(60, 13, 7)));
    private static Mesh? _ice;
    private static readonly Vector3 Red = new(1, .085f, .035f);

    public void Draw(Scene scene, World world, in Sight sight)
    {
        float s = sight.Seconds;
        foreach (var it in world.Fray.Missiles)
        {
            var at = Vector3.Lerp(it.Before, it.At, sight.Blend); float beat = .86f + .09f * MathF.Sin(s * 31) + .08f * MathF.Sin(s * 47.3f + it.Age * .01f) * MathF.Sin(s * 11.1f);
            void Put(Mesh mesh, Vector3 half, Vector4 color, float turn = 0) => scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateScale(half * 2) * Matrix4x4.CreateFromYawPitchRoll(turn, turn * .7f, turn * .3f) * Matrix4x4.CreateTranslation(at), color)]) { Id = "arms-" + it.Kind, Passes = mesh == Core ? RenderPass.Color : RenderPass.Color | RenderPass.Shadow });
            switch (it.Kind)
            {
                case "star" when it.Lies:
                    // The light comes from one point, so every shadow points away from it and turns while it drifts.
                    float how = world.Fray.Lit * beat; Put(Core, new(.16f + .10f * how), Vector4.One);
                    sight.Lights.Add(LocalLight.Point(at, Red * (520 * how), 120) with { Shadows = true, Scatter = 1.0f, Specular = .6f }); break;
                case "star": Put(Core, new(.07f), Vector4.One); sight.Lights.Add(LocalLight.Point(at, Red * (30 * beat), 22)); break;
                case "flare":
                    float left = MathF.Min(1, it.Left / 120f); Put(Core, new(.035f), Vector4.One); sight.Lights.Add(LocalLight.Point(at + new Vector3(0, .85f, 0), new Vector3(1, .055f, .035f) * (12 * beat * left), 18) with { Shadows = it.Lies, Scatter = 0 });
                    sight.Lights.Add(LocalLight.Point(at + new Vector3(0, .10f, 0), Red * (1.2f * beat * left), 5) with { Scatter = 3 }); break;
                case "bottle": var flies = Flask.Thrown(it, sight.Blend); Flask.Draw(scene, flies, 1); Flask.Glow(sight, Vector3.Transform(Flask.Tip, flies), 6); break;
                case "lamp": Lantern.Draw(scene, at, 1, (it.Age + sight.Blend) * .12f, new((it.Age + sight.Blend) * .15f, 0), 0, false); sight.Lights.Add(LocalLight.Point(at, new Vector3(1, .55f, .22f) * (7 * beat), 9)); break;
                case "dynamite":
                    var lies = Charge.Thrown(it, sight.Blend); float fuse = it.Left / (float)Arms.Fuse; Charge.Draw(scene, lies, fuse, true, .1f); Charge.Glow(sight, Vector3.Transform(Charge.Tip(fuse), lies) + new Vector3(0, .12f, 0), 2.6f); break;
                case "block": Put(_ice ??= Lump(), new(.17f, .13f, .20f), new(0, 0, 0, 1), (it.Age + sight.Blend) * .16f); break;
            }
        }
        // Lamplight falls through the canvas onto the snow around a tent. It jumps while somebody pulls at the lamp, and goes out with it.
        foreach (var lamp in world.Fray.Beacons)
        {
            float age = (lamp.Since + sight.Blend) / 60f, how = lamp.Lit ? MathF.Min(1, age * 2) : MathF.Max(0, 1 - age * 5); if (how <= 0) continue; how *= 1 + .04f * MathF.Sin(s * 9 + lamp.At.X) + .03f * MathF.Sin(s * 23);
            if (lamp.Shaken) how *= .45f + .35f * MathF.Sin(s * 19) * MathF.Sin(s * 7.3f) + .15f * MathF.Sin(s * 41);
            // A haze of light over the ridge. Snow swallows it, so the further away it is, the stronger it burns: from every lamp one finds the next.
            float far = Vector3.Distance(lamp.At, sight.Eye); sight.Lights.Add(LocalLight.Point(lamp.At + new Vector3(0, 3.4f, 0), new Vector3(1, .52f, .16f) * (.24f * MathF.Exp(MathF.Min(far, 30) * .085f) * MathF.Max(0, how)), 3.2f) with { Scatter = 6, Specular = 0 });
            foreach (float side in (ReadOnlySpan<float>)[-1, 1]) sight.Lights.Add(LocalLight.Point(lamp.At + new Vector3(side * lamp.Round * .75f, 3.3f, lamp.Round * .35f * side), new Vector3(1, .60f, .27f) * (13 * MathF.Max(0, how)), lamp.Round + 7) with { Scatter = 0 });
        }
        // Fires throw a light that never stands still.
        foreach (var fire in world.Fray.Flames)
        {
            float age = (world.Tick - fire.Since) / 60f, left = (fire.Until - world.Tick) / 60f, how = MathF.Min(1, age * 4) * Math.Clamp(left / 2, 0, 1), a = s + fire.Id * 3.7f, beat = .82f + .12f * MathF.Sin(a * 13) + .10f * MathF.Sin(a * 21.7f) * MathF.Sin(a * 5.3f); if (how <= 0) continue;
            sight.Lights.Add(LocalLight.Point(fire.At + new Vector3(.12f * MathF.Sin(a * 9), .75f + .08f * MathF.Sin(a * 15), .12f * MathF.Sin(a * 11 + 1)), new Vector3(1, .44f, .13f) * (26 * how * beat * MathF.Min(1.5f, fire.Wide)), 17) with { Shadows = true });
        }
    }
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Turntable() => Show.Add("lump", (scene, tick) => { for (int k = 0; k < 3; k++) scene.Batches.Add(new(_ice ??= Lump(), [new(Matrix4x4.CreateScale(.34f, .26f, .40f) * Matrix4x4.CreateFromYawPitchRoll(tick * .02f + k * 2, k * 1.9f, k) * Matrix4x4.CreateTranslation((k - 1) * .45f, .22f, 0), new Vector4(0, 0, 0, 1))]) { Id = "lump", Passes = RenderPass.Color | RenderPass.Shadow }); }, .7f);
    /// <summary>A lump of ice, broken along twelve planes. The edges between them are worn a little. It is half a metre in radius, like the ball below.</summary>
    private static Mesh Lump()
    {
        const int Up = 30, Around = 44; var planes = new (Vector3 Way, float Far)[12];
        for (int k = 0; k < planes.Length; k++) { float y = 1 - 2 * (k + .5f) / planes.Length, a = k * 2.39996f + .7f * MathF.Sin(k * 5.3f), r = MathF.Sqrt(1 - y * y); planes[k] = (new(MathF.Cos(a) * r, y, MathF.Sin(a) * r), .72f + .24f * MathF.Abs(MathF.Sin(k * 7.7f + 1))); }
        var v = new List<Vertex>(); var o = new List<uint>();
        for (int y = 0; y <= Up; y++) for (int x = 0; x <= Around; x++)
        {
            float a = MathF.PI * y / Up, b = MathF.Tau * x / Around; var way = new Vector3(MathF.Sin(a) * MathF.Cos(b), MathF.Cos(a), MathF.Sin(a) * MathF.Sin(b)); float sum = 0; var n = Vector3.Zero;
            foreach (var (to, far) in planes) { float w = MathF.Max(0, Vector3.Dot(way, to) / far); w = MathF.Pow(w, 26); sum += w; n += to * (w / far); }
            var at = way * MathF.Pow(sum, -1 / 26f); v.Add(new(at * .5f, Vector3.Normalize(n), new(Vector3.Clamp(at * .5f + new Vector3(.5f), Vector3.Zero, Vector3.One), 1), default));
        }
        for (uint y = 0; y < Up; y++) for (uint x = 0; x < Around; x++) { uint a = y * (Around + 1) + x, b = a + Around + 1; o.AddRange([a, a + 1, b, a + 1, b + 1, b]); }
        return new Mesh([.. v], [.. o]) { Shading = Stock.Core.Surface("arms_lump").CreateMaterial(new PbrMaterial(Vector4.One, 0, .3f), new MaterialState { Blend = MaterialBlend.Opaque }) }.Drawn();
    }
    /// <summary>A ball half a metre in radius, so that it scales like the cube.</summary>
    private static Mesh Round(PbrMaterial material)
    {
        const int Up = 10, Around = 16; var v = new List<Vertex>(); var i = new List<uint>();
        for (int y = 0; y <= Up; y++) for (int x = 0; x <= Around; x++) { float a = MathF.PI * y / Up, b = MathF.Tau * x / Around; var n = new Vector3(MathF.Sin(a) * MathF.Cos(b), MathF.Cos(a), MathF.Sin(a) * MathF.Sin(b)); v.Add(new(n * .5f, n, Vector4.One, default)); }
        for (uint y = 0; y < Up; y++) for (uint x = 0; x < Around; x++) { uint a = y * (Around + 1) + x, b = a + Around + 1; i.AddRange([a, a + 1, b, a + 1, b + 1, b]); }
        return new([.. v], [.. i]) { Material = material };
    }
}
