using System.Diagnostics;
using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The snow that the wind piles up against everything that stands on the land: a steep bank before it and a long tail behind it. It is found by feeling for
/// solids just above the ground, so whoever builds a wall gets its drift. It is soft, and nobody bumps into it.
/// </summary>
internal sealed class Drifts
{
    private const int Side = 24; private const float Cell = .35f, Tall = 2.2f, Deepest = .55f;
    private static readonly RigidFilter Still = new() { Dynamic = false, Kinematic = false };
    private static readonly Instance[] Here = [new(Matrix4x4.Identity, Vector4.One)];
    private static readonly RigidShape Finger = RigidShape.Sphere(.07f);
    private sealed class Tile { public readonly float[] Stands = new float[Side * Side]; public float[]? Lies, Wanted; public Mesh? Mesh; public bool Felt, Any, Stale = true; public Vector3 Low, High; }
    private readonly Dictionary<(int, int), Tile> _tiles = []; private readonly List<(int, int)> _near = []; private Level? _level; private Vector2 _way; private int _turn, _seen; private (int, int) _middle = (int.MinValue, 0); private int _wide = 1; private float _long = 1;

    /// <summary>Goes up whenever snow piles up or blows away somewhere.</summary>
    public int Changes { get; private set; }
    /// <summary>How high it is piled up at a point, in metres.</summary>
    public float At(float x, float z)
    {
        x /= Cell; z /= Cell; int i = (int)MathF.Floor(x), j = (int)MathF.Floor(z), a = (int)MathF.Floor(i / (float)Side), b = (int)MathF.Floor(j / (float)Side); if (!_tiles.TryGetValue((a, b), out var tile) || tile.Lies is not { } lies) return 0;
        i -= a * Side; j -= b * Side; float u = x - MathF.Floor(x), v = z - MathF.Floor(z); int k = j * (Side + 1) + i; return (lies[k] * (1 - u) + lies[k + 1] * u) * (1 - v) + (lies[k + Side + 1] * (1 - u) + lies[k + Side + 2] * u) * v;
    }

    /// <summary>A drift for the look at a chapter before it begins. The first real one may only lie at its end.</summary>
    public static void Every(Scene scene) => scene.Batches.Add(new(new Mesh([new(), new(), new()], [0, 1, 2]) { Shading = Snow.Ground }, Here) { StaticTransforms = true });

    /// <param name="reach">How many tiles of 8.4 metres to every side.</param>
    public void Draw(Scene scene, World world, Vector3 eye, int reach, bool now)
    {
        _left = false; if (world.Level.Ground is not { } land || world.Air.Cold > 0 || world.Air.Deep > .6f || eye.Y - land.Height(eye.X, eye.Z) > 60) return;
        if (_level != world.Level) { _tiles.Clear(); _level = world.Level; _seen = 0; _job = null; _middle = (int.MinValue, 0); float speed = Gale.Speed(world.Air); _way = world.Level.Storm is { } storm ? Vector2.Normalize(storm.Way) : speed > .1f ? world.Air.Wind / speed : Vector2.UnitX; _wide = world.Level.Storm != null ? 2 : 1; _long = world.Level.Storm?.Long ?? 1; }
        const float wide = Side * Cell; var here = ((int)MathF.Floor(eye.X / wide), (int)MathF.Floor(eye.Z / wide)); _seen++;
        if (here != _middle)
        {
            _middle = here; _near.Clear(); for (int j = -reach - _wide; j <= reach + _wide; j++) for (int i = -reach - _wide; i <= reach + _wide; i++) _near.Add((here.Item1 + i, here.Item2 + j));
            _near.Sort((a, b) => Far(a).CompareTo(Far(b))); foreach (var key in _tiles.Keys.Where(k => Far(k) > (reach + 2 + _wide) * (reach + 2 + _wide) * 2).ToArray()) _tiles.Remove(key);
            int Far((int X, int Z) t) => (t.X - here.Item1) * (t.X - here.Item1) + (t.Z - here.Item2) * (t.Z - here.Item2);
        }
        // It works for a short time in every picture and goes on in the next one where it stopped, because a single tile can take longer than a picture may.
        long end = Stopwatch.GetTimestamp() + (long)(Stopwatch.Frequency * (_seen < 60 ? .004f : .0007f)); int again = _turn + 1;
        if (!Cover.Rushes) do { _job ??= Next(land, world.Level, here, reach, again); if (_job == null) break; if (!_job.MoveNext()) _job = null; } while (now || Stopwatch.GetTimestamp() < end);
        _left = !Cover.Rushes && _turn < again; bool net = world.Level.Blanket != null && Cover.Lies(world, eye);
        foreach (var key in _near)
            if (Within(key, here, reach) && _tiles.TryGetValue(key, out var tile) && tile is { Any: true, Mesh: { } mesh }) scene.Batches.Add(new(net && Vector3.Distance(Vector3.Clamp(eye, tile.Low, tile.High), eye) < Cover.Reach ? Blanket.Sunk(mesh, default, eye, world.Level.Blanket!) : mesh, Here) { StaticTransforms = true, Bounds = new(tile.Low, tile.High), Id = "drift" });
    }

