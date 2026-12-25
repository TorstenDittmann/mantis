using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The three places of the way out where the roof is cracked. The makers propped it with arches of stone. Their crowns have sunk, dust trickles out of the
/// joints, and one stone at the right is split: there the dynamite goes in. Then its own stones come down first, and slate from above fills the tunnel.
/// </summary>
internal sealed class CrackedRoof
{
    private static Path Way => Burrows.Out;
    /// <summary>A stone of an arch in the frame of the way: x to the right, y up.</summary>
    private readonly record struct Stone(float X, float Y, float Turn, Vector3 Half, float Raw, bool Post);
    // The posts, the haunches and the sunken crown. The second stone at the right is split at the height of a hand.
    private static readonly Stone[] Stones =
    [
        new(-2.36f, .20f, 0, new(.46f, .77f, .57f), .3f, true), new(-2.33f, 1.47f, .02f, new(.42f, .48f, .52f), .2f, true), new(-2.37f, 2.45f, -.02f, new(.43f, .47f, .55f), 1.6f, true),
        new(2.36f, .17f, 0, new(.46f, .75f, .57f), .3f, true), new(2.32f, 1.14f, -.03f, new(.43f, .22f, .54f), .7f, true), new(2.36f, 1.70f, .10f, new(.43f, .27f, .53f), .7f, true), new(2.38f, 2.43f, .04f, new(.43f, .46f, .55f), .4f, true),
        new(-2.02f, 3.38f, -.42f, new(.45f, .46f, .54f), .3f, false), new(-1.32f, 4.02f, -1.02f, new(.45f, .42f, .52f), .5f, false),
        new(2.00f, 3.36f, .47f, new(.45f, .45f, .54f), .5f, false), new(1.27f, 3.90f, 1.12f, new(.45f, .41f, .56f), 1.8f, false),
        new(-.62f, 4.16f, .07f, new(.36f, .48f, .54f), .6f, false), new(.06f, 3.84f, -.14f, new(.33f, .52f, .58f), 2.4f, false), new(.68f, 4.06f, -.22f, new(.31f, .46f, .53f), .8f, false),
    ];
    private static Marks.Block Put(int i, in Stone p)
    {
        float s = Burrows.Arches[i]; Vector3 right = Way.Right(s), way = -Way.Way(s); var (sin, cos) = SinCos(p.Turn); var x = Scale(right, cos) + new Vector3(0, sin, 0); var y = Scale(right, -sin) + new Vector3(0, cos, 0);
        return new(Way.At(s) + Scale(right, p.X) + new Vector3(0, p.Y, 0), x, y, way, p.Half, p.Raw);
    }

    /// <summary>What a boot, a shoulder or a head can run into.</summary>
    public static void Lay(Level level)
    {
        for (int i = 0; i < Burrows.Arches.Length; i++) foreach (var p in Stones) { var b = Put(i, p); level.Solid([RigidShape.Box(b.Half)], b.At, Quaternion.CreateFromRotationMatrix(new(b.X.X, b.X.Y, b.X.Z, 0, b.Y.X, b.Y.Y, b.Y.Z, 0, b.Z.X, b.Z.Y, b.Z.Z, 0, 0, 0, 0, 1)), Stuff.Stone); }
    }

    // ---- The picture

    private Mesh[][]? _stones; private readonly ParticleEmitter?[] _trickle = new ParticleEmitter?[3], _cloud = new ParticleEmitter?[3], _roll = new ParticleEmitter?[6], _sparks = new ParticleEmitter?[3], _sand = new ParticleEmitter?[3]; private ParticleEmitter? _burst, _crumbs, _breath;
    private static readonly ParticleEffect Trickle = new() { Capacity = 700, Rate = 460, Lifetime = new(.7f, 1.25f), Shape = ParticleShape.Box, ShapeSize = new(.55f, .03f, .10f), Direction = -Vector3.UnitY, Spread = .05f, Speed = new(.1f, .6f), Gravity = new(0, -5.2f, 0), Size = new(.008f, .026f), Opacity = new(.9f, .8f, .55f, 0), StartColor = new(.17f, .17f, .16f), EndColor = new(.17f, .17f, .16f), Look = ParticleLook.Lit };
    private static readonly ParticleEffect Cloud = new() { Capacity = 260, Rate = 90, Duration = 1.7f, Bursts = [new(0, 40)], Lifetime = new(2.2f, 6.5f), Shape = ParticleShape.Box, ShapeSize = new(2, 1.8f, 1.2f), Direction = Vector3.UnitY, Spread = 1.5f, Speed = new(1.5f, 8), Gravity = new(0, -.25f, 0), Drag = 1.5f, Size = new(1.2f, 2.8f), SizeCurve = new(.4f, 1, 1.6f, 2.2f), Opacity = new(.55f, .42f, .2f, 0), StartColor = new(.06f, .06f, .057f), EndColor = new(.045f, .045f, .043f), Look = ParticleLook.Puff };

