using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The great tunnel from the vault down, fifteen feet each way, and the cave of 75 by 50 feet at its end. The upper part is lined with stones; further
/// down the lining has fallen and the living rock shows. Something keeps the floor smooth. Five galleries lead out of the cave.
/// </summary>
internal sealed class Cavern : Place
{
    /// <summary>Half the width of the tunnel, and the height at which its arch begins.</summary>
    public const float Half = 2.3f;
    private static readonly Vector3 M = BlindBirds.Mouth, P = BlindBirds.Polished;
    /// <summary>Where the tunnel ends in the cave, and where the lining ends.</summary>
    public static readonly float End = P.Z + 11.4f, Lined = M.Z - 22;
    /// <summary>Where three stone arches hold the roof, 62, 45 and 25 metres from the cave. They have cracks.</summary>
    public static readonly float[] Arches = [End + 62, End + 45, End + 25];
    /// <summary>The middle of the tunnel's floor at a Z. It bends, so that nobody sees far along it.</summary>
    public static Vector3 Way(float z) { float t = Math.Clamp((M.Z - z) / (M.Z - End), 0, 1); return new(3.4f * 4 * t * (1 - t) * Exact.SinCos(t * Math.Tau).Sin, M.Y + (P.Y - M.Y) * t, z); }
    /// <summary>Points along the tunnel from one Z to another, for somebody who runs through it.</summary>
    public static Vector3[] Walk(float from, float to, float side = 0) { int n = Math.Max(1, (int)(MathF.Abs(to - from) / 6)); return [.. Enumerable.Range(1, n).Select(i => Way(from + (to - from) * i / n) + new Vector3(side, 0, 0))]; }

    /// <summary>A way out of the cave: where its middle line meets the wall, and which way it goes.</summary>
    internal readonly record struct Gallery(string Name, Vector3 At, Vector3 Out, float Bend);
    public static readonly Gallery[] Galleries = [new("north", P + new Vector3(0, 0, -11.4f), new(0, 0, -1), -.03f), new("east", P + new Vector3(7.6f, 0, -4), new(1, 0, 0), .035f), new("west", P + new Vector3(-7.6f, 0, -4), new(-1, 0, 0), -.035f), new("north-east", P + new Vector3(5.2f, 0, -11.4f), new(0, 0, -1), .04f)];
    /// <summary>Places at the wall where a man fits, out of the way of what passes. Each is the point where he stands and the way to the open.</summary>
    public static readonly (Vector3 At, Vector3 Open)[] Niches = [(P + new Vector3(-7.7f, 0, 3.6f), new(1, 0, 0)), (P + new Vector3(7.9f, 0, 2.2f), new(-1, 0, 0)), (P + new Vector3(-5.6f, 0, -9.6f), new(.6f, 0, .8f))];
    /// <summary>Two stumps of rock that carry the roof.</summary>
    public static readonly Vector3[] Pillars = [P + new Vector3(-3.1f, 0, 1.2f), P + new Vector3(3.4f, 0, -7.4f)];

    /// <summary>How far the galleries go. Whoever builds what lies behind them cuts them at eight metres.</summary>
    public float Reach { get; init; } = 17;
    public Rubble Rubble { get; } = new(); private readonly List<Lining> _lining = [];
    private SculptedGround _rock = null!; private SculptedGeometry? _look; private readonly List<Batch> _drawn = [];

    /// <summary>The hall below the vault. Whoever comes down walks through it without a thought, and whoever flees looks back in it, in chapter 13.</summary>
    private LastHall? _hall; private const float HallAt = -85.4f; private LastHall Hall => _hall ??= Between();
    private LastHall Between()
    {
        int n = (int)((M.Z - End) / 4); var up = new Path([.. Enumerable.Range(0, n + 1).Select(i => Way(End + (M.Z - End) * i / n))]); return new(up, up.Near(Way(HallAt)).S - LastHall.Middle, p => { float high = p.Y - Floor(p); return MathF.Max(Space(p, high, 0), -high); }, false);
    }

    // ---- The shape of the rock

