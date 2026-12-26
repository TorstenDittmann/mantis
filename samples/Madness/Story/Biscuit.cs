using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Gedney breaks his biscuit and gives Juno the first half. In chapter 4 she does not take it. In chapter 6 it still lies where the dogs were tied. In chapter 10
/// the other half, which was in his pocket, lies before her nose on the sledge. Nobody says a word about it.
/// </summary>
internal sealed class Biscuit(params Biscuit.Left[] lies) : Place
{
    /// <summary>Where a half lies, how it is turned, which of the two it is, and from which fact on.</summary>
    internal readonly record struct Left(Vector3 At, float Turn, bool Second = false, string? Since = null);
    /// <summary>He has offered it to her.</summary>
    public const string Broken = "juno.offered";
    private Vector3[] _spots = [];
    public override void Lay(World world, Level level) => _spots = [.. lies.Select(l => level.On(l.At.X, l.At.Z) + new Vector3(0, l.At.Y, 0))];
    public override IEnumerable<float> Load(World world) { for (int i = 0; i < 2; i++) { _ = Half(i == 1, Matrix4x4.Identity); yield return (i + 1) / 2f; } }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        for (int i = 0; i < lies.Length; i++) if ((lies[i].Since is not { } since || world.Facts.Contains(since)) && Vector3.DistanceSquared(sight.Eye, _spots[i]) < 250) scene.Batches.Add(Half(lies[i].Second, Matrix4x4.CreateRotationX(.10f) * Matrix4x4.CreateRotationY(lies[i].Turn) * Matrix4x4.CreateTranslation(_spots[i])));
    }
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Turntable()
    {
        Show.Add("biscuit", (scene, _) => { scene.Batches.Add(Half(false, Matrix4x4.CreateRotationY(.12f) * Matrix4x4.CreateTranslation(0, 0, -.006f))); scene.Batches.Add(Half(true, Matrix4x4.CreateRotationY(-.06f) * Matrix4x4.CreateTranslation(0, 0, .008f))); }, .10f);
        Show.Add("pencil", (scene, _) => { scene.Add(Desk.Pencil(), [new Instance(Matrix4x4.CreateTranslation(-.012f, 0, -.035f), Vector4.One)]); scene.Add(Desk.Pencil(bitten: true), [new Instance(Matrix4x4.CreateTranslation(.012f, 0, -.035f), Vector4.One)]); }, .055f);
    }
    private static readonly Mesh?[] Halves = new Mesh?[2];
    public static Batch Half(bool second, in Matrix4x4 at) => new(Halves[second ? 1 : 0] ??= Bake(second), [new Instance(at, Vector4.One)]) { Id = "biscuit" };

    /// <summary>Hard ship's biscuit, nine centimetres long and one and a half thick, with rows of holes. The break is the same line on both halves.</summary>
    private static Mesh Bake(bool second)
    {
        const float wide = .068f, whole = .094f, thick = .0135f; const int N = 90, M = 72; Vector3 crust = new(.50f, .30f, .125f), crumb = new(.72f, .55f, .33f), burnt = new(.20f, .095f, .035f);
        float Break(float x) => .010f * (Sheet.Noise(x * 60 + 4, 3) - .5f) * 2 + .0035f * (Sheet.Noise(x * 260, 8) - .5f) * 2 + .004f; float far = second ? whole / 2 : -whole / 2;
        // A place on the top: from the outer edge to the break, with a rounded rim.
        (Vector3 At, Vector3 Tone) Top(int i, int j)
        {
            float u = i / (float)N * 2 - 1, t = j / (float)M, x = u * wide / 2, end = Break(x), z = float.Lerp(far, end, t), rim = Min((1 - Abs(u)) * wide / 2, Abs(z - far)), corner = Math.Clamp(1 - rim / .0055f, 0, 1), hole = 0;
            for (int a = -2; a <= 2; a++) for (int b = -3; b <= 3; b++) { float d = new Vector2(x - a * .0125f, z - b * .0125f).Length(); hole = Max(hole, Math.Clamp((.0017f - d) / .0009f, 0, 1)); }
            float blister = Sheet.Noise(x * 170 + 9, z * 170) - .5f, grain = Sheet.Noise(x * 900, z * 900 + 5) - .5f, near = Exp(-Abs(z - end) / .0016f); float y = thick - .0045f * corner * corner + .0011f * blister + .00035f * grain - .0036f * hole - .0012f * near * Sheet.Noise(x * 700, 2);
            var tone = Vector3.Lerp(crust, burnt, Math.Clamp(corner * .55f + Max(0, blister) * .9f + hole * .7f, 0, 1)); return (new(x, y, z), Vector3.Lerp(tone * (.9f + .4f * grain), crumb, near * .8f));
        }
        var v = new List<Vertex>(); var ids = new List<uint>(); void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 tone) { var n = Vector3.Cross(b - a, c - a); if (n.LengthSquared() < 1e-16f) return; n = Vector3.Normalize(n); uint o = (uint)v.Count; foreach (var p in (Vector3[])[a, b, c, d]) v.Add(new(p, n, new(tone, 1), default)); ids.AddRange([o, o + 1, o + 2, o, o + 2, o + 3]); }
        for (int j = 0; j <= M; j++) for (int i = 0; i <= N; i++) { var (p, tone) = Top(i, j); var n = Vector3.Cross(Top(i, Math.Min(M, j + 1)).At - Top(i, Math.Max(0, j - 1)).At, Top(Math.Min(N, i + 1), j).At - Top(Math.Max(0, i - 1), j).At); if (n.Y < 0) n = -n; v.Add(new(p, Vector3.Normalize(n), new(tone, 1), default)); }
        for (int j = 0; j < M; j++) for (int i = 0; i < N; i++) { uint a = (uint)(j * (N + 1) + i), b = a + 1, c = a + N + 1, d = c + 1; ids.AddRange(second ? [a, b, c, b, d, c] : [a, c, b, b, c, d]); }
        // The sides, in layers where it is broken.
        void Wall(Func<int, Vector3> top, int n, bool broken, bool flip) { const int R = 7; for (int k = 0; k < n; k++) for (int r = 0; r < R; r++) { Vector3 P(int kk, int rr) { var p = top(kk); float y = p.Y * (1 - rr / (float)R); float deep = broken && rr > 0 && rr < R ? .0022f * (Sheet.Noise(p.X * 420, rr * 1.9f) - .5f) * 2 : 0; return new(p.X, y, p.Z + deep); } var tone = broken ? crumb * (.75f + .4f * Sheet.Noise(k * .9f, r * 1.3f)) : Vector3.Lerp(crust, burnt, .25f + .3f * r / R); Vector3 a = P(k, r), b = P(k + 1, r), c = P(k + 1, r + 1), d = P(k, r + 1); if (flip) Face(a, d, c, b, tone); else Face(a, b, c, d, tone); } }
        Wall(k => Top(k, M).At, N, true, !second); Wall(k => Top(k, 0).At, N, false, second); Wall(k => Top(0, k).At, M, false, !second); Wall(k => Top(N, k).At, M, false, second);
        return new Mesh([.. v], [.. ids]) { Material = new PbrMaterial(Vector4.One, 0, .82f) }.Drawn();
    }
}
