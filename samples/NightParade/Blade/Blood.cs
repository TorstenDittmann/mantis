using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Blade;

/// <summary>A blow of yours that landed: when, where, which way the steel went, and how hard. Whoever draws a foe may bend it by the last one.</summary>
internal readonly record struct Landed(long Tick, Vector3 At, Vector3 Way, float Force, bool Heavy, bool Dry = false, Coat Coat = Coat.None);

/// <summary>A stroke in the rain: where the blade was in the middle of it, which way it went, and which way it pointed.</summary>
internal readonly record struct Rinsed(long Tick, Vector3 Hilt, Vector3 Tip, Vector3 Way, Vector3 Out, float Much = 1);

/// <summary>What a blow throws: drops that fly with the steel, fall, and lie where they fell until the hunt has moved on.</summary>
internal static class Blood
{
    private const int Lies = 60 * 40;
    private static readonly PbrMaterial Wet = new(Vector4.One, 0, .27f), Dry = new(Vector4.One, 0, .34f);
    // Round in front, and drawn out thin behind.
    private static readonly Mesh Drop = Solid.Turned([new(0, -1.5f), new(.10f, -1.1f), new(.27f, -.55f), new(.62f, .05f), new(.80f, .42f), new(.66f, .76f), new(.34f, .95f), new(0, 1)], 8).With(Wet), Spot = Solid.Sphere(1, 11, 4).With(Dry);
    private static readonly Dictionary<Landed, One[]> Known = [];
    /// <summary>One drop: how it flies, how large it is, and when and where it meets the ground.</summary>
    private readonly record struct One(Vector3 From, Vector3 Way, float Size, float Lands, Vector3 Rest, Vector3 Up, float Turn);

    private static One[] Throw(Landed b, Vector3 eye)
    {
        // It leaves the coat on the side that you see, with the steel and a little toward you. A blade that is shaken throws it where it goes.
        var seen = Vector3.Normalize(eye - b.At); bool cut = b.Force >= 3; var way0 = cut ? Vector3.Normalize(b.Way with { Y = MathF.Max(b.Way.Y, -.15f) } + seen * .55f + new Vector3(0, .35f, 0)) : b.Way; var from = cut ? b.At + seen * .11f : b.At;
        int n = b.Force < 3 ? 26 : b.Heavy ? 170 : 110; var all = new One[n]; float hard = 1 + b.Force * .05f; var lift = Vector3.Normalize(Vector3.UnitY + seen * .5f);
        for (int i = 0; i < n; i++)
        {
            float R(int k) => (SeededNoise.Hash((int)b.Tick, i, k) & 0xffff) / 65535f;
            var round = new Vector3(R(1) * 2 - 1, R(2) * 2 - 1, R(3) * 2 - 1); float quick = R(4), large = R(6) * R(7);
            // Most tears off the sheet, each on its own arc, and the large drops are slow. The rest wells out and falls close by.
            var way = i % 4 == 0 ? round * .7f + new Vector3(0, .4f, 0) : Vector3.Normalize(way0 + lift * (cut ? .9f * R(5) : 0) + round * .22f) * ((.9f + 4.4f * quick * quick) * hard * (1 - .55f * large)) + round * .25f;
            all[i] = Fall(from + round * .02f, way, (.0010f + .0062f * large * large + .0016f * R(9)), R(8));
        }
        return all;
    }

    // In the first moment it is one sheet that hangs on the edge of the blade. It opens like a fan, thins, and is torn into strands.
    private const float Torn = .10f;
    private static void Sheet(List<Instance> fly, Landed b, Vector3 eye, float t, Vector4 red)
    {
        var seen = Vector3.Normalize(eye - b.At); var way = Vector3.Normalize(b.Way with { Y = MathF.Max(b.Way.Y, -.15f) } + seen * .35f); var up = Vector3.Normalize(Vector3.UnitY + seen * .5f); up = Vector3.Normalize(up - way * Vector3.Dot(up, way)); var flat = Vector3.Cross(way, up);
        const int Pieces = 34; float torn = t / Torn, open = b.Heavy ? 1.25f : 1;
        for (int i = 0; i < Pieces; i++)
        {
            float R(int k) => (SeededNoise.Hash((int)b.Tick, 900 + i, k) & 0xffff) / 65535f;
            float turn = (i / (Pieces - 1f) * .95f - .12f) * open + .05f * (R(1) - .5f); var (sin, cos) = MathF.SinCos(turn); var dir = way * cos + up * sin; float far = .03f + (1.1f + 3.2f * R(2) * R(4)) * t, half = far * (.55f - .35f * torn);
            float wide = (far * .95f * open / Pieces * (.7f + .9f * R(5)) + .0025f) * MathF.Max(.04f, 1 - torn * (.7f + .6f * R(3))); var side = Vector3.Cross(flat, dir); var at = b.At + seen * .10f + dir * (far * (.60f + .40f * torn)) - new Vector3(0, 4.9f * t * t, 0);
            fly.Add(new(new Matrix4x4(side.X * wide, side.Y * wide, side.Z * wide, 0, dir.X * half, dir.Y * half, dir.Z * half, 0, flat.X * .0016f, flat.Y * .0016f, flat.Z * .0016f, 0, at.X, at.Y, at.Z, 1), red));
        }
    }