    // The distance to the walls of a passage with upright sides and a round roof.
    private static float Arch(float side, float up) => up > Half ? MathF.Sqrt(side * side + (up - Half) * (up - Half)) - Half : MathF.Abs(side) - Half;
    private static float Soft(float a, float b, float blend) { float h = MathF.Max(blend - MathF.Abs(a - b), 0) / blend; return MathF.Min(a, b) - h * h * blend * .25f; }
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    private static float Floor(Vector3 p) => p.Z > End ? Way(p.Z).Y : P.Y;
    /// <summary>How much lies about at a place, from 0 to 1. The south of the cave is full of it, and nothing lies where something passes.</summary>
    private static float Litter(Vector3 p)
    {
        // It comes from the west and leaves to the east and the north. Outside its path the stones stay where they fell.
        float path = MathF.Min(MathF.Abs(p.Z - (P.Z - 4)) - 2.2f, MathF.Max(MathF.Abs(p.X) - 1.6f, -99)); float south = Ease((p.Z - (P.Z + .5f)) / 4) * Ease((End + 3 - p.Z) / 3), away = Ease((path - .4f) / 1.6f); return p.Z > End + 3 ? 0 : MathF.Max(south * .9f, away * .5f * Ease((MathF.Abs(p.X) - 3) / 3));
    }
    private static float Polish(Vector3 p) { float up = p.Y - Floor(p); if (up > 2.6f || up < -1) return 0; return (1 - Litter(p) * 1.3f) * (1 - Ease((up - .2f) / 2.3f) * .85f); }

    // The empty part, negative inside, without its floor. Noise is dear, and only what is close to the surface takes it.
    private float Space(Vector3 p, float up) { float space = Space(p, up, 0); return MathF.Abs(space) > 1.1f || space < 0 && up < -.3f ? space : Space(p, up, SeededNoise.Fractal(Exact.Scale(p, .42f), 3, 91)); }
    private float Space(Vector3 p, float up, float uneven)
    {
        float space = 99;
        if (p.Z > End - 3) { var way = Way(p.Z); float raw = Ease((Lined + 5 - p.Z) / 7); space = Arch(p.X - way.X, up) - Fresh.Bed(raw < 1e-4f ? .14f : .14f + raw * (.10f + uneven * .55f), p.X - way.X, up, p.Z); space = MathF.Max(space, End - 2.5f - p.Z); if (MathF.Abs(p.Z - HallAt) < 9) space = MathF.Min(space, Hall.Field(p) - uneven * .25f); }
        if (p.Z < End + 9)
        {
            var q = new Vector3(p.X - P.X, p.Y - P.Y - 1.5f, p.Z - P.Z); var a = new Vector3(q.X / 8, q.Y / 5.6f, q.Z / 11.8f); var b = new Vector3(q.X / 64, q.Y / 31.36f, q.Z / 139.24f); float k = Exact.Length(a), cave = k < .05f ? -5 : k * (k - 1) / Exact.Length(b); space = Soft(space, cave - uneven * .7f, 1.6f);
            foreach (var g in Galleries)
            {
                float x = p.X - g.At.X, z = p.Z - g.At.Z, along = x * g.Out.X + z * g.Out.Z, side = -x * g.Out.Z + z * g.Out.X, far = MathF.Max(0, along - 8); if (along < -3) continue; float raw = Ease((7.4f - along) / 3) + Ease((along - 8.6f) / 3);
                space = Soft(space, MathF.Max(Arch(side - far * far * g.Bend, up) - raw * (.05f + uneven * .5f), MathF.Max(-along - 2.5f, along - Reach)), 1);
            }
            foreach (var (at, _) in Niches) { float x = p.X - at.X, y = up - 1, z = p.Z - at.Z; y = MathF.Max(0, MathF.Abs(y) - .55f); space = Soft(space, MathF.Sqrt(x * x + y * y + z * z) - .85f, .7f); }
            foreach (var at in Pillars) { float x = p.X - at.X, z = p.Z - at.Z, waist = up - 2.2f, wide = .75f + waist * waist * .045f; space = -Soft(-space, MathF.Sqrt(x * x + z * z) - wide - uneven * .3f, 1.4f); }
        }
        return space;
    }
    /// <summary>Whether a wall that somebody can see comes this close to a point.</summary>
    public bool Near(Vector3 p, float far) { float up = p.Y - Floor(p); return MathF.Abs(MathF.Max(Space(p, up, 0), -up)) < far && Outside(p) < far; }
    private float Rock(Vector3 p)
    {
        float up = p.Y - Floor(p), lined = Ease((p.Z - (Lined - 4)) / 3), litter = Litter(p); float bumps = MathF.Abs(up) < .6f && lined < 1 ? SeededNoise.Fractal(Exact.Scale(p, .9f), 2, 17) : 0;
        return MathF.Max(-MathF.Max(Space(p, up), -(up - bumps * (.035f + .13f * litter) + .16f * lined)) * .92f, Outside(p));
    }
    // Nothing of the rock reaches the vault, or whatever another piece builds behind the galleries.
    private float Outside(Vector3 p) { float r = Reach > 8 ? Reach + 3 : 8; return MathF.Max(MathF.Max(p.Z - (M.Z - .7f), P.Z - 11.4f - r - p.Z), MathF.Max(MathF.Abs(p.X) - 7.6f - r, MathF.Max(p.Y - (M.Y + 9), P.Y - 4 - p.Y))); }

