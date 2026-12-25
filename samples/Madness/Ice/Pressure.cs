using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The pressure ridges: slabs as tall as houses that two fields of ice have pushed up against each other, blue where they broke, with lanes between them (<see cref="Lanes"/>).
/// Snow smokes through the lanes where the wind goes. Once the ice moves while the team is in it, and a new ridge comes up across the way.
/// </summary>
internal sealed class Pressure : Place
{
    private readonly record struct Slab(int Kind, Vector3 At, Quaternion Turn, Vector3 Size);
    private const int Kinds = 7, Step = 36; private static readonly Vector3 Half = new(1.5f, 2.6f, .52f);
    private readonly List<Slab> _slabs = []; private readonly List<(Slab Slab, int Solid, float When)> _born = []; private Level _level = null!;
    /// <summary>The tick in which the new ridge began to rise, or -1.</summary>
    public int Began { get; private set; } = -1;
    /// <summary>The team that is on its way through. What comes up under its sledge throws it over.</summary>
    public Team? Team { get; set; }
    private readonly HashSet<int> _waits = [];
    /// <summary>Seconds that the gap in it stays open.</summary>
    public const float Open = 6.5f;

    private static float R(int i, int k) => SeededNoise.At(i, k, 0, 953);
    private static uint Seed(int kind) => (uint)kind * 53 + 311;
    private static Quaternion Pose(float yaw, float lean, float roll) => Mul(Turn(Vector3.UnitY, yaw), Mul(Turn(Vector3.UnitX, lean), Turn(Vector3.UnitZ, roll)));

