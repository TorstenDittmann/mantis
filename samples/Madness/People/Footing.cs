using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Ways over real ground for anybody who walks. The ground is looked at only where somebody wants to go, half a metre at a time, and remembered.
/// A chapter's land is far too wide for a mesh of all of it, and rubble has no plan.
/// </summary>
internal sealed class Footing
{
    public const float Cell = .5f; private const float Climb = .46f, Tall = 1.75f, Wide = .26f;
    private static readonly ConditionalWeakTable<Level, Footing> All = [];
    /// <summary>The ways through one level. Everybody in it shares them.</summary>
    public static Footing Of(Level level) => All.GetValue(level, static l => new(l));

    private static readonly RigidFilter Still = new() { Dynamic = false };
    private static readonly RigidShape Body = RigidShape.Capsule((Tall - .5f) / 2 - Wide, Wide);
    private readonly Level _level; private readonly Dictionary<(int, int, int), float> _known = []; private int _bodies;
    private Footing(Level level) => _level = level;

    // ---- One step

    /// <summary>Whether a man can stand there who comes from somewhere at height <paramref name="from"/>, and on which height.</summary>
    public bool Stand(float x, float z, float from, out float y)
    {
        // Something was built or came down, so look again.
        if (_level.Rigid.Count != _bodies) { _known.Clear(); _bodies = _level.Rigid.Count; }
        var key = ((int)MathF.Round(x * 8), (int)MathF.Round(z * 8), (int)MathF.Round(from * 5));
        if (!_known.TryGetValue(key, out y)) { if (_known.Count > 200_000) _known.Clear(); _known[key] = y = Look(key.Item1 / 8f, key.Item2 / 8f, key.Item3 / 5f); }
        return !float.IsNaN(y);
    }
    private float Look(float x, float z, float from)
    {
        if (!_level.Rigid.CastRay(new(x, from + 1, z), new(x, from - 1.1f, z), out var hit, Still) || hit.Normal.Y < .55f) return float.NaN;
        float y = hit.Point.Y; return _level.Rigid.Overlaps(Body, new(x, y + .5f + (Tall - .5f) / 2, z), null, Still) ? float.NaN : y;
    }
    /// <summary>Whether one can walk from one height to another within some metres.</summary>
    private static bool Steps(float a, float b, float far) => MathF.Abs(b - a) <= MathF.Max(Climb, far * 1.1f);

    /// <summary>Whether the straight way is free, and where on the floor it ends.</summary>
    public bool Straight(Vector3 from, Vector3 to, out Vector3 end, float most = 24)
    {
        float x = to.X - from.X, z = to.Z - from.Z, far = MathF.Sqrt(x * x + z * z); end = from; if (far > most) return false; int steps = Math.Max(1, (int)MathF.Ceiling(far / .3f));
        for (int i = 1; i <= steps; i++) { float t = i / (float)steps; if (!Stand(from.X + x * t, from.Z + z * t, end.Y, out float y) || !Steps(end.Y, y, far / steps)) return false; end = new(from.X + x * t, y, from.Z + z * t); }
        return MathF.Abs(end.Y - to.Y) < 1.2f;
    }
    /// <summary>How much room there is to both sides of a place, for a way in some direction. A door has little.</summary>
    public float Room(Vector3 at, Vector3 way, float most = 1.6f)
    {
        float room = 0; var side = new Vector3(-way.Z, 0, way.X); float n = Length(side); if (n < 1e-3f) return most * 2; side = Scale(side, 1 / n);
        for (int s = -1; s <= 1; s += 2) for (float d = .4f; d <= most; d += .4f) { if (!Stand(at.X + side.X * d * s, at.Z + side.Z * d * s, at.Y, out _)) break; room += .4f; }
        return room;
    }

    // ---- A long way

    /// <summary>A search that goes on for as many ticks as it needs.</summary>
    internal sealed class Search(Footing paths, Vector3 from, Vector3 to)
    {
        private readonly PriorityQueue<(int X, int Z, int Y), (float, int)> _open = new(); private readonly Dictionary<(int, int, int), (float Cost, float Height, (int, int, int) Before)> _seen = [];
        private (int, int, int) _best; private float _near = float.MaxValue; private int _count, _order;
        public Vector3 To => to;
        /// <summary>Points to walk to, once it is done. They end as close as one can get.</summary>
        public List<Vector3>? Way { get; private set; }
        public bool Reached { get; private set; }

        private static (int, int, int) Key(int x, int z, float y) => (x, z, (int)MathF.Round(y / 1.5f));
        private float Guess(int x, int z) { float dx = MathF.Abs(x * Cell - to.X), dz = MathF.Abs(z * Cell - to.Z); return MathF.Max(dx, dz) + .414f * MathF.Min(dx, dz); }
        public bool Go(int budget = 50)
        {
            if (Way != null) return true; if (_count == 0) { int x = (int)MathF.Round(from.X / Cell), z = (int)MathF.Round(from.Z / Cell); var key = _best = Key(x, z, from.Y); _seen[key] = (0, from.Y, key); _open.Enqueue(key, (0, 0)); }
            for (; budget > 0; budget--)
            {
                if (_count++ > 5000 || !_open.TryDequeue(out var key, out _)) return Finish(false); var (cost, height, _) = _seen[key]; float left = Guess(key.X, key.Z); if (left < _near) (_near, _best) = (left, key);
                if (left < Cell && MathF.Abs(height - to.Y) < 1.6f) { _best = key; return Finish(true); }
                for (int i = 0; i < 8; i++)
                {
                    int dx = i is 0 or 4 or 5 ? 1 : i is 1 or 6 or 7 ? -1 : 0, dz = i is 2 or 4 or 6 ? 1 : i is 3 or 5 or 7 ? -1 : 0, x = key.X + dx, z = key.Z + dz; float far = dx != 0 && dz != 0 ? Cell * 1.414f : Cell;
                    if (!paths.Stand(x * Cell, z * Cell, height, out float y) || !Steps(height, y, far) || !paths.Stand((x - dx * .5f) * Cell, (z - dz * .5f) * Cell, (height + y) / 2, out _)) continue;
                    var next = Key(x, z, y); float sum = cost + far + MathF.Abs(y - height) * .7f; if (_seen.TryGetValue(next, out var old) && old.Cost <= sum + 1e-4f) continue;
                    _seen[next] = (sum, y, key); _open.Enqueue(next, (sum + Guess(x, z) * 1.05f, ++_order));
                }
            }
            return false;
        }
        private bool Finish(bool reached)
        {
            Reached = reached; var back = new List<Vector3>(); for (var key = _best; ;) { var (_, y, before) = _seen[key]; back.Add(new(key.Item1 * Cell, y, key.Item2 * Cell)); if (before == key) break; key = before; }
            // Leave out what lies on a straight line.
            back.Reverse(); Way = []; var here = from; for (int i = 0; i < back.Count;) { int far = i; for (int k = Math.Min(back.Count - 1, i + 24); k > i; k -= Math.Max(1, (k - i) / 3)) if (paths.Straight(here, back[k], out _, 14)) { far = k; break; } here = back[far]; Way.Add(here); i = far + 1; }
            return true;
        }
    }
}
