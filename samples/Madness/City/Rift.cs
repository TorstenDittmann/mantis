using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A crack that runs through the snow, past whoever stands there: an open line in the ice, with the crust lifted along both of its lips.</summary>
internal sealed class Rift(Vector2 from, Vector2 to, int seed) : Place
{
    private const float Step = .22f; private const int Piece = 12, Speed = 26; private int _since = -1; private Mesh[] _pieces = [], _lips = []; private readonly List<Vector3> _way = [];
    /// <summary>Let it run. It needs a second for each 26 metres.</summary>
    public void Run() { if (_since < 0) _since = 0; }
    private float Length => Vector2.Distance(from, to);
    private Vector2 Along(float s)
    {
        // It turns sharply every few feet, and keeps its direction all the same.
        var way = (to - from) / Length; var side = new Vector2(-way.Y, way.X); float Sharp(float x, int k) { int i = (int)MathF.Floor(x); return float.Lerp(Masonry.Hash(i, seed, k), Masonry.Hash(i + 1, seed, k), x - i) - .5f; }
        float ends = MathF.Min(1, MathF.Min(s, Length - s) / 3); return from + way * s + side * (ends * 2.6f * Sharp(s / 7, 1) + .9f * Sharp(s / 1.7f, 2) + .16f * Sharp(s / .45f, 3));
    }
    public override void Lay(World world, Level level) { _since = -1; _way.Clear(); int n = (int)(Length / Step); for (int i = 0; i <= n; i++) { var p = Along(i * Length / n); _way.Add(level.On(p.X, p.Y)); } }
    public override void Tick(World world)
    {
        if (_since < 0) return; _since++; int all = (int)(Length / Speed * 60); if (_since > all || _since % 11 != 1) return; var at = _way[Math.Min(_way.Count - 1, _since * _way.Count / all)]; world.Say("crack", at, Vector3.UnitY, 1.4f, "rift", "ice"); if (world.Hero.Flat(at) < 5) world.Hero.Stumble(.35f, .4f);
    }
    private void Build()
    {
        var gap = Matter.Round("clearice", new Wear(.1f, 0) { Tint = new(.03f, .06f, .10f, .2f) }); var crust = Matter.Round("glacier", new Wear(0, 0) { Snow = .35f, Hard = .6f }); int n = (_way.Count - 1) / Piece; (_pieces, _lips) = (new Mesh[n], new Mesh[n]);
        for (int p = 0; p < n; p++)
        {
            var (dark, points, order, rows) = (new List<Vertex>(), new List<Vertex>(), new List<uint>(), new List<uint>());
            for (int i = 0; i <= Piece; i++)
            {
                int q = p * Piece + i; var at = _way[q]; var way = _way[Math.Min(q + 2, _way.Count - 1)] - _way[Math.Max(0, q - 2)]; var side = Vector3.Normalize(new(-way.Z, 0, way.X)); float share = q / (float)_way.Count, wide = (.05f + .11f * Masonry.Hash(q / 5, seed, 4)) * MathF.Min(1, 6 * MathF.Min(share, 1 - share)) + .008f;
                foreach (int k in (ReadOnlySpan<int>)[-1, 1]) dark.Add(new(at + side * (k * wide) + new Vector3(0, .012f, 0), Vector3.UnitY, Vector4.One, new(k, q)));
                if (i < Piece) { uint a = (uint)i * 2; order.AddRange([a, a + 1, a + 3, a, a + 3, a + 2, a, a + 3, a + 1, a, a + 2, a + 3]); }
                // Each lip is a plate that has been pushed up on the side of the crack, and falls off to the snow.
                foreach (int k in (ReadOnlySpan<int>)[-1, 1])
                {
                    float up = .02f + .10f * Masonry.Hash(q / 3, seed + k, 5) * Masonry.Hash(q / 9, seed + k, 6), far = .16f + .4f * Masonry.Hash(q / 4, seed + k, 7); uint first = (uint)points.Count; Vector3 rim = at + side * (k * wide), tip = rim + new Vector3(0, up, 0), foot = at + side * (k * (wide + far)) - new Vector3(0, .03f, 0); var out_ = Vector3.Normalize(new Vector3(side.X * k * up, far, side.Z * k * up));
                    points.AddRange([new(rim - new Vector3(0, .05f, 0), side * -k, Vector4.One with { W = .3f }, default), new(tip, side * -k, Vector4.One, default), new(tip, out_, Vector4.One, default), new(foot, out_, Vector4.One, default)]);
                    if (i < Piece) foreach (uint j in (ReadOnlySpan<uint>)[0, 2]) { uint a = first + j, b = a + 1, c = a + 8, d = b + 8; rows.AddRange([a, b, d, a, d, c, a, d, b, a, c, d]); }
                }
            }
            _pieces[p] = new([.. dark], [.. order]) { Shading = gap }; _lips[p] = new([.. points], [.. rows]) { Shading = crust };
        }
    }
    public override IEnumerable<float> Load(World world) { Build(); yield return 1; }
    public override void Every(Scene scene) { foreach (var mesh in (Mesh[])[_pieces[0], _lips[0]]) scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color }); }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_since < 0) return; if (_pieces.Length == 0) Build(); int open = Math.Min(_pieces.Length, 1 + (int)(_since * Speed / 60f / (Step * Piece)));
        for (int p = 0; p < open; p++) { scene.Batches.Add(new(_pieces[p], [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color, Id = "rift" }); scene.Batches.Add(new(_lips[p], [new(Matrix4x4.Identity, Vector4.One)]) { Id = "rift" }); }
    }
}
