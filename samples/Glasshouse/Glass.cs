using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Vector3;

namespace MantisProject;

internal sealed partial class Conservatory
{
    private enum Tile { Glass, Glow, Shaft, Mist }
    private const int MistBanks = 6;
    private readonly record struct Pane(Vector3 A, Vector3 B, Vector3 C, Vector3 D, Vector4 Color, Tile Tile);
    private readonly List<Pane> _panes = [];
    private readonly List<(Vector3 Position, float Size)> _glows = [];
    private readonly Vector3[] _pollen = new Vector3[132];
    // Three meshes share one sorted vertex array: the glass shell, the soft mist and shafts, then glows.
    private readonly Mesh[] _layers = new Mesh[3];
    private int _fixed;
    private float[] _depths = [];
    private int[] _order = [];

    // One alpha atlas lets us interleave glints, panes, light and mist in the same sorted draw.
    // Reserve pure white at UV(0,0) for the architecture, plants and viewfinder.
    private static Atlas GlassAtlas()
    {
        var rgba = new byte[512 * 512 * 4];
        for (int y = 0; y < 512; y++)
        for (int x = 0; x < 512; x++)
        {
            int index = 4 * (y * 512 + x);
            var tile = (Tile)(x / 256 + 2 * (y / 256));
            float u = (x % 256 - 127.5f) / 127.5f, v = (y % 256 - 127.5f) / 127.5f;
            float diagonal = u + v * .67f;
            float radius = Sqrt(u * u + v * v);
            float alpha = tile switch
            {
                // Narrow refracted streaks soften towards the middle of each pane.
                Tile.Glass => .45f + .16f * v + .19f * Pow(Max(Abs(u), Abs(v)), 7)
                    + .28f * Exp(-86 * (diagonal - .4f) * (diagonal - .4f))
                    + .16f * Exp(-730 * (diagonal - .57f) * (diagonal - .57f)),
                Tile.Glow => Pow(Max(0, 1 - radius), 3.5f),
                Tile.Shaft => (1 - Abs(v)) * Pow(1 - u * u, 3) * (.78f + .22f * Sin(u * 14)),
                _ => Max(0, 1 - radius) * (.734f + .19f * Sin(u * 8 + v * 4) + .069f * Cos(23 * u - 6 * v))
            };
            rgba[index] = rgba[index + 1] = rgba[index + 2] = 255;
            rgba[index + 3] = index == 0 ? (byte)255 : (byte)(255 * Math.Clamp(alpha, 0, 1));
        }
        return new(512, 512, rgba);
    }

    private void Panel(Vector3 origin, Vector3 u, Vector3 v, int color, float alpha) =>
        _panes.Add(new(origin, origin + u, origin + u + v, origin + v, Rgb(color, alpha), Tile.Glass));

    private void PrepareGlass()
    {
        for (int i = 0; i < 15; i++)
        {
            var p = new Vector3(Range(-2.3f, 2.2f), .11f, Range(-9, 6));
            var q = p + Sun * 16;
            var w = UnitX * Range(.24f, 1.27f);
            _panes.Add(new(p - w, p + w, q + w, q - w, Rgb(0xffe5ac, Range(.07f, .19f)), Tile.Shaft));
        }
        for (int i = 0; i < _pollen.Length; i++)
            _pollen[i] = new(Range(-4, 4), Range(.57f, 5.2f), Range(-9, 9));

        _fixed = _panes.Count;
        int count = _fixed + _glows.Count + _pollen.Length + MistBanks;
        _depths = new float[count];
        _order = new int[count];
        uint[] indices = new uint[count * 6];
        for (int i = 0; i < count; i++)
        {
            uint n = (uint)(4 * i);
            indices[6 * i] = indices[6 * i + 3] = n;
            indices[6 * i + 1] = n + 1;
            indices[6 * i + 2] = indices[6 * i + 4] = n + 2;
            indices[6 * i + 5] = n + 3;
        }
        // Layer sizes stay fixed: the panes and shafts above, then six mist banks and the glows.
        var vertices = new Vertex[count * 4];
        int glass = _panes.Count(p => p.Tile == Tile.Glass), soft = _fixed - glass + MistBanks;
        _layers[0] = new(vertices, indices[..(glass * 6)]) { Surface = Surface.Smoke };
        _layers[1] = new(vertices, indices[(glass * 6)..((glass + soft) * 6)]) { Surface = Surface.Smoke };
        _layers[2] = new(vertices, indices[((glass + soft) * 6)..]) { Surface = Surface.Smoke };
    }

