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
    /// <summary>
    /// Held for this many ticks, the light button asks for a heavy blow. That is longer than a click, however hard someone
    /// hammers the button, and still before the blade of a light blow comes forward.
    /// </summary>
    public const int HoldFor = 11;

    /// <summary>
    /// Mouse left strikes and held strikes hard, E strikes hard at once, mouse right guards, space dodges or climbs, shift
    /// sprints, C or control walks softly, Q locks on, R drinks and F acts. On a pad light is the right shoulder, heavy the right trigger, guard the
    /// left shoulder and lock on a click of the right stick.
    /// </summary>
    public static readonly CommandBindings Bindings = CommandBindings.Default
        .Remap("PadRightTrigger", "PadRightShoulder", swap: true).Remap("PadLeftTrigger", "PadLeftShoulder", swap: true).Remap("PadLeftTrigger", "PadRightStick", swap: true);

    private int _held; private bool _leant, _sprintHeld; private int _flick; private int _unseen;

    /// <summary>The foe the player is locked on, or null.</summary>
    public Fighter? Lock { get; private set; }
    /// <summary>Whom the camera follows: the one locked on, and for a moment longer the one who just fell.</summary>
    public Fighter? Watched => Lock ?? (_mourns > 0 ? _fallen : null);
    private Fighter? _fallen; private int _mourns;
    public void Reset() => (_held, _leant, Lock, _flick, _unseen, _mourns) = (0, false, null, 0, 0, 0);

    /// <param name="yaw">The heading of the camera's view.</param>
    public Intent Read(World world, in PlayerCommand input, float yaw)
    {
        var hero = world.Hero; var view = Turn.Heading(yaw); var right = new Vector3(-view.Z, 0, view.X);
        var flat = view * (float)input.MoveY + right * (float)input.MoveX; var move = new Vector2(flat.X, flat.Z); if (move.LengthSquared() > 1) move = Vector2.Normalize(move);
        LockOn(world, hero, input, view, right);

        var (pressed, held) = (input.Pressed, input.Held); bool Down(PlayerButtons b) => (pressed & b) != 0; bool Held(PlayerButtons b) => (held & b) != 0;
        bool heavy = input.Lean > .5, strikes = Held(PlayerButtons.Fire); var act = Act.None; _held = strikes || heavy ? _held + 1 : 0;
        // A press belongs to one blow. The one that began this blow can still make it a heavy one, and any other waits its turn.
        // Who keeps the button down after a light blow gets the heavy one next.
        bool swings = hero.Doing == Doing.Moving, mine = swings && _held >= hero.Since + 2, grows = false;
        if (Down(PlayerButtons.Fire)) act = Act.Light; else if (heavy && _held == 1) act = Act.Heavy;
        else if (strikes && _held == HoldFor) { grows = mine; if (!mine) act = Act.Heavy; }
        else if (strikes && _held > HoldFor && mine && hero.Motion is { Cuts.Length: > 0, Charge.Most: 0 } done && hero.At >= done.Next) act = Act.Heavy;
        if (Down(PlayerButtons.Jump)) act = Act.Dodge; else if (Down(PlayerButtons.Reload)) act = Act.Heal; else if (Down(PlayerButtons.Vault)) act = Act.Bash;
        _sprintHeld = Held(PlayerButtons.Sprint); var pace = _sprintHeld && move != default ? Pace.Sprint : move.Length() < .55f || Held(PlayerButtons.Crouch) ? Pace.Walk : Pace.Run;

        // Without a lock the blow still finds the foe that the stick, or else the camera, points at.
        if (Lock == null && (act is Act.Light or Act.Heavy or Act.Bash || Held(PlayerButtons.Aim) || hero.Target is not { Alive: true })) hero.Target = Aimed(world, hero, move != default ? new(move.X, 0, move.Y) : hero.Heading);
        else if (Lock != null) hero.Target = Lock;
        bool faces = Lock != null || hero.Target is { Alive: true } near && Vector3.Distance(near.Feet, hero.Feet) < 4.5f && (hero.Doing == Doing.Moving && hero.Motion is { Cuts.Length: > 0 } || Held(PlayerButtons.Aim));
        if (Held(PlayerButtons.Crouch) && pace == Pace.Walk) move *= .40f;
        return new(pace == Pace.Walk && move != default ? move / Max(.55f, move.Length()) * Min(1, move.Length() / .55f) : move, pace, faces ? hero.Target?.Middle : null, act, Held(PlayerButtons.Aim), (strikes || heavy) && (mine || !swings), Held(PlayerButtons.Jump), grows);
    }

    private void LockOn(World world, Fighter hero, in PlayerCommand input, Vector3 view, Vector3 right)
    {
        bool lean = input.Lean < -.5, pressed = lean && !_leant; _leant = lean; if (_flick > 0) _flick--; if (_mourns > 0) _mourns--;
        if (pressed) { Lock = Lock == null ? Nearest(world, hero, view, 16, .35f) : null; return; }
        if (Lock == null) return;
        // Let go of the dead, the far and those long behind a wall. The next one near takes the place of a dead one.
        if (!Lock.Alive) { (_fallen, _mourns) = (Lock, 70); Lock = Nearest(world, hero, view, 8, -.2f); return; }
        _unseen = Sees(world, hero, Lock) ? 0 : _unseen + 1; if (_unseen > (Abs(Lock.Feet.Y - hero.Feet.Y) > 3 ? 20 : 150) || Vector3.Distance(Lock.Feet, hero.Feet) > 22) { Lock = null; return; }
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

    /// <summary>The foe that a blow in this direction is meant for.</summary>
    public static Fighter? Aimed(World world, Fighter hero, Vector3 way) => Nearest(world, hero, way, 4.2f, .2f);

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
    private readonly Dictionary<Fighter, (SkinPose Whole, SkinPose Mid, SkinPose Far)[]> _poses = [];
    /// <summary>Models by the name of the kind. A kind without one shows the jointed figure.</summary>
    public static readonly Dictionary<string, Func<SkinnedModel>> Models = new() { ["knight"] = () => Suit.Of("knight").Model, ["strigoi"] = () => Wardrobe.Shared.Body("strigoi", Frame.Strigoi), ["ilie"] = () => Relics.Suit("ilie"), ["matei"] = () => Relics.Suit("matei"), ["toma"] = () => Relics.Suit("toma"), ["radu"] = () => Suit.Of("radu", Suit.Tarnish.Raven).Model,
        ["thrall-hook"] = () => Wardrobe.Shared.Body("thrall-hook", Frame.Plain), ["thrall-fork"] = () => Wardrobe.Shared.Body("thrall-fork", Frame.Plain), ["thrall-torch"] = () => Wardrobe.Shared.Body("thrall-torch", Frame.Plain) };
    /// <summary>
    /// What every surface of a body is made with. A body that burns has holes, and only the pass after the world can cut them. There it still has
    /// to hide what lies behind it.
    /// </summary>
    public static readonly MaterialState Solid = new() { DepthWrite = true };
    /// <summary>
    /// Threads and wool are cut out of cards by their surface. The depth that is drawn first knows nothing of that, so they go into the pass after
    /// the world, ahead of everything else there.
    /// </summary>
    public static readonly MaterialState Loose = new() { DepthWrite = true, Order = -9 };
    /// <summary>Adds a posed body to the picture, with its loose threads in their own pass.</summary>
    public static void Add(Scene scene, SkinPose pose, Matrix4x4 place, Vector4 color, RenderPass passes = RenderPass.Both)
    {
        int from = scene.Batches.Count; pose.AddTo(scene, place, color, passes); if (passes == RenderPass.Shadow) return;
        for (int i = from; i < scene.Batches.Count; i++) if (scene.Batches[i].Mesh.Shading?.State.Order == Loose.Order) scene.Batches[i] = scene.Batches[i] with { Passes = RenderPass.Transparent };
    }
    /// <summary>The pass in which a body or its cloak shows itself.</summary>
    public static RenderPass Shown(float ash) => ash > .3f ? RenderPass.Transparent : RenderPass.Color;
    /// <summary>The kinds whose model holds no weapon yet. They get a plain sword and shield.</summary>
    public static readonly HashSet<string> Unarmed = [];
    /// <summary>Cloaks by the name of the kind.</summary>
    public static readonly Dictionary<string, Drape> Cuts = new() { ["knight"] = Drape.Knight, ["radu"] = Drape.Lord, ["matei"] = Relics.Shroud, ["toma"] = Relics.Vestment };
    private readonly Dictionary<Fighter, Cloak> _cloaks = [];

    /// <summary>Everybody's cloak hangs still again.</summary>
    public void Reset() => _cloaks.Clear();

    /// <summary>Let the cloaks swing after everybody moved.</summary>
    public void Tick(World world, Mantis.Core.WindField wind)
    {
        _swinging.Clear();
        foreach (var fighter in world.Fighters)
        {
            if (!Cuts.TryGetValue(fighter.Kind.Name, out var cut)) continue; float far = Vector3.Distance(fighter.Feet, world.Hero.Feet);
            // Nobody sees the cloak of somebody in another part of the castle. It hangs anew when the knight comes near.
            if (far > Seen) { _cloaks.Remove(fighter); continue; }
            if (!_cloaks.TryGetValue(fighter, out var cloak)) _cloaks[fighter] = cloak = new(cut);
            if (far > Swings) cloak.Tick(fighter, wind, false); else _swinging.Add((cloak, fighter));
        }
        // Every cloak minds only its own, so they can swing at the same time.
        if (_swinging.Count == 1) _swinging[0].Item1.Tick(_swinging[0].Item2, wind); else Parallel.ForEach(_swinging, c => c.Item1.Tick(c.Item2, wind));
    }
    private readonly List<(Cloak, Fighter)> _swinging = []; private const float Swings = 24;

    /// <summary>Everything that is drawn for a kind, posed by the same bones.</summary>
    public static SkinPose[] Of(Kind kind, SkinningMode mode, bool fine = true) => [.. Parts(kind).Select(m => (!fine && Suit.Lesser.TryGetValue(m, out var less) ? less.Mid : m).CreatePose(mode))];

    private static SkinnedModel[] Parts(Kind kind)
    {
        if (!Models.TryGetValue(kind.Name, out var model)) return [Dummy.Model(!kind.Paired)];
        return Unarmed.Contains(kind.Name) ? [model(), Dummy.Arms(!kind.Paired)] : [model()];
    }

    /// <summary>Metres up to which the full model and the middle one are drawn, up to which bodies cast shadows, and up to which anybody is drawn.</summary>
    private const float Near = 6, Middle = 14, Shaded = 38, Seen = 75;

    /// <summary>Everybody, seen from a point. The full model is only for those close to it, and shadows never need it.</summary>
    public void Draw(Scene scene, World world, float blend, Vector3? eye = null, bool playing = false)
    {
        if (_poses.Count > 0 && !_poses.ContainsKey(world.Hero)) _poses.Clear();
        foreach (var fighter in world.Fighters)
        {
            var place = fighter.PlacementAt(blend); float far = eye is { } from ? Vector3.Distance(place.Translation, from) : 0; if (far > Seen || fighter.Ash >= 1) continue;
            if (!_poses.TryGetValue(fighter, out var poses))
                _poses[fighter] = poses = [.. Parts(fighter.Kind).Select(m =>
                {
                    var whole = m.CreatePose(SkinningMode.Gpu); if (!Suit.Lesser.TryGetValue(m, out var less)) return (whole, whole, whole);
                    var mid = less.Mid.CreatePose(SkinningMode.Gpu); return (whole, mid, less.Mid == less.Far ? mid : less.Far.CreatePose(SkinningMode.Gpu));
                })];
            // The lord casts no shadow of his own, see Shade.
            bool shades = far < Shaded && !Shade.Leads(fighter);
            // Under an arch the camera can end up inside the helmet or mantle.
            // Keep the shadow in the room, without showing the inside of the suit.
            bool inside = playing && fighter == world.Hero && eye is { } camera
                && (NearJoint(Rig.Head, camera, .29f) || NearJoint(Rig.Chest, camera, .40f));
            bool NearJoint(int joint, Vector3 point, float radius)
            {
                var at = Vector3.Lerp(fighter.JointBefore(joint).Position, fighter.Joint(joint).Position, blend);
                return Vector3.DistanceSquared(point, at) < radius * radius;
            }
            foreach (var (whole, mid, last) in poses)
            {
                void Show(SkinPose pose, RenderPass passes) { pose.Blend(fighter.BonesBefore, fighter.Bones, blend); Add(scene, pose, place, new(1, 1, 1, 1 - fighter.Ash), passes); }
                if (inside) { if (shades) Show(last, RenderPass.Shadow); continue; }
                var chosen = far < Near ? whole : far < Middle ? mid : last;
                var seen = Shown(fighter.Ash);
                if (chosen == last && shades && seen == RenderPass.Color) Show(last, RenderPass.Both); else { Show(chosen, seen); if (shades && seen == RenderPass.Color) Show(last, RenderPass.Shadow); }
            }
            if (inside) continue;
            if (_cloaks.TryGetValue(fighter, out var cloak)) cloak.Draw(scene, blend, far < Near, fighter.Ash);
            Flask.Draw(scene, fighter, blend);
        }
    }
}