    // The wave of dust that the fall pushes along the tunnel, to both sides.
    private static readonly ParticleEffect Roll = Cloud with { Capacity = 220, Rate = 70, Duration = 1.5f, Bursts = [new(0, 24)], Shape = ParticleShape.Box, ShapeSize = new(1.7f, 1.2f, .4f), Spread = .45f, Speed = new(5, 12), Drag = 1.7f, Lifetime = new(2.5f, 5.5f), Opacity = new(.0f, .34f, .20f, 0), StartColor = new(.008f, .008f, .0077f), EndColor = new(.007f, .007f, .0067f) };
    private static readonly ParticleEffect Sparks = new() { Capacity = 90, Rate = 130, Lifetime = new(.12f, .42f), Shape = ParticleShape.Sphere, ShapeSize = new(.01f, .01f, .01f), Direction = Vector3.UnitY, Spread = 2.6f, Speed = new(.6f, 2.6f), Gravity = new(0, -4, 0), Size = new(.006f, .018f), Opacity = new(1, 1, .8f, 0), StartColor = new(6, 3.4f, 1.1f), EndColor = new(3, .8f, .1f), Look = ParticleLook.Glow };
    // Warm wet air that comes through the gap into the cold, in two strokes.
    private static readonly ParticleEffect Breath = new() { Capacity = 90, Rate = 0, Duration = 1.9f, Bursts = [new(.45f, 26), new(1.4f, 22)], Lifetime = new(.9f, 1.9f), Shape = ParticleShape.Box, ShapeSize = new(.30f, .10f, .05f), Direction = Vector3.UnitZ, Spread = .35f, Speed = new(.5f, 1.7f), Gravity = new(0, .18f, 0), Drag = 1.6f, Size = new(.22f, .5f), SizeCurve = new(.35f, .8f, 1.3f, 1.8f), Opacity = new(0, .16f, .08f, 0), StartColor = new(.012f, .017f, .013f), EndColor = new(.008f, .011f, .009f), Look = ParticleLook.Puff };
    private static readonly Slate[] Rim = [.. Edge()];
    private static IEnumerable<Slate> Edge()
    {
        var random = new Mason(919); const int n = 11; for (int k = 0; k < n; k++) { var (sin, cos) = SinCos((k + .7f * random.Next()) * MathF.Tau / n); float square = 1 / MathF.Max(MathF.Abs(sin), MathF.Abs(cos)), big = .34f + .42f * random.Next(), reach = big * (.40f + .16f * random.Next()); yield return new((int)(random.Next() * 9) % 9, new(cos * (GapWide / 2 * square * .92f + reach), sin * (GapTall / 2 * square * .95f + reach * .8f), -.12f + .14f * random.Next()), big, random.Next() * 6.28f, 0); }
    }
    private static readonly Mesh Stick = Turned();
    // A stick of dynamite of one metre across and high, with a rolled edge.
    private static Mesh Turned()
    {
        const int n = 18; (float R, float Y, float Up)[] cut = [(0, .5f, 1), (.40f, .5f, 1), (.48f, .49f, .7f), (.5f, .47f, 0), (.5f, -.47f, 0), (.48f, -.49f, -.7f), (.40f, -.5f, -1), (0, -.5f, -1)]; var v = new List<Vertex>(); var o = new List<uint>();
        foreach (var (r, y, up) in cut) for (int k = 0; k <= n; k++) { var (a, b) = MathF.SinCos(k * MathF.Tau / n); float flat = 1 - MathF.Abs(up); v.Add(new(new(b * r, y, a * r), Vector3.Normalize(new(b * flat, up, a * flat)), Vector4.One, new(k / (float)n, y))); }
        for (int r = 0; r + 1 < cut.Length; r++) for (int k = 0; k < n; k++) { uint a = (uint)(r * (n + 1) + k), c = a + n + 1; o.AddRange([a, a + 1, c + 1, a, c + 1, c]); } return new([.. v], [.. o]);
    }