    // The camera stays inside the convex shell, so its glass is behind everything else that blends.
    // Mist and light shafts fade over 60 cm where they cut through the path, beds and stands.
    private static int Layer(Tile tile) => tile switch { Tile.Glass => 0, Tile.Shaft or Tile.Mist => 1, _ => 2 };

    private void DrawGlass(Shot shot)
    {
        _panes.RemoveRange(_fixed, _panes.Count - _fixed);
        var forward = Normalize(shot.Target - shot.Eye);
        var right = Normalize(Cross(forward, UnitY));
        var up = Cross(right, forward);
        void Glow(Vector3 p, float radius, Vector4 tint)
        {
            var x = right * radius;
            var y = up * radius;
            _panes.Add(new(p - x - y, p + x - y, p + x + y, p - x + y, tint, Tile.Glow));
        }

        foreach (var (p, size) in _glows)
            Glow(p - forward * size * .13f, size * .56f, Rgb(0xffad2e, .81f));
        for (int i = 0; i < _pollen.Length; i++)
        {
            float a = i * 2.4f + shot.Phase;
            var p = _pollen[i] + new Vector3(.51f * Sin(a), .27f * Cos(a) + .08f * Sin(3 * a + i), .46f * Cos(a + i));
            float visible = Math.Clamp((Dot(p - shot.Eye, forward) - .45f) * 1.4f, 0, 1);
            Glow(p, .043f + .018f * Sin(2 * a), Rgb(0xffef8b, visible * (.64f + .28f * Cos(3 * a))));
        }
        for (int i = 0; i < MistBanks; i++)
        {
            var p = new Vector3(Signs[i % 2] * 2.4f + Sin(shot.Phase + i), .25f, -8 + 2.4f * i);
            var x = right * 5;
            var y = UnitY * 1.45f;
            _panes.Add(new(p - x - y, p + x - y, p + x + y, p - x + y, Rgb(0xbee5cd, .24f), Tile.Mist));
        }

        // Depth test against the path and foliage. Submit farthest centers first within each layer,
        // without letting a near pane write depth over a distant glow. Reuse the same GPU buffers.
        for (int i = 0; i < _panes.Count; i++)
        {
            var pane = _panes[i];
            _depths[i] = -Dot((pane.A + pane.B + pane.C + pane.D) * .25f - shot.Eye, forward)
                + 1e4f * (Layer(pane.Tile) - 2);
            _order[i] = i;
        }
        Array.Sort(_depths, _order);
        for (int i = 0; i < _order.Length; i++)
        {
            var pane = _panes[_order[i]];
            float u = ((int)pane.Tile & 1) * .5f + .002f;
            float v = ((int)pane.Tile / 2) * .5f + .002f;
            var data = _layers[0].Vertices.AsSpan(i * 4, 4);
            // A fanlight wedge has one corner at the hub. Split its left edge
            // so both triangles use the same fixed index layout as sorted quads.
            bool wedge = pane.A == pane.B;
            data[0] = new(wedge ? (pane.A + pane.D) * .5f : pane.A, UnitY, pane.Color,
                new(u, wedge ? v + .248f : v));
            data[1] = new(pane.B, UnitY, pane.Color, new(wedge ? u : u + .496f, v));
            data[2] = new(pane.C, UnitY, pane.Color, new(u + .496f, v + .496f));
            data[3] = new(pane.D, UnitY, pane.Color, new(u, v + .496f));
        }
        _layers[0].MarkVerticesChanged();
        _scene.Batches.Add(new(_layers[0], IdentityInstance) { Passes = RenderPass.Transparent });
        _scene.Batches.Add(new(_layers[1], IdentityInstance) { Passes = RenderPass.Transparent, SoftDistance = .6f });
        _scene.Batches.Add(new(_layers[2], IdentityInstance) { Passes = RenderPass.Transparent });
    }
}