    public override void Lay(World world, Level level)
    {
        _level = level; _slabs.Clear(); _born.Clear(); _cells = null; _drawn = 0; _smoke.Clear(); (Began, Team) = (-1, null); _waits.Clear(); int n = 0;
        // Beside every lane stand slabs, one against the other. Some lean over it.
        for (int a = 0; a < Lanes.All.Length; a++)
        {
            var arm = Lanes.All[a]; for (int i = 1; i < arm.Points.Length; i++)
            {
                Vector2 p = arm.Points[i - 1], q = arm.Points[i], way = q - p; float long_ = MathF.Sqrt(way.X * way.X + way.Y * way.Y); way *= 1 / long_; float yaw = MathF.Atan2(way.X, -way.Y);
                for (float s = .8f; s < long_; s += 2.1f + .9f * R(n, 1)) foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                {
                    n++; var out_ = new Vector2(-way.Y, way.X) * side; float size = .75f + .75f * R(n, 2) * R(n, 3) + .25f * R(n, 4), off = arm.Half + .55f + .55f * size + .5f * R(n, 5); var at = p + way * s + out_ * off; if (at.Y is > Lanes.South_ + 3 or < Lanes.North - 3 || Lanes.Find(at.X, at.Y).Off < .35f + .5f * size) continue;
                    // The broad side looks into the lane. A lean of more than nothing hangs over it.
                    float lean = side * (R(n, 6) < .3f ? .10f + .26f * R(n, 7) : -.05f - .35f * R(n, 7)); Put(n, at, 1.35f * size, Pose(-yaw + MathF.PI / 2 + .55f * (R(n, 8) - .5f), lean, .5f * (R(n, 9) - .5f)), new(size * (.9f + .4f * R(n, 10)), size, size * (.8f + .7f * R(n, 11))), true);
                    // Behind it lies a second one, larger and flatter.
                    if (R(n, 12) < .55f) { var back = at + out_ * (2.4f + 1.6f * R(n, 13)); if (Lanes.Find(back.X, back.Y).Off > 2.8f) { float big = 1.1f + .9f * R(n, 14); Put(n + 5000, back, .9f * big, Pose(R(n, 15) * 6.28f, .5f + .6f * R(n, 16), .4f * R(n, 17)), new(big * 1.1f, big, big), false); } }
                }
            }
        }
        // Between the lanes and beside them it goes on as far as one sees.
        for (int gz = 0; gz < 34; gz++) for (int gx = -13; gx < 15; gx++) { int id = 20000 + gz * 40 + gx; float x = gx * 10 + 9 * R(id, 1), z = Lanes.South_ - 4 - gz * 10 - 8 * R(id, 2); if (z < Lanes.North + 2 || Lanes.Find(x, z).Off < 4.5f || R(id, 3) < .25f) continue; float big = .8f + 1.3f * R(id, 4) * R(id, 5); Put(id, new(x, z), .5f * big, Pose(R(id, 6) * 6.28f, .2f + .9f * R(id, 7), .5f * R(id, 8)), new(big * 1.2f, big, big * 1.2f), false); }
        // The front, where one comes in: nobody drives past it on the outside.
        for (int k = -34; k <= 38; k++) { int id = 30000 + k + 60; float x = k * 2.9f + R(id, 1), z = Lanes.South_ + 1.5f - 3 * R(id, 2); if (Lanes.Find(x, z).Off < 1.1f) continue; float size = .7f + .7f * R(id, 3); Put(id, new(x, z), 1.2f * size, Pose(.7f * (R(id, 4) - .5f), -.1f - .4f * R(id, 5), .4f * (R(id, 6) - .5f)), new(size * 1.1f, size, size), true); }
        // The ridge that is not there yet: it comes up from the east wall, and the gap closes at the west one.
        for (int k = 0; k < 9; k++)
        {
            float t = k / 8f; var at = new Vector2(Lanes.Birth.X + 4.6f - 9.2f * t, Lanes.Birth.Y - 1.2f * MathF.Sin(k * 2.1f)); float size = .72f + .35f * R(k, 21); var turn = Pose(.5f * (R(k, 22) - .5f), (k % 2 == 0 ? 1 : -1) * (.12f + .35f * R(k, 23)), .5f * (R(k, 24) - .5f)); var slab = new Slab(k % Kinds, Upland.Way(at.X, at.Y) + new Vector3(0, .9f * size, 0), turn, new(size, size, size * 1.2f)); int solid = level.Solid([RigidShape.Convex(Hull(slab))], slab.At, slab.Turn, Stuff.Ice); level.Rigid.SetEnabled(solid, false); _born.Add((slab, solid, t));
        }
        void Put(int id, Vector2 at, float up, Quaternion turn, Vector3 size, bool solid) { var slab = new Slab((int)(R(id, 18) * Kinds) % Kinds, Upland.Way(at.X, at.Y) + new Vector3(0, up, 0), turn, size); _slabs.Add(slab); if (solid) level.Solid([RigidShape.Convex(Hull(slab))], slab.At, slab.Turn, Stuff.Ice); }
    }
    private static readonly Vector3[]?[] _corners = new Vector3[Kinds][];
    private static ConvexHull Hull(Slab slab) { var c = _corners[slab.Kind] ??= FloeShape.Corners(Half, Seed(slab.Kind)); return ConvexHull.FromPoints([.. c.Select(p => new Vector3(p.X * slab.Size.X, p.Y * slab.Size.Y, p.Z * slab.Size.Z))]); }

