using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The way that a thing in the hands would fly if one let it go now, and where it comes down. Only for the eye.</summary>
internal sealed class Arc
{
    /// <summary>It lands well, somebody catches it or it hits what it should, or it is lost.</summary>
    public enum Ends { Safe, Hits, Lost }
    private const float Apart = .34f;
    private static readonly Vector3 Pale = new(1.5f, 1.55f, 1.6f), Warm = new(2.6f, 1.75f, .75f), Rust = new(1.9f, .42f, .22f);
    private readonly List<Vector3> _way = []; private Vector3 _lands, _up = Vector3.UnitY, _colour = Pale; private float _on, _was, _wide = .5f; private bool _shown;

    /// <summary>Say it again in each tick in which it should be seen.</summary>
    /// <param name="way">Points of the flight, from the hands on.</param>
    /// <param name="up">Which way the ground faces where it lands.</param>
    /// <param name="wide">The radius of the ring there.</param>
    /// <param name="side">How far beside the eyes it begins. Seen from right behind, a throw is only a column.</param>
    public void Show(List<Vector3> way, Vector3 lands, Ends ends, Vector3? up = null, float wide = .5f, Vector3 side = default)
    {
        _way.Clear(); for (int i = 0; i < way.Count; i++) { float left = 1 - i / MathF.Max(1f, way.Count - 1); _way.Add(way[i] + side * (left * left)); } (_lands, _up, _wide, _shown) = (lands, up ?? Vector3.UnitY, wide, true); var to = ends switch { Ends.Hits => Warm, Ends.Lost => Rust, _ => Pale }; _colour = _on < .05f ? to : Vector3.Lerp(_colour, to, .25f);
    }
    public void Tick() { _was = _on; _on = Math.Clamp(_on + (_shown ? .12f : -.14f), 0, 1); _shown = false; }

    private static Mesh Quad(float ring) => new([Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1)], [0, 1, 2, 0, 2, 3])
    {
        Shading = Stock.Core.Surface("hands_arc").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, Cull = MaterialCull.None, Fog = false }).With("rimmed", new Vector4(ring, 0, 0, 0))
    };
    private static Vertex Corner(float x, float y) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, new((x + 1) / 2, (y + 1) / 2));
    private static Mesh? s_bead, s_ring;
    /// <summary>Both of its shapes, for whoever has not thrown anything yet. See Game.Looks.</summary>
    public static void Every(Scene scene, Matrix4x4 at) { scene.Batches.Add(new(s_bead ??= Quad(0), [new(at, Vector4.One)]) { Passes = RenderPass.Transparent, Id = "arc" }); scene.Batches.Add(new(s_ring ??= Quad(1), [new(at, Vector4.One)]) { Passes = RenderPass.Transparent, Id = "landing" }); }

    public void Draw(Scene scene, World world, in Sight sight)
    {
        float on = _was + (_on - _was) * sight.Blend; if (on <= .01f || _way.Count < 2) return; s_bead ??= Quad(0); s_ring ??= Quad(1); var beads = new List<Instance>(); float now = (world.Tick + sight.Blend) / 60, whole = 0; for (int i = 1; i < _way.Count; i++) whole += Vector3.Distance(_way[i - 1], _way[i]);
        // They run slowly along the way, and none is right before the eyes.
        float next = now * .9f % Apart, gone = 0;
        for (int i = 1; i < _way.Count; i++)
        {
            var (a, b) = (_way[i - 1], _way[i]); float far = Vector3.Distance(a, b);
            for (; next <= gone + far && beads.Count < 90; next += Apart)
            {
                var at = Vector3.Lerp(a, b, (next - gone) / MathF.Max(1e-4f, far)); var way = sight.Eye - at; float off = way.Length(); float there = Math.Clamp((off - .7f) / .9f, 0, 1) * Math.Clamp((whole - next) / .3f, 0, 1) * on; if (there <= .01f) continue;
                beads.Add(new(Matrix4x4.CreateScale(MathF.Max(.036f, off * .0085f)) * Facing(way / off) * Matrix4x4.CreateTranslation(at), new(_colour, there * .85f)));
            }
            gone += far;
        }
        if (beads.Count > 0) scene.Batches.Add(new(s_bead, [.. beads]) { Passes = RenderPass.Transparent, Id = "arc" });
        float beat = 1 + .05f * MathF.Sin(now * 5); scene.Batches.Add(new(s_ring, [new(Matrix4x4.CreateScale(_wide * beat) * Facing(_up) * Matrix4x4.CreateTranslation(_lands + _up * .05f), new(_colour, on))]) { Passes = RenderPass.Transparent, Id = "landing" });
    }
    private static Matrix4x4 Facing(Vector3 way) { var side = Vector3.Normalize(Vector3.Cross(MathF.Abs(way.Y) > .95f ? Vector3.UnitX : Vector3.UnitY, way)); var up = Vector3.Cross(way, side); return new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, way.X, way.Y, way.Z, 0, 0, 0, 0, 1); }
}
