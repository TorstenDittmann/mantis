using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>
/// What one sees from the street of who is at home: somebody goes past the lamp behind the paper, and the light of the windows lies on the ground before the house. A house without light has none of it, so that a lit one means something.
/// All of it follows from the time alone.
/// </summary>
internal static class AtHome
{
    private const float Ken = Townhouse.Ken, Sill = .72f, Wide = Ken - .10f, High = Townhouse.First - .92f; private const int Most = 5;
    private static readonly Mantis.Game.Assets Files = Mantis.Game.Assets.Load(typeof(ProjectGame).Assembly);
    private static readonly Lazy<Mesh> Window = new(() =>
    {
        const int n = 8; var v = new List<Vertex>(); var ix = new List<uint>(); for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++) { float x = Wide * i / n, y = High * j / n; v.Add(new(new(x, y, 0), Vector3.UnitZ, Vector4.One, new(x, y))); }
        for (uint j = 0; j < n; j++) for (uint i = 0; i < n; i++) { uint q = j * (n + 1) + i, r = q + n + 1; ix.AddRange([q, q + 1, r, q + 1, r + 1, r]); }
        return new([.. v], [.. ix]) { Shading = Files.Surface("homes_passer").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix, Cull = MaterialCull.None }) };
    });

    /// <summary>Where somebody is behind a front that is <paramref name="far"/> metres wide, and which way he goes. He walks through, is busy in the back, and comes again.</summary>
    private static (float X, bool Right) Walks(int house, float time, float far)
    {
        float turn = 15 + 9 * Maker.Dice(house, 5301), t = (time + 40 * Maker.Dice(house, 5302)) % (2 * turn); bool right = t < turn; float go = t % turn * .62f - .6f; return (right ? go : far - go, right);
    }

    private static readonly List<(float Far, Vector3 At, Vector3 Out, float Strong)> Falls = [];
    /// <summary>One house with light in it, whose front stands at <paramref name="at"/>. <see cref="Fall"/> has to follow when all houses of a place are told.</summary>
    public static void Draw(Canvas canvas, Townhouse house, Homestead at, float strong = 1)
    {
        var middle = at.On(0, 1.5f, house.Z); float far = Vector3.Distance(canvas.Eye, middle); if (far > 48 || !canvas.Sees(middle, house.X + 5, 60)) return; var out_ = at.On(0, 0, 1) - at.On(0, 0, 0); if (Vector3.Dot(canvas.Eye - middle, out_) < 0) return;
        var place = at.Place; var (x, right) = Walks(house.Seed, canvas.Time, 2 * house.X); float who = (house.Seed % 3) * .5f; List<Instance> panes = []; float best = 9, bay = float.NaN;
        for (int i = 0; i < house.Front.Length; i++)
        {
            if (!house.Shines(i)) continue; float left = -house.X + i * Ken + .05f, p = x - i * Ken - .05f; if (p > -.6f && p < Wide + .6f) panes.Add(new(Matrix4x4.CreateTranslation(left, Sill, house.Z + .045f) * place, new((p + 0) / 8, who, right ? 1 : 0, 1)));
            float off = Abs(left + Wide / 2); if (off < best) (best, bay) = (off, left + Wide / 2);
        }
        if (panes.Count > 0) canvas.Scene.Batches.Add(new(Window.Value, [.. panes]) { Id = "home-passer-" + house.Seed, Passes = RenderPass.Color });
        if (!float.IsNaN(bay)) Falls.Add((far, at.On(bay, 1.75f, house.Z + .30f), out_, strong));
    }
    /// <summary>The light of the nearest windows on the ground before them. It throws no shadows, and beyond the fifth house nobody misses it.</summary>
    public static void Fall(Canvas canvas)
    {
        Falls.Sort((a, b) => a.Far.CompareTo(b.Far)); for (int i = 0; i < Falls.Count && i < Most; i++) { var (far, at, out_, strong) = Falls[i]; float seen = Math.Clamp((48 - far) / 10, 0, 1); canvas.Lights.Add(LocalLight.Spot(at, new Vector3(1, .58f, .25f) * (2.4f * strong * seen), 10, Vector3.Normalize(out_ - new Vector3(0, .75f, 0)), .40f, 1.30f) with { Falloff = 1.1f, Scatter = .1f, Specular = .2f }); }
        Falls.Clear();
    }
}