    /// <summary>The ice moves, and a new ridge comes up across the lane.</summary>
    public void Move(World world) { if (Began >= 0) return; Began = world.Tick; world.Say("crack", Upland.Way(Lanes.Birth.X, Lanes.Birth.Y), Vector3.UnitY, 1.8f, "wall", "ice"); world.Say("collapse", Upland.Way(Lanes.Birth.X + 8, Lanes.Birth.Y), Vector3.UnitY, 1, "ice"); }
    /// <summary>It stands already, for a beat that begins later.</summary>
    public void Stand() { Began = 0; foreach (var (_, solid, _) in _born) _level.Rigid.SetEnabled(solid, true); }
    private static float Up(float when, float seconds) { float t = Math.Clamp((seconds - when * Open) / 1.9f, 0, 1); return t * t * (3 - 2 * t); }
    public override void Tick(World world)
    {
        if (Began < 0) return; float t = (world.Tick - Began) / 60f; if (t > Open + 60) return; foreach (var (slab, solid, when) in _born)
        {
            // It is only hard when nobody is in it.
            if (_waits.Contains(solid)) { if (Team is { } team && Length(slab.At - team.At) < 3.2f) { if (team.Speed > .5f) team.Tip(world, slab.At.X > team.At.X ? -1 : 1); } else { _waits.Remove(solid); _level.Rigid.SetEnabled(solid, true); } }
            float up = Up(when, t); if (up > .22f && Up(when, t - World.Dt) <= .22f) { _waits.Add(solid); world.Say("crack", slab.At, Vector3.UnitY, 1.2f, "wall", "ice"); world.Hero.Feel.Push(new(0, -.02f, 0), new(.012f, .01f, .012f)); }
            if (up is > 0 and < 1 && world.Tick % 11 == 0) Smoke(world, slab.At with { Y = Upland.Snow(slab.At.X, slab.At.Z) }, Burst);
        }
        if (t < Open && world.Tick % 23 == 0) world.Say("rubble", _born[(int)(t / Open * 8)].Slab.At, Vector3.UnitY, .9f, "ice", "ice");
    }

    // ---- The wind

    private readonly List<(ParticleEffect Effect, Vector3 At, int Tick)> _smoke = []; private readonly List<ParticleEmitter> _clouds = []; private int _drawn;
    private void Smoke(World world, Vector3 at, ParticleEffect effect) { _smoke.Add((effect, at, world.Tick)); if (_smoke.Count > 60) _smoke.RemoveRange(0, 20); }
    private static readonly ParticleEffect Burst = new() { Capacity = 26, Bursts = [new(0, 22)], Lifetime = new(.7f, 2.2f), Shape = ParticleShape.Sphere, ShapeSize = new(.7f), Direction = Vector3.UnitY, Spread = .8f, Speed = new(1, 4.2f), Gravity = new(.6f, -2.6f, 0), Drag = 1, Size = new(.25f, .7f), SizeCurve = new(.5f, 1, 1.7f, 2.4f), Opacity = new(.7f, .45f, .15f, 0), StartColor = new(.78f, .82f, .88f), EndColor = new(.86f, .89f, .93f), Look = ParticleLook.Lit, SoftDistance = .5f };
    private static readonly ParticleEffect Stream = new() { Capacity = 60, Bursts = [new(0, 18), new(.25f, 18), new(.5f, 18)], Lifetime = new(1.4f, 2.8f), Shape = ParticleShape.Sphere, ShapeSize = new(1.5f), Spread = .07f, Speed = new(8, 15), Gravity = new(0, .15f, 0), Drag = .25f, Size = new(.7f, 2.0f), SizeCurve = new(.5f, 1, 1.8f, 2.6f), Opacity = new(0, .26f, .16f, 0), StartColor = new(.84f, .88f, .93f), EndColor = new(.90f, .92f, .96f), Look = ParticleLook.Lit, SoftDistance = .6f };
    /// <summary>Snow streams toward the team through each lane where the wind goes. Call it in every tick.</summary>
    public void Blow(World world, Vector3 at)
    {
        if (world.Tick % 14 != 0) return; int turn = world.Tick / 14; for (int a = 0; a < Lanes.All.Length; a++)
        {
            var arm = Lanes.All[a]; if (!arm.Blows) continue; int leg = 1 + turn * 5 % (arm.Points.Length - 1); var p = arm.Points[leg]; var q = arm.Points[leg - 1]; float t = R(turn, 31); var from = Vector2.Lerp(p, q, t); if (Vector2.Distance(from, new(at.X, at.Z)) > 55) continue; var way = Vector2.Normalize(q - p);
            Smoke(world, Upland.Way(from.X, from.Y) + new Vector3(0, .5f, 0), Stream with { Direction = new(way.X, .02f, way.Y) }); if (turn % 9 == 0) world.Say("gust", Upland.Way(from.X, from.Y) + new Vector3(0, 2, 0), new(way.X, 0, way.Y), .35f, "ridge");
        }
    }