    private static bool Within((int X, int Z) key, (int X, int Z) here, int reach) => Math.Abs(key.X - here.X) <= reach && Math.Abs(key.Z - here.Z) <= reach;
    private IEnumerator<bool>? _job;
    // What is to be done next: the snow of the closest tile that is ready for it, then a new tile, then a step of a drift that grows, and otherwise one old tile, to see what was built or broken since.
    private IEnumerator<bool>? Next(Terrain land, Level level, (int, int) here, int reach, int again)
    {
        foreach (var key in _near) if (Within(key, here, reach) && _tiles.TryGetValue(key, out var tile) && tile.Stale && Around(key) is { } around) return Settle(land, level, key, around, tile, _seen < 240 || !Within(key, here, 2)).GetEnumerator();
        foreach (var key in _near) if (!_tiles.TryGetValue(key, out var tile) || !tile.Felt) return New(land, level, key).GetEnumerator();
        for (int i = 0; i < _near.Count; i++) if (_tiles.TryGetValue(_near[(_grown + i) % _near.Count], out var tile) && Within(_near[(_grown + i) % _near.Count], here, reach) && tile.Wanted != null && tile.Lies != tile.Wanted) { var key = _near[(_grown + i) % _near.Count]; _grown = (_grown + i + 1) % _near.Count; if (_seen == _grew) break; _grew = _seen; return Grow(land, level, key, tile).GetEnumerator(); }
        return _turn < again && _near.Count > 0 ? Old(land, level, _near[_turn++ % _near.Count]).GetEnumerator() : null;
    }
    private int _grown, _grew;
    private IEnumerable<bool> Settle(Terrain land, Level level, (int, int) key, Tile[] around, Tile tile, bool whole) { foreach (bool _ in Pile(level, key, around, tile, whole)) yield return true; foreach (bool _ in Shape(land, level, key, tile, 0)) yield return true; Changes++; }
    private IEnumerable<bool> Grow(Terrain land, Level level, (int, int) key, Tile tile) { foreach (bool _ in Shape(land, level, key, tile, .012f)) yield return true; Changes++; }
    private IEnumerable<bool> New(Terrain land, Level level, (int, int) key) { var tile = _tiles[key] = new(); foreach (bool _ in Feel(land, level, key, tile)) yield return true; tile.Felt = true; }
    private IEnumerable<bool> Old(Terrain land, Level level, (int X, int Z) key)
    {
        if (!_tiles.TryGetValue(key, out var old)) yield break; bool changed = false; foreach (bool other in Feel(land, level, key, old)) { changed |= other; yield return true; }
        if (changed) for (int j = -_wide; j <= _wide; j++) for (int i = -_wide; i <= _wide; i++) if (_tiles.TryGetValue((key.X + i, key.Z + j), out var next)) next.Stale = true;
    }

    private bool _left;
    /// <summary>Pile up the snow around whoever stands at the beginning of a chapter, before anybody looks. Otherwise the drifts would rise before everybody's eyes.</summary>
    public IEnumerable<float> Load(World world, int reach)
    {
        var nobody = new Scene(); float done = 0; do { Draw(nobody, world, world.Hero.Feet + new Vector3(0, 1.7f, 0), reach, false); nobody.Batches.Clear(); yield return done += (1 - done) * .05f; } while (_left);
    }

