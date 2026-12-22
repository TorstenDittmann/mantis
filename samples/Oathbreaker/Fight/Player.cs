using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Turns buttons into the will of the knight: which way to walk against the camera, whom to face, and whether a press of the
/// attack button means a light blow or a heavy one.
/// </summary>
internal sealed class Player
{
    /// <summary>Held for this many ticks, the light button becomes a heavy blow. The first ticks of both look the same.</summary>
    public const int HoldFor = 9;

    /// <summary>
    /// Mouse left strikes and held strikes hard, E strikes hard at once, mouse right guards, space dodges or climbs, shift
    /// sprints, Q locks on, R drinks and F acts. On a pad light is the right shoulder, heavy the right trigger, guard the
    /// left shoulder and lock on a click of the right stick.
    /// </summary>
    public static readonly CommandBindings Bindings = CommandBindings.Default
        .Remap("PadRightTrigger", "PadRightShoulder", swap: true).Remap("PadLeftTrigger", "PadLeftShoulder", swap: true).Remap("PadLeftTrigger", "PadRightStick", swap: true);

    private int _held; private bool _leant, _sprintHeld; private int _flick; private int _unseen;

    /// <summary>The foe the player is locked on, or null.</summary>
    public Fighter? Lock { get; private set; }
    public void Reset() => (_held, _leant, Lock, _flick, _unseen) = (0, false, null, 0, 0);

    /// <param name="yaw">The heading of the camera's view.</param>
    public Intent Read(World world, in PlayerCommand input, float yaw)
    {
        var hero = world.Hero; var view = Turn.Heading(yaw); var right = new Vector3(-view.Z, 0, view.X);
        var flat = view * (float)input.MoveY + right * (float)input.MoveX; var move = new Vector2(flat.X, flat.Z); if (move.LengthSquared() > 1) move = Vector2.Normalize(move);
        LockOn(world, hero, input, view, right);

        var (pressed, held) = (input.Pressed, input.Held); bool Down(PlayerButtons b) => (pressed & b) != 0; bool Held(PlayerButtons b) => (held & b) != 0;
        bool heavy = input.Lean > .5, strikes = Held(PlayerButtons.Fire); var act = Act.None; _held = strikes || heavy ? _held + 1 : 0;
        if (Down(PlayerButtons.Fire)) act = Act.Light; else if (strikes && _held == HoldFor || heavy && _held == 1) act = Act.Heavy;
        if (Down(PlayerButtons.Jump)) act = Act.Dodge; else if (Down(PlayerButtons.Reload)) act = Act.Heal; else if (Down(PlayerButtons.Vault)) act = Act.Bash;
        _sprintHeld = Held(PlayerButtons.Sprint); var pace = _sprintHeld && move != default ? Pace.Sprint : move.Length() < .55f ? Pace.Walk : Pace.Run;

        // Without a lock the blow still finds the foe that the stick, or else the camera, points at.
        if (Lock == null && (act is Act.Light or Act.Heavy or Act.Bash || Held(PlayerButtons.Aim) || hero.Target is not { Alive: true })) hero.Target = Nearest(world, hero, move != default ? new(move.X, 0, move.Y) : hero.Heading, 4.2f, .2f);
        else if (Lock != null) hero.Target = Lock;
        bool faces = Lock != null || hero.Target is { Alive: true } near && Vector3.Distance(near.Feet, hero.Feet) < 4.5f && (hero.Doing == Doing.Moving && hero.Motion is { Cuts.Length: > 0 } || Held(PlayerButtons.Aim));
        return new(pace == Pace.Walk && move != default ? move / Max(.55f, move.Length()) * Min(1, move.Length() / .55f) : move, pace, faces ? hero.Target?.Middle : null, act, Held(PlayerButtons.Aim), strikes || heavy, Held(PlayerButtons.Jump));
    }

    private void LockOn(World world, Fighter hero, in PlayerCommand input, Vector3 view, Vector3 right)
    {
        bool lean = input.Lean < -.5, pressed = lean && !_leant; _leant = lean; if (_flick > 0) _flick--;
        if (pressed) { Lock = Lock == null ? Nearest(world, hero, view, 16, .35f) : null; return; }
        if (Lock == null) return;
        // Let go of the dead, the far and those long behind a wall. The next one near takes the place of a dead one.
        if (!Lock.Alive) { Lock = Nearest(world, hero, view, 8, -.2f); return; }
        _unseen = Sees(world, hero, Lock) ? 0 : _unseen + 1; if (_unseen > 150 || Vector3.Distance(Lock.Feet, hero.Feet) > 22) { Lock = null; return; }
        // A flick of the camera goes to the next foe on that side.
        if (Math.Abs(input.LookX) < .055 || _flick > 0) return;
        float side = Sign((float)input.LookX), best = float.PositiveInfinity; Fighter? next = null; var to = Vector3.Normalize(Lock.Feet - hero.Feet);
        foreach (var foe in world.Foes)
        {
            if (foe == Lock || !foe.Alive || Vector3.Distance(foe.Feet, hero.Feet) > 16) continue;
            var way = Vector3.Normalize(foe.Feet - hero.Feet); float off = Atan2(Vector3.Dot(way, right), Vector3.Dot(way, view)) - Atan2(Vector3.Dot(to, right), Vector3.Dot(to, view)); if (off * side <= .02f || Abs(off) > 1.9f || !Sees(world, hero, foe)) continue;
            if (Abs(off) < best) (best, next) = (Abs(off), foe);
        }
        if (next != null) { Lock = next; _flick = 18; }
    }

