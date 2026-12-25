using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Great;

/// <summary>What flies and falls in the den: the stones that it breaks out of the slope, needles under the tree where it sits, and the fire that dies and comes back.</summary>
internal static class Thrown
{
    private static readonly Mesh[] Rocks = [.. Enumerable.Range(0, 3).Select(Rock)];
    private static readonly Mesh Needle = Sliver();
    private static readonly PuffField Smoke = new(48, new() { Erosion = .8f, Translucency = .5f, Billows = 1.4f });

    /// <summary>A lump with broken faces: a ball, cut by a dozen planes, and rough where it lay in the earth.</summary>
    private static Mesh Rock(int kind)
    {
        const int rows = 26, columns = 40; var cuts = Enumerable.Range(0, 13).Select(i => (Way: Vector3.Normalize(new Vector3(SeededNoise.At(i, kind * 9 + 1) - .5f, SeededNoise.At(i, kind * 9 + 2) - .5f, SeededNoise.At(i, kind * 9 + 3) - .5f)), At: .66f + .24f * SeededNoise.At(i, kind * 9 + 4))).ToArray();
        Vector3 On(float u, float v)
        {
            var (s, c) = SinCos(u * Tau); var (r, y) = SinCos(v * PI); var way = new Vector3(c * r, y, s * r); float far = 1; foreach (var cut in cuts) { float d = Vector3.Dot(way, cut.Way); if (d > .05f) far = Min(far, cut.At / d); }
            return way * (far + .07f * (Grain.Cloud(way * 3.1f + new Vector3(kind * 4)) - .5f) + .035f * (Grain.Cloud(way * 11 + new Vector3(kind * 7)) - .5f)) * new Vector3(1, .78f, .9f);
        }
        var points = new List<Vertex>(); var corners = new List<uint>();
        for (int k = 0; k <= rows; k++) for (int i = 0; i <= columns; i++)
        {
            float u = i / (float)columns, v = k / (float)rows; var p = On(u, v); var a = On(u + .008f, v) - On(u - .008f, v); var b = On(u, Math.Min(1, v + .012f)) - On(u, Math.Max(0, v - .012f)); var n = Vector3.Cross(a, b); n = n.LengthSquared() < 1e-9f ? Vector3.Normalize(p) : Vector3.Normalize(n); if (Vector3.Dot(n, p) < 0) n = -n;
            // Earth sticks to one side of it, and the broken faces are paler.
            float earth = Grain.Smooth(.42f, .62f, Grain.Cloud(p * 2.3f + new Vector3(kind * 3 + 5))), tone = .75f + .5f * Grain.Cloud(p * 9); var c = Vector3.Lerp(new(.145f, .140f, .132f), new(.052f, .036f, .024f), earth) * tone; points.Add(new(p, n, new(c, 1), new(u, v)));
        }
        for (int k = 0; k < rows; k++) for (int i = 0; i < columns; i++) { uint a = (uint)(k * (columns + 1) + i), b = a + 1, c = a + columns + 1, d = c + 1; corners.AddRange([a, b, c, b, d, c]); }
        return new([.. points], [.. corners]) { Material = new PbrMaterial(Vector4.One, 0, .92f) };
    }