    // ---- Solids

    private readonly record struct Lining(Vector3 At, Vector3 Right, Vector3 Up, float Wide, float High, float Sunk, bool Floor);
    // The outline of the tunnel by metres from the left foot, as one looks down it.
    private static Vector2 Rim(float s, float half = Half) { float bow = MathF.PI * half; if (s <= Half) return new(-half, s); s -= Half; if (s < bow) { var (sin, cos) = Exact.SinCos(s / half); return new(-half * cos, Half + half * sin); } return new(half, Half - (s - bow)); }

    private void Line()
    {
        var mason = new Mason(4012); float round = Half * 2 + MathF.PI * Half; const float Deep = 1.12f; int rings = (int)((M.Z - Lined) / Deep) + 6; var held = new bool[9]; Array.Fill(held, true);
        for (int i = 0; i < rings; i++)
        {
            float z = M.Z - i * Deep; var (from, to) = (Way(z), Way(z - Deep)); var ahead = to - from; float gone = Math.Clamp((i - rings + 9) / 8f, 0, .95f); int stones = 9;
            // Seen from inside: the left hand of somebody who looks at the wall is where the tunnel comes from on one side only, so all rows run round the arch.
            float at = 0; for (int k = 0; k < stones; k++)
            {
                float share = k is 0 or 8 ? (i % 2 == 0 ? 1.15f : 1.55f) : (round - (i % 2 == 0 ? 2.3f : 3.1f)) / 7, next = k == stones - 1 ? round : at + share; var (a, b) = (Rim(at), Rim(next)); at = next; float chance = mason.Next(), sunk = mason.Next(); if (z < HallAt + 6.2f && z > HallAt - 5.0f) continue;
                // Where one has fallen, those behind it have nothing left to lean on. A single one on the bare rock would look like a sheet of paper.
                if (!(held[k] &= chance >= gone * (k is 0 or 8 ? .45f : 1))) continue;
                var right = new Vector3(b.X - a.X, b.Y - a.Y, 0); float wide = Exact.Length(right); _lining.Add(new(from + new Vector3(a.X, a.Y, 0), Exact.Scale(right, 1 / wide), ahead, wide, 1, (sunk - .5f) * .03f, false));
            }
            float cut = mason.Next(1.5f, 3.1f); if (i < rings - 3) foreach (var (low, high) in (ReadOnlySpan<(float, float)>)[(0, cut), (cut, Half * 2)]) _lining.Add(new(from + new Vector3(low - Half, 0, 0), Vector3.UnitX, ahead, high - low, 1, 0, true));
        }
    }