    // How high something stands at every point of a tile, or 0. It says row by row whether that changed.
    private static IEnumerable<bool> Feel(Terrain land, Level level, (int X, int Z) key, Tile tile)
    {
        for (int j = 0; j < Side; j++)
        {
            bool changed = false; for (int i = 0; i < Side; i++) changed |= Point(i, j); yield return changed;
        }
        bool Point(int i, int j)
        {
            float x = (key.X * Side + i) * Cell, z = (key.Z * Side + j) * Cell, y = land.Height(x, z), high = 0;
            if (level.Rigid.Overlaps(Finger, new(x, y + .22f, z), filter: Still)) high = level.Rigid.CastRay(new(x, y + Tall, z), new(x, y, z), out var hit, Still) ? MathF.Max(.2f, hit.Point.Y - y) : Tall;
            if (MathF.Abs(tile.Stands[j * Side + i] - high) > .1f) { tile.Stands[j * Side + i] = high; return true; }
            return false;
        }
    }

    // The tiles whose solids reach into this one: nine, or twenty-five after a storm.
    private Tile[]? Around((int X, int Z) key)
    {
        int n = _wide * 2 + 1; var all = new Tile[n * n]; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { if (!_tiles.TryGetValue((key.X + i - _wide, key.Z + j - _wide), out var t) || !t.Felt) return null; all[j * n + i] = t; } return all;
    }

    // whole: it is there at once, because nobody sees it come.
    private IEnumerable<bool> Pile(Level level, (int X, int Z) key, Tile[] around, Tile tile, bool whole)
    {
        tile.Stale = false; const int across = Side + 1; var lies = new float[across * across]; bool any = false; foreach (var t in around) foreach (float h in t.Stands) if (h > 0) { any = true; break; }
        if (any)
        {
            int n = _wide * 2 + 1, reach = _wide == 1 ? 21 : 45;
            float Stands(float x, float z) { int i = Math.Clamp((int)MathF.Floor(x + .5f) + Side * _wide, 0, Side * n - 1), j = Math.Clamp((int)MathF.Floor(z + .5f) + Side * _wide, 0, Side * n - 1); return around[j / Side * n + i / Side].Stands[j % Side * Side + i % Side]; }
            var (wx, wz) = (_way.X, _way.Y); var raw = new float[(across + 2) * (across + 2)];
            for (int j = -1; j <= across; j++) for (int i = -1; i <= across; i++)
            {
                if (i % 6 == 5) yield return true;
                float most = 0;
                // Upwind of this point something keeps the wind off: the tail, which grows narrower the further it reaches.
                for (int s = 0; s < reach; s++)
                {
                    float x = i - wx * s, z = j - wz * s, off = .8f + s * .13f / _long, h = Stands(x, z) * .4f + (Stands(x - wz * off, z + wx * off) + Stands(x + wz * off, z - wx * off)) * .3f; if (h <= 0) continue;
                    float t = s * Cell / MathF.Min((h * 3.4f + .3f) * _long, (reach + 2) * Cell); if (t < 1) most = MathF.Max(most, h * .42f * MathF.Pow(1 - t, 1.4f) * (.6f + .4f * MathF.Min(1, t * 5)));
                }
                // Downwind of it something stops the snow: the bank, with a gap that the eddy keeps clean.
                for (int s = 1; s < 9; s++)
                {
                    float x = i + wx * s, z = j + wz * s, h = Stands(x, z) * .5f + (Stands(x - wz, z + wx) + Stands(x + wz, z - wx)) * .25f; if (h <= 0) continue;
                    float t = s * Cell / (h * 1.1f + .3f); if (t < 1) most = MathF.Max(most, h * .30f * (1 - t) * (1 - t) * (.45f + .55f * MathF.Min(1, t * 3)));
                }
                raw[(j + 1) * (across + 2) + i + 1] = Deepest * MathF.Tanh(most / Deepest);
            }
            for (int j = 0; j < across; j++) for (int i = 0; i < across; i++)
            {
                if (i % 12 == 0) yield return true;
                float sum = 0; for (int b = 0; b < 3; b++) for (int a = 0; a < 3; a++) sum += raw[(j + b) * (across + 2) + i + a] * (a == 1 ? 2 : 1) * (b == 1 ? 2 : 1); float x = (key.X * Side + i) * Cell, z = (key.Z * Side + j) * Cell;
                float d = sum / 16; if (d > .004f && level.Ground is { } land) d *= (1 - MathF.Min(1, (level.Room(new(x, land.Height(x, z) + .5f, z))?.Shelter ?? 0) * 1.6f)) * (.8f + .2f * MathF.Sin(x * 1.9f + MathF.Sin(z * 1.3f) * 1.7f)); 
                // No drift climbs a cliff.
                if (d > .004f && level.Ground is { } ground) { const float e = Cell * 2.5f; if (MathF.Max(MathF.Abs(ground.Height(x + e, z) - ground.Height(x - e, z)), MathF.Abs(ground.Height(x, z + e) - ground.Height(x, z - e))) > e * 1.6f) d = 0; } lies[j * across + i] = d;
            }
        }
        tile.Wanted = lies; tile.Lies ??= whole || !any ? lies : new float[across * across];
    }

