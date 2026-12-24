using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The way from the city down to the abyss, which chapters 12 and 13 share: a hall, two steep passages with a landing between them, the round vault a
/// hundred feet wide and fifty high with low archways all around, and below it the <see cref="Cavern"/>.
/// </summary>
internal sealed class DeepWay : Place
{
    /// <summary>The vault from its middle to a wall, and the height at which the dome begins.</summary>
    private const float Wide = 15, Drum = Halls.Foot + Halls.Band * 5; private const int Sides = 20;
    private static readonly Vector3 V = BlindBirds.Vault;
    private static readonly RoomMood Dry = new(.10f, .35f, .6f), Warm = new(0, .75f, .25f, 0, .15f) { Courses = ["ornament", "story", "dots", "copy", "ornament"] };
    /// <summary>The low archways that are not choked, by their direction, and where one can stand in them.</summary>
    public static readonly Vector3[] Hides = [Around(3, Wide + 2.6f), Around(7, Wide + 2.6f), Around(13, Wide + 2.6f), Around(17, Wide + 2.6f)];
    private readonly Halls _halls = new(); private readonly Room _drum; private readonly List<Vector3[]> _dome = [], _rim = []; private Batch? _cap; private Batch? _behind;
    public Cavern Cavern { get; }
    /// <param name="cut">Something else goes on behind the galleries of the cave, eight metres in.</param>
    public DeepWay(bool cut = false)
    {
        Cavern = new() { Reach = cut ? 8 : 17 }; var h = _halls;
        var hall = h.Box("way-hall", new(-5, 0, -4), new(5, 5.2f, 6), Dry, 81); var one = h.Passage("way-one", new(0, 0, -4.8f), new(0, -3.5f, -20.2f), 3.4f, 4.1f, Dry, 82); var landing = h.Box("way-landing", new(-4.6f, -3.5f, -28), new(4.6f, 1.4f, -21), Dry with { Damp = .55f }, 83); var two = h.Passage("way-two", new(0, -3.5f, -28.8f), new(0, -8, -42.2f), 3.4f, 4.1f, Warm, 84);
        float corner = Wide / Exact.SinCos(Math.PI / Sides).Cos; _drum = h.Add(new() { Name = "vault", Floor = [.. Enumerable.Range(0, Sides).Select(i => V + Exact.Scale(Direction((i + .5) * Math.Tau / Sides), corner))], High = Drum, Mood = Warm, Seed = 85, Corbel = 0, Roofed = false });
        h.Door(hall, one, new(0, 0, -4.4f)); h.Door(one, landing, new(0, -3.5f, -20.6f)); h.Door(landing, two, new(0, -3.5f, -28.4f)); h.Door(two, _drum, new(0, -8, -42.6f), 2.5f, 3.5f, Warm);
        for (int i = 1; i < Sides; i += 2)
        {
            bool open = i is 3 or 7 or 13 or 17; float deep = open ? 6.4f : 3.6f; var side = h.Passage($"arch-{i}", Around(i, Wide + .8f), Around(i, Wide + .8f + deep), 2.5f, 2.5f, Warm, 90 + i); h.Door(_drum, side, Around(i, Wide), 1.9f, 2.15f, Warm); h.Rubble.Heap(Around(i, Wide + deep - .1f), 1.25f, 1.9f, 26, .9f, 300 + i);
        }
        // The black mouth of the great tunnel is an arch as wide as the tunnel.
        var (wall, u) = _drum.Nearest(BlindBirds.Mouth); const float R = Cavern.Half; var rows = new List<(float, float, float)> { (0, u - R, u + R) }; for (int i = 0; i <= 5; i++) { var (s, c) = Exact.SinCos(i * Math.PI / 10); rows.Add((R + R * s, u - R * c, u + R * c)); } rows[^1] = (R * 2, u, u); _drum.Gaps.Add(new(wall, [.. rows], true));
        // Rows of stones up to a cap, on a circle that is a little higher than wide, so that the whole is fifty feet high.
        const int Rows = 11; const float High = 15.24f - Drum - .3f; float R0 = Wide - .02f; double most = Math.PI / 2 * .965;
        for (int r = 0; r < Rows; r++)
        {
            var (a, b) = (Exact.SinCos(most * r / Rows), Exact.SinCos(most * (r + 1) / Rows)); int n = R0 * a.Cos > 4.6f ? 40 : 20;
            for (int i = 0; i < n; i++) { var (p, q) = (Direction((i + r % 2 * .5) * Math.Tau / n), Direction((i + 1 + r % 2 * .5) * Math.Tau / n)); var low = V + new Vector3(0, Drum + .3f + High * a.Sin, 0); var up = V + new Vector3(0, Drum + .3f + High * b.Sin, 0); _dome.Add([low + Exact.Scale(q, R0 * a.Cos), low + Exact.Scale(p, R0 * a.Cos), up + Exact.Scale(p, R0 * b.Cos), up + Exact.Scale(q, R0 * b.Cos)]); }
        }
        var top = Exact.SinCos(most); _dome.Add([.. Enumerable.Range(0, 20).Select(i => V + new Vector3(0, Drum + .3f + High * top.Sin, 0) + Exact.Scale(Direction(i * Math.Tau / 20), R0 * top.Cos))]);
        // A ledge between the wall and the dome.
        float inner = corner * (Wide - .34f) / Wide; for (int i = 0; i < Sides; i++) { var (p, q) = (Direction((i - .5) * Math.Tau / Sides), Direction((i + .5) * Math.Tau / Sides)); var (y0, y1) = (V + new Vector3(0, Drum, 0), V + new Vector3(0, Drum + .34f, 0)); Vector3 A(Vector3 y, Vector3 d, float r) => y + Exact.Scale(d, r); _rim.Add([A(y0, q, inner), A(y0, p, inner), A(y1, p, inner), A(y1, q, inner)]); _rim.Add([A(y0, q, corner + .1f), A(y0, p, corner + .1f), A(y0, p, inner), A(y0, q, inner)]); _rim.Add([A(y1, q, inner), A(y1, p, inner), A(y1, p, corner + .3f), A(y1, q, corner + .3f)]); }
        h.Rubble.Heap(V + new Vector3(8.4f, 0, 5), 1.6f, .9f, 30, .9f, 401).Heap(V + new Vector3(-9.6f, 0, -4.4f), 1.3f, .7f, 24, .8f, 402).Heap(V + new Vector3(-3.4f, 0, 9.8f), .9f, .5f, 16, .6f, 403).Scatter(new(-4.4f, -3.5f, -21.4f), new(-4.4f, -3.5f, -27.6f), -1, 40, .28f, 404).Scatter(new(4.8f, 0, 5.8f), new(4.8f, 0, -3.8f), 1, 50, .3f, 405);
    }
    // Clockwise from the south, seen from above: 0 is the way in, half a turn is the tunnel.
    private static Vector3 Direction(double turn) { var (s, c) = Exact.SinCos(turn); return new(s, 0, c); }
    private static Vector3 Around(int side, float far) => V + Exact.Scale(Direction(side * Math.Tau / Sides), far);