    private SculptedGround Sculpt() => new(Sculpture.Of(Rock, steepness: 1.25f).Paint(Sculpture.Of(p => .62f - Polish(p), steepness: 2), 2).Paint(Sculpture.Of(p => MathF.Max(Polish(p) - .62f, .3f - Polish(p)), steepness: 2), 1).Paint(Sculpture.Of(p => MathF.Max(.42f - Litter(p), MathF.Abs(p.Y - Floor(p)) - .4f), steepness: 2), 3), .3125f, 4096);

    public override void Lay(World world, Level level)
    {
        _lining.Clear(); Rubble.Clear(); Line(); _rock ??= Sculpt(); Hall.Lay(level);
        level.Later.Enqueue(() => { int id = level.Rigid.AddGround(_rock, .7f); level.Made(id, at => Litter(at) > .45f ? Stuff.Gravel : at.Y < Floor(at) + .3f ? Stuff.Polished : Stuff.Rock); });
        level.Later.Enqueue(() =>
        {
            var (walls, floor) = (new Halls.Hull(), new Halls.Hull()); foreach (var s in _lining) { var (a, b) = (s.At, s.At + Exact.Scale(s.Right, s.Wide)); if (s.Floor) floor.Quad(a, b, b + s.Up, a + s.Up); else walls.Quad(b, a, a + s.Up, b + s.Up); } walls.Lay(level, Stuff.Stone); floor.Lay(level, Stuff.Polished);
            foreach (float z in Arches) for (int i = 0; i < Ring; i++) { var (a, b, c, d) = Wedge(z, i); var deep = new Vector3(0, 0, -.9f); level.Solid([RigidShape.Convex(ConvexHull.FromPoints([a, b, c, d, a + deep, b + deep, c + deep, d + deep]))], Vector3.Zero, null, Stuff.Stone); }
        });
        // What fell out of the lining, what fell from the roof of the cave, and ends for the galleries.
        for (int i = 0; i < 5; i++) { float z = Lined - 1 - i * 1.7f; var way = Way(z); float side = i % 2 == 0 ? 1 : -1; Rubble.Heap(way + new Vector3(side * 1.75f, 0, 0), .65f, .5f, 9, .6f, 50 + i); }
        Rubble.Heap(P + new Vector3(-4.4f, 0, 7.6f), 1.7f, 1.0f, 34, .95f, 61).Heap(P + new Vector3(4.8f, 0, 6.6f), 1.5f, .8f, 28, .8f, 62).Scatter(P + new Vector3(-6.8f, 0, 2), P + new Vector3(-3, 0, 9.6f), 1.6f, 60, .3f, 63).Scatter(P + new Vector3(6.8f, 0, 1), P + new Vector3(3, 0, 9.6f), -1.6f, 60, .3f, 64).Scatter(P + new Vector3(-1.8f, 0, 9.8f), P + new Vector3(1.8f, 0, 6), 2, 50, .16f, 65); level.Later.Enqueue(() => Rubble.Lay(level));
        level.Zones.Add(new("tunnel", new(-7, P.Y - 1, End), new(7, M.Y + 5, M.Z), "tunnel") { Shelter = 1, Warmer = 10 }); level.Zones.Add(new("polished", new(P.X - 26, P.Y - 1, P.Z - 30), new(P.X + 26, P.Y + 8, End), "cave") { Shelter = 1, Warmer = 12 });
    }

    // The stones of an arch: the inner left and right corner, then the outer right and left one. One of them has slipped.
    private const int Ring = 11;
    private static (Vector3 A, Vector3 B, Vector3 C, Vector3 D) Wedge(float z, int i)
    {
        var way = Way(z); float inner = Half - .30f, round = Half * 2 + MathF.PI * inner, s = i * round / Ring, t = (i + 1) * round / Ring; var (a, b) = (Rim(s, inner), Rim(t, inner)); float slip = (i * 7 + (int)z) % Ring == 5 ? -.07f : 0;
        Vector2 Out(Vector2 p) { if (p.Y <= Half) return new(p.X + (p.X < 0 ? -.55f : .55f), p.Y); float x = p.X, y = p.Y - Half, k = (inner + .55f) / inner; return new(x * k, Half + y * k); }
        var (c, d) = (Out(b), Out(a)); Vector3 At(Vector2 p) => way + new Vector3(p.X, p.Y + slip, .45f); return (At(a), At(b), At(c), At(d));
    }