    /// <summary>When something throws itself against the heap from behind, in seconds after the fall.</summary>
    public static readonly float[] Pushes = [3.4f, 4.7f, 7.6f];
    // How far the heap has moved toward the other side, for a stone at a height.
    private static float Pushed(float age, float high, float own) { float sum = 0; foreach (float push in Pushes) { float t = age - push - own * .05f; if (t > 0) sum += .035f + .16f * MathF.Exp(-t * 5) * MathF.Sin(MathF.Min(t * 22, MathF.PI)); } return sum * (.25f + high * .22f); }

    /// <summary>How far the gap in the heap is open, from 0 to 1, in seconds after the fall. The second push opens it, and after two seconds the stones slip back.</summary>
    public static float Gap(float age) { float t = age - Pushes[1], a = Math.Clamp(t / .30f, 0, 1), b = Math.Clamp((t - 2.1f) / .45f, 0, 1); return a * a * (3 - 2 * a) * (1 - b * b); }
    /// <summary>The middle of that gap above the floor, and its size.</summary>
    public const float GapHigh = 3.52f, GapWide = .9f, GapTall = .5f;

    // A stone of the heap that is thrown toward the hall. It turns in the air, lands, and leaves the middle of the way free.
    private static (Vector3 At, float Spin) Thrown(in Slate h, Vector3 right, float s, float t)
    {
        float own = h.Turn / 6.28f, other = own * 7.3f % 1, wait = .10f * other + MathF.Max(0, .8f - h.At.Z) * .05f; t = MathF.Max(0, t - wait); float up = 1.2f + 2.6f * other, rest = h.Size * .26f - h.At.Y, land = (up + MathF.Sqrt(up * up + 19.6f * MathF.Max(0, -rest))) / 9.8f, fly = MathF.Min(t, land), slide = MathF.Min(MathF.Max(0, t - land) * 3, 1);
        float ahead = (3.0f + 6.5f * own) * fly + .7f * slide * (2 - slide), side = h.At.X >= 0 ? 1 : -1, aim = side * (h.At.Z + ahead < 1.6f ? 1.25f + .55f * other : 1.5f + 1.9f * other), x = h.At.X + (aim - h.At.X) * MathF.Min(1, fly / land); var floor = Way.At(s + h.At.Z + ahead);
        return (floor + right * x + new Vector3(0, h.At.Y + MathF.Max(rest, up * fly - 4.9f * fly * fly), 0), fly * (3 + 5 * own));
    }

    /// <summary>What falls from above: which kind of slate, where it comes to lie, how large, and when it lets go.</summary>
    private readonly record struct Slate(int Kind, Vector3 At, float Size, float Turn, float After);
    private static readonly Slate[] Heap = [.. Pile()];
    private static IEnumerable<Slate> Pile()
    {
        // Row upon row, the lowest first, and each lies across the joint of those below.
        var random = new Mason(4711); for (int row = 0; row < 6; row++) for (int deep = -1; deep <= 1; deep++) for (int k = 0; k < 4; k++)
        {
            float x = (k - 1.5f) * 1.18f + (row % 2 == 0 ? .28f : -.28f) + (random.Next() - .5f) * .4f, y = .32f + row * .80f + (random.Next() - .5f) * .25f, z = deep * (1.25f - row * .10f) + (random.Next() - .5f) * .5f;
            yield return new((int)(random.Next() * 9) % 9, new(Math.Clamp(x, -1.95f, 1.95f), y, z), 1.35f + random.Next() * .75f, random.Next() * 6.28f, .28f + row * .16f + random.Next() * .28f);
        }
        // What has rolled out in front of it.
        for (int k = 0; k < 26; k++) { float far = 1.9f + 3.4f * random.Next() * random.Next(); yield return new((int)(random.Next() * 9) % 9, new((random.Next() - .5f) * 3.9f, .10f, k % 2 == 0 ? far : -far), .22f + .5f * random.Next() * random.Next(), random.Next() * 6.28f, .5f + random.Next() * .9f); }
    }

