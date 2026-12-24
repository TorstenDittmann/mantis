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
        new(-2.36f, .45f, 0, new(.44f, .52f, .56f), .3f, true), new(-2.33f, 1.47f, .02f, new(.42f, .48f, .52f), .2f, true), new(-2.37f, 2.45f, -.02f, new(.43f, .47f, .55f), .3f, true),
        new(2.36f, .42f, 0, new(.44f, .50f, .56f), .3f, true), new(2.30f, 1.15f, -.05f, new(.42f, .19f, .53f), .9f, true), new(2.36f, 1.68f, .13f, new(.42f, .22f, .52f), .9f, true), new(2.38f, 2.43f, .04f, new(.43f, .46f, .55f), .4f, true),
        new(-2.02f, 3.38f, -.42f, new(.45f, .46f, .54f), .3f, false), new(-1.32f, 4.02f, -1.02f, new(.45f, .42f, .52f), .5f, false),
        new(2.00f, 3.36f, .47f, new(.45f, .45f, .54f), .5f, false), new(1.27f, 3.90f, 1.12f, new(.45f, .41f, .56f), .9f, false),
        new(-.62f, 4.16f, .07f, new(.36f, .48f, .54f), .6f, false), new(.06f, 3.84f, -.14f, new(.33f, .52f, .58f), 1.1f, false), new(.68f, 4.06f, -.22f, new(.31f, .46f, .53f), .8f, false),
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

    private Mesh[][]? _stones; private readonly ParticleEmitter?[] _trickle = new ParticleEmitter?[3], _cloud = new ParticleEmitter?[3];
    private static readonly ParticleEffect Trickle = new() { Capacity = 700, Rate = 460, Lifetime = new(.7f, 1.25f), Shape = ParticleShape.Box, ShapeSize = new(.55f, .03f, .10f), Direction = -Vector3.UnitY, Spread = .05f, Speed = new(.1f, .6f), Gravity = new(0, -5.2f, 0), Size = new(.008f, .026f), Opacity = new(.9f, .8f, .55f, 0), StartColor = new(.17f, .17f, .16f), EndColor = new(.17f, .17f, .16f), Look = ParticleLook.Lit };
    private static readonly ParticleEffect Cloud = new() { Capacity = 260, Rate = 90, Duration = 1.7f, Bursts = [new(0, 40)], Lifetime = new(2.2f, 6.5f), Shape = ParticleShape.Box, ShapeSize = new(2, 1.8f, 1.2f), Direction = Vector3.UnitY, Spread = 1.5f, Speed = new(1.5f, 8), Gravity = new(0, -.25f, 0), Drag = 1.5f, Size = new(1.2f, 2.8f), SizeCurve = new(.4f, 1, 1.6f, 2.2f), Opacity = new(.55f, .42f, .2f, 0), StartColor = new(.11f, .11f, .105f), EndColor = new(.10f, .10f, .095f), Look = ParticleLook.Puff };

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
    public void Draw(Scene scene, in Sight sight, int[] fell)
    {
        if (Environment.GetEnvironmentVariable("MAD_FELL") is { } f) fell = [int.Parse(f), -1, -1]; // DEBUG
        if (Burrows.Out.Near(sight.Eye).Off > 24) return;
        _stones ??= [.. Enumerable.Range(0, 3).Select(i => Stones.Select((p, k) => { var points = new List<Vertex>(); var order = new List<uint>(); Marks.Hew(points, order, Put(i, p), 900 + i * 40 + k, new Vector4(.26f, .27f, .27f, 1)); return new Mesh([.. points], [.. order]) { Shading = DeepFinish.Stone(new(.05f, .4f, .4f, 0), .05f, 0, "slate", "rubble", 1.1f, .55f) }; }).ToArray())];
        for (int i = 0; i < 3; i++)
        {
            float s = Burrows.Arches[i]; var foot = Way.At(s); if (Vector3.Distance(foot, sight.Eye) > 45) continue; var (right, way) = (Way.Right(s), Way.Way(s)); float age = fell[i] < 0 ? -1 : MathF.Max(0, sight.Tick - fell[i] + sight.Blend) / 60;
            for (int k = 0; k < Stones.Length; k++) scene.Batches.Add(new(_stones[i][k], [new(Down(i, k, age, foot, right, way), Vector4.One)]) { Id = $"cracked-{i}-{k}" });
            if (age < 0)
            {
                foreach (var group in Scree.GroupBy(h => h.Kind)) scene.Batches.Add(new(Rubble.Bare(group.Key, s_slate ??= Broken()), [.. group.Select(h => new Instance(Matrix4x4.CreateScale(h.Size) * Matrix4x4.CreateFromYawPitchRoll(h.Turn, .2f, h.Turn * .3f) * Matrix4x4.CreateTranslation(Way.At(s + h.At.Z) + right * h.At.X + new Vector3(0, h.At.Y, 0)), new(.24f, .26f, .26f, 1)))]) { Id = "cracked-scree" });
                // It never stops trickling, and from time to time a little more comes.
                _trickle[i] ??= new(Trickle, (uint)(70 + i), foot + right * .36f + new Vector3(0, 3.55f, 0), sight.Seconds - 3); _trickle[i]!.Advance(sight.Seconds); _trickle[i]!.Draw(scene); continue;
            }
            var groups = Heap.GroupBy(h => h.Kind); foreach (var group in groups)
            {
                var list = new List<Instance>(); foreach (var h in group)
                {
                    float t = age - h.After; if (t < 0) continue; float drop = MathF.Max(0, 5.6f - 4.9f * t * t - h.At.Y), spin = MathF.Min(1, drop / 3) * 1.6f; if (drop > 0 && h.At.Y + drop > 5.4f) continue;
                    var at = Way.At(s + h.At.Z) + right * h.At.X + new Vector3(0, h.At.Y + drop, 0); list.Add(new(Matrix4x4.CreateScale(h.Size) * Matrix4x4.CreateFromYawPitchRoll(h.Turn, h.Turn * .4f % .6f - .3f + spin, h.Turn * .7f % .5f - .25f) * Matrix4x4.CreateTranslation(at), new(new Vector3(.30f, .33f, .33f) * (.8f + h.Turn % .4f), 1)));
                }
                if (list.Count > 0) scene.Batches.Add(new(Rubble.Bare(group.Key, s_slate ??= Broken()), [.. list]) { Id = "cracked-heap" });
            }
            _cloud[i] ??= new(Cloud, (uint)(170 + i), foot + new Vector3(0, 1.8f, 0), sight.Seconds - age); _cloud[i]!.Advance(sight.Seconds); _cloud[i]!.Draw(scene);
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
