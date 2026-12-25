using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Great;

/// <summary>What flies and falls in the den: the stones that it breaks out of the slope, needles under the tree where it sits, and the fire that dies and comes back.</summary>
internal static class Thrown
{
    /// <summary>What a stone looks like: whole, its two halves with the fresh break, and the splinters.</summary>
    private static readonly ShaderMaterial Stony = Matter.Of("fieldstone", new Wear(.35f, .75f, .55f) { Relief = 1.3f, Uneven = .8f }, .5f);
    internal static readonly Mesh[] Rocks = [.. Enumerable.Range(0, 3).Select(k => Rock(k, 0))], Halves = [.. Enumerable.Range(0, 3).SelectMany(k => new[] { Rock(k, 1), Rock(k, -1) })], Shards = [.. Enumerable.Range(0, 4).Select(k => Rock(k + 5, 1))];
    private static readonly Mesh Needle = Sliver();
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    /// <summary>The bark of the cedars, for wood that does not sway. Its UV counts pictures, not metres.</summary>
    internal static readonly ShaderMaterial Bark = Matter.Of("cedar", new Wear(.2f, .1f)).With("picture", Woods.Picture(Files, "cedarbark")).With("facts", Woods.Facts(Files, "cedarbark")).With("weave", new Vector4(1, 1, 1.15f, 0));
    private static readonly PuffField Smoke = new(48, new() { Erosion = .8f, Translucency = .5f, Billows = 1.4f });

