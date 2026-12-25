using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The hall between the last cracked arch and the vault. Here the two turn round, and what follows them stands in the mouth of the tunnel like a train in a
/// station. The makers set three frames around that mouth, each one larger, and piers that carry the roof.
/// </summary>
/// <param name="way">The tunnel in which it lies, upward.</param>
/// <param name="shift">How many metres further along this tunnel it lies than along the way out of chapter 13.</param>
/// <param name="open">How far a point of that tunnel is from its rock, less than 0 where it is free.</param>
/// <param name="ends">Whether the vault behind the tunnel is a place of its own and has to be painted.</param>
internal sealed class LastHall(Path way, float shift, Func<Vector3, float> open, bool ends)
{
    /// <summary>The middle of the hall in metres along the way out.</summary>
    public const float Middle = 71.4f;
    /// <summary>The hall as those who flee see it, and as those see it who come down. It is the same one.</summary>
    public static LastHall Up => s_up ??= new(Burrows.Out, 0, Burrows.Open, true); private static LastHall? s_up;
    private Path Way { get; } = way;
    private const float Gate = 76.75f;
    private static readonly Vector3 s_half = new(4.3f, 3.35f, 5.7f); private readonly Vector3 _middle = way.At(Middle + shift); private readonly float _slope = (way.At(Middle + shift + 4).Y - way.At(Middle + shift - 4).Y) / (way.At(Middle + shift + 4).Z - way.At(Middle + shift - 4).Z);

    /// <summary>How far a point is from the walls of the hall, less than 0 inside. Its floor climbs with the way.</summary>
    public float Field(Vector3 p)
    {
        const float round = 1.3f; float x = MathF.Abs(p.X - _middle.X) - s_half.X + round, z = MathF.Abs(p.Z - _middle.Z) - s_half.Z + round, y = MathF.Abs(p.Y - _middle.Y - _slope * (p.Z - _middle.Z) - s_half.Y) - s_half.Y + round, qx = MathF.Max(x, 0), qy = MathF.Max(y, 0), qz = MathF.Max(z, 0);
        return MathF.Sqrt(qx * qx + qy * qy + qz * qz) + MathF.Min(MathF.Max(x, MathF.Max(y, z)), 0) - round;
    }

