using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;

using Bone = Mantis.Rendering.Bone;

/// <summary>People in hot water: bare shoulders, wet hair and a folded towel on the head. Below the water there is nothing of them.</summary>
internal sealed partial class Likeness
{
    /// <summary>How somebody is dressed: for outside, for a house in which hats hang by the door, for the bath, or for outside with hair that never dries.</summary>
    internal enum Kind { Out, Within, Bathing, Soaked }
    public Kind Dressed { get; set; }

    /// <summary>Whose shoulders Art/folk/Bare.cs has made, how high the water stands on them in the measure of a body of a metre and a half, how far they lean forward, and how the head is held: to the left, up and to the side.</summary>
    private static readonly Dictionary<string, (float Water, float Lean, Vector3 Head)> Bathers = new()
    {
        ["tokuji"] = (1.130f, -.06f, default), ["dokai"] = (1.112f, .04f, new(0, -.10f, 0)), ["kanbei"] = (1.045f, -.16f, new(.10f, .24f, .06f)), ["roku"] = (1.020f, .24f, new(.20f, -1.18f, .16f))
    };
    // An old woman kneels in the water in her shirt, and it reaches to her collar.
    private const float Kneeling = .590f;
    /// <summary>How far below the water the feet of somebody are who bathes, in metres.</summary>
    public static float Deep(string name) => (Bathers.TryGetValue(name, out var b) ? b.Water : Kneeling) * Outfits[name].Tall;

    /// <summary>Draw somebody without clothes, from the breast up.</summary>
    public void Bathe(Canvas canvas, in Matrix4x4 at, float breath)
    {
        var (water, lean, held) = Bathers[_model.Name]; Turn = _model.Name == "roku" ? held + new Vector3(0, .02f * breath, 0) : Turn * (_model.Name == "kanbei" ? .25f : 1) + held;
        // They lean around the line where the water touches them, so that nobody rises out of it.
        var line = new Vector3(0, water, 0); Draw(canvas, Matrix4x4.CreateTranslation(-line) * Matrix4x4.CreateRotationX(lean) * Matrix4x4.CreateTranslation(line) * Matrix4x4.CreateScale(Tall) * at, new(0, .0022f * breath, .0012f * breath));
    }