    // Where it meets the ground.
    private static One Fall(Vector3 at, Vector3 way, float size, float turn)
    {
        float t = .05f; var p = at; for (; t < 2; t += .02f) { p = at + way * t - new Vector3(0, 4.9f * t * t, 0); if (p.Y <= Ground.Height(p.X, p.Z)) break; }
        float h = Ground.Height(p.X, p.Z), dx = Ground.Height(p.X + .1f, p.Z) - h, dz = Ground.Height(p.X, p.Z + .1f) - h;
        return new(at, way, size, t, new(p.X, h + .003f, p.Z), Vector3.Normalize(new(-dx, .1f, -dz)), turn * MathF.Tau);
    }

    // The rain on a blade leaves it during the stroke, first at the point, and hangs in the air as a fan. It is only water, so nothing of it stays.
    private static void Rain(Canvas canvas, Rinsed b, float since)
    {
        if (since is < 0 or > .8f) return; const int Drops = 90; var all = new List<Instance>(Drops); var way = b.Way / MathF.Max(b.Way.Length(), .001f);
        for (int i = 0; i < Drops; i++)
        {
            float R(int k) => (SeededNoise.Hash((int)b.Tick, 700 + i, k) & 0xffff) / 65535f;
            float along = 1 - .75f * R(1) * R(1), t = since - .05f * R(2); if (t < 0) continue;
            var go = way * ((3.2f + 4.5f * R(3)) * along) + new Vector3(R(4) - .5f, R(5) * 1.3f - .15f, R(6) - .5f) * 1.1f + b.Out * (1.2f * R(7)); var at = Vector3.Lerp(b.Hilt, b.Tip, along) + go * t - new Vector3(0, 4.9f * t * t, 0);
            var now = go - new Vector3(0, 9.8f * t, 0); float fast = now.Length(), thin = (.0011f + .0016f * R(8) * R(8)) * (1 - since / .8f); if (at.Y < Ground.Height(at.X, at.Z)) continue;
            all.Add(new(Matrix4x4.CreateScale(thin, .004f + fast * .006f, thin) * Canvas.Upright(now / MathF.Max(fast, .01f)) * Matrix4x4.CreateTranslation(at), new(.80f, .85f, .90f, 1)));
        }
        if (all.Count > 0) canvas.Scene.Batches.Add(new(Drop, [.. all]) { Id = "rinse", Passes = RenderPass.Color });
    }

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        var fly = new List<Instance>(); var lie = new List<Instance>(); var red = new Vector4(.055f, .0024f, .0021f, 1);
        if (game.Hunter.Rinse is { } wet) Rain(canvas, wet, (game.Tick - wet.Tick + canvas.Turns) / 60);
        foreach (var b in (game.Hunter.Shed is { } shed ? game.Hunter.Blows.Append(shed) : game.Hunter.Blows).Concat(game.Hunter.Bow.Hits))
        {
            if (b.Dry) continue; float t = (game.Tick - b.Tick + canvas.Turns) / 60; if (t < 0 || t * 60 > Lies) continue;
            if (!Known.TryGetValue(b, out var all)) { if (Known.Count > 40) Known.Clear(); Known[b] = all = Throw(b, game.Hunter.Eyes); }
            if (t < Torn && b.Force >= 3) Sheet(fly, b, game.Hunter.Eyes, t, red);
            foreach (var d in all)
                if (t < d.Lands)
                {
                    var now = d.Way - new Vector3(0, 9.8f * t, 0); float speed = now.Length(), length = d.Size * (1.1f + MathF.Min(2.6f, speed * .55f)), thin = d.Size * .80f / MathF.Sqrt(1 + speed * .16f);
                    fly.Add(new(Matrix4x4.CreateScale(thin, length, thin) * Canvas.Upright(now / MathF.Max(speed, .01f)) * Matrix4x4.CreateTranslation(d.From + d.Way * t - new Vector3(0, 4.9f * t * t, 0)), red));
                }
                else
                {
                    float wide = d.Size * 3.4f * MathF.Min(1, .5f + (t - d.Lands) * 6), old = MathF.Min(1, (t - d.Lands) / 20);
                    lie.Add(new(Matrix4x4.CreateScale(wide * 1.5f, .0035f, wide) * Matrix4x4.CreateRotationY(d.Turn) * Canvas.Upright(d.Up) * Matrix4x4.CreateTranslation(d.Rest), red with { X = .050f - .028f * old }));
                }
        }
        if (fly.Count > 0) canvas.Scene.Batches.Add(new(Drop, [.. fly]) { Id = "blood", Passes = RenderPass.Color }); if (lie.Count > 0) canvas.Scene.Batches.Add(new(Spot, [.. lie]) { Id = "spots", Passes = RenderPass.Color });
    }
}