    /// <summary>A stout limb with a broken end, and a few stubs on it. It begins at the origin and grows along -Z, and one can lie on it.</summary>
    private static Mesh Bough()
    {
        var points = new List<Vertex>(); var corners = new List<uint>();
        void Limb(Vector3 from, Vector3 to, float thick, float thin, float sag, int seed)
        {
            const int rows = 14, columns = 14; uint first = (uint)points.Count; var along = Vector3.Normalize(to - from); var side = Vector3.Normalize(Vector3.Cross(along, Abs(along.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var up = Vector3.Cross(side, along);
            for (int k = 0; k <= rows; k++) for (int i = 0; i <= columns; i++)
            {
                float t = k / (float)rows; var (s, c) = SinCos(i * Tau / columns); var way = side * c + up * s; float ridge = Grain.Cloud(new Vector3(c * 3 + seed, s * 3, t * 2.2f)), r = float.Lerp(thick, thin, Sqrt(t)) * (.86f + .3f * ridge) * (k == rows ? .25f + .5f * SeededNoise.At(i % columns, seed) : 1);
                points.Add(new(Vector3.Lerp(from, to, t) - new Vector3(0, sag * Sin(t * PI), 0) + way * r, way, new(new Vector3(.082f, .058f, .044f) * (.45f + 1.1f * ridge), 1), new(i / (float)columns, t)));
            }
            for (uint k = 0; k < rows; k++) for (uint i = 0; i < columns; i++) { uint a = first + k * (columns + 1) + i, b = a + 1, c = a + columns + 1, d = c + 1; corners.AddRange([a, c, b, b, c, d]); }
        }
        Limb(new(0, -.10f, .25f), new(.05f, .06f, -1.5f), .115f, .055f, .05f, 3); Limb(new(.02f, -.04f, -.62f), new(.62f, .26f, -1.22f), .055f, .02f, .02f, 5); Limb(new(.0f, 0, -1.0f), new(-.34f, .20f, -1.42f), .036f, .014f, 0, 8);
        return new([.. points], [.. corners]) { Material = new PbrMaterial(Vector4.One, 0, .9f) };
    }
    private static readonly Mesh Limbs = Bough();

    private static Mesh Sliver()
    {
        Vertex P(float x, float y, float z) => new(new(x, y, z), Vector3.Normalize(new Vector3(.3f, .4f, 1)), new(.075f, .070f, .030f, 1), default); Vertex[] all = [P(-.0016f, 0, 0), P(.0016f, 0, 0), P(0, .055f, .006f), P(-.0016f, 0, -.001f), P(.0016f, 0, -.001f), P(0, .055f, .005f)];
        return new(all, [0, 1, 2, 4, 3, 5]) { Material = new PbrMaterial(Vector4.One, 0, .7f) };
    }

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        var ape = game.Ape; float now = canvas.Time;
        foreach (var s in ape.Stones)
        {
            float age = s.Age + canvas.Blend, spin = age * (s.Returned ? .31f : .17f); int kind = (int)(Abs(s.Speed.X) * 977) % 3;
            canvas.Scene.Batches.Add(new(Rocks[kind], [new(Matrix4x4.CreateScale(.27f) * Matrix4x4.CreateFromYawPitchRoll(spin * .4f, spin, .5f) * Matrix4x4.CreateTranslation(canvas.Between(s.Before, s.At)), Vector4.One)]));
        }
        if (game.Chapter != Chapter.Den) return;
        // Your dog lies across a bough, too high to jump.
        if (ape.Nest is { } nest) { var way = Vector3.Normalize((Valley.Den - nest) with { Y = 0 }); canvas.Scene.Batches.Add(new(Limbs, [new(Matrix4x4.CreateRotationY(Atan2(-way.X, -way.Z)) * Matrix4x4.CreateTranslation(nest - way * .5f - new Vector3(0, .07f, 0)), Vector4.One)])); }
        // It moved up there, and that comes down slowly.
        if (ape.Shed is { } shed && game.Tick - shed.Tick < 260)
        {
            var needles = new List<Instance>(); float since = game.Tick - shed.Tick + canvas.Blend;
            for (int i = 0; i < 130; i++)
            {
                float a = SeededNoise.At(i, 1), b = SeededNoise.At(i, 2), c = SeededNoise.At(i, 3), t = since - 70 * c; if (t < 0) continue;
                var at = shed.At + new Vector3((a - .5f) * 2.6f + .10f * Sin(t * .07f + i), .8f - (b * .8f) - t * (.021f + .016f * a), (SeededNoise.At(i, 4) - .5f) * 2.6f + .10f * Cos(t * .06f + i * 2)); float ground = Ground.Height(at.X, at.Z) + .01f; bool lies = at.Y < ground; if (lies) at.Y = ground;
                needles.Add(new(Matrix4x4.CreateScale(1 + .5f * b) * Matrix4x4.CreateFromYawPitchRoll(lies ? i : i + t * .09f, lies ? 1.5f : i * 2 + t * .05f, 0) * Matrix4x4.CreateTranslation(at), Vector4.One));
            }
            if (needles.Count > 0) canvas.Scene.Batches.Add(new(Needle, [.. needles]) { Passes = RenderPass.Color });
        }
        // Just before it comes, two eyes open up there.
        if (ape.Wakes) for (int s = 0; s < 2; s++) { var eye = Vector3.Lerp(ape.Motion.Was[ApeBones.Eye + s].Translation, ape.Motion.Now[ApeBones.Eye + s].Translation, canvas.Blend); canvas.Glow(eye + ape.Ahead * .06f, .026f); }
        if (game.Fire) return;
        // Embers under the ash. Your breath makes them bright, and at last a flame stands on them.
        var fire = Ground.On(ProjectGame.Embers, .12f); float heat = game.Kindled / (float)ProjectGame.Kindles, glow = .10f + .9f * heat * heat, breath = .8f + .2f * Sin(now * 5);
        canvas.Lights.Add(LocalLight.Point(fire + new Vector3(0, .28f, 0), new Vector3(1, .32f, .08f) * (glow * breath * 1.1f), 5 + 7 * heat));
        for (int i = 0; i < 9; i++) canvas.Glow(Matrix4x4.CreateScale(.028f + .022f * SeededNoise.At(i, 6) + .03f * heat) * Matrix4x4.CreateTranslation(fire + new Vector3(.34f * (SeededNoise.At(i, 7) - .5f), .03f * SeededNoise.At(i, 8), .34f * (SeededNoise.At(i, 9) - .5f))));
        Smoke.Clear(); for (int i = 0; i < 14; i++) { float t = (now * .22f + i / 14f) % 1; Smoke.Add(new(fire + new Vector3(.25f * Sin(i * 2.4f) * (.3f + t), .1f + 2.4f * t, .25f * Cos(i * 1.7f) * (.3f + t)), .10f + .5f * t, new(.42f, .40f, .40f), .16f * Min(1, t * 8) * (1 - t), SeededNoise.At(i, 5), 0, t, now)); } Smoke.Draw(canvas.Scene);
    }
}