    // ---- The picture

    private readonly Mesh[] _near = new Mesh[Kinds], _middle = new Mesh[Kinds], _far = new Mesh[Kinds]; private (Vector3 Middle, int Kind, Instance[] At)[]? _cells;
    public override IEnumerable<float> Load(World world)
    {
        for (int k = 0; k < Kinds; k++) { if (_near[k] != null) continue; var s = new Shape(); FloeShape.Block(s, Half, Seed(k), 9, 1.5f); _near[k] = s.Build(Looks.Cliff).Drawn(); yield return (k + .4f) / Kinds; s = new(); FloeShape.Block(s, Half, Seed(k), 5, 1.5f); _middle[k] = s.Build(Looks.Cliff).Drawn(); yield return (k + .7f) / Kinds; s = new(); FloeShape.Block(s, Half, Seed(k), 2, 1.5f); _far[k] = s.Build(Looks.Cliff).Drawn(); yield return (k + 1f) / Kinds; }
    }
    private static Matrix4x4 Matrix(Slab s) => Matrix4x4.CreateScale(s.Size) * Matrix4x4.CreateFromQuaternion(s.Turn) * Matrix4x4.CreateTranslation(s.At);
    private static readonly Vector4 Piece = new(0, .25f, 0, 1), Rests = new(0, 1, 0, 1);
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        while (_smoke.Count > 0 && _smoke[0].Tick < _drawn) _smoke.RemoveAt(0); foreach (var (effect, at, tick) in _smoke) _clouds.Add(new(effect, (uint)(tick * 7 + (int)(at.X * 31)), at, sight.Seconds - Math.Clamp(world.Tick - 1 + sight.Blend - tick, 0, 120) / 60f)); _smoke.Clear(); foreach (var cloud in _clouds) { cloud.Advance(sight.Seconds); cloud.Draw(scene); } float now = sight.Seconds; _clouds.RemoveAll(c => c.Finished(now));
        if (_near[0] == null || sight.Eye.Z < Lanes.North - 260 || sight.Eye.Z > 60) return; _cells ??= [.. _slabs.GroupBy(s => (X: (int)MathF.Floor(s.At.X / Step), Z: (int)MathF.Floor(s.At.Z / Step), s.Kind)).Select(g => (new Vector3((g.Key.X + .5f) * Step, Upland.High, (g.Key.Z + .5f) * Step), g.Key.Kind, g.Select(s => new Instance(Matrix(s), Rests)).ToArray()))];
        foreach (var (middle, kind, at) in _cells) { float far = Vector2.Distance(new(middle.X, middle.Z), new(sight.Eye.X, sight.Eye.Z)); if (far < 330) scene.Batches.Add(new(far < 30 ? _near[kind] : far < 75 ? _middle[kind] : _far[kind], at) { StaticTransforms = true, Id = far < 75 ? "ridge" : "ridge_far" }); }
        if (Began < 0) return; float t = Began == 0 ? 99 : (world.Tick - 1 - Began + sight.Blend) / 60; foreach (var (slab, _, when) in _born) { float up = Up(when, t); if (up <= 0) continue; var m = Matrix4x4.CreateScale(slab.Size) * Matrix4x4.CreateFromQuaternion(slab.Turn) * Matrix4x4.CreateRotationZ((1 - up) * .5f) * Matrix4x4.CreateTranslation(slab.At - new Vector3(0, (1 - up) * 4.4f, 0)); scene.Batches.Add(new(_near[slab.Kind], [new(m, Piece)]) { Id = "ridge_born" }); }
    }
}
