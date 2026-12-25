using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The mast of the wireless: nine metres of spruce that lie in the snow, two short legs over which the rope gets its height, stays with their pegs, and
/// the aerial itself. Men on the rope raise it. It stays where they have pulled it.
/// </summary>
/// <param name="foot">Where it stands. It lies to the north, and the men pull from the south.</param>
internal sealed class Aerial(Vector3 foot) : Place
{
    private const float Long = 9, Tied = 6.6f, Legs = 2.7f;
    /// <summary>How far it is up, from 0 on the ground to 1.</summary>
    public float Share { get; set; }
    private float _share, _was; private static Mesh? _spar, _rope, _iron, _white, _legs;
    /// <summary>The hands that hold the rope, from the mast to its loose end.</summary>
    public Func<float, IEnumerable<Vector3>>? Hands { get; set; }

    /// <summary>Metres of rope that have gone through the hands.</summary>
    public float Runs { get; set; }

    public override void Lay(World world, Level level) { }
    public override void Tick(World world) => (_was, _share) = (_share, Share);
    private static Vector3 Way(float share) { var (s, c) = SinCos(.055 + (Math.PI / 2 - .055) * share); return new(0, s, -c); }
    private Vector3 Ground(Vector3 at) => at with { Y = South.Height(at.X, at.Z) };
    /// <summary>The last place where the rope lies on wood before it goes to the men.</summary>
    public Vector3 Last(float share) { var foot_ = Ground(foot); var tie = foot_ + Way(share) * Tied; var top = foot_ + new Vector3(0, Legs * 1.03f, .5f); return share > .52f ? tie : top; }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var eye = sight.Eye; if (Vector3.Distance(sight.Eye, foot) > 260) return;
        if (_spar == null)
        {
            var s = new Shape(); s.Tube([new(0, 0, 0), new(0, 4.5f, 0), new(0, Long, 0)], t => .062f - .026f * t, 14); _spar = s.Build(Looks.Spar).Drawn();
            var one = new Shape(); one.Tube([Vector3.Zero, new(0, 0, -.5f), new(0, 0, -1)], _ => 1, 6, false); _rope = one.Build(Looks.Rope).Drawn();
            var iron = new Shape(); foreach (float y in (ReadOnlySpan<float>)[.03f, 4.45f, 4.6f, Tied, Long - .12f]) iron.Tube(new(0, y - .035f, 0), new(0, y + .035f, 0), .070f - .026f * y / Long, 16); foreach (float a in (ReadOnlySpan<float>)[0, 2.1f, 4.2f]) { var (n, c) = MathF.SinCos(a); iron.Tube([.. Enumerable.Range(0, 9).Select(i => { var (u, v) = MathF.SinCos(i * MathF.Tau / 8); return new Vector3(n * (.055f + .02f * v), Long - .12f + .02f * u, c * (.055f + .02f * v)); })], _ => .005f, 6, false); } _iron = iron.Build(Looks.Iron).Drawn();
            var egg = new Shape(); egg.Lump(default, new(.035f, .035f, .055f), 3, .0f, 14, 10); _white = egg.Build(Looks.Paint).Drawn();
            var legs = new Shape(); foreach (int k in (ReadOnlySpan<int>)[-1, 1]) legs.Tube([new(k * .95f, -.1f, .95f), new(-k * .10f, Legs + .22f, .5f)], t => .042f - .010f * t, 12); _legs = legs.Build(Looks.Spar).Drawn();
        }
        var foot_ = Ground(foot); float share = _was + (_share - _was) * sight.Blend; var way = Way(share); var out_ = new Vector3(0, way.Z, -way.Y); var turn = new Matrix4x4(1, 0, 0, 0, way.X, way.Y, way.Z, 0, 0, -out_.Y, -out_.Z, 0, foot_.X, foot_.Y, foot_.Z, 1); var top = foot_ + way * (Long - .12f);
        scene.Batches.Add(new(_spar, [new(turn, Vector4.One)]) { Id = "aerial" }); scene.Batches.Add(new(_iron!, [new(turn, Vector4.One)]) { Id = "aerial" }); scene.Batches.Add(new(_legs!, [new(Matrix4x4.CreateTranslation(foot_), Vector4.One)]) { Id = "aerial" });
        var ropes = new List<Instance>(); void Line(Vector3 a, Vector3 b, float r, float sag, int parts = 12) { var last = a; r = MathF.Max(r, Vector3.Distance(eye, (a + b) / 2) * .0007f); for (int k = 1; k <= parts; k++) { float t = k / (float)parts; var p = Vector3.Lerp(a, b, t) - new Vector3(0, sag * 4 * t * (1 - t), 0); float ground = South.Height(p.X, p.Z) + r; if (p.Y < ground) p.Y = ground; ropes.Add(new(Musher.Between(last, p, r), Vector4.One)); last = p; } }
        // Two stays to the sides are tight from the start, for they lie in the line of its foot. The one to the north comes tight at the end.
        var pegs = new Instance[4]; for (int i = 0; i < 4; i++) { var (s, c) = SinCos(i * Math.PI / 2); var peg = Ground(foot + new Vector3(s * 5.2f, 0, -c * 5.2f)); pegs[i] = new(Matrix4x4.CreateScale(.25f, .055f, .25f) * Matrix4x4.CreateRotationX(.5f * c) * Matrix4x4.CreateRotationZ(-.5f * s) * Matrix4x4.CreateTranslation(peg + new Vector3(0, .08f, 0)), Vector4.One); if (i != 2 || share > .995f) Line(top, peg + new Vector3(0, .14f, 0), .007f, i is 1 or 3 ? .12f : i == 0 ? 2.6f * (1 - share) + .05f : .05f, 18); }
        scene.Batches.Add(new(_spar, pegs) { Id = "aerial" });
        // The rope that raises it.
        var tie = foot_ + way * Tied; var last_ = Last(share); if (last_ != tie) Line(tie, last_, .011f, .02f); if (Hands?.Invoke(sight.Blend) is { } hands) { var from = last_; bool first = true; var held = new List<Vector3>(); foreach (var hand in hands) { if (first) Line(from, hand, .011f, .05f); else for (int k = 0; k < 8; k++) held.Add(Vector3.Lerp(from, hand, k / 8f) - new Vector3(0, .015f * k * (8 - k) / 16f, 0)); from = hand; first = false; } held.Add(from); if (held.Count > 1) Cord.Draw(scene, held, .011f, Runs, .1f); var end = Ground(from + new Vector3(.25f, 0, .5f)); Line(from, end, .011f, .12f); for (int k = 0; k < 3; k++) { var was = Coil(end, 0, k); for (int i = 1; i <= 16; i++) { var p = Coil(end, i, k); ropes.Add(new(Musher.Between(was, p, .011f), Vector4.One)); was = p; } } }
        else if (share > .995f) for (int k = 0; k < 6; k++) for (int i = 0; i < 12; i++) ropes.Add(new(Musher.Between(Turn(i, k), Turn(i + 1, k), .011f), Vector4.One));
        // The aerial between the top and the post by the tents, with an egg of china at both ends.
        if (share > .995f) { var post = Ground(foot + new Vector3(-13, 0, 6)) + new Vector3(0, 3.4f, 0); var span = Vector3.Normalize(post - top); Line(top + span * .5f, post - span * .5f, .004f, .35f, 24); Line(top, top + span * .5f, .006f, 0, 1); Line(post - span * .5f, post, .006f, 0, 1); scene.Batches.Add(new(_white!, [new(Matrix4x4.CreateWorld(top + span * .5f, span, Vector3.UnitY), Vector4.One), new(Matrix4x4.CreateWorld(post - span * .5f, span, Vector3.UnitY), Vector4.One)]) { Id = "aerial" }); scene.Batches.Add(new(_spar, [new(Matrix4x4.CreateScale(1, 3.5f / Long, 1) * Matrix4x4.CreateTranslation(post - new Vector3(0, 3.4f, 0)), Vector4.One)]) { Id = "aerial" }); }
        scene.Batches.Add(new(_rope!, [.. ropes]) { Id = "aerial" });
        Vector3 Turn(int i, int k) { var (s, c) = SinCos(i * Math.Tau / 12); return foot_ + new Vector3(s * .072f, 1.0f + k * .023f + i * .0019f, c * .072f); }
        Vector3 Coil(Vector3 at, int i, int k) { var (s, c) = SinCos(i * Math.Tau / 16 + k); float r = .17f + .04f * k; return at + new Vector3(s * r, .012f + .018f * k, c * r); }
    }
}
