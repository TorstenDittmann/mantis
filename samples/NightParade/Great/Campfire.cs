using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Great;

/// <summary>The fire of the den: a ring of stones, five logs that burn from the middle, and ash. When the beast kicks it, the logs lie apart.</summary>
internal static class Campfire
{
    private static readonly Mesh[] Logs = [.. Enumerable.Range(0, 5).Select(Log)];
    private static readonly Mesh Bed = Ashes();
    /// <summary>What lies over the mouth of the hole behind the den: three blocks that slid down and wedged.</summary>
    private static readonly (Mesh Shape, Vector3 At, float Turn, float Lean)[] Roof = [(Thrown.Rock(11, 0, new(4.6f, 1.25f, 2.7f)), new(-.6f, 5.0f, -.2f), .10f, .07f), (Thrown.Rock(12, 0, new(2.7f, 1.5f, 2.2f)), new(3.1f, 5.7f, -.6f), -.4f, -.16f), (Thrown.Rock(14, 0, new(2.2f, 1.0f, 1.8f)), new(-2.8f, 6.3f, -1.0f), .7f, .12f)];
    private static readonly Mesh[] Shades = [Thrown.Rock(11, 0, new(4.6f, 1.25f, 2.7f), true), Thrown.Rock(12, 0, new(2.7f, 1.5f, 2.2f), true), Thrown.Rock(14, 0, new(2.2f, 1.0f, 1.8f), true)], Stones = [.. Enumerable.Range(0, 3).Select(i => Thrown.Rock(i, 0, null, true))];
    private static ParticleEmitter[]? _fire;

    private static Mesh Log(int i)
    {
        var points = new List<Vertex>(); var corners = new List<uint>(); float D(int n) => SeededNoise.At(i, 40 + n) - .5f; float r = .062f + .03f * D(1), l = .78f + .3f * D(2);
        Thrown.Limb(points, corners, 20 + i, .97f, new(0, 0, 0, r * .8f), new(l * .35f, .05f * D(3), .06f * D(4), r), new(l * .7f, .05f * D(5), .07f * D(6), r * 1.06f), new(l, .04f * D(7), .05f * D(8), r));
        if (i % 2 == 0) Thrown.Limb(points, corners, 30 + i, .3f, new(l * .6f, 0, 0, r * .4f), new(l * .68f, r * 1.5f, r, r * .32f), new(l * .74f, r * 2.1f, r * 1.7f, r * .26f));
        return new([.. points], [.. corners]) { Shading = Thrown.Bark };
    }

