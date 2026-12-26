using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>What water has built out of lime, drop by drop: pillars with flutes and terraces, icicles of stone, hollow straws, curtains and candles. Models of ours, placed by the <see cref="Hollow"/>.</summary>
internal sealed class Drips
{
    internal enum Kind { Pillar, Slim, Twins, Icicle, Cluster, Curtain, Straw, Candle, Block }
    private readonly record struct Piece(Kind Kind, Matrix4x4 At, Vector3 Place, float Size, Vector4 Tone, int Id);
    private readonly List<Piece> _pieces = []; private Vector3 _from = new(9999), _looks; private readonly Dictionary<(Kind, int), Instance[]> _shown = []; private static readonly System.Collections.Concurrent.ConcurrentDictionary<Kind, Mesh[]> Meshes = Stock.Passing(new System.Collections.Concurrent.ConcurrentDictionary<Kind, Mesh[]>());

    /// <summary>Place one. Pillars and candles stand on their foot, and everything else hangs from its root. Models are one metre high, and a pillar is .2 metres wide at its waist.</summary>
    public void Put(Kind kind, Vector3 at, float turn, float high, float wide, float pale = 1, int id = -1)
    {
        _pieces.Add(new(kind, Matrix4x4.CreateScale(wide, high, wide) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), at, high, new(new Vector3(pale), 1), id)); _from = new(9999);
    }
    public void Clear() { _pieces.Clear(); _shown.Clear(); _from = new(9999); }
    /// <summary>Take away the pillar with this number.</summary>
    public void Break(int id) { _pieces.RemoveAll(p => p.Id == id); _from = new(9999); }

    private static float Noise(float x, float y, float z, uint seed) => SeededNoise.Gradient(new Vector3(x, y, z), seed);
    /// <summary>One body of dripstone around an upright line, as thick as a function of its height says. Water has cut flutes into it, and each stop of it left a rim.</summary>
    private static Sculpture Body(Func<float, float> thick, float low, float high, float widest, uint seed, float flutes = 1, float lean = 0) => Sculpture.Of(p =>
    {
        float t = (p.Y - low) / (high - low), x = p.X - lean * Noise(1, p.Y * 2.1f, 0, seed + 9), z = p.Z - lean * Noise(9, p.Y * 1.7f, 0, seed + 5), far = MathF.Sqrt(x * x + z * z), c = far > 1e-4f ? x / far : 1, s = far > 1e-4f ? z / far : 0, r = thick(Math.Clamp(t, 0, 1));
        float cut = Noise(c * 1.6f, p.Y * 1.2f, s * 1.6f, seed) * .34f + Noise(c * 4.2f, p.Y * 2.4f, s * 4.2f, seed + 1) * .20f + Noise(c * 9, p.Y * 4, s * 9, seed + 2) * .09f, step = Noise(0, p.Y * 9 + c * .3f, s * .4f, seed + 3) * .12f + Noise(c, p.Y * 26, s, seed + 4) * .05f;
        return MathF.Max((far - r * (1 + flutes * cut + step)) * .55f, MathF.Abs(p.Y - (low + high) / 2) - (high - low) / 2);
    }, new(-widest, low, -widest), new(widest, high, widest), 1.3f);
    private static float Spread(float t, float waist, float foot, float head) { float a = MathF.Max(0, .34f - t) / .34f, b = MathF.Max(0, t - .60f) / .40f; return waist + foot * a * a * a + head * b * b * (.4f + .6f * b); }
    private static Sculpture Spike(Vector3 root, float long_, float wide, uint seed) => Body(t => wide * (.10f + .9f * MathF.Pow(t, .72f)), -long_, .04f, wide * 1.7f, seed, .55f, .03f * long_).Move(root);
    private static Sculpture Shape(Kind kind)
    {
        switch (kind)
        {
            case Kind.Pillar:
                var all = Body(t => Spread(t, .10f, .13f, .20f), 0, 1, .46f, 3); for (int i = 0; i < 9; i++) { var (s, c) = SinCos(i * 2.4f); float off = .16f + .10f * Maker.Hash(i, 3); all = all.Join(Spike(new(c * off, .97f, s * off), .10f + .22f * Maker.Hash(i, 4), .022f + .02f * Maker.Hash(i, 5), (uint)(40 + i)), .02f); } return all;
            case Kind.Slim: return Body(t => Spread(t, .085f, .10f, .13f) * (1 - .32f * MathF.Exp(-MathF.Pow((t - .44f) * 7, 2))), 0, 1, .36f, 21, .7f, .05f).Join(Spike(new(.14f, .98f, .05f), .25f, .028f, 61), .02f).Join(Spike(new(-.10f, .98f, .11f), .15f, .024f, 62), .02f);
            case Kind.Twins: return Body(t => Spread(t, .075f, .10f, .13f), 0, 1, .32f, 31, 1, .02f).Join(Body(t => Spread(t, .05f, .09f, .10f), 0, 1, .28f, 32, .8f, .03f).Move(new(.15f, 0, .04f)), .03f).Join(Body(t => Spread(t, .038f, .07f, .08f), 0, 1, .24f, 33, .8f, .03f).Move(new(-.09f, 0, .13f)), .03f);
            case Kind.Icicle: return Spike(Vector3.Zero, .96f, .10f, 71);
            case Kind.Cluster: { Sculpture? some = null; for (int i = 0; i < 11; i++) { var (s, c) = SinCos(i * 2.4f + 1); float off = .055f * MathF.Sqrt(i) * 1.5f, l = (.96f - .06f * i) * (.45f + .55f * Maker.Hash(i, 14)); var next = Spike(new(c * off, 0, s * off), i == 0 ? .96f : l, .030f + .03f * Maker.Hash(i, 15), (uint)(80 + i)); some = some == null ? next : some.Join(next, .035f); } return some!; }
            // A curtain grows along the way that water runs down the roof: nothing at its ends, longest near one of them, and each fold ends in a tip of its own.
            case Kind.Curtain: return Sculpture.Of(p => { float t = -p.Y, side = Math.Clamp((p.X + .48f) / .96f, 0, 1), hem = MathF.Pow(side, .8f) * MathF.Pow(1 - side, 1.5f) * 2.9f * (.72f + .30f * Noise(p.X * 3, 0, 3, 91)) + .13f * MathF.Pow(MathF.Abs(SinCos(p.X * 7.5f + Noise(p.X * 2, 0, 0, 93)).Sin), 5) * MathF.Min(1, side * (1 - side) * 9), fold = .105f * SinCos(p.X * 15 + 2 * Noise(p.X * 2, p.Y * .6f, 0, 93)).Sin * (.35f + .65f * MathF.Min(1, t * 1.6f)); return MathF.Max(MathF.Max(MathF.Abs(p.Z - fold) * .55f - (.011f + .010f * MathF.Max(0, .3f - t) + .006f * Noise(p.X * 3, p.Y * 30, 0, 94)), t - hem), MathF.Max(MathF.Abs(p.X) - .48f, p.Y - .30f)); }, new(-.5f, -1, -.18f), new(.5f, .33f, .18f), 1.5f);
            case Kind.Straw: { Sculpture? some = null; for (int i = 0; i < 9; i++) { var (s, c) = SinCos(i * 2.4f); float off = .10f * MathF.Sqrt(i), l = .30f + .66f * Maker.Hash(i, 17); var next = Sculpture.Capsule(new(c * off, .02f, s * off), new(c * off, -l, s * off), .0085f, .0065f); some = some == null ? next : some.Join(next); } return some!; }
            // A piece of the roof, with a stump of dripstone on it.
            case Kind.Block: return Sculpture.Box(new(1, .62f, .84f), .10f).Rough(.16f, .5f, 3, 5).Join(Spike(new(.12f, -.24f, .05f), .30f, .10f, 64), .06f);
            default: return Body(t => t > .7f ? .13f * MathF.Sqrt(MathF.Max(0, 1 - (t - .7f) * (t - .7f) * 11)) : .13f + .16f * MathF.Pow(1 - t / .7f, 2.2f), 0, 1, .34f, 51, .35f, .02f);
        }
    }
    private static int Cells(Kind kind) => kind switch { Kind.Pillar or Kind.Slim or Kind.Twins => 150, Kind.Curtain => 150, Kind.Cluster => 90, Kind.Straw => 110, _ => 80 };

    /// <summary>Model the kinds that are here, one at a time.</summary>
    public IEnumerable<int> Model(ShaderMaterial look)
    {
        foreach (var kind in _pieces.Select(p => p.Kind).Append(Kind.Block).Distinct().ToArray()) if (!Meshes.ContainsKey(kind)) { var shape = Shape(kind); var near = Red(kind, 0, () => Solid.Sculpted(shape, Cells(kind), parts: 1).Mesh); yield return 0; var some = Red(kind, 1, () => Solid.Sculpted(shape, Cells(kind) * 2 / 5, parts: 1).Mesh); yield return 0; Meshes[kind] = [near.Drawn(), some, Red(kind, 2, () => Less(some, 5)).Drawn()]; some.Drawn(); yield return 0; }
        Mesh Red(Kind kind, int level, Func<Mesh> make) { var mesh = Casts.Of($"drip-{kind}-{level}".ToLowerInvariant(), make); return new([.. mesh.Vertices.Select(v => v with { Color = kind == Kind.Block ? new(.2f, 0, .35f, 1) : new(1, 0, 0, 1) })], mesh.Indices) { Shading = look }; }
    }
    /// <summary>The same shape with a part of its triangles, for where the lamp hardly reaches.</summary>
    public static Mesh Less(Mesh mesh, int part) { var less = MeshReducer.Simplify(mesh, mesh.Indices.Length / 3 / part); return new(less.Vertices, less.Indices) { Shading = mesh.Shading }; }
    /// <summary>Pieces that have come off, wherever they are now.</summary>
    public void Loose(Scene scene, List<Instance> blocks) { if (Meshes.TryGetValue(Kind.Block, out var mesh)) scene.Batches.Add(new(mesh[2], [.. blocks]) { Id = "drips-loose" }); }
    public void Draw(Scene scene, in Sight sight)
    {
        // Nothing that is behind him, and only what is close or big throws a shadow into the light of his torch.
        if (Vector3.DistanceSquared(_from, sight.Eye) > .8f || Vector3.Dot(_looks, sight.Forward) < .97f) { _from = sight.Eye; _looks = sight.Forward; var eye = sight.Eye; var ahead = _looks; _shown.Clear(); foreach (var group in _pieces.Select(p => (p, Far: Vector3.Distance(p.Place, eye))).Where(p => p.Far < 12 + p.p.Size * 14 && Shows(p.p.Place - eye, ahead, p.p.Size)).GroupBy(p => (p.p.Kind, (p.Far < .8f + p.p.Size * .9f ? 0 : p.Far < 3 + p.p.Size * 1.5f ? 1 : 2) + (p.Far < 3 + p.p.Size * 4 ? 0 : 3)))) _shown[group.Key] = [.. group.Select(p => new Instance(p.p.At, p.p.Tone))]; }
        foreach (var ((kind, level), list) in _shown) if (Meshes.TryGetValue(kind, out var mesh)) scene.Batches.Add(new(mesh[level % 3], list) { Id = $"drips-{kind}", Passes = level < 3 ? RenderPass.Color | RenderPass.Shadow : RenderPass.Color });
    }
    /// <summary>Whether something this big can still be seen, or throw its shadow into the picture, by whoever looks ahead.</summary>
    public static bool Shows(Vector3 way, Vector3 ahead, float size) => way.LengthSquared() < (1.5f + size) * (1.5f + size) || Vector3.Dot(way, ahead) > way.Length() * .15f - size;
}