    public override void Lay(World world, Level level)
    {
        _halls.Lay(world, level); Cavern.Lay(world, level);
        level.Later.Enqueue(() => { var shape = new Halls.Hull(); foreach (var s in _dome) for (int i = 1; i + 1 < s.Length; i++) shape.Add(s[0], s[i], s[i + 1]); foreach (var s in _rim) shape.Quad(s[0], s[1], s[2], s[3]); shape.Lay(level, Stuff.Stone); });
        level.Zones.Add(new("way", new(-6, -9, -43), new(6, 6, 7), "tunnel") { Shelter = 1, Warmer = 2 }); level.Zones.Add(new("vault", V - new Vector3(23, 1, 23), V + new Vector3(23, 16, 15.4f), "vault") { Shelter = 1, Warmer = 6 });
        // The tunnel is behind the vault and must win there.
        level.Zones.Add(new("mouth", new(-3, -9, Cavern.Lined), new(3, -3, BlindBirds.Mouth.Z), "tunnel") { Shelter = 1, Warmer = 8 });
    }

    public override IEnumerable<float> Load(World world)
    {
        foreach (float t in _halls.Load(world)) yield return t * .5f;
        var mason = new Mason(8080); int k = 0; foreach (var s in _dome.Concat(_rim)) { Set(mason, s, Warm.Tone * (k > _dome.Count ? 1.05f : .95f)); if (++k % 60 == 0) yield return .5f; }
        if (mason.Mesh(DeepFinish.Stone(Warm.Look, 0)) is { } mesh) _cap = Batch(mesh, "dome"); var dark = new List<Vertex>(); var faces = new List<uint>();
        foreach (var s in _dome) { uint first = (uint)dark.Count; foreach (var p in s) { var out_ = Vector3.Normalize(p - V - new Vector3(0, Drum, 0)); dark.Add(new(p + out_ * .12f, -out_, new(.1f, .1f, .1f, .2f), new(p.X, p.Z))); } for (uint i = 1; i + 1 < s.Length; i++) faces.AddRange([first, first + i, first + i + 1]); } _behind = Batch(new([.. dark], [.. faces]) { Shading = DeepFinish.Stone(Warm.Look, 0) }, "behind-dome"); yield return .55f;
        foreach (float t in Cavern.Load(world)) yield return .55f + t * .45f;
    }
    private static Batch Batch(Mesh mesh, string id) => new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Id = id, StaticTransforms = true };
    // Corners in order as seen from below.
    private static void Set(Mason mason, Vector3[] s, Vector3 tone) { var right = Vector3.Normalize(s[1] - s[0]); var middle = Vector3.Zero; foreach (var p in s) middle += p / s.Length; var up = middle - s[0]; up = Vector3.Normalize(up - right * Vector3.Dot(up, right)); mason.Stone(new Face(s[0], right, up), [.. s.Select(p => new Vector2(Vector3.Dot(p - s[0], right), Vector3.Dot(p - s[0], up)))], tone, mason.Next(-.01f, .02f), 1.5f, .02f, .05f); }

    public override void Draw(Scene scene, World world, in Sight sight) { _halls.Draw(scene, world, sight); if (_cap is { } cap) scene.Batches.Add(cap); if (_behind is { } behind) scene.Batches.Add(behind); Cavern.Draw(scene, world, sight); }
}