    private static IEnumerable<SkinPart> Bathed(Model who, SkinnedModel from, int head, Matrix4x4 undo, int level)
    {
        if (Bathers.TryGetValue(who.Name, out var sits))
        {
            var rig = Rig($"folk_{who.Name}_bath"); float years = Years(who.Name); var skin = Colours[who.Name].Skin;
            yield return Wear(rig, rig.Parts.Single(p => p.Name == level switch { 0 => "near", 1 => "mid", _ => "far" }), m => new(m.Vertices, m.Indices) { Shading = Files.Surface("folk_bare").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f) { Scatter = new(.38f, .21f, .15f), ScatterDepth = .0030f }, Solid_).With("tone", new Vector4(skin * new Vector3(.99f, 1.08f, 1.17f), .10f + .35f * years)).With("moist", new Vector4(1, sits.Water, 0, 0)) }, "bare");
        }
        if (who.Name is "tokuji" or "kanbei" or "toyo") yield return Towel(who, from, head, undo, level);
    }

    /// <summary>A wet towel, folded twice each way, that lies on the crown and follows what is below it.</summary>
    private static SkinPart Towel(Model who, SkinnedModel from, int head, Matrix4x4 undo, int level)
    {
        // The form of the head with its hair, as a map of heights, a little smoothed because cloth spans over what is hollow.
        const int N = 27; const float Step = .0075f; float half = (N - 1) / 2f; var (mid, turn) = who.Name switch { "kanbei" => (new Vector2(.004f, .022f), .10f), "toyo" => (new Vector2(-.004f, .010f), -.14f), _ => (new Vector2(.006f, .016f), .22f) }; var high = new float[N, N];
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) high[i, j] = 1.36f;
        foreach (var p in from.Parts.Single(p => p.Name == "skin").Mesh.Vertices.ToArray().Concat(Rig($"folk_{who.Made}_hair").Parts[0].Mesh.Vertices.ToArray().Where((_, i) => i % 12 is > 1 and < 9))) { int x = (int)Round((p.Position.X - mid.X) / Step + half), z = (int)Round((p.Position.Z - mid.Y) / Step + half); if (x < 0 || z < 0 || x >= N || z >= N) continue; high[x, z] = MathF.Max(high[x, z], p.Position.Y); }
        for (int round = 0; round < 6; round++) { var was = (float[,])high.Clone(); for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) { float sum = 0; int n = 0; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { int x = i + a, z = j + b; if (x < 0 || z < 0 || x >= N || z >= N) continue; sum += was[x, z]; n++; } high[i, j] = MathF.Max(sum / n, round < 3 ? was[i, j] : 0); } }
        float top = high.Cast<float>().Max(); for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) high[i, j] = MathF.Max(high[i, j], top - .026f);
        float On(float x, float z) { float u = Math.Clamp(x / Step + half, 0, N - 1.001f), v = Math.Clamp(z / Step + half, 0, N - 1.001f); int i = (int)u, j = (int)v; return float.Lerp(float.Lerp(high[i, j], high[i + 1, j], u - i), float.Lerp(high[i, j + 1], high[i + 1, j + 1], u - i), v - j); }
        const float Wide = .064f, Long = .042f, Thick = .0060f; int layers = level == 2 ? 1 : 4, along = level switch { 0 => 40, 1 => 14, _ => 6 }, round_ = level switch { 0 => 40, 1 => 16, _ => 10 }; float full = Thick * 4 / layers; var at = new List<Vertex>(); var ix = new List<uint>();
        for (int k = 0; k < layers; k++)
        {
            float slip = .0035f * (k % 2 * 2 - 1), less = 1 - .02f * k; Vector3 P(float u, float v)
            {
                float a = v * Tau, c = Cos(a), s = Sin(a), x = (u - .5f) * 2 * Wide * less + slip, z = Math.Sign(c) * Pow(Abs(c), .32f) * Long * less + slip * .6f; float hangs = .0022f * Sin(x * 70 + k * 2) * Sin(z * 60 + k), y = On(x, z) + .0035f + (k + .5f) * full + Math.Sign(s) * Pow(Abs(s), .55f) * full * .52f + hangs;
                return new(mid.X + x * Cos(turn) + z * Sin(turn), y, mid.Y - x * Sin(turn) + z * Cos(turn));
            }
            uint start = (uint)at.Count; for (int j = 0; j <= round_; j++) for (int i = 0; i <= along; i++)
            {
                float u = i / (float)along, v = j / (float)round_; var n = Vector3.Cross(P(u, v + .01f) - P(u, v - .01f), P(MathF.Min(1, u + .02f), v) - P(MathF.Max(0, u - .02f), v)); var outward = new Vector3(0, Sin(v * Tau), Cos(v * Tau) * .5f); n = n.LengthSquared() < 1e-14f ? Vector3.UnitY : Vector3.Normalize(n); if (n.Y * outward.Y < 0) n = -n;
                // Undyed cotton, with two indigo lines near its ends.
                float line = Abs(Abs(u - .5f) - .36f) < .022f || Abs(Abs(u - .5f) - .42f) < .010f ? 1 : 0, weave = .93f + .07f * Sin(u * 700) * Sin(v * 900); at.Add(new(P(u, v), n, new(Vector3.Lerp(new(.52f, .49f, .43f), new(.050f, .075f, .150f), line) * weave * (.55f + .45f * Smooth_(Sin(v * Tau) + .6f)), 1), new(u, v)));
            }
            for (uint j = 0; j < round_; j++) for (uint i = 0; i < along; i++) { uint q = start + j * (uint)(along + 1) + i, r = q + (uint)along + 1; ix.AddRange([q, q + 1, r + 1, q, r + 1, r]); }
            // The two open ends show the folds.
            foreach (int end in (int[])[0, along]) { var c = Vector3.Zero; for (int j = 0; j < round_; j++) c += at[(int)start + j * (along + 1) + end].Position / round_; var n = new Vector3(end == 0 ? -1 : 1, 0, 0); uint m = (uint)at.Count; at.Add(new(c, n, new(.20f, .19f, .165f, 1), default)); for (int j = 0; j <= round_; j++) at.Add(at[(int)start + j * (along + 1) + end] with { Normal = n }); for (uint j = 0; j < round_; j++) ix.AddRange([m, m + 1 + j, m + 2 + j]); }
        }
        for (int i = 0; i < ix.Count; i += 3) { var (a, b, c) = (at[(int)ix[i]], at[(int)ix[i + 1]], at[(int)ix[i + 2]]); if (Vector3.Dot(Vector3.Cross(b.Position - a.Position, c.Position - a.Position), a.Normal + b.Normal + c.Normal) < 0) (ix[i + 1], ix[i + 2]) = (ix[i + 2], ix[i + 1]); }
        return new("towel", new Mesh([.. at], [.. ix]) { Material = new PbrMaterial(Vector4.One, 0, .62f) }, [head], [undo], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), at.Count)], []);
        static float Smooth_(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    }
}