    // What has already come down. It is the first thing that somebody sees who looks at his feet.
    private static readonly Slate[] Scree = [.. Enumerable.Range(0, 30).Select(k => { float a = k * .618f % 1, b = k * .387f % 1, side = k % 3 == 0 ? -1 : 1; return new Slate(k % 9, new(side * (1.75f - a * a * 1.5f), .03f + (a < .3f ? .12f : 0), (b - .5f) * 2.2f), .07f + .22f * b * (1 - a), k * 2.4f % 6.28f, 0); })];

    /// <param name="fell">For each arch the tick in which it fell, or less than 0.</param>
    /// <param name="shut">The arch whose heap it stands behind, or -1.</param>
    /// <param name="broke">The tick in which something came through the stones of the last arch, or less than 0.</param>
    /// <param name="fuse">For each arch how many ticks its fuse still burns.</param>
    public void Draw(Scene scene, in Sight sight, int[] fell, int[] fuse, int shut, float length, int broke = -1)
    {
        if (Burrows.Out.Near(sight.Eye).Off > 24) return;
        _stones ??= [.. Enumerable.Range(0, 3).Select(i => Stones.Select((p, k) => { var points = new List<Vertex>(); var order = new List<uint>(); Marks.Hew(points, order, Put(i, p), 900 + i * 40 + k, new Vector4(.16f, 0, 0, 0)); return new Mesh([.. points], [.. order]) { Shading = Burrows.Rock }; }).ToArray())];
        for (int i = 0; i < 3; i++)
        {
            float s = Burrows.Arches[i]; var foot = Way.At(s); if (Vector3.Distance(foot, sight.Eye) > 45) continue; var (right, way) = (Way.Right(s), Way.Way(s)); float age = fell[i] < 0 ? -1 : MathF.Max(0, sight.Tick - fell[i] + sight.Blend) / 60;
            for (int k = 0; k < Stones.Length; k++) scene.Batches.Add(new(_stones[i][k], [new(Down(i, k, age, foot, right, way), Vector4.One)]) { Id = $"cracked-{i}-{k}" });
            if (age < 0)
            {
                foreach (var group in Scree.GroupBy(h => h.Kind)) scene.Batches.Add(new(Rubble.Bare(group.Key, s_slate ??= Broken()), [.. group.Select(h => new Instance(Matrix4x4.CreateScale(h.Size) * Matrix4x4.CreateFromYawPitchRoll(h.Turn, .2f, h.Turn * .3f) * Matrix4x4.CreateTranslation(Way.At(s + h.At.Z) + right * h.At.X + new Vector3(0, h.At.Y, 0)), new(.24f, .26f, .26f, 1)))]) { Id = "cracked-scree" });
                // It never stops trickling, and from time to time a little more comes.
                _trickle[i] ??= new(Trickle, (uint)(70 + i), foot + right * .36f + new Vector3(0, 3.55f, 0), sight.Seconds - 3); _trickle[i]!.Advance(sight.Seconds); _trickle[i]!.Draw(scene);
                var split = foot + right * 1.93f + new Vector3(0, 1.41f, 0); _sand[i] ??= new(Trickle with { Rate = 130, ShapeSize = new(.03f, .02f, .5f) }, (uint)(80 + i), split, sight.Seconds - 3); _sand[i]!.Advance(sight.Seconds); _sand[i]!.Draw(scene);
                if (fuse[i] <= 0) continue;
                // Three sticks tied together in the split, and the fuse that eats its way in.
                float left = fuse[i] / (length * 60); for (int k = 0; k < 3; k++) scene.Batches.Add(new(new Mesh(Stick.Vertices, Stick.Indices) { Material = new PbrMaterial(new(.30f, .035f, .025f, 1), 0, .75f) }, [new(Matrix4x4.CreateScale(.034f, .24f, .034f) * Matrix4x4.CreateRotationZ(MathF.PI / 2) * new Matrix4x4(right.X, 0, right.Z, 0, 0, 1, 0, 0, way.X, 0, way.Z, 0, 0, 0, 0, 1) * Matrix4x4.CreateTranslation(split + new Vector3(0, k == 2 ? .035f : 0, 0) + way * ((k - .5f) * (k == 2 ? 0 : .04f)) - right * .02f), Vector4.One)]) { Id = "dynamite" });
                var fire = split - right * (.14f + .12f * left) + new Vector3(0, .03f + .05f * left, 0); _sparks[i] ??= new(Sparks, (uint)(90 + i), fire, sight.Seconds - .3f); _sparks[i]!.Position = fire; _sparks[i]!.Advance(sight.Seconds); _sparks[i]!.Draw(scene); sight.Lights.Add(LocalLight.Point(fire, new Vector3(1, .62f, .26f) * (3 + 1.6f * MathF.Sin(sight.Seconds * 47) * MathF.Sin(sight.Seconds * 31)), 6) with { Scatter = .4f }); continue;
            }
            float open = i == shut ? Gap(age) : 0, through = i == 2 && broke >= 0 ? MathF.Max(0, sight.Tick - broke + sight.Blend) / 60 : -1;
            if (open > .01f && through < 0) Peep.Draw(scene, sight, Way.At(s + .9f) + way * Pushed(age, GapHigh, .5f) + new Vector3(0, GapHigh, 0), way, GapWide, GapTall, open, sight.Eye);
            if (open > .01f && through < 0)
            {
                // The edge is a ragged one: splinters stick out of it all round. Crumbs run from it, and what stands behind it breathes.
                var hole = Way.At(s + .95f) + way * Pushed(age, GapHigh, .5f) + new Vector3(0, GapHigh, 0); foreach (var group in Rim.GroupBy(h => h.Kind)) scene.Batches.Add(new(Rubble.Bare(group.Key, s_slate ??= Broken()), [.. group.Select(h => new Instance(Matrix4x4.CreateScale(h.Size * MathF.Min(1, open * 1.6f)) * Matrix4x4.CreateFromYawPitchRoll(h.Turn, h.Turn * 1.7f, h.Turn * .6f) * Matrix4x4.CreateTranslation(hole + right * h.At.X + way * h.At.Z + new Vector3(0, h.At.Y, 0)), new(new Vector3(.19f, .21f, .21f) * (.7f + h.Turn % .4f), 1)))]) { Id = "cracked-rim" });
                float since = age - Pushes[1]; _crumbs ??= new(Trickle with { Rate = 220, Duration = 1.1f, ShapeSize = new(.45f, .02f, .06f) }, 331, hole + way * .2f - new Vector3(0, GapTall / 2, 0), sight.Seconds - since); _breath ??= new(Breath, 337, hole + way * .1f, sight.Seconds - since);
            }
            if (i == shut && age < Pushes[1]) (_crumbs, _breath) = (null, null);
            if (i == shut && _crumbs != null) { _crumbs.Advance(sight.Seconds); _crumbs.Draw(scene); _breath!.Advance(sight.Seconds); _breath.Draw(scene); }
            var groups = Heap.GroupBy(h => h.Kind); foreach (var group in groups)
            {
                var list = new List<Instance>(); foreach (var h in group)
                {
                    float t = age - h.After; if (t < 0) continue; float drop = MathF.Max(0, 5.6f - 4.9f * t * t - h.At.Y), spin = MathF.Min(1, drop / 3) * 1.6f; if (drop > 0 && h.At.Y + drop > 5.4f) continue;
                    // Two stones of the fifth row let it look through, and the roof of the gap is lifted a hand.
                    float aside = 0, lift = 0, own = open > 0 ? Gap(age - h.Turn % .22f) : 0; if (own > 0 && h.Size > .9f) { float clear = GapWide / 2 + h.Size * .62f; if (h.At.Y is > 3.0f and < 4.0f) aside = MathF.Sign(h.At.X) * MathF.Max(0, clear - MathF.Abs(h.At.X)) * own; else if (MathF.Abs(h.At.X) < clear) lift = (h.At.Y >= 4 ? MathF.Max(0, GapHigh + GapTall / 2 + h.Size * .50f - h.At.Y) : h.At.Y > 2.3f ? MathF.Min(0, GapHigh - GapTall / 2 - h.Size * .50f - h.At.Y) : 0) * own; }
                    var at = Way.At(s + h.At.Z) + right * (h.At.X + aside) + way * Pushed(age, h.At.Y, h.Turn / 6.28f) + new Vector3(0, h.At.Y + drop + lift, 0);
                    if (through >= 0) (at, spin) = Thrown(h, right, s, through);
                    list.Add(new(Matrix4x4.CreateScale(h.Size) * Matrix4x4.CreateFromYawPitchRoll(h.Turn, h.Turn * .4f % .6f - .3f + spin, h.Turn * .7f % .5f - .25f) * Matrix4x4.CreateTranslation(at), new(new Vector3(.30f, .33f, .33f) * (.8f + h.Turn % .4f), 1)));
                }
                if (list.Count > 0) scene.Batches.Add(new(Rubble.Bare(group.Key, s_slate ??= Broken()), [.. list]) { Id = "cracked-heap" });
            }
            if (through >= 0) { _burst ??= new(Roll with { Direction = Vector3.Normalize(way + new Vector3(0, .15f, 0)), Bursts = [new(0, 60)], Duration = .8f }, 311, foot + way * .5f + new Vector3(0, 2, 0), sight.Seconds - through); _burst.Advance(sight.Seconds); _burst.Draw(scene); }
            _cloud[i] ??= new(Cloud, (uint)(170 + i), foot + new Vector3(0, 1.8f, 0), sight.Seconds - age); _cloud[i]!.Advance(sight.Seconds); _cloud[i]!.Draw(scene);
            for (int k = 0; k < 2; k++) { int j = i * 2 + k; float to = k * 2 - 1; _roll[j] ??= new(Roll with { Direction = Vector3.Normalize(way * to + new Vector3(0, .12f, 0)) }, (uint)(270 + j), foot + way * to + new Vector3(0, 1.5f, 0), sight.Seconds - age + .35f); _roll[j]!.Advance(sight.Seconds); _roll[j]!.Draw(scene); }
        }
    }
    private static ShaderMaterial? s_slate; private static ShaderMaterial Broken() => DeepFinish.Stone(new(0, .3f, .7f, 0), .05f, 0, "slate");

