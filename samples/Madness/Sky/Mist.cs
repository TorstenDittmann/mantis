using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Mist that lies on the floors of the deep. It is air on a grid of cells around the hero: whoever walks tears it open and drags it along, a big body pushes it
/// ahead, and in a few seconds it closes again. It only knows the floors that one can walk to from the hero, so it stays out of walls. Only for the eye.
/// </summary>
internal sealed class Mist
{
    private const int N = 128; private const float Cell = .4f, Drop = 1.1f;
    private static readonly RigidFilter Still = new() { Dynamic = false, Kinematic = false };
    private struct Air { public int X, Z; public float Floor, Thick, Rest; public byte State; } // State: 0 unknown, 1 floor, 2 wall
    private Air[] _air = new Air[N * N], _next = new Air[N * N]; private Vector2[] _flow = new Vector2[N * N], _then = new Vector2[N * N];
    private readonly Queue<(int X, int Z, float From)> _edge = new(); private readonly Dictionary<string, Vector3> _were = []; private Level? _level; private Vector3 _feet; private int _turn;
    private readonly Atlas _picture = new(N, N, new byte[N * N * 4]); private ShaderMaterial Look => field ??= Stock.Core.Surface("sky_mist").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, DepthTest = false, Cull = MaterialCull.Front, Fog = false, Order = -4 }).With("still", new TextureMap(_picture, WrapS: 10497, WrapT: 10497));
    private float _base; private bool _full;

    private static int Slot(int x, int z) => (z & N - 1) * N + (x & N - 1);

    /// <summary>One tick of the air.</summary>
    public void Tick(World world)
    {
        if (world.Air.Mist <= .02f || world.Air.Deep < .5f) { _level = null; return; }
        var feet = world.Hero.Feet; if (_level != world.Level || Vector3.DistanceSquared(feet, _feet) > 100) { _level = world.Level; Array.Clear(_air); Array.Clear(_flow); _edge.Clear(); _were.Clear(); _base = feet.Y; _full = true; }
        if (MathF.Abs(feet.Y - _base) > 12) { _base = feet.Y; }
        _feet = feet; int cx = (int)MathF.Floor(feet.X / Cell), cz = (int)MathF.Floor(feet.Z / Cell); ref var under = ref _air[Slot(cx, cz)]; if (under.State != 1 || under.X != cx || under.Z != cz) _edge.Enqueue((cx, cz, feet.Y));
        Spread(world.Level, cx, cz, _full ? N * N * 2 : 500); _full = false;
        Stir("hero", feet, .35f, 1.7f); foreach (var being in world.Beings) Stir(being.Id, being.Feet, being.Girth, being.Tall);
        Flow(world.Tick);
    }

    // Find the floor cell by cell from where the hero stands. A cell remembers which place it is, as the grid wraps around.
    private void Spread(Level level, int cx, int cz, int rays)
    {
        // Now and then look again along the rim, where the grid has moved on, and at any cell whose door may have opened.
        for (int k = 0; k < 60; k++) { int at = _turn++ * 37 & N * N - 1; ref var a = ref _air[at]; if (a.State == 1 && Near(a.X, a.Z)) Beside(a.X, a.Z, a.Floor, k == 0); }
        while (rays > 0 && _edge.TryDequeue(out var e))
        {
            ref var a = ref _air[Slot(e.X, e.Z)]; if (a.State == 1 && a.X == e.X && a.Z == e.Z || !Near(e.X, e.Z)) continue; rays--; var from = new Vector3((e.X + .5f) * Cell, e.From + Drop, (e.Z + .5f) * Cell);
            bool wall = level.Rigid.Overlaps(Finger, from, filter: Still); float floor = e.From; if (!wall) { if (level.Rigid.CastRay(from, from - new Vector3(0, Drop + 3, 0), out var hit, Still)) floor = hit.Point.Y; else wall = true; }
            a = new() { X = e.X, Z = e.Z, Floor = floor, State = (byte)(wall ? 2 : 1), Rest = wall ? 0 : level.Mist?.Invoke(new(from.X, floor, from.Z)) ?? 1 }; a.Thick = a.Rest; _flow[Slot(e.X, e.Z)] = default; if (!wall) Beside(e.X, e.Z, floor, false);
        }
        bool Near(int x, int z) => Math.Abs(x - cx) < N / 2 - 1 && Math.Abs(z - cz) < N / 2 - 1;
        void Beside(int x, int z, float floor, bool walls) { Try(x + 1, z); Try(x - 1, z); Try(x, z + 1); Try(x, z - 1); void Try(int i, int j) { ref var a = ref _air[Slot(i, j)]; if (a.X != i || a.Z != j || a.State == 0 || walls && a.State == 2) _edge.Enqueue((i, j, floor)); } }
    }
    private static readonly RigidShape Finger = RigidShape.Sphere(.1f);

    private void Stir(string id, Vector3 at, float wide, float tall)
    {
        if (!_were.TryGetValue(id, out var before) || Vector3.DistanceSquared(at, before) > 9) { _were[id] = at; return; }
        _were[id] = at; var go = new Vector2(at.X - before.X, at.Z - before.Z) / World.Dt; float fast = go.Length(); if (Vector3.DistanceSquared(at, _feet) > 28 * 28) return;
        wide = MathF.Max(.35f, wide * 1.15f); float reach = wide * 2.1f; int x0 = (int)MathF.Floor((at.X - reach) / Cell), x1 = (int)MathF.Floor((at.X + reach) / Cell), z0 = (int)MathF.Floor((at.Z - reach) / Cell), z1 = (int)MathF.Floor((at.Z + reach) / Cell);
        for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
        {
            int k = Slot(x, z); ref var a = ref _air[k]; if (a.State != 1 || a.X != x || a.Z != z || MathF.Abs(a.Floor - at.Y) > tall) continue; var off = new Vector2((x + .5f) * Cell - at.X, (z + .5f) * Cell - at.Z); float d = off.Length(), t = d / reach; if (t >= 1) continue;
            float push = (1 - t) * (1 - t), ahead = fast > .05f && d > .01f ? Vector2.Dot(off / d, go / fast) : 0; if (d > .01f) _flow[k] = Vector2.Lerp(_flow[k], go * .75f + off / d * fast * .55f, push * .5f);
            if (d < wide) a.Thick *= 1 - .10f * MathF.Min(1, fast * .7f + .12f); else a.Thick = MathF.Min(2, a.Thick + .035f * push * MathF.Max(0, ahead) * MathF.Min(fast, 5));
        }
    }

    private void Flow(int tick)
    {
        for (int z = 0; z < N; z++) for (int x = 0; x < N; x++)
        {
            int k = z * N + x; ref readonly var a = ref _air[k]; _next[k] = a; if (a.State != 1) { _then[k] = default; continue; }
            // Air that moves brings what was upstream. Walls let nothing through.
            var v = _flow[k]; float bx = x - v.X * World.Dt / Cell, bz = z - v.Y * World.Dt / Cell; int ix = (int)MathF.Floor(bx), iz = (int)MathF.Floor(bz); float fx = bx - ix, fz = bz - iz, thick = 0, share = 0; Vector2 flow = default;
            Add(ix, iz, (1 - fx) * (1 - fz)); Add(ix + 1, iz, fx * (1 - fz)); Add(ix, iz + 1, (1 - fx) * fz); Add(ix + 1, iz + 1, fx * fz);
            if (share > 0) { thick /= share; flow /= share; } else thick = a.Thick;
            // It evens out, and more of it creeps up from below.
            float mean = 0; int count = 0; Mean(x + 1, z); Mean(x - 1, z); Mean(x, z + 1); Mean(x, z - 1); if (count > 0) thick += (mean / count - thick) * .035f; _next[k].Thick = thick + (a.Rest - thick) * (a.Rest == 1 ? .0035f : .03f); _then[k] = flow * .982f;
            void Add(int i, int j, float w) { int s = Slot(i, j); if (_air[s].State != 1) return; thick += _air[s].Thick * w; flow += _flow[s] * w; share += w; }
            void Mean(int i, int j) { int s = Slot(i, j); if (_air[s].State != 1) return; mean += _air[s].Thick; count++; }
        }
        (_air, _next, _flow, _then) = (_next, _air, _then, _flow);
    }

    // The picture is blended between cells, so a cell without a floor shows that of its neighbour. Else the mist would bunch up in a thin skin along the walls.
    private float Beside(int x, int z)
    {
        float sum = 0; int count = 0; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { ref readonly var a = ref _air[Slot(x + i, z + j)]; if (a.State == 1) { sum += a.Floor; count++; } }
        return count > 0 ? sum / count : _base;
    }

    public void Draw(Scene scene, World world, in Sight sight, Vector3 lamp, Vector3 way, float dim)
    {
        float mist = world.Air.Mist; if (_level != world.Level || mist <= .02f) return; float low = _base - 20;
        for (int k = 0; k < _air.Length; k++) { ref readonly var a = ref _air[k]; int code = Math.Clamp((int)(((a.State == 1 ? a.Floor : Beside(k & N - 1, k / N)) - low) / 40 * 65535), 0, 65535); (_picture.Pixels[k * 4], _picture.Pixels[k * 4 + 1], _picture.Pixels[k * 4 + 2], _picture.Pixels[k * 4 + 3]) = ((byte)Math.Clamp(a.Thick * 127, 0, 255), (byte)(code >> 8), (byte)code, (byte)(a.State == 1 ? 255 : 0)); }
        _picture.MarkPixelsChanged();
        var other = Vector4.Zero; foreach (var being in world.Beings) if (being is Person { Lit: true, Dead: false } friend && Vector3.DistanceSquared(friend.Feet, sight.Eye) < 30 * 30) { other = new(friend.Feet + new Vector3(0, 1.3f, 0), 1); break; }
        var look = Look.With("body", new Vector4(1.0f * MathF.Pow(mist, .8f), .5f + 1.8f * mist, low, N * Cell)).With("lampat", new Vector4(lamp, world.Hero.Lit ? dim : 0)).With("lampway", new Vector4(way, sight.Seconds)).With("friend", other + new Vector4(0, 0, 0, Heaven.Still ? 180 : 52));
        scene.Batches.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = look }, [new(Matrix4x4.CreateScale(120) * Matrix4x4.CreateTranslation(sight.Eye), Vector4.One)]) { Passes = RenderPass.Transparent, Id = "mist" });
    }
}
