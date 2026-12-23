using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The chapel's pews are burnt and brittle. A heavy blow, a body that is thrown against one or a roll goes right through, and its parts fly and lie where they
/// fall. The rules run this and the picture only reads it.
/// </summary>
internal sealed class Wreck
{
    /// <summary>A part of a pew that has come loose.</summary>
    public sealed class Board
    {
        public required string Name; public required Matrix4x4 Shape; public required Vector4 Tint; public required int Body; public Vector3 Was, At; public Quaternion Turned, Turn; public float Last; public int Slow; public bool Fixed, Landed;
        public Matrix4x4 Place(float blend) => Shape * Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(Turned, Turn, blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(Was, At, blend));
    }

    private readonly (int From, int To)[] _solids = new (int, int)[ChapelStones.Pews.Length]; private readonly int[] _props = new int[ChapelStones.Pews.Length];
    private Level _level = null!; private RigidWorld? _physics; private int _time; private uint _dice;
    public bool[] Gone { get; } = new bool[ChapelStones.Pews.Length];
    public List<Board> Boards { get; } = [];

    private float Dice() { _dice = _dice * 1664525 + 1013904223; return (_dice >> 8) / 16777216f; }
    private Vector3 Dice3() => new(Dice() * 2 - 1, Dice() * 2 - 1, Dice() * 2 - 1);
    private static (float Half, float Wide, float Tall) Size(int pew) { var (_, _, burnt, over) = ChapelStones.Pews[pew]; return (burnt ? 1.0f : 1.3f, .36f, over ? .6f : .95f); }

    /// <summary>Set the pews up again. Called after every reset.</summary>
    public void Lay(Level level)
    {
        (_level, _physics, _time, _dice) = (level, null, 0, 41); Array.Clear(Gone); Boards.Clear();
        for (int i = 0; i < Gone.Length; i++) { var (at, turn, _, _) = ChapelStones.Pews[i]; var (half, wide, tall) = Size(i); int from = level.Solids.Count; Crypt.Turned(level, at, turn, half, wide, tall); _solids[i] = (from, level.Solids.Count); }
    }