    // Snow that is new grows step by step, so that nothing jumps when somebody builds a wall.
    private static IEnumerable<bool> Shape(Terrain land, Level level, (int X, int Z) key, Tile tile, float step)
    {
        const int across = Side + 1; var lies = tile.Lies!; var wanted = tile.Wanted!;
        if (lies != wanted)
        {
            var next = new float[across * across]; bool done = true; for (int k = 0; k < next.Length; k++) { next[k] = lies[k] + Math.Clamp(wanted[k] - lies[k], -step * 3, step); done &= MathF.Abs(next[k] - wanted[k]) < 1e-4f; }
            tile.Lies = lies = done ? wanted : next;
        }
        var use = new int[across * across]; var vertices = new List<Vertex>(); var indices = new List<uint>(); var (low, high) = (new Vector3(1e9f), new Vector3(-1e9f));
        for (int j = 0; j < Side; j++) for (int i = 0; i < Side; i++)
        {
            if (i == 0) yield return true;
            if (MathF.Max(MathF.Max(lies[j * across + i], lies[j * across + i + 1]), MathF.Max(lies[(j + 1) * across + i], lies[(j + 1) * across + i + 1])) < .010f) continue;
            uint a = At(i, j), b = At(i + 1, j), c = At(i + 1, j + 1), d = At(i, j + 1); indices.AddRange([a, d, c, a, c, b]);
        }
        tile.Any = indices.Count > 0; if (!tile.Any) { tile.Mesh = null; yield break; }
        tile.Mesh = new([.. vertices], [.. indices]) { Shading = Snow.Ground }; (tile.Low, tile.High) = (low, high);
        uint At(int i, int j)
        {
            ref int have = ref use[j * across + i]; if (have > 0) return (uint)have - 1; float x = (key.X * Side + i) * Cell, z = (key.Z * Side + j) * Cell, d = lies[j * across + i]; var at = new Vector3(x, land.Height(x, z) + (level.Blanket?.Over(x, z) ?? 0) + d - .012f, z);
            float L(int a, int b) => lies[Math.Clamp(b, 0, Side) * across + Math.Clamp(a, 0, Side)] + land.Height(x + (Math.Clamp(a, 0, Side) - i) * Cell, z + (Math.Clamp(b, 0, Side) - j) * Cell);
            float ex = (L(i + 1, j) - L(i - 1, j)) / (Cell * (Math.Min(i + 1, Side) - Math.Max(i - 1, 0))), ez = (L(i, j + 1) - L(i, j - 1)) / (Cell * (Math.Min(j + 1, Side) - Math.Max(j - 1, 0)));
            float whole = Math.Clamp((d - .02f) / .10f, 0, 1); vertices.Add(new(at, Vector3.Normalize(new(-ex, 1, -ez)), Vector4.Lerp(level.Shade(at, Snow.Shade(level.Lies(at))), new(1, .12f, 0, 1), whole), new(x, z))); low = Vector3.Min(low, at); high = Vector3.Max(high, at); have = vertices.Count; return (uint)have - 1;
        }
    }
}
