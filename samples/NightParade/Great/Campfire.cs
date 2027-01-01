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

    /// <summary>
    /// A piece of a thick branch that has burnt from one end. The bark ends in a black skin of small cushions with cracks between them, and the fire is still in the cracks.
    /// The burnt end is at the origin, and it goes along X.
    /// </summary>
    private static Mesh Log(int i) => Billet(i, false);
    /// <summary>What throws the shadow of a log.</summary>
    private static readonly Mesh[] LogShades = [.. Enumerable.Range(0, 5).Select(i => Billet(i, false, true))];
    private static Mesh Billet(int i, bool heart, bool shade = false)
    {
        int columns = shade ? 7 : 22, rows = shade ? 6 : heart ? 14 : 44; var points = new List<Vertex>(); var corners = new List<uint>(); float D(int n) => SeededNoise.At(i, 40 + n) - .5f; float thick = .062f + .03f * D(1), l = .78f + .3f * D(2), end = heart ? .52f : 1;
        Vector3 Line(float s) => new(l * s, .07f * Sin(s * 2.6f + D(3) * 6) * s, .08f * Sin(s * 2.1f + D(4) * 6) * s);
        float Burnt(float s, float turn) => 1 - Grain.Smooth(.44f, .72f, s + .16f * (SeededNoise.Value(new Vector2(turn * 1.3f + i * 7, s * 6), 71) - .5f));
        Vector3 Skin(float s, float turn)
        {
            float lump = Grain.Cloud(new Vector3(Cos(turn) * 1.6f + i * 3, Sin(turn) * 1.6f, s * 2.4f)), r = thick * (.84f + .32f * lump) * (.80f + .20f * Grain.Smooth(0, .22f, s)); float burnt = Burnt(s, turn);
            if (heart) r *= .905f - .10f * Grain.Smooth(.05f, .5f, s) + .05f * (SeededNoise.Value(new Vector2(turn * 2.2f + i * 5, s * 11), 76) - .5f); else { var (crack, high) = Cushion(s, turn); r *= 1 - burnt * (.125f * crack - .05f * high) + (1 - burnt) * .05f * (SeededNoise.Value(new Vector2(turn * 5, s * 3 + i * 9), 72) - .5f); }
            return Line(s) + new Vector3(0, Cos(turn) * r, Sin(turn) * r);
        }
        (float Crack, float High) Cushion(float s, float turn)
        {
            float along = s * l / .038f + 1.5f * SeededNoise.Value(new Vector2(turn * 2, s * 9 + i), 73), row = Floor(along), about = turn / Tau * 8 + SeededNoise.At((int)row, i + 74) + .5f * SeededNoise.Value(new Vector2(turn * 3, s * 13 + i), 77), u = along - row, v = about - Floor(about), edge = Min(Min(u, 1 - u), Min(v, 1 - v)); return (1 - Grain.Smooth(.015f, .11f, edge), Grain.Smooth(.1f, .5f, edge));
        }
        for (int k = 0; k <= rows; k++) for (int c = 0; c <= columns; c++)
        {
            float s = end * k / rows, turn = c % columns * Tau / columns; var p = Skin(s, turn); var n = Vector3.Normalize(Vector3.Cross(Skin(s + .004f, turn) - Skin(Max(0, s - .004f), turn), Skin(s, turn + .05f) - Skin(s, turn - .05f))); if (Vector3.Dot(n, p - Line(s)) < 0) n = -n;
            float burnt = Burnt(s, turn), pale = burnt * Grain.Smooth(.55f, .8f, SeededNoise.Value(new Vector2(turn * 3 + i, s * 14), 75)) * Grain.Smooth(.4f, 0, s); var tone = Vector3.Lerp(new Vector3(.62f, .56f, .50f) * (.7f + .3f * n.Y), Vector3.Lerp(new(.030f, .027f, .026f), new(.42f, .40f, .38f), pale * .55f), burnt);
            // Between bark and coal it is brown and scorched.
            tone *= 1 - .45f * Grain.Smooth(.02f, .4f, burnt) * Grain.Smooth(1, .6f, burnt); points.Add(new(p, n, new(tone, 1), new(turn / Tau * Max(1, Round(thick * 7)), -s * l / 1.1f)));
        }
        for (uint k = 0; k < rows; k++) for (uint c = 0; c < columns; c++) { uint p = k * (uint)(columns + 1) + c, q = p + (uint)columns + 1; corners.AddRange([p, p + 1, q, p + 1, q + 1, q]); }
        // Both ends are closed: the one that burnt is eaten round, the other was broken off by hand.
        for (int e = 0; e < (heart ? 1 : 2); e++)
        {
            uint ring = (uint)(e * rows * (columns + 1)), hub = (uint)points.Count; var face = new Vector3(e * 2 - 1, 0, 0); var tone = e == 0 ? new Vector4(.05f, .045f, .04f, 1) : new(.34f, .27f, .20f, 1); points.Add(new(Line(e) + face * (e == 0 ? .022f : .006f), face, tone, new(.5f, .5f)));
            for (uint c = 0; c <= columns; c++) { var v = points[(int)(ring + c)]; points.Add(v with { Normal = Vector3.Normalize(face + v.Normal * .4f), Color = tone }); } for (uint c = 0; c < columns; c++) corners.AddRange(e == 0 ? [hub, hub + 2 + c, hub + 1 + c] : [hub, hub + 1 + c, hub + 2 + c]);
        }
        return new([.. points], [.. corners]) { Shading = heart ? null : Thrown.Bark };
    }
    /// <summary>What still burns in the cracks, brighter and darker.</summary>
    private static readonly Mesh[][] Hearts = [.. Enumerable.Range(0, 5).Select(i => { var m = Billet(i, true); return Enumerable.Range(0, 5).Select(k => new Mesh(m.Vertices, m.Indices) { Material = new PbrMaterial(new(.05f, .02f, .01f, 1), 0, 1, new Vector3(3.0f, .52f, .05f) * Pow(.42f, k)) }).ToArray(); })];

    private static Mesh Ashes()
    {
        const int rings = 14, columns = 36; var points = new List<Vertex>(); var corners = new List<uint>(); Vector3 On(float r, float a) { float wide = 1 + .55f * r / .72f * (SeededNoise.Value(new Vector2(Cos(a) * 2.4f + 5, Sin(a) * 2.4f), 78) - .42f) + .25f * r / .72f * (SeededNoise.Value(new Vector2(Cos(a) * 7 + 5, Sin(a) * 7), 79) - .5f); float x = r * wide * Cos(a), z = r * wide * Sin(a), high = .055f * (1 - Grain.Smooth(.15f, .62f, r)) + .05f * (Grain.Cloud(new Vector3(x * 7, 3, z * 7)) - .5f) * (1 - Grain.Smooth(.45f, .7f, r)) - .10f * Grain.Smooth(.42f, .72f, r); return new(x, high, z); }
        for (int k = 0; k <= rings; k++) for (int i = 0; i <= columns; i++)
        {
            float r = .72f * k / rings, a = i % columns * Tau / columns; var p = On(r, a); var n = Vector3.Normalize(Vector3.Cross(On(r + .01f, a + .02f) - On(r + .01f, a - .02f), On(r + .02f, a) - On(Max(0, r), a))); if (n.Y < 0) n = -n; float coal = Grain.Smooth(.46f, .60f, Grain.Cloud(p * 11 + new Vector3(2))), pale = float.Lerp(.20f * (.6f + .8f * Grain.Cloud(p * 23)), .022f, Max(coal, Grain.Smooth(.26f, .50f, r + .30f * (Grain.Cloud(p * 5 + new Vector3(7)) - .5f)))); points.Add(new(p, n, new(pale, pale, pale, 1), new(p.X, p.Z)));
        }
        for (uint k = 0; k < rings; k++) for (uint i = 0; i < columns; i++) { uint a = k * (columns + 1) + i, b = a + 1, c = a + columns + 1, d = c + 1; corners.AddRange([a, b, c, b, d, c]); }
        return new([.. points], [.. corners]) { Shading = Matter.Of("ash", new Wear(.4f, .1f)) };
    }

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        var hole = Ground.On(Valley.Cave); if (Vector3.Distance(canvas.Eye, hole) < 160) for (int i = 0; i < Roof.Length; i++) { var r = Roof[i]; Instance[] lies = [new(Matrix4x4.CreateRotationZ(r.Lean) * Matrix4x4.CreateRotationY(r.Turn) * Matrix4x4.CreateTranslation(hole + r.At), Vector4.One)]; canvas.Scene.Batches.Add(new(r.Shape, lies) { Passes = RenderPass.Color }); canvas.Scene.Batches.Add(new(Shades[i], lies) { Passes = RenderPass.Shadow }); }
        Litter.Older(canvas); Hounds.Sling.Draw(canvas);
        var at = Ground.On(ProjectGame.Embers, .02f); if (Vector3.Distance(canvas.Eye, at) > 90) return; bool kicked = game.Ape.Dark || game.Ape.Turned;
        // Struck apart, the logs fly for half a second. While you blow on the embers they come together again.
        float since = game.Ape.Doused is { } hit ? (game.Tick - hit.Tick + canvas.Turns) / 60 : 9, apart = !kicked || game.Fire ? 0 : 1 - Grain.Smooth(.1f, .9f, float.Lerp(game.KindledBefore, game.Kindled, canvas.Blend) / ProjectGame.Kindles);
        canvas.Scene.Batches.Add(new(Bed, [new(Matrix4x4.CreateTranslation(at), Vector4.One)]) { Passes = RenderPass.Color });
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
            canvas.Scene.Batches.Add(new(Logs[i], [new(place, Vector4.One)]) { Passes = RenderPass.Color }); canvas.Scene.Batches.Add(new(LogShades[i], [new(place, Vector4.One)]) { Passes = RenderPass.Shadow }); float cools = game.Fire ? 0 : Min(4, since / 14 + .8f + .5f * Sin(canvas.Time * 1.3f + i * 2)); if (game.Fire || game.Chapter != Chapter.Free) canvas.Scene.Batches.Add(new(Hearts[i][Math.Clamp((int)Round(cools), 0, 4)], [new(place, Vector4.One)]) { Passes = RenderPass.Color });
        }
        if (!game.Fire) { if (game.Ape.Doused is { } blow) Bursts(canvas, at, blow.Way, (game.Tick - blow.Tick + canvas.Turns) / 60); return; }
        foreach (var burns in _fire ??= [new(EffectLibrary.Flames(.52f), 13, at + new Vector3(0, .10f, 0), 0), new(EffectLibrary.Embers(.34f), 7, at + new Vector3(0, .16f, 0), 0)]) { burns.Advance(canvas.Time); burns.Draw(canvas.Scene); }
    }

    // White when they leave the fire, then orange, then red, and gone.
    private static readonly Mesh[] Sparks = [.. ((Vector3[])[new(11, 8.2f, 4.4f), new(9, 4.1f, .85f), new(5.6f, 1.45f, .16f), new(2.1f, .26f, .03f)]).Select(c => Solid.Box(new(1)).With(new PbrMaterial(new(0, 0, 0, 1), 0, 1, c)))];

    // What was burning goes up at once: sparks on arcs of their own, more to the side the blow went to, and a cloud of ash that takes the light with it.
    private static void Bursts(Canvas canvas, Vector3 at, Vector3 way, float t)
    {
        if (t > 3.2f) return;
        var all = Enumerable.Range(0, Sparks.Length).Select(_ => new List<Instance>()).ToArray(); const float air = 1.9f, down = 1.5f;
        for (int i = 0; i < 380; i++)
        {
            float D(int n) => SeededNoise.At(i, 120 + n); float life = .5f + 2.4f * D(1) * D(1); if (t > life) continue;
            float a = Tau * D(2), out_ = .6f + 2.6f * D(3); var speed = new Vector3(Cos(a) * out_, 2.2f + 6.5f * D(4), Sin(a) * out_) + way * (2.6f * D(5)); var from = at + new Vector3(.3f * Cos(a), .15f, .3f * Sin(a));
            Vector3 At(float s) => from + speed * ((1 - Exp(-air * s)) / air) - Vector3.UnitY * (down * s * s) + new Vector3(Sin(s * 5 + i), 0, Cos(s * 4 + i * 2)) * (.10f * s);
            var p = At(t); var q = At(Max(0, t - .030f)); var d = p - q; float l = d.Length(); if (l < .001f || p.Y < Ground.Height(p.X, p.Z)) continue;
            // Every third is only a point. The others are as long as they are quick.
            float thin = (.0009f + .0030f * D(6) * D(6) * D(6)) * (1 - .6f * t / life) + .0006f; bool point = i % 3 == 0; if (point) thin *= 1.5f; int glows = Math.Clamp((int)(t / life * 3.2f + 1.1f * D(8)), 0, 3);
            all[glows].Add(new(Matrix4x4.CreateScale(thin, point ? thin : Max(l * (.35f + .9f * D(7)), thin * 1.6f), thin) * Canvas.Upright(d / l) * Matrix4x4.CreateTranslation((p + q) / 2), Vector4.One));
        }
        for (int k = 0; k < all.Length; k++) if (all[k].Count > 0) canvas.Scene.Batches.Add(new(Sparks[k], [.. all[k]]) { Passes = RenderPass.Color });
        float glow = Exp(-t * 3.2f); if (glow > .01f) canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, .5f + t, 0), new Vector3(1, .42f, .12f) * (3.2f * glow), 11) with { Scatter = .4f });
    }
}