    /// <summary>A heavy blow lands. True if there was a pew to break.</summary>
    public bool Smash(World world, Vector3 at, Vector3 way)
    {
        if (at.Z > ChapelSouth || at.Z < ChapelNorth || At(at, .15f) is not (>= 0 and int pew)) return false; Break(world, pew, at, way, 1); return true;
    }
    /// <summary>The pew that stands at a point, or -1.</summary>
    private int At(Vector3 at, float near)
    {
        if (at.Y is < -.1f or > 1.3f) return -1;
        for (int i = 0; i < Gone.Length; i++)
        {
            if (Gone[i]) continue; var (middle, turn, _, _) = ChapelStones.Pews[i]; var (half, wide, tall) = Size(i); var p = Vector3.Transform(at - middle, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -turn));
            if (Vector3.Distance(p, Vector3.Clamp(p, new(-half, 0, -wide), new(half, tall, wide))) < near) return i;
        }
        return -1;
    }

    private void Break(World world, int pew, Vector3 at, Vector3 way, float force)
    {
        way.Y = 0; way = way.LengthSquared() > 1e-4f ? Vector3.Normalize(way) : Vector3.UnitZ; var physics = Physics(); Gone[pew] = true; for (int i = _solids[pew].From; i < _solids[pew].To; i++) _level.Solids[i] = Level.Nowhere; physics.SetEnabled(_props[pew], false);
        world.Say("timber", at, way * .6f + Vector3.UnitY, force); bool burnt = ChapelStones.Pews[pew].Burnt; var (_, _, place, tint) = ChapelStones.Benches[pew]; var turn = Quaternion.CreateFromRotationMatrix(place);
        for (int part = 0; part < 7; part++)
        {
            if (burnt && part == 1) continue; string name = $"pew{(burnt ? 1 : 0)}_{part}"; var piece = Fittings.Load("wreck")[name]; var middle = (piece.Low + piece.High) / 2; var from = Vector3.Transform(middle, place); var size = (piece.High - piece.Low) / 2;
            // What is close to the blow flies far, the rest only loses its hold.
            float near = Math.Clamp(1.35f - .8f * Vector3.Distance(from, at), .22f, 1) * force; var speed = way * (1.0f + 2.4f * Dice()) * near + new Vector3(0, .5f + 2.2f * Dice(), 0) * near + Dice3() * .8f * near;
            int body = physics.Add(RigidMotion.Dynamic, [RigidShape.Box(Vector3.Max(size * new Vector3(.94f, .92f, .88f), new(.02f)), density: .7f)], from, turn, .7f, .06f); physics.SetVelocity(body, speed, (Vector3.Cross(Vector3.UnitY, way) * (1 + 2 * Dice()) + Dice3() * 3) * near);
            Boards.Add(new() { Name = name, Shape = Matrix4x4.CreateTranslation(-middle), Tint = tint, Body = body, Was = from, At = from, Turned = turn, Turn = turn });
        }
    }

    private RigidWorld Physics()
    {
        if (_physics != null) return _physics; var w = _physics = new RigidWorld { SleepVelocity = .16f, SleepSeconds = .25f, Substeps = 2, LinearDamping = .15f, AngularDamping = 1.1f, RollingResistance = .12f };
        for (int i = 0; i < _level.Solids.Count; i++)
        {
            var box = _level.Solids[i]; if (Array.Exists(_solids, s => i >= s.From && i < s.To) || box.Center.Y < -500) continue; Vector3 low = Vector3.Max(box.Center - box.HalfSize, new(-ChapelHalf - 1, -2, ChapelNorth - 1)), high = Vector3.Min(box.Center + box.HalfSize, new(ChapelHalf + 1, 6, ChapelSouth + 1)); if (low.X >= high.X || low.Y >= high.Y || low.Z >= high.Z) continue;
            w.Add(RigidMotion.Static, [RigidShape.Box((high - low) / 2)], (low + high) / 2, friction: .8f);
        }
        for (int i = 0; i < _props.Length; i++) { var (at, turn, _, _) = ChapelStones.Pews[i]; var (half, wide, tall) = Size(i); _props[i] = w.Add(RigidMotion.Static, [RigidShape.Box(new(half, tall / 2, wide))], at + new Vector3(0, tall / 2, 0), Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn), friction: .8f); if (Gone[i]) w.SetEnabled(_props[i], false); }
        return w;
    }

    public void Tick(World world)
    {
        _time++;
        foreach (var f in world.Fighters)
        {
            if (f.Feet.Z > ChapelSouth || f.Feet.Z < ChapelNorth || Abs(f.Feet.Y) > 1) continue;
            // A roll breaks what lies ahead of it, not what it leaves behind.
            var rolls = f.Rolls; if (rolls != default) { var ahead = f.Feet + new Vector3(0, .45f, 0) + rolls * .25f; if (At(ahead, .32f) is >= 0 and int hit) Break(world, hit, ahead, rolls, .7f); continue; }
            if (!(f.Doing is Doing.Down or Doing.Dead && f.Since < 60)) continue; var body = f.Joint(Rig.Chest).Position; if (At(body, .45f) is >= 0 and int pew) Break(world, pew, body, body - f.Feet, .8f);
        }
        if (_physics == null || Boards.TrueForAll(b => b.Fixed)) return; _physics.Step(); int loud = 0;
        foreach (var board in Boards)
        {
            (board.Was, board.Turned) = (board.At, board.Turn); if (board.Fixed) continue; var body = _physics[board.Body]; (board.At, board.Turn) = (body.Position, body.Orientation); float speed = body.Velocity.Length();
            if (!board.Landed && board.Last - speed > 1.2f) { board.Landed = true; if (loud++ == 0) world.Say("timber", board.At, Vector3.UnitY, .3f); }
            board.Slow = body.Sleeping || speed < .4f && board.Landed ? board.Slow + 1 : 0; if (board.Slow > 40) { _physics.SetMotion(board.Body, RigidMotion.Static); board.Fixed = true; } board.Last = speed;
        }
    }

    /// <summary>The loose boards, drawn at the detail that their distance asks for.</summary>
    public void Draw(Scene scene, Dictionary<string, Carving> kit, in Sight sight)
    {
        float blend = sight.Blend; var eye = sight.Eye;
        foreach (var group in Boards.GroupBy(b => b.Name)) { var levels = kit[group.Key].Levels; float far = group.Min(b => Vector3.Distance(b.At, eye)); scene.Batches.Add(new(levels[far < 6 ? 0 : 1], [.. group.Select(b => new Instance(b.Place(blend), b.Tint))])); }
    }
}