    private static Mesh Ashes()
    {
        const int rings = 14, columns = 40; var points = new List<Vertex>(); var corners = new List<uint>(); Vector3 On(float r, float a) { float x = r * Cos(a), z = r * Sin(a), high = .055f * (1 - Grain.Smooth(.15f, .62f, r)) + .05f * (Grain.Cloud(new Vector3(x * 7, 3, z * 7)) - .5f) * (1 - Grain.Smooth(.45f, .7f, r)) - .10f * Grain.Smooth(.42f, .72f, r); return new(x, high, z); }
        for (int k = 0; k <= rings; k++) for (int i = 0; i <= columns; i++)
        {
            float r = .72f * k / rings, a = i % columns * Tau / columns; var p = On(r, a); var n = Vector3.Normalize(Vector3.Cross(On(r + .01f, a + .02f) - On(r + .01f, a - .02f), On(r + .02f, a) - On(Max(0, r), a))); if (n.Y < 0) n = -n; float coal = Grain.Smooth(.48f, .62f, Grain.Cloud(p * 9 + new Vector3(2))), pale = float.Lerp(.30f, .05f, Max(coal, Grain.Smooth(.36f, .62f, r))); points.Add(new(p, n, new(pale, pale, pale, 1), new(p.X, p.Z)));
        }
        for (uint k = 0; k < rings; k++) for (uint i = 0; i < columns; i++) { uint a = k * (columns + 1) + i, b = a + 1, c = a + columns + 1, d = c + 1; corners.AddRange([a, b, c, b, d, c]); }
        return new([.. points], [.. corners]) { Shading = Matter.Of("ash", new Wear(.4f, .1f)) };
    }

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        var hole = Ground.On(Valley.Cave); if (Vector3.Distance(canvas.Eye, hole) < 160) for (int i = 0; i < Roof.Length; i++) { var r = Roof[i]; Instance[] lies = [new(Matrix4x4.CreateRotationZ(r.Lean) * Matrix4x4.CreateRotationY(r.Turn) * Matrix4x4.CreateTranslation(hole + r.At), Vector4.One)]; canvas.Scene.Batches.Add(new(r.Shape, lies) { Passes = RenderPass.Color }); canvas.Scene.Batches.Add(new(Shades[i], lies) { Passes = RenderPass.Shadow }); }
        Litter.Older(canvas);
        var at = Ground.On(ProjectGame.Embers, .02f); if (Vector3.Distance(canvas.Eye, at) > 90) return; bool kicked = game.Ape.Dark || game.Ape.Turned;
        // Struck apart, the logs fly for half a second. While you blow on the embers they come together again.
        float since = game.Ape.Doused is { } hit ? (game.Tick - hit.Tick + canvas.Blend) / 60 : 9, apart = !kicked || game.Fire ? 0 : 1 - Grain.Smooth(.1f, .9f, game.Kindled / (float)ProjectGame.Kindles);
        canvas.Scene.Batches.Add(new(Bed, [new(Matrix4x4.CreateTranslation(at), Vector4.One)]));
        for (int i = 0; i < 9; i++)
        {
            float D(int n) => SeededNoise.At(i, 60 + n) - .5f; float a = i * Tau / 9 + .25f * D(1), r = .64f + .08f * D(2), size = .125f + .06f * D(3); if (kicked && i is 2 or 3) r += .35f + .3f * D(4);
            var p = Ground.On(at + new Vector3(Cos(a) * r, 0, Sin(a) * r), size * .42f); float soot = .36f + .2f * D(5); Instance[] one = [new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromYawPitchRoll(i * 2.1f, .5f * D(6), .5f * D(7)) * Matrix4x4.CreateTranslation(p), new(soot, soot, soot, 1))]; canvas.Scene.Batches.Add(new(Thrown.Rocks[i % 3], one) { Passes = RenderPass.Color }); canvas.Scene.Batches.Add(new(Stones[i % 3], one) { Passes = RenderPass.Shadow });
        }
        for (int i = 0; i < 5; i++)
        {
            float D(int n) => SeededNoise.At(i, 80 + n) - .5f; float a = i * Tau / 5 + .5f * D(1); Matrix4x4 place;
            // Standing together they lean on each other. Struck apart they lie on the ground, and one lies far off.
            var stands = at + new Vector3(.07f * Cos(a), .34f + .05f * D(3), .07f * Sin(a)); place = Matrix4x4.CreateRotationZ(-.42f + .1f * D(2)) * Matrix4x4.CreateRotationY(-a) * Matrix4x4.CreateTranslation(stands);
            if (apart > 0 && i is not (1 or 3))
            {
                float far = .5f + 1.1f * (D(4) + .5f), t = Min(1, since / (.42f + .22f * far)) * apart, turn = i * 2 + (1 - t) * (4 + 5 * D(6)); var lies = Ground.On(at + new Vector3(far * Cos(a), 0, far * Sin(a)), .07f);
                place = Matrix4x4.CreateRotationX(turn) * Matrix4x4.CreateRotationZ(-.42f * (1 - t) + 1.3f * D(7) * 4 * t * (1 - t)) * Matrix4x4.CreateRotationY(-a + 1.4f * D(5) * t) * Matrix4x4.CreateTranslation(Vector3.Lerp(stands, lies, t) + new Vector3(0, (.35f + .5f * far) * 4 * t * (1 - t) * (since < 2 ? 1 : .12f), 0));
            }
            canvas.Scene.Batches.Add(new(Logs[i], [new(place, Vector4.One)]));
        }
        if (!game.Fire) { if (game.Ape.Doused is { } blow) Bursts(canvas, at, blow.Way, (game.Tick - blow.Tick + canvas.Blend) / 60); return; }
        foreach (var burns in _fire ??= [new(EffectLibrary.Flames(.52f), 13, at + new Vector3(0, .10f, 0), 0), new(EffectLibrary.Embers(.34f), 7, at + new Vector3(0, .16f, 0), 0)]) { burns.Advance(canvas.Time); burns.Draw(canvas.Scene); }
    }

    private static readonly Mesh Spark = Solid.Box(new(1)).With(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(7.5f, 3.1f, .7f)));

    // What was burning goes up at once: sparks on arcs of their own, more to the side the blow went to, and a cloud of ash that takes the light with it.
    private static void Bursts(Canvas canvas, Vector3 at, Vector3 way, float t)
    {
        if (t > 3.2f) return;
        var all = new List<Instance>(); const float air = 1.9f, down = 1.5f;
        for (int i = 0; i < 260; i++)
        {
            float D(int n) => SeededNoise.At(i, 120 + n); float life = .5f + 2.4f * D(1) * D(1); if (t > life) continue;
            float a = Tau * D(2), out_ = .6f + 2.6f * D(3); var speed = new Vector3(Cos(a) * out_, 2.2f + 6.5f * D(4), Sin(a) * out_) + way * (2.6f * D(5)); var from = at + new Vector3(.3f * Cos(a), .15f, .3f * Sin(a));
            Vector3 At(float s) => from + speed * ((1 - Exp(-air * s)) / air) - Vector3.UnitY * (down * s * s) + new Vector3(Sin(s * 5 + i), 0, Cos(s * 4 + i * 2)) * (.10f * s);
            var p = At(t); var q = At(Max(0, t - .030f)); var d = p - q; float l = d.Length(); if (l < .001f || p.Y < Ground.Height(p.X, p.Z)) continue;
            float thin = (.0016f + .0075f * D(6) * D(6) * D(6)) * (1 - t / life) + .0008f; all.Add(new(Matrix4x4.CreateScale(thin, Max(l, thin * 1.6f), thin) * Canvas.Upright(d / l) * Matrix4x4.CreateTranslation((p + q) / 2), Vector4.One));
        }
        if (all.Count > 0) canvas.Scene.Batches.Add(new(Spark, [.. all]) { Passes = RenderPass.Color });
        float glow = Exp(-t * 3.2f); if (glow > .01f) canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, .5f + t, 0), new Vector3(1, .42f, .12f) * (3.2f * glow), 11) with { Scatter = .4f });
    }
}