    // A stone of the arch lets go: the crown at once, then the haunches, and the posts lean in last.
    private static Matrix4x4 Down(int i, int k, float age, Vector3 foot, Vector3 right, Vector3 way)
    {
        var p = Stones[k]; if (age < 0) return Matrix4x4.Identity; var from = Put(i, p).At; float after = p.Post ? .55f + .08f * (k % 4) : MathF.Abs(p.X) * .14f, t = MathF.Max(0, age - after); if (t <= 0) return Matrix4x4.Identity;
        if (p.Post) { float lean = -MathF.Sign(p.X) * .10f * MathF.Min(1, t * t * 6) * (p.Y / 2); var tip = Matrix4x4.CreateFromAxisAngle(way, -lean); return Matrix4x4.CreateTranslation(-foot - right * p.X) * tip * Matrix4x4.CreateTranslation(foot + right * p.X); }
        float rest = .42f + (k % 3) * .22f, high = MathF.Max(rest, p.Y - 4.9f * t * t), done = Math.Clamp((p.Y - high) / (p.Y - rest), 0, 1); var at = foot + right * (p.X * (1 - .25f * done)) + way * ((k % 2 == 0 ? 1.5f : -1.5f) * done) + new Vector3(0, high, 0);
        return Matrix4x4.CreateTranslation(-from) * Matrix4x4.CreateFromAxisAngle(way, done * (1.2f + k % 3 * .5f)) * Matrix4x4.CreateFromAxisAngle(right, done * (k % 2 == 0 ? .7f : -.9f)) * Matrix4x4.CreateTranslation(at);
    }
}
