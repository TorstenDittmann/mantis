using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// What is left where a shoggoth has gone: a band of black slime as wide as a cart, thick at its edges, that comes down one wall, crosses the floor and goes up
/// another. Drops hang from it where it is steep. Nothing is drawn before <see cref="Since"/> is set.
/// </summary>
/// <param name="way">Points in its middle, on the floor and on the walls.</param>
/// <param name="outs">For each point the direction out of the stone.</param>
internal sealed class Passed(Vector3[] way, Vector3[] outs, float wide) : Place
{
    /// <summary>The tick at which it went through here.</summary>
    public int? Since { get; set; }
    private const int Across = 28, Puffs = 90; private readonly PuffField _steam = new(Puffs, new() { Erosion = .6f, Translucency = .8f, Billows = 2 }); private const float Step = .12f; private Mesh? _band; 
    public override void Lay(World world, Level level) { }
    public override IEnumerable<float> Load(World world)
    {
        var points = new List<Vertex>(); var order = new List<uint>(); var rows = new List<(Vector3 At, Vector3 Out)>();
        for (int i = 0; i + 1 < way.Length; i++)
        {
            Vector3 a = i > 0 ? way[i - 1] : way[i] * 2 - way[i + 1], b = way[i], c = way[i + 1], d = i + 2 < way.Length ? way[i + 2] : way[i + 1] * 2 - way[i]; int steps = Math.Max(2, (int)(Vector3.Distance(b, c) / Step)); bool bend = Vector3.Dot(outs[i], outs[i + 1]) < .99f;
            for (int k = 0; k < steps; k++) { float t = k / (float)steps; rows.Add((bend || !Flat(i) ? Vector3.Lerp(b, c, t) : .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t), Vector3.Normalize(Vector3.Lerp(outs[i], outs[i + 1], t)))); }
        }
        bool Flat(int i) => outs[i].Y > .9f && outs[i + 1].Y > .9f;
        yield return .1f; float gone = 0;
        for (int r = 0; r < rows.Count; r++)
        {
            var (at, out_) = rows[r]; var ahead = Vector3.Normalize(rows[Math.Min(r + 3, rows.Count - 1)].At - rows[Math.Max(r - 3, 0)].At); var side = Vector3.Normalize(Vector3.Cross(ahead, out_)); if (r > 0) gone += Vector3.Distance(at, rows[r - 1].At); float end = Math.Clamp(MathF.Min(r, rows.Count - 1 - r) / 9f, 0, 1);
            for (int k = 0; k <= Across; k++)
            {
                // It heaved itself along in pulls: the edge swells and draws in, and what it pushed aside lies in thick folds.
                float x = k * 2f / Across - 1, edge = MathF.Abs(x), pull = SeededNoise.Fractal(new Vector2(gone * .55f, x > 0 ? 3 : 9), 3, 811), half = wide / 2 * (.86f + .34f * pull) * (.25f + .75f * end), fold = MathF.Exp(-MathF.Pow((edge - .88f) / .085f, 2)), dry = SeededNoise.Fractal(new Vector2(gone * .8f, x * 2.6f), 3, 812);
                float high = (edge >= .999f ? -.02f : .032f + .055f * fold * (.7f + .8f * pull) + .010f * MathF.Max(0, dry) + .008f * MathF.Sin(gone * 7 + x * x * 5) * (1 - edge)); points.Add(new(at + side * (x * half) + out_ * high, out_, Vector4.One, new(x, gone)));
                if (r + 1 < rows.Count && k < Across) { uint q = (uint)(r * (Across + 1) + k), n = q + Across + 1; order.AddRange([q, q + 1, n + 1, q, n + 1, n]); }
            }
            if (r % 60 == 59) yield return .1f + .6f * r / rows.Count;
        }
        // Normals from the shape itself, and the side that one sees.
        for (int r = 0; r < rows.Count; r++) { for (int k = 0; k <= Across; k++) { int i = r * (Across + 1) + k; Vector3 u = points[r * (Across + 1) + Math.Min(k + 1, Across)].Position - points[r * (Across + 1) + Math.Max(k - 1, 0)].Position, v = points[Math.Min(r + 1, rows.Count - 1) * (Across + 1) + k].Position - points[Math.Max(r - 1, 0) * (Across + 1) + k].Position, n = Vector3.Normalize(Vector3.Cross(u, v)); points[i] = points[i] with { Normal = Vector3.Dot(n, rows[r].Out) < 0 ? -n : n }; } if (r % 80 == 79) yield return .7f + .2f * r / rows.Count; }
        for (int i = 0; i < order.Count; i += 3) { var (a, b, c) = (points[(int)order[i]], points[(int)order[i + 1]], points[(int)order[i + 2]]); if (Vector3.Dot(Vector3.Cross(b.Position - a.Position, c.Position - a.Position), a.Normal) < 0) (order[i + 1], order[i + 2]) = (order[i + 2], order[i + 1]); }
        _band = new Mesh([.. points], [.. order]) { Shading = Burrows.Rock }.Drawn(); yield return 1;
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        // Before it has gone through, a crumb of it lies under the floor, so that no picture stops for its shader.
        if (_band is { } band) scene.Batches.Add(new(band, [new(Since != null ? Matrix4x4.Identity : Matrix4x4.CreateScale(.0001f) * Matrix4x4.CreateTranslation(sight.Eye + sight.Forward - new Vector3(0, 3, 0)), Vector4.One)]) { Data = [new(3, Since is { } then ? .05f * MathF.Exp(-(sight.Seconds - then / 60f) / 60) : 0, 0, 0)], Passes = RenderPass.Color, Id = "passed" });
        // It is as warm as blood, and the air is eighteen below. Thin steam stands over it, until it is cold.
        _steam.Clear(); float since = Since is { } from ? sight.Seconds - from / 60f : 0, warm = Since != null ? .30f + .70f * MathF.Exp(-since / 45) : 0; float whole = 0; for (int i = 2; i + 3 < way.Length; i++) whole += Vector3.Distance(way[i], way[i + 1]);
        for (int i = 0; i < Puffs; i++)
        {
            float H(int n) => Masonry.Hash(i, n, 913); float turn = (sight.Seconds * (.09f + .06f * H(0)) + H(1)) % 1, along = H(2) * whole, off = (H(3) - .5f) * wide * .7f, size = .75f + 1.5f * turn; int k = 2; while (k + 4 < way.Length && along > Vector3.Distance(way[k], way[k + 1])) { along -= Vector3.Distance(way[k], way[k + 1]); k++; }
            var at = Vector3.Lerp(way[k], way[k + 1], Math.Clamp(along / Vector3.Distance(way[k], way[k + 1]), 0, 1)) + new Vector3(.25f * MathF.Sin(sight.Seconds * .5f + i), .12f + 1.15f * turn, off); float cover = .036f * warm * MathF.Min(1, turn * 5) * (1 - turn) * (1 - turn) * 1.6f; if (cover > .001f) _steam.Add(new(at, size, new(.80f, .82f, .80f), cover, H(5), Wear: .1f + .6f * turn, Height: size * 1.5f));
            else if (i == 0) _steam.Add(new(sight.Eye + sight.Forward - new Vector3(0, 3, 0), .01f, Vector3.One, .002f, 0));
        }
        _steam.Draw(scene);
    }
}