    /// <summary>A block that broke along flat faces, with worn edges. <paramref name="side"/> cuts it through and keeps one half. <paramref name="shade"/> makes the coarse copy that throws the shadow.</summary>
    internal static Mesh Rock(int kind, int side, Vector3? big = null, bool shade = false)
    {
        float Dice(int i, int n) => SeededNoise.At(i, kind * 9 + n); const int count = 13; const float worn = .030f;
        var cuts = Enumerable.Range(0, count).Select(i => { float y = 1 - (i + .5f) * 2 / count, a = i * 2.39996f + kind, r = Sqrt(1 - y * y); return (Way: Vector3.Normalize(new Vector3(Cos(a) * r, y, Sin(a) * r) + .6f * new Vector3(Dice(i, 1) - .5f, Dice(i, 2) - .5f, Dice(i, 3) - .5f)), At: .60f + .32f * Dice(i, 4)); }).ToList();
        if (side != 0) cuts.Add((Vector3.Normalize(new Vector3(.9f, .35f, .2f * (kind % 3 - 1))) * side, .04f)); int fresh = side == 0 ? -1 : cuts.Count - 1;
        // What is left of a plane when all the others have cut it.
        static List<Vector3> Face(List<(Vector3 Way, float At)> all, int me)
        {
            var (n, at) = all[me]; var u = Vector3.Normalize(Vector3.Cross(n, Abs(n.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var v = Vector3.Cross(n, u); List<Vector3> poly = [n * at + 4 * (u + v), n * at + 4 * (v - u), n * at - 4 * (u + v), n * at + 4 * (u - v)];
            for (int k = 0; k < all.Count && poly.Count > 2; k++)
            {
                if (k == me) continue; var next = new List<Vector3>(); for (int i = 0; i < poly.Count; i++) { Vector3 a = poly[i], b = poly[(i + 1) % poly.Count]; float da = Vector3.Dot(a, all[k].Way) - all[k].At, db = Vector3.Dot(b, all[k].Way) - all[k].At; if (da <= 0) next.Add(a); if (da < 0 != db < 0 && Abs(da - db) > 1e-7f) next.Add(Vector3.Lerp(a, b, da / (da - db))); } poly = next;
            }
            return poly;
        }
        // A narrow face along every edge, so that light catches on it.
        var faces = Enumerable.Range(0, cuts.Count).Select(i => Face(cuts, i)).ToArray(); var planes = cuts.ToList();
        for (int a = 0; a < cuts.Count; a++) for (int b = a + 1; b < cuts.Count; b++)
        {
            var both = faces[a].Where(p => Abs(Vector3.Dot(p, cuts[b].Way) - cuts[b].At) < 1e-4f).ToArray(); if (both.Length < 2) continue; var n = Vector3.Normalize(cuts[a].Way + cuts[b].Way); planes.Add((n, Vector3.Dot(both[0], n) - worn * (.6f + .9f * Dice(a * 17 + b, 5)) * (a == fresh || b == fresh ? .3f : 1)));
        }
        var points = new List<Vertex>(); var corners = new List<uint>(); var form = big ?? new Vector3(1.12f, .82f, .95f); float fine = shade ? 9 : big == null ? .10f : .07f;
        void Add(Vector3 p, int face)
        {
            var n = Vector3.Zero; for (int k = 0; k < planes.Count; k++) n += planes[k].Way * Exp(-Max(0, planes[k].At - Vector3.Dot(p, planes[k].Way)) / .007f); n = Vector3.Normalize(n); bool raw = face == fresh;
            // What the earth held is dark, what broke just now is pale.
            float earth = raw ? 0 : Grain.Smooth(.50f, .66f, Grain.Cloud(p * 2.1f + new Vector3(kind * 3 + 5))), rough = Grain.Cloud(p * 5 + new Vector3(kind * 4)) - .5f; var tint = raw ? new Vector3(.95f, .97f, 1) : Vector3.Lerp(new(.52f, .55f, .60f), new(.26f, .22f, .17f), earth); points.Add(new((p + n * (.06f * rough + (big == null ? 0 : .10f * (Grain.Cloud(p * 2.2f + new Vector3(kind)) - .5f) + .018f * (Grain.Cloud(p * 17) - .5f)))) * form, Vector3.Normalize(n / form), new(tint, 1), default));
        }
        void Split(Vector3 a, Vector3 b, Vector3 c, int face, int deep)
        {
            // The longest side in the middle, until all are short.
            float ab = Vector3.Distance(a, b), bc = Vector3.Distance(b, c), ca = Vector3.Distance(c, a), most = Max(ab, Max(bc, ca)); if (deep == 0 || most < fine) { uint at = (uint)points.Count; Add(a, face); Add(b, face); Add(c, face); corners.AddRange([at, at + 1, at + 2]); return; }
            if (most == ab) { var m = (a + b) / 2; Split(a, m, c, face, deep - 1); Split(m, b, c, face, deep - 1); } else if (most == bc) { var m = (b + c) / 2; Split(a, b, m, face, deep - 1); Split(a, m, c, face, deep - 1); } else { var m = (c + a) / 2; Split(a, b, m, face, deep - 1); Split(m, b, c, face, deep - 1); }
        }
        for (int f = 0; f < planes.Count; f++) { var poly = Face(planes, f); if (poly.Count < 3) continue; var middle = poly.Aggregate(Vector3.Zero, (a, b) => a + b) / poly.Count; for (int i = 0; i < poly.Count; i++) Split(middle, poly[i], poly[(i + 1) % poly.Count], f, 9); }
        return Matter.Dress(new([.. points], [.. corners]), Stony, kind);
    }

    /// <summary>A piece of a tree along points with their thickness. A <paramref name="burnt"/> one has been in the fire with its first end.</summary>
    internal static void Limb(List<Vertex> points, List<uint> corners, int seed, float burnt, params Vector4[] way)
    {
        const int each = 7, columns = 18; int rows = (way.Length - 1) * each; uint first = (uint)points.Count; float along = 0; Vector4 Spot(float t) { int i = Math.Min((int)t, way.Length - 2); float f = t - i; Vector4 a = way[Math.Max(i - 1, 0)], b = way[i], c = way[i + 1], d = way[Math.Min(i + 2, way.Length - 1)]; return .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f); }
        for (int k = 0; k <= rows; k++)
        {
            float t = k / (float)each; var here = Spot(t); var at = here.AsVector3(); var go = Vector3.Normalize(Spot(Min(t + .05f, way.Length - 1)).AsVector3() - Spot(Max(t - .05f, 0)).AsVector3()); var right = Vector3.Normalize(Vector3.Cross(go, new Vector3(.2f, .3f, 1))); var up = Vector3.Cross(right, go); if (k > 0) along += Vector3.Distance(at, Spot(t - 1f / each).AsVector3());
            for (int i = 0; i <= columns; i++)
            {
                var (s, c) = SinCos(i % columns * Tau / columns); float lump = Grain.Cloud(new Vector3(c * 1.6f + seed, s * 1.6f, along * 2.2f)), r = here.W * (.84f + .32f * lump); var out_ = right * c + up * s;
                float light = (.6f + .4f * Min(1, .7f + .5f * out_.Y)) * (1 - burnt * Grain.Smooth(.35f, .75f, 1 - (float)k / rows + .3f * (lump - .5f))); points.Add(new(at + out_ * r, out_, new(light, light, light, 1), new(i / (float)columns * Max(1, Round(here.W * 7)), -along / 1.1f)));
            }
        }
        if (burnt > 0) for (int end = 0; end < 2; end++)
        {
            // The cut ends of a log.
            uint ring = first + (uint)(end * rows * (columns + 1)), hub = (uint)points.Count; var here = Spot(end * (way.Length - 1)).AsVector3(); var face = Vector3.Normalize(here - Spot(end == 0 ? .1f : way.Length - 1.1f).AsVector3()); points.Add(new(here, face, end == 0 ? new(.05f, .05f, .05f, 1) : new(2.6f, 2.0f, 1.4f, 1), new(.5f, .5f)));
            for (uint i = 0; i <= columns; i++) { var v = points[(int)(ring + i)]; points.Add(v with { Normal = face, Color = points[(int)hub].Color, UV = new(.5f + .05f * Cos(i * Tau / columns), .5f + .05f * Sin(i * Tau / columns)) }); } for (uint i = 0; i < columns; i++) corners.AddRange(end == 0 ? [hub, hub + 2 + i, hub + 1 + i] : [hub, hub + 1 + i, hub + 2 + i]);
        }
        for (uint k = 0; k < rows; k++) for (uint i = 0; i < columns; i++) { uint a = first + k * (columns + 1) + i, b = a + 1, c = a + columns + 1, d = c + 1; corners.AddRange([a, c, b, b, c, d]); }
    }

    /// <summary>Where the trunk forks: a thick limb grows out of it, bends up and divides. The origin is the face of the trunk, and it grows along -Z. One can lie on it.</summary>
    private static Mesh Fork()
    {
        var points = new List<Vertex>(); var corners = new List<uint>();
        void Limb(int seed, params Vector4[] way) => Thrown.Limb(points, corners, seed, 0, way);
        Limb(3, new(0, -1.35f, .22f, .07f), new(0, -.85f, .14f, .15f), new(0, -.42f, .04f, .20f), new(0, -.12f, -.20f, .165f), new(.05f, .02f, -.52f, .135f), new(.26f, .34f, -.88f, .10f), new(.36f, .95f, -1.12f, .075f), new(.30f, 1.75f, -1.20f, .05f), new(.36f, 2.7f, -1.32f, .018f));
        Limb(5, new(.03f, -.02f, -.42f, .10f), new(-.14f, .16f, -.80f, .085f), new(-.46f, .44f, -1.20f, .06f), new(-.62f, 1.0f, -1.46f, .042f), new(-.95f, 1.6f, -1.60f, .012f));
        Limb(8, new(.30f, .60f, -1.0f, .035f), new(.62f, .80f, -1.12f, .026f), new(.95f, 1.18f, -1.10f, .008f)); Limb(9, new(-.42f, .40f, -1.15f, .03f), new(-.52f, .44f, -1.55f, .02f), new(-.40f, .62f, -1.95f, .006f)); Limb(11, new(.33f, 1.5f, -1.17f, .03f), new(.05f, 1.8f, -1.30f, .02f), new(-.10f, 2.3f, -1.32f, .005f)); Limb(12, new(.02f, -.25f, -.10f, .03f), new(.28f, -.28f, -.26f, .022f), new(.40f, -.22f, -.34f, .015f));
        return new([.. points], [.. corners]) { Shading = Bark };
    }
    private static readonly Mesh Forked = Fork();

    private static Mesh Sliver()
    {
        Vertex P(float x, float y, float z) => new(new(x, y, z), Vector3.Normalize(new Vector3(.3f, .4f, 1)), new(.075f, .070f, .030f, 1), default); Vertex[] all = [P(-.0016f, 0, 0), P(.0016f, 0, 0), P(0, .055f, .006f), P(-.0016f, 0, -.001f), P(.0016f, 0, -.001f), P(0, .055f, .005f)];
        return new(all, [0, 1, 2, 4, 3, 5]) { Material = new PbrMaterial(Vector4.One, 0, .7f) };
    }

    private const float Size = .30f;
    private static readonly PuffField Dust = new(64, new() { Erosion = .7f, Translucency = .3f, Billows = 1.2f });

    /// <summary>A stone has broken: half of it drops where your blade was, splinters jump, and dust hangs there for a second.</summary>
    private static void Fall(Canvas canvas, Break b, float t)
    {
        // Thrown up, it falls, jumps once and lies.
        (Vector3 At, float Turned) Way(int i, Vector3 speed, float size)
        {
            const float g = Ape.Gravity; var at = b.At + speed * t; at.Y -= g * t * t / 2; float floor = Ground.Height(at.X, at.Z) + size * .5f; if (at.Y > floor) return (at, t);
            float drop = b.At.Y - floor, lands = (speed.Y + Sqrt(Max(0, speed.Y * speed.Y + 2 * g * drop))) / g, up = .28f * (g * lands - speed.Y), after = t - lands, hop = Min(after, 2 * up / g); at = b.At + speed * lands + speed * .4f * hop; at.Y = Ground.Height(at.X, at.Z) + size * .5f + Max(0, up * hop - g * hop * hop / 2); return (at, lands + hop * .5f);
        }
        void Piece(Mesh mesh, int i, Vector3 speed, float size, float tint) { var (at, turned) = Way(i, speed, size); float fade = Math.Clamp((900 - t) / 60, 0, 1); canvas.Scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromYawPitchRoll(i + turned * .07f, i * 2 + turned * .19f, i * 3) * Matrix4x4.CreateTranslation(at - new Vector3(0, (1 - fade) * size * 1.6f, 0)), new(tint, tint, tint, 1))])); }
        float D(int i, int n) => SeededNoise.At(i + (int)(b.Tick & 1023), n) - .5f; var back = b.Speed;
        if (b.Half) Piece(Halves[b.Kind * 2 + 1], 1, new Vector3(-back.X * .05f + .03f * D(0, 1), -.012f, -back.Z * .05f + .03f * D(0, 2)), Size, 1); else { Piece(Halves[b.Kind * 2], 1, new Vector3(back.X * .10f + .04f * D(0, 1), -.006f, back.Z * .10f + .04f * D(0, 2)), Size * .8f, 1); Piece(Halves[b.Kind * 2 + 1], 2, new Vector3(back.X * .05f + .05f * D(1, 1), -.018f, back.Z * .05f + .05f * D(1, 2)), Size * .7f, 1); }
        for (int i = 0; i < 14; i++) Piece(Shards[i & 3], i + 3, back * (.10f + .16f * (D(i, 3) + .5f)) + new Vector3(.13f * D(i, 4), .015f + .07f * (D(i, 5) + .5f), .13f * D(i, 6)), .025f + .06f * (D(i, 7) + .5f) * (D(i, 8) + .5f), 1.1f);
        if (t > 70) return;
        Dust.Clear(); for (int i = 0; i < 16; i++) { float out_ = 1 - Exp(-t * .09f); Dust.Add(new(b.At + new Vector3(D(i, 10), D(i, 11) + .1f, D(i, 12)) * (1.5f * out_) + back * (1.6f * out_ * (D(i, 13) + .5f)) - new Vector3(0, .004f * t, 0), .08f + .34f * out_, new(.40f, .37f, .33f), .34f * (1 - t / 70) * Min(1, t / 3), D(i, 14) + .5f, 0, t / 70, canvas.Time)); } Dust.Draw(canvas.Scene);
    }

    private static readonly House Straw = new("great-hat", (shell, _, _) => Things.Hat(shell), 1);

    /// <summary>It moved up there, and that comes down slowly.</summary>
    private static void Needles(Canvas canvas, Vector3 from, float since)
    {
        if (since is < 0 or > 260) return; var needles = new List<Instance>();
        for (int i = 0; i < 130; i++)
        {
            float a = SeededNoise.At(i, 1), b = SeededNoise.At(i, 2), c = SeededNoise.At(i, 3), t = since - 70 * c; if (t < 0) continue;
            var at = from + new Vector3((a - .5f) * 2.6f + .10f * Sin(t * .07f + i), .8f - (b * .8f) - t * (.021f + .016f * a), (SeededNoise.At(i, 4) - .5f) * 2.6f + .10f * Cos(t * .06f + i * 2)); float ground = Ground.Height(at.X, at.Z) + .01f; bool lies = at.Y < ground; if (lies) at.Y = ground;
            needles.Add(new(Matrix4x4.CreateScale(1 + .5f * b) * Matrix4x4.CreateFromYawPitchRoll(lies ? i : i + t * .09f, lies ? 1.5f : i * 2 + t * .05f, 0) * Matrix4x4.CreateTranslation(at), Vector4.One));
        }
        if (needles.Count > 0) canvas.Scene.Batches.Add(new(Needle, [.. needles]) { Passes = RenderPass.Color });
    }

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        var ape = game.Ape; float now = canvas.Time;
        foreach (var s in ape.Stones)
        {
            float age = s.Age + canvas.Blend, spin = age * (s.Returned ? .31f : .17f); int kind = s.Kind;
            canvas.Scene.Batches.Add(new(s.Returned ? Halves[kind * 2] : Rocks[kind], [new(Matrix4x4.CreateScale(Size) * Matrix4x4.CreateFromYawPitchRoll(spin * .4f, spin, .5f) * Matrix4x4.CreateTranslation(canvas.Between(s.Before, s.At)), Vector4.One)]));
        }
        foreach (var b in ape.Breaks) Fall(canvas, b, game.Tick - b.Tick + canvas.Turns);
        foreach (var d in ape.Decoys)
        {
            float t = game.Tick - d.Tick + canvas.Turns; if (t > 3600) continue; float lies = Math.Clamp(t / d.Flies, 0, 1); var at = d.At(t) + new Vector3(0, d.Hat ? .20f * Math.Clamp(t / d.Flies, 0, 1) + .03f : .05f, 0);
            if (d.Hat) Straw.Draw(canvas, Matrix4x4.CreateTranslation(0, 0, -.02f) * Matrix4x4.CreateRotationX(-1.45f) * Matrix4x4.CreateRotationZ(.7f * (1 - lies)) * Matrix4x4.CreateRotationY(Min(t, d.Flies) * .34f) * Matrix4x4.CreateTranslation(at));
            else canvas.Scene.Batches.Add(new(Rocks[1], [new(Matrix4x4.CreateScale(.17f) * Matrix4x4.CreateFromYawPitchRoll(Min(t, d.Flies) * .1f, Min(t, d.Flies) * .2f, .4f) * Matrix4x4.CreateTranslation(at + new Vector3(0, .04f, 0)), Vector4.One)]));
            Needles(canvas, d.To + new Vector3(0, 3, 0), t - d.Flies);
        }
        if (ape.Hunts && ape.Lift > 1)
        {
            // The moon stands behind it and draws the edge of its mane. This light is for the ape alone.
            var heart = canvas.Between(ape.Before[(int)Part.Chest].A, ape.Heart); var back = Vector3.Normalize((heart - canvas.Eye) with { Y = 0 }); canvas.Lights.Add(LocalLight.Point(heart + back * 1.5f + new Vector3(back.Z * .9f, 1.5f, -back.X * .9f), new Vector3(.52f, .70f, 1) * .85f, 4.2f) with { Layers = 2, Scatter = 0 });
        }
        if (ape.Shed is { } sheds) Needles(canvas, sheds.At, game.Tick - sheds.Tick + canvas.Turns);
        // Just before it comes, and while it looks at your light, two eyes open up there.
        if (ape.Wakes) for (int s = 0; s < 2; s++) { var eye = Vector3.Lerp(ape.Motion.Was[ApeBones.Eye + s].Translation, ape.Motion.Now[ApeBones.Eye + s].Translation, canvas.Blend); canvas.Glow(eye + ape.Ahead * .06f, ape.Hunts ? .020f : .026f); }
        if (game.Chapter != Chapter.Den) return;
        // Your dog lies in the fork of a tree, too high to jump. The moon comes through the crown there, so that one sees who it is.
        if (ape.Nest is { } dog && ape.Prey != null)
        {
            // It stands behind the dog, so that only the edge of its back has moon.
            var open = Vector3.Normalize((dog - Valley.Den) with { Y = 0 }) * 2.6f + new Vector3(.8f, 5.2f, 0);
            canvas.Lights.Add(LocalLight.Spot(dog + open, new Vector3(1, .74f, .58f) * .075f, 11, Vector3.Normalize(-open), .04f, .30f) with { Falloff = 0, Scatter = 0 });
        }
        if (ape.Nest is { } nest) { var way = Vector3.Normalize((Valley.Den - nest) with { Y = 0 }); canvas.Scene.Batches.Add(new(Forked, [new(Matrix4x4.CreateRotationY(Atan2(-way.X, -way.Z)) * Matrix4x4.CreateTranslation(nest - way * .5f), Vector4.One)])); }
        if (game.Fire) return;
        // Embers under the ash. Your breath makes them bright, and at last a flame stands on them.
        var fire = Ground.On(ProjectGame.Embers, .12f); float heat = game.Kindled / (float)ProjectGame.Kindles, glow = .10f + .9f * heat * heat, breath = .8f + .2f * Sin(now * 5);
        canvas.Lights.Add(LocalLight.Point(fire + new Vector3(0, .22f, 0), new Vector3(1, .32f, .08f) * (glow * breath * .8f), 5 + 7 * heat) with { Scatter = .25f });
        for (int i = 0; i < 26; i++) { float size = (.007f + .010f * SeededNoise.At(i, 6)) * (.7f + .3f * Sin(now * 3 + i * 1.7f) + 1.1f * heat), a = i * 2.4f, r = .27f * Sqrt(SeededNoise.At(i, 7)); canvas.Glow(Matrix4x4.CreateScale(size * 1.5f, size * .7f, size) * Matrix4x4.CreateRotationY(a) * Matrix4x4.CreateTranslation(fire + new Vector3(r * Cos(a), -.055f - .10f * r * r / .07f * .5f, r * Sin(a)))); }
        Smoke.Clear(); for (int i = 0; i < 14; i++) { float t = (now * .22f + i / 14f) % 1; Smoke.Add(new(fire + new Vector3(.25f * Sin(i * 2.4f) * (.3f + t), .1f + 2.4f * t, .25f * Cos(i * 1.7f) * (.3f + t)), .10f + .5f * t, new(.42f, .40f, .40f), .16f * Min(1, t * 8) * (1 - t), SeededNoise.At(i, 5), 0, t, now)); } Smoke.Draw(canvas.Scene);
    }
}