    private static Fighter? Nearest(World world, Fighter hero, Vector3 way, float far, float front)
    {
        Fighter? best = null; float least = float.PositiveInfinity; way = Vector3.Normalize(way with { Y = 0 } + new Vector3(1e-5f, 0, 0));
        foreach (var foe in world.Foes)
        {
            if (!foe.Alive || foe.Untouchable) continue; var to = foe.Feet - hero.Feet; float distance = to.Length(); if (distance > far || Abs(to.Y) > 4) continue;
            float ahead = Vector3.Dot(Vector3.Normalize(to with { Y = 0 } + new Vector3(1e-5f, 0, 0)), way); if (ahead < front || !Sees(world, hero, foe)) continue;
            float cost = distance * (1.9f - ahead); if (cost < least) (least, best) = (cost, foe);
        }
        return best;
    }

    public static bool Sees(World world, Fighter from, Fighter to)
    {
        var eye = from.Feet + Vector3.UnitY * 1.6f * from.Kind.Scale; return !Clash.Wall(world.Level, eye, eye, to.Middle, out _, out _, out _);
    }
}

/// <summary>Draws the bodies of everyone who fights.</summary>
internal sealed class Bodies
{
    private readonly Dictionary<Fighter, (SkinPose Whole, SkinPose? Far)> _poses = [];
    /// <summary>Models by the name of the kind. A kind without one shows the jointed figure.</summary>
    public static readonly Dictionary<string, Func<SkinnedModel>> Models = new() { ["knight"] = () => Suit.Of("knight").Model };
    /// <summary>Cloaks by the name of the kind.</summary>
    public static readonly Dictionary<string, Drape> Cuts = new() { ["knight"] = Drape.Knight };
    private readonly Dictionary<Fighter, Cloak> _cloaks = [];

    /// <summary>Everybody's cloak hangs still again.</summary>
    public void Reset() => _cloaks.Clear();

    /// <summary>Let the cloaks swing after everybody moved.</summary>
    public void Tick(World world, Mantis.Core.WindField wind)
    {
        foreach (var fighter in world.Fighters)
        {
            if (!Cuts.TryGetValue(fighter.Kind.Name, out var cut)) continue;
            if (!_cloaks.TryGetValue(fighter, out var cloak)) _cloaks[fighter] = cloak = new(cut);
            cloak.Tick(fighter, wind);
        }
    }

    private const float Near = 8;

    /// <summary>Everybody, seen from a point. The full model is only for those close to it, and its shadow never needs it.</summary>
    public void Draw(Mantis.Rendering.Scene scene, World world, float blend, Vector3? eye = null)
    {
        if (_poses.Count > 0 && !_poses.ContainsKey(world.Hero)) _poses.Clear();
        foreach (var fighter in world.Fighters)
        {
            if (!_poses.TryGetValue(fighter, out var pose))
            {
                var model = Models.TryGetValue(fighter.Kind.Name, out var made) ? made() : Dummy.Model(!fighter.Kind.Paired);
                _poses[fighter] = pose = (model.CreatePose(SkinningMode.Gpu), Suit.Lesser.TryGetValue(model, out var less) ? less.CreatePose(SkinningMode.Gpu) : null);
            }
            var place = fighter.PlacementAt(blend); bool near = pose.Far == null || eye is not { } from || Vector3.DistanceSquared(place.Translation, from) < Near * Near;
            if (near) { pose.Whole.Blend(fighter.BonesBefore, fighter.Bones, blend); pose.Whole.AddTo(scene, place, Vector4.One, pose.Far == null ? RenderPass.Both : RenderPass.Color); }
            if (pose.Far is { } far) { far.Blend(fighter.BonesBefore, fighter.Bones, blend); far.AddTo(scene, place, Vector4.One, near ? RenderPass.Shadow : RenderPass.Both); }
            if (_cloaks.TryGetValue(fighter, out var cloak)) cloak.Draw(scene, blend);
        }
    }
}