    // ---- The picture

    public override IEnumerable<float> Load(World world)
    {
        var tone = new Vector3(.60f, .63f, .64f); var (walls, floor) = (new Mason(88), new Mason(89));
        foreach (var s in _lining)
        {
            var face = s.Floor ? new Face(s.At, s.Right, s.Up) : new Face(s.At + s.Right * s.Wide, -s.Right, s.Up); (s.Floor ? floor : walls).Stone(face, [new(0, 0), new(s.Wide, 0), new(s.Wide, s.High), new(0, s.High)], tone, s.Sunk, s.Floor ? 2.2f : 1.3f, s.Floor ? .006f : .016f, .05f);
        }
        foreach (float part in Hall.Load()) yield return part * .1f;
        foreach (float z in Arches) for (int i = 0; i < Ring; i++)
        {
            var (a, b, c, d) = Wedge(z, i); var deep = new Vector3(0, 0, -.9f); float slip = walls.Next(-.02f, .02f); Side(b, a, a + deep, b + deep); Side(a, b, c, d); Side(b + deep, a + deep, d + deep, c + deep);
            void Side(Vector3 p, Vector3 q, Vector3 r, Vector3 s) { var right = Vector3.Normalize(q - p); var up = Vector3.Normalize(s - p - right * Vector3.Dot(s - p, right)); Vector2 On(Vector3 v) => new(Vector3.Dot(v - p, right), Vector3.Dot(v - p, up)); walls.Stone(new Face(p, right, up), [On(p), On(q), On(r), On(s)], tone * 1.04f, slip, 2, .014f, .05f); }
        }
        if (walls.Mesh(DeepFinish.Stone(new(0, .75f, .25f, 0), .1f)) is { } w) _drawn.Add(new(w, [new(Matrix4x4.Identity, Vector4.One)]) { Id = "lining", StaticTransforms = true }); if (floor.Mesh(DeepFinish.Stone(new(0, .3f, 0, 0), 0, .85f)) is { } f) _drawn.Add(new(f, [new(Matrix4x4.Identity, Vector4.One)]) { Id = "lining-floor", StaticTransforms = true }); yield return .2f;
        // Only the pieces that hold a wall, a few at a time.
        float size = _rock.ChunkSize; float reach = 8 + Reach; var near = new List<GroundChunk>(); for (float z = P.Z - 12 - reach; z < M.Z + size; z += size) for (float y = P.Y - 4; y < M.Y + 9; y += size) for (float x = -8 - reach; x < 8 + reach; x += size) { var at = new Vector3(x, y, z); if (at.Z > End + 10 && MathF.Abs(x) > 12) continue; near.Add(_rock.ChunkAt(at)); }
        yield return .25f; int done = 0; var clock = System.Diagnostics.Stopwatch.StartNew(); foreach (var chunk in near) { done++; if (!Near(_rock.BoxOf(chunk).Center, size * 1.05f)) continue; _rock.Load(chunk); _rock.Prepare(chunk); if (clock.ElapsedMilliseconds > 14) { yield return .25f + .7f * done / near.Count; clock.Restart(); } }
        _look = new(_rock, m => m switch { 1 => new(.5f, 0, 0, 1), 2 => new(1, 0, 0, 1), 3 => new(0, 1, 0, 1), _ => new(0, 0, 0, 1) }) { Shading = DeepFinish.Rock(new(0, .7f, .2f, 0), bright: 1.55f) };
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_look == null || sight.Eye.Z > M.Z + 34) return; foreach (var batch in _drawn) scene.Batches.Add(batch); Rubble.Draw(scene, () => DeepFinish.Stone(new(0, .6f, .3f, 0), 0, 0, "slate")); _look.AppendVisible(scene, 1920, 1080); Hall.Draw(scene, world, sight, Burrows.Rock);
    }
}