    private Marks.Block Put(float s, float x, float y, float turn, Vector3 half, float raw, float yaw = 0)
    {
        s += shift; Vector3 right = Way.Right(s), way = -Way.Way(s); var (sy, cy) = SinCos(yaw); (right, way) = (Scale(right, cy) + Scale(way, sy), Scale(way, cy) - Scale(right, sy)); var (sin, cos) = SinCos(turn); var side = Way.Right(s);
        return new(Way.At(s) + Scale(side, x) + new Vector3(0, y, 0), Scale(right, cos) + new Vector3(0, sin, 0), Scale(right, -sin) + new Vector3(0, cos, 0), way, half, raw);
    }
    private Marks.Block[]? _blocks; private Marks.Block[] Blocks => _blocks ??= [.. Lie()];
    private IEnumerable<Marks.Block> Lie()
    {
        // Three frames around the mouth, each with straight sides and a roof of two slopes, and each half a metre nearer to who looks back.
        for (int k = 0; k < 3; k++)
        {
            float s = 66.15f + k * .52f, wide = 2.42f + k * .56f, wall = 2.55f + k * .42f, top = 4.75f + k * .55f, thick = .30f; int n = 3; float jolt = k * 1.7f;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < n; i++) { float high = (wall + .5f) / n; yield return Put(s, side * (wide + thick), -.5f + high * (i + .5f), .012f * MathF.Sin(jolt + i * 2 + side), new(thick, high / 2 - .012f, .27f), (k * 5 + i * 3 + side) % 4 == 0 ? 1.4f : .4f); }
                // The slopes lean against each other over the middle.
                float run = wide + thick, rise = top - wall, length = MathF.Sqrt(run * run + rise * rise), lean = side * -MathF.Atan2(rise, run); for (int i = 0; i < 2; i++) { float at = (i + .5f) / 2; if (k == 2 && side > 0 && i == 1) continue; yield return Put(s, side * run * (1 - at), wall + thick * .6f + rise * at, lean, new(length / 4 - .012f, thick, .27f), i == 1 ? .8f : .4f); }
            }
        }
        // What is missing in the third frame lies below it.
        yield return Put(67.75f, 2.45f, .26f, .10f, new(.80f, .27f, .26f), 1.8f, .7f);
        // The piers with their beams. One pier has lost its head.
        foreach (float s in (float[])[70.3f, 74.0f]) for (int side = -1; side <= 1; side += 2)
        {
            bool broken = s > 72 && side < 0; int n = broken ? 3 : 6; for (int i = 0; i < n; i++) { float big = i == 0 ? .62f : i == 5 ? .60f : .47f - .012f * i; yield return Put(s, side * 3.35f, .30f + i * 1.05f, 0, new(big, .535f, big), broken && i == n - 1 ? 2.6f : (i + side) % 3 == 0 ? .9f : .3f, .05f * MathF.Sin(i * 2.7f + s + side)); }
            if (broken) { yield return Put(s - 1.5f, side * 2.75f, .42f, .12f, new(.45f, .52f, .45f), 2.2f, .9f); yield return Put(s + .4f, side * 2.45f, .28f, -.5f, new(.30f, .34f, .28f), 2.4f, 2.1f); }
        }
        yield return Put(70.3f, 0, 6.22f, .008f, new(3.9f, .36f, .42f), .8f);
        // The way on begins with a gate of five sides, as the way home does everywhere down here.
        foreach (float s in ends ? (float[])[Gate, Way.Length - shift - 1.4f] : [Gate]) for (int side = -1; side <= 1; side += 2) { yield return Put(s, side * 2.06f, 1.38f, -MathF.Atan2(side * .85f, 2.63f), new(.36f, 1.98f, .42f), .9f); yield return Put(s + .02f, side * 1.32f, 4.10f, -MathF.Atan2(side * -2.23f, 1.62f), new(.35f, 1.72f, .40f), side > 0 ? 1.4f : .6f); }
    }

    public void Lay(Level level)
    {
        foreach (var b in Blocks) level.Solid([RigidShape.Box(b.Half)], b.At, Quaternion.CreateFromRotationMatrix(new(b.X.X, b.X.Y, b.X.Z, 0, b.Y.X, b.Y.Y, b.Y.Z, 0, b.Z.X, b.Z.Y, b.Z.Z, 0, 0, 0, 0, 1)), Stuff.Stone);
    }

    // ---- The stars that lead out

    private readonly record struct Star(Matrix4x4 Turn, float S);
    private readonly List<Star> _stars = [], _lines = []; private float[] _held = []; private Instance[] _now = [], _nowLines = []; private Mesh? _star, _line, _stones; private Mesh[] _loose = []; private float _then = -1; private Instance _dark; private static readonly Mesh Night = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.004f, .006f, .009f, 1), 0, 1, Emissive: new(.006f, .012f, .022f)) }; private int _chain;

    /// <summary>The chapter begins again with the same stones, and no star is lit yet.</summary>
    public void Again() { Array.Clear(_held); _then = -1; }
    /// <summary>A chain of clear stones under the roof, from the hall to the vault. They drink light like the stars of the vault and give it back for some seconds.</summary>
    public IEnumerable<float> Load()
    {
        (_star, _line) = StoneSky.Cut(); _stars.Clear(); _lines.Clear(); var random = new Mason(77); Vector3? last = null; float before = 0;
        for (float s = 72.4f + shift; s < Way.Length - 1; s += .85f + .75f * random.Next())
        {
            float side = (random.Next() - .5f) * 1.5f; var at = Roof(s, side); float size = MathF.Abs(s - shift - Gate) < 1 ? .42f : .17f + .20f * random.Next(); Lie(_stars, at, Out(at), Vector3.UnitZ, size, size, size, s);
            // Strips lie between them, in pieces that follow the stone.
            if (last is { } from) { int parts = Math.Max(1, (int)(Vector3.Distance(from, at) / .45f)); for (int k = 0; k < parts; k++) { Vector3 On(float t) { var p = Vector3.Lerp(from, at, t); return Roof(before + (s - before) * t, Vector3.Dot(p - Way.At(before + (s - before) * t), Way.Right(s))); } var (a, b) = (On((k + .05f) / parts), On((k + .95f) / parts)); Lie(_lines, (a + b) / 2, Out((a + b) / 2), b - a, .013f, .016f, Vector3.Distance(a, b) / 2, s); } }
            (last, before) = (at, s);
        }
        _chain = _stars.Count;
        // Behind the last gate lies the vault, which is a place of its own. From here one sees that it is wide and black, and that it has stars.
        if (ends)
        {
            var end = Way.At(Way.Length - .55f); var right = Way.Right(Way.Length); _dark = new(new(right.X * 8, 0, right.Z * 8, 0, 0, 9, 0, 0, 0, 0, .1f, 0, end.X, end.Y + 2.5f, end.Z, 1), Vector4.One);
            for (int i = 0; i < 420; i++) { float x = (random.Next() - .5f) * 5, y = .9f + random.Next() * 4; if (random.Next() > .25f + .75f * MathF.Exp(-(y - 2.4f - x * .5f) * (y - 2.4f - x * .5f) * 2)) continue; float size = .009f + .032f * MathF.Pow(random.Next(), 3); Lie(_stars, end + right * x + new Vector3(0, y, 0) - Way.Way(Way.Length) * .12f, -Way.Way(Way.Length), Vector3.UnitY, size, size, size, Way.Length); }
            Lie(_stars, end + new Vector3(0, 3.1f, 0) - Way.Way(Way.Length) * .14f, -Way.Way(Way.Length), Vector3.UnitY, .19f, .19f, .19f, Way.Length);
        }
        _held = new float[_stars.Count]; _now = new Instance[_stars.Count]; _nowLines = new Instance[_lines.Count];
        // The stones, two at a time, so that a browser goes on drawing.
        yield return .1f; var points = new List<Vertex>(); var order = new List<uint>(); _loose = new Mesh[Loose.Length]; for (int i = 0; i < Blocks.Length; i++)
        {
            int free = Array.FindIndex(Loose, l => l.Stone == i); if (free < 0) Marks.Hew(points, order, Blocks[i], 1200 + i, new Vector4(.30f, 0, 0, 0)); else { var own = new List<Vertex>(); var turns = new List<uint>(); Marks.Hew(own, turns, Blocks[i], 1200 + i, new Vector4(.30f, 0, 0, 0)); _loose[free] = new Mesh([.. own], [.. turns]).Drawn(); }
            if (i % 2 == 1) yield return .1f + .9f * i / Blocks.Length;
        }
        _stones = new Mesh([.. points], [.. order]).Drawn();
        // From the middle of the way up to the stone.
        Vector3 Roof(float s, float side) { var p = Way.At(s) + Way.Right(s) * side + new Vector3(0, 2.6f, 0); for (int i = 0; i < 40; i++) { float free = -open(p); if (free < .05f) break; p.Y += MathF.Max(.02f, free * .7f); } return p; }
        Vector3 Out(Vector3 p) { const float e = .08f; float d = open(p); var n = new Vector3(open(p + new Vector3(e, 0, 0)) - d, open(p + new Vector3(0, e, 0)) - d, open(p + new Vector3(0, 0, e)) - d); return n.LengthSquared() < 1e-9f ? -Vector3.UnitY : -Vector3.Normalize(n); }
        static void Lie(List<Star> to, Vector3 at, Vector3 n, Vector3 along, float x, float y, float z, float s) { var u = Vector3.Normalize(Vector3.Cross(n, along)); var v = Vector3.Cross(u, n); to.Add(new(new(u.X * x, u.Y * x, u.Z * x, 0, n.X * y, n.Y * y, n.Z * y, 0, v.X * z, v.Y * z, v.Z * z, 0, at.X, at.Y, at.Z, 1), s)); }
    }

    private void Lead(Scene scene, World world, in Sight sight)
    {
        if (_star == null || _line == null || _stars.Count == 0) return; float step = _then < 0 ? 0 : Math.Clamp(sight.Seconds - _then, 0, .1f); _then = sight.Seconds; var beam = world.Hero.Limbs.Beam(world, sight); bool on = world.Hero.Lit;
        // What bursts there throws so much light that all of them drink their fill.
        var it = world.Find<Shoggoth>("it"); float flash = it != null && it.Doing == "burst" ? 1 : 0; var tone = new Vector3(.62f, .82f, 1);
        for (int i = 0; i < _stars.Count; i++)
        {
            var at = _stars[i].Turn.Translation; float want = flash; if (on) { var to = at - beam.At; float near = Math.Clamp((Vector3.Dot(Vector3.Normalize(to), beam.Way) - .74f) / .2f, 0, 1); want = MathF.Max(want, near * near * (3 - 2 * near) * Math.Clamp(1.6f - to.Length() / 22, 0, 1)); }
            _held[i] = want > _held[i] ? MathF.Min(want, _held[i] + step * 2.4f) : MathF.Max(want, _held[i] - step * (.03f + .16f * _held[i])); _now[i] = new(_stars[i].Turn, new(tone, (.16f + 6 * _held[i]) * (1 + .1f * MathF.Sin(sight.Seconds * 1.7f + i * 2.4f))));
        }
        for (int i = 0, k = 0; i < _lines.Count; i++) { while (k + 1 < _chain && _stars[k].S < _lines[i].S) k++; _nowLines[i] = new(_lines[i].Turn, new(tone, .06f + 1.6f * (_held[k] + _held[Math.Max(0, k - 1)]) / 2)); }
        if (ends) scene.Batches.Add(new(Night, [_dark]) { Id = "lead-dark", Passes = RenderPass.Color }); scene.Batches.Add(new(_star, _now) { Id = "lead", Passes = RenderPass.Color }); scene.Batches.Add(new(_line, _nowLines) { Id = "lead-lines", Passes = RenderPass.Color });
        // Four of them stand for the light that all of them give.
        for (int k = 0; k < 4; k++) { int from = k * _chain / 4, to = (k + 1) * _chain / 4; float sum = 0; for (int i = from; i < to; i++) sum += _held[i]; sum /= Math.Max(1, to - from); var at = _stars[(from + to) / 2].Turn.Translation - new Vector3(0, .55f, 0); sight.Lights.Add(LocalLight.Point(at, new Vector3(.42f, .66f, .95f) * (1.6f + 26 * sum + (k == 3 ? 10 * sum + 3 : 0)), 12) with { Scatter = .15f, Specular = .4f }); }
    }

    // ---- What gives way

    // Stones of the frames that the thing pushes out as it comes through: which one, how far it must have come for that, and where the stone comes to lie.
    private static readonly (int Stone, float At, float Side, float Ahead, float Turn)[] Loose = [(LooseA, 65.4f, 1.95f, 1.7f, 1.9f), (LooseB, 66.3f, -2.35f, 2.3f, -1.4f), (LooseC, 67.1f, 2.7f, 1.1f, 2.6f)];
    // Counted as they are laid: ten stones for each whole frame, three for each side and then its two slopes.
    private const int LooseA = 10 + 5 + 4, LooseB = 20 + 3, LooseC = 20 + 5 + 2;
    private readonly int[] _fell = [-1, -1, -1];

    /// <summary>The rules for these stones, once a tick while it is in the hall.</summary>
    public void Step(World world, Being it)
    {
        float s = Way.Near(it.Feet).S - shift; for (int k = 0; k < Loose.Length; k++) if (_fell[k] < 0 && s > Loose[k].At) { _fell[k] = world.Tick; world.Say("shove", Blocks[Loose[k].Stone].At, Vector3.UnitY, 1.5f, "it"); }
    }
    /// <summary>All stones stand in their places again.</summary>
    public void Mend() => Array.Fill(_fell, -1);

    private void Fall(Scene scene, in Sight sight, ShaderMaterial rock)
    {
        for (int k = 0; k < Loose.Length; k++)
        {
            var (stone, _, side, ahead, turn) = Loose[k]; var block = Blocks[stone]; var place = Matrix4x4.Identity; if (_fell[k] >= 0)
            {
                // It is pushed out, drops, strikes the floor once more and lies.
                float t = MathF.Max(0, sight.Tick - _fell[k]) / 60, s = Way.Near(block.At).S; var rest = Way.At(s + ahead) + Way.Right(s) * side + new Vector3(0, block.Half.Y - .02f, 0); float high = block.At.Y - rest.Y, land = MathF.Sqrt(high / 4.9f), fly = MathF.Min(1, t / land), after = MathF.Max(0, t - land), hop = after < .36f ? 1.76f * after - 4.9f * after * after : 0;
                var at = Vector3.Lerp(block.At, rest, fly); at.Y = rest.Y + MathF.Max(0, high - 4.9f * t * t) + MathF.Max(0, hop); float spin = fly * .8f + .2f * MathF.Min(1, after / .36f);
                // It comes to lie flat, turned a little.
                var stands = new Matrix4x4(block.X.X, block.X.Y, block.X.Z, 0, block.Y.X, block.Y.Y, block.Y.Z, 0, block.Z.X, block.Z.Y, block.Z.Z, 0, 0, 0, 0, 1); var lies = Matrix4x4.CreateRotationY(turn); if (stands.GetDeterminant() < 0) lies = Matrix4x4.CreateScale(1, 1, -1) * lies; var flat = Quaternion.CreateFromRotationMatrix(Matrix4x4.Transpose(stands) * lies);
                place = Matrix4x4.CreateTranslation(-block.At) * Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(Quaternion.Identity, flat, spin)) * Matrix4x4.CreateTranslation(at);
            }
            scene.Batches.Add(new(_loose[k].WithShading(rock), [new(place, Vector4.One)]) { Id = $"last-hall-{k}" });
        }
    }

    public void Draw(Scene scene, World world, in Sight sight, ShaderMaterial rock)
    {
        if (Vector3.Distance(sight.Eye, _middle) > 45) { _then = -1; return; } Lead(scene, world, sight);
        if (_stones == null) return; scene.Batches.Add(new(_stones.WithShading(rock), [new(Matrix4x4.Identity, Vector4.One)]) { Id = "last-hall" }); Fall(scene, sight, rock);
    }
}
