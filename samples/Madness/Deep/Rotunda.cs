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
    private readonly Halls _halls = new(); private readonly Room _drum; private readonly List<Vector3[]> _dome = [], _rim = []; private Batch? _cap; private Batch? _behind, _frame;
    private readonly StoneSky _sky = new(V + new Vector3(0, Drum + .3f, 0), Wide - .02f, 15.24f - Drum - .3f);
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
        var top = Exact.SinCos(most); _dome.Add([.. Enumerable.Range(0, 20).Reverse().Select(i => V + new Vector3(0, Drum + .3f + High * top.Sin, 0) + Exact.Scale(Direction(i * Math.Tau / 20), R0 * top.Cos))]);
        // A ledge between the wall and the dome.
        float inner = corner * (Wide - .34f) / Wide; for (int i = 0; i < Sides; i++) { var (p, q) = (Direction((i - .5) * Math.Tau / Sides), Direction((i + .5) * Math.Tau / Sides)); var (y0, y1) = (V + new Vector3(0, Drum, 0), V + new Vector3(0, Drum + .34f, 0)); Vector3 A(Vector3 y, Vector3 d, float r) => y + Exact.Scale(d, r); _rim.Add([A(y0, q, inner), A(y0, p, inner), A(y1, p, inner), A(y1, q, inner)]); _rim.Add([A(y0, q, corner + .1f), A(y0, p, corner + .1f), A(y0, p, inner), A(y0, q, inner)]); _rim.Add([A(y1, q, inner), A(y1, p, inner), A(y1, p, corner + .3f), A(y1, q, corner + .3f)]); }
        h.Rubble.Heap(V + new Vector3(8.4f, 0, 5), 1.6f, .9f, 30, .9f, 401).Heap(V + new Vector3(-9.6f, 0, -4.4f), 1.3f, .7f, 24, .8f, 402).Heap(V + new Vector3(-3.4f, 0, 9.8f), .9f, .5f, 16, .6f, 403).Scatter(new(-4.4f, -3.5f, -21.4f), new(-4.4f, -3.5f, -27.6f), -1, 40, .28f, 404).Scatter(new(4.8f, 0, 5.8f), new(4.8f, 0, -3.8f), 1, 50, .3f, 405);
    }
    // The frame of the great mouth: two jambs, each a pile of heads with five lobes that lean over whoever comes, and a lintel that is far too heavy.
    private static IEnumerable<Marks.Block> Frame()
    {
        const float R = Cavern.Half; var wall = V + new Vector3(0, 0, -Wide); Marks.Block Put(float x, float y, float z, float tip, float wide, float tall, float deep, float raw) { float size = 1 / MathF.Sqrt(1 + tip * tip); return new(wall + new Vector3(x, y, z), Vector3.UnitX, new(0, size, tip * size), new(0, -tip * size, size), new(wide / 2, tall / 2, deep / 2), raw); }
        for (int k = -1; k <= 1; k += 2)
        {
            float x = k * (R + .72f); yield return Put(x, .32f, .60f, 0, 1.75f, .70f, 1.70f, .6f);
            for (int i = 0; i < 4; i++) { float y = .68f + i * 1.12f; yield return Put(x, y + .50f, .42f + i * .05f, .06f, 1.32f - i * .03f, 1.02f, 1.10f, .5f); yield return Put(x, y + 1.02f, .52f + i * .05f, .06f, 1.50f, .16f, 1.34f, .3f); }
        }
        yield return Put(0, 5.72f, .62f, .10f, 7.9f, 1.05f, 1.60f, .8f); yield return Put(0, 6.52f, .72f, .16f, 6.6f, .62f, 1.60f, .6f); yield return Put(0, 7.10f, .74f, .2f, 4.4f, .60f, 1.40f, .9f);
    }
    // A head of the makers as those saw it who came last and were afraid: five arms around a mouth with slits, a lidded eye on each, and the lower ones hang down like roots.
    private static void Face(List<Vertex> points, List<uint> order, Vector3 at, float size, int seed, float bow = 0)
    {
        const int Rings = 72, Turns = 240; int first = points.Count; float lean = SeededNoise.Fractal(new Vector2(seed * 3.3f, 1), 2, 61) * .35f; static float Hill(float x, float wide) => MathF.Exp(-x * x / (wide * wide)); static float Step(float x) => Math.Clamp(x, 0, 1);
        for (int r = 0; r <= Rings; r++) for (int t = 0; t <= Turns; t++)
        {
            float a = t % Turns / (float)Turns * MathF.Tau, q = r / (float)Rings, wave = MathF.Cos(5 * (a - lean)), part = MathF.Round((a - lean) / (MathF.Tau / 5)), arm = part * MathF.Tau / 5 + lean, own = 1 + .24f * SeededNoise.Fractal(new Vector2((part % 5 + 5) % 5 * 5.1f, seed * 1.7f), 2, 62);
            float d = q * (.50f + .50f * MathF.Pow(.5f + .5f * wave, 1.5f)) * own; var (s, c) = MathF.SinCos(a); var (es, ec) = MathF.SinCos(arm); float x = s * d, y = c * d, along = (x * es + y * ec) / own, across = (x * ec - y * es) / own, out_ = along - .66f, eye = MathF.Sqrt(out_ * out_ + across * across);
            // An arm with a keel and folds, then a mouth with lips, slits and teeth, then an eye in its socket with a lid half down.
            float high = .13f + .17f * MathF.Sqrt(MathF.Max(0, 1 - q * q)) + .10f * Hill(across, .07f) * Step((along - .30f) * 10) * Step((.60f - along) * 10) - (MathF.Sin(along * 75) > .35f ? .035f * Step((along - .36f) * 20) * Step((.52f - along) * 25) : 0);
            high += .12f * Hill(d - .245f, .05f); float pit = 1 / (1 + MathF.Exp((d - .16f) / .012f)); high = high * (1 - pit) + .02f * pit; high -= .10f * Hill(MathF.Sin(2.5f * (a - lean + MathF.PI / 5)) * d, .016f) * Hill(d - .27f, .08f);
            if (d is < .19f and > .06f) high = MathF.Max(high, .02f + .24f * Step(1 - MathF.Abs(across) / (.05f * Step((d - .06f) / .12f) + 1e-4f)));
            float socket = 1 / (1 + MathF.Exp((eye - .155f) / .008f)); high = high * (1 - socket) + socket * (eye < .125f ? .12f + .155f * MathF.Sqrt(1 - eye * eye / .015625f) + (out_ > .015f ? .03f : 0) : .10f) + .06f * Hill(eye - .185f, .02f) + .05f * Hill(out_ - .13f, .03f) * Hill(across, .12f) + .02f * SeededNoise.Fractal(new Vector2(x * 6 + seed, y * 6), 3, 63);
            // Some arms broke off long ago, and a rough scar shows where they were.
            int limb = (int)((part % 5 + 5) % 5); if (((limb * 7 + seed * 5) % 11) < 2 && bow == 0) { float rough = SeededNoise.Fractal(new Vector2(x * 9 + seed * 3, y * 9), 3, 64), gone = Step((along - .40f - rough * .10f) * 22); high = high * (1 - gone) + gone * (.11f + .08f * rough); }
            if (r == Rings) high = bow == 0 ? -.12f : -.75f; if (y < 0) y *= 1.2f; points.Add(new(at + new Vector3(x, y - .06f, high) * size, Vector3.UnitZ, Vector4.One, new(x * size + seed, y * size)));
        }
        for (int r = 0; r <= Rings; r++) for (int t = 0; t <= Turns; t++)
        {
            Vector3 On(int i, int j) => points[first + Math.Clamp(i, 0, Rings) * (Turns + 1) + (j + Turns) % Turns].Position; int k = first + r * (Turns + 1) + t; var n = r == 0 ? Vector3.UnitZ : Vector3.Cross(On(r, t + 1) - On(r, t - 1), On(r + 1, t) - On(r - 1, t)); n = n.LengthSquared() > 1e-14f ? Vector3.Normalize(n) : Vector3.UnitZ; if (n.Z < 0) n = -n;
            float deep = Math.Clamp((points[k].Position.Z - at.Z) / size * 3.6f, .05f, 1); points[k] = points[k] with { Normal = n, Color = new(.60f * deep, .62f * deep, .59f * deep, 1) };
        }
        for (int r = 0; r < Rings; r++) for (int t = 0; t < Turns; t++) { uint a = (uint)(first + r * (Turns + 1) + t), b = a + Turns + 1; order.AddRange([a, a + 1, b + 1, a, b + 1, b]); }
        // The head bows, so that it looks at whoever stands below it.
        if (bow != 0) { var turn = Matrix4x4.CreateRotationX(bow); for (int k = first; k < points.Count; k++) points[k] = points[k] with { Position = at + Vector3.Transform(points[k].Position - at, turn) + new Vector3(0, 0, MathF.Sin(bow) * size * .55f), Normal = Vector3.TransformNormal(points[k].Normal, turn) }; }
    }
    // Where the broken arms lie: across, away from the wall of the mouth, and how they are turned.
    private static readonly (float X, float Z, float Yaw)[] Fallen = [(-3.05f, 2.55f, .7f), (-1.75f, 3.3f, 2.3f), (2.6f, 2.7f, -1.1f), (3.4f, 3.5f, 3.6f)];
    // An arm that broke off and lies on the floor, eye up, round below and rough where it broke.
    private static void Arm(List<Vertex> points, List<uint> order, Vector3 at, float size, int seed, float yaw)
    {
        const int Rings = 60, Turns = 72; int first = points.Count; var turn = Matrix4x4.CreateRotationZ(.16f * MathF.Sin(seed * 2.1f)) * Matrix4x4.CreateRotationY(yaw); static float Hill(float x, float wide) => MathF.Exp(-x * x / (wide * wide));
        Vector3 On(int r, int t)
        {
            // The first six rings close the broken end, the others run to the tip.
            float a = (t + Turns) % Turns / (float)Turns * MathF.Tau; r = Math.Clamp(r, 0, Rings); float grow = MathF.Min(1, r / 6f), q = MathF.Max(0, r - 6) / (Rings - 6f), along = q * .72f; var (s, c) = MathF.SinCos(a);
            float wide = (.19f + .05f * Hill(q - .52f, .28f)) * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(q, 3.4f))) * grow, x = c * wide, y = s * wide * (s > 0 ? .95f : .62f);
            float out_ = along - .36f, eye = MathF.Sqrt(out_ * out_ + x * x); if (s > 0 && r > 6)
            {
                y -= .022f * (MathF.Sin(along * 75) > .35f ? 1 : 0) * Math.Clamp((.17f - along) * 20, 0, 1); float socket = 1 / (1 + MathF.Exp((eye - .145f) / .008f)); y = y * (1 - socket) + socket * (eye < .118f ? .11f + .14f * MathF.Sqrt(1 - eye * eye / .013924f) + (out_ > .015f ? .025f : 0) : .10f) + .04f * Hill(eye - .175f, .02f) * s;
            }
            float rough = SeededNoise.Fractal(new Vector2(x * 11 + seed, y * 11 + seed * .7f), 3, 66), chip = SeededNoise.Fractal(new Vector2(along * 7 + c * 1.5f, s * 1.5f + seed), 3, 67); return new Vector3(x * (1 + .10f * chip), y + .02f * chip + .13f, along + (r <= 6 ? .11f * rough - .05f * grow : (1 - Math.Clamp((r - 6) / 8f, 0, 1)) * (.11f * rough - .05f)));
        }
        for (int r = 0; r <= Rings; r++) for (int t = 0; t <= Turns; t++)
        {
            var n = r == 0 ? -Vector3.UnitZ : r == Rings ? Vector3.UnitZ : Vector3.Normalize(Vector3.Cross(On(r + 1, t) - On(r - 1, t), On(r, t + 1) - On(r, t - 1)) + new Vector3(0, 1e-7f, 0)); var p = On(r, t); var middle = new Vector3(0, .13f, p.Z); if (r > 6 && Vector3.Dot(n, p - middle) < 0) n = -n; if (r is > 0 and <= 6 && n.Z > 0) n = -n;
            float dark = Math.Clamp(.35f + p.Y * 2.6f, .25f, 1); points.Add(new(at + Vector3.Transform(p * size, turn), Vector3.TransformNormal(n, turn), new(.60f * dark, .62f * dark, .59f * dark, 1), new(t / (float)Turns * size * 1.4f + seed, p.Z * size)));
        }
        for (int r = 0; r < Rings; r++) for (int t = 0; t < Turns; t++) { uint a = (uint)(first + r * (Turns + 1) + t), b = a + Turns + 1; order.AddRange([a, a + 1, b + 1, a, b + 1, b]); }
    }
    // Clockwise from the south, seen from above: 0 is the way in, half a turn is the tunnel.
    private static Vector3 Direction(double turn) { var (s, c) = Exact.SinCos(turn); return new(s, 0, c); }
    private static Vector3 Around(int side, float far) => V + Exact.Scale(Direction(side * Math.Tau / Sides), far);

    public override void Lay(World world, Level level)
    {
        // Warm air comes up the great tunnel and creeps out over the floor of the vault.
        level.Mist ??= p => p.Z < BlindBirds.Mouth.Z + 1 ? 1.95f : Math.Clamp(1.95f - (Exact.Length(p - BlindBirds.Mouth) - 1) / 7, .12f, 1.95f);
        foreach (var (x, z, yaw) in Fallen) { var turn = Exact.Turn(Vector3.UnitY, yaw); level.Solid([RigidShape.Box(new(.12f, .09f, .21f))], V + new Vector3(x, .10f, -Wide + z) + Exact.Rotate(new(0, 0, .20f), turn), turn, Stuff.Stone); }
        foreach (var b in Frame()) level.Solid([RigidShape.Box(b.Half)], b.At, Quaternion.CreateFromRotationMatrix(new(b.X.X, b.X.Y, b.X.Z, 0, b.Y.X, b.Y.Y, b.Y.Z, 0, b.Z.X, b.Z.Y, b.Z.Z, 0, 0, 0, 0, 1)), Stuff.Stone);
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
        _sky.Load();
        var points = new List<Vertex>(); var order = new List<uint>(); int seed = 700; foreach (var b in Frame()) Marks.Hew(points, order, b, seed++, new Vector4(.52f, .55f, .53f, 1));
        for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 4; i++) Face(points, order, V + new Vector3(side * (Cavern.Half + .72f), 1.22f + i * 1.12f, -Wide + .93f + i * .08f), .60f, seed++); Face(points, order, V + new Vector3(0, 5.95f, -Wide + 1.42f), 1.25f, seed++, .42f);
        foreach (var (x, z, yaw) in Fallen) Arm(points, order, V + new Vector3(x, 0, -Wide + z), .62f, seed++, yaw);
        _frame = Batch(new([.. points], [.. order]) { Shading = DeepFinish.Stone(new(0, .6f, .2f, 0), .2f, .1f) }, "mouth");
        foreach (float t in Cavern.Load(world)) yield return .55f + t * .45f;
    }
    private static Batch Batch(Mesh mesh, string id) => new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Id = id, StaticTransforms = true };
    // Corners in order as seen from below.
    private static void Set(Mason mason, Vector3[] s, Vector3 tone) { var right = Vector3.Normalize(s[1] - s[0]); var middle = Vector3.Zero; foreach (var p in s) middle += p / s.Length; var up = middle - s[0]; up = Vector3.Normalize(up - right * Vector3.Dot(up, right)); mason.Stone(new Face(s[0], right, up), [.. s.Select(p => new Vector2(Vector3.Dot(p - s[0], right), Vector3.Dot(p - s[0], up)))], tone, mason.Next(-.01f, .02f), 1.5f, .02f, .05f); }

    public override void Draw(Scene scene, World world, in Sight sight) { _halls.Draw(scene, world, sight); if (_cap is { } cap) scene.Batches.Add(cap); if (_behind is { } behind) scene.Batches.Add(behind); if (_frame is { } frame) scene.Batches.Add(frame); _sky.Draw(scene, world, sight); Cavern.Draw(scene, world, sight); }
}
