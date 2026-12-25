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
        canvas.Scene.Batches.Add(new(Bed, [new(Matrix4x4.CreateTranslation(at), Vector4.One)]));
        for (int i = 0; i < 9; i++)
        {
            float D(int n) => SeededNoise.At(i, 60 + n) - .5f; float a = i * Tau / 9 + .25f * D(1), r = .64f + .08f * D(2), size = .125f + .06f * D(3); if (kicked && i is 2 or 3) r += .35f + .3f * D(4);
            var p = Ground.On(at + new Vector3(Cos(a) * r, 0, Sin(a) * r), size * .42f); float soot = .36f + .2f * D(5); Instance[] one = [new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromYawPitchRoll(i * 2.1f, .5f * D(6), .5f * D(7)) * Matrix4x4.CreateTranslation(p), new(soot, soot, soot, 1))]; canvas.Scene.Batches.Add(new(Thrown.Rocks[i % 3], one) { Passes = RenderPass.Color }); canvas.Scene.Batches.Add(new(Stones[i % 3], one) { Passes = RenderPass.Shadow });
        }
        for (int i = 0; i < 5; i++)
        {
            float D(int n) => SeededNoise.At(i, 80 + n) - .5f; float a = i * Tau / 5 + .5f * D(1); Matrix4x4 place;
            // Standing together they lean on each other. Kicked apart they lie on the ground, and one lies far off.
            if (!kicked || i is 1 or 3) place = Matrix4x4.CreateRotationZ(-.42f + .1f * D(2)) * Matrix4x4.CreateRotationY(-a) * Matrix4x4.CreateTranslation(at + new Vector3(.07f * Cos(a), .34f + .05f * D(3), .07f * Sin(a)));
            else { float far = .5f + 1.1f * (D(4) + .5f); place = Matrix4x4.CreateRotationX(i * 2) * Matrix4x4.CreateRotationY(-a + 1.4f * D(5)) * Matrix4x4.CreateTranslation(Ground.On(at + new Vector3(far * Cos(a), 0, far * Sin(a)), .07f)); }
            canvas.Scene.Batches.Add(new(Logs[i], [new(place, Vector4.One)]));
        }
        if (!game.Fire) return;
        foreach (var burns in _fire ??= [new(EffectLibrary.Flames(.52f), 13, at + new Vector3(0, .10f, 0), 0), new(EffectLibrary.Embers(.34f), 7, at + new Vector3(0, .16f, 0), 0)]) { burns.Advance(canvas.Time); burns.Draw(canvas.Scene); }
    }
}
