using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Running for one's life. Walking, with three things more: crouch at a run is a slide, a blow or a fall slows the legs for a moment, and fear gives breath.
/// </summary>
/// <param name="quiet">Only for whoever plays by itself: put out the light and creep.</param>
internal sealed class Flee(bool quiet = false) : Role
{
    private readonly Walk _legs = new(); private int _slide, _stumble, _wait; private float _dip;
    public const int Slide = 46;
    public bool Slides => _slide > 0;
    /// <summary>Ticks for which the legs do not do what they should.</summary>
    public void Stumble(World world, int ticks) { _stumble = Math.Max(_stumble, ticks); world.Say("stumble", world.Hero.Feet, Vector3.UnitY, ticks / 60f, "hero"); }

    public override void Begin(World world) { _legs.Begin(world); }
    public override void End(World world) => _legs.End(world);
    public override void Tick(World world, in PlayerCommand command)
    {
        var hero = world.Hero; var now = command; if (_wait > 0) _wait--;
        if ((command.Pressed & PlayerButtons.Crouch) != 0 && hero.Speed > 3 && _slide == 0 && _wait == 0 && hero.Grounded) { _slide = Slide; _wait = Slide + 18; world.Say("slide", hero.Feet, hero.Forward, 1, "hero"); }
        if (_slide > 0) { _slide--; now = now with { MoveY = 1, MoveX = command.MoveX * .4, Held = (command.Held | PlayerButtons.Sprint) & ~PlayerButtons.Jump, Pressed = command.Pressed & ~(PlayerButtons.Crouch | PlayerButtons.Jump) }; }
        else if (hero.Speed > 3) now = now with { Pressed = command.Pressed & ~PlayerButtons.Crouch };
        if (_stumble > 0) { _stumble--; now = now with { MoveX = now.MoveX * .5, MoveY = now.MoveY * .6, Held = now.Held & ~(PlayerButtons.Sprint | PlayerButtons.Jump), Pressed = now.Pressed & ~PlayerButtons.Jump }; }
        world.Needs.Breath = MathF.Max(world.Needs.Breath, .35f); _legs.Tick(world, now);
        float dip = _slide > 6 ? .80f : _stumble > 0 ? .22f : 0; _dip += (dip - _dip) * (_slide > 0 ? .28f : .16f); if (_dip > .002f) hero.Eye -= new Vector3(0, _dip, 0);
        hero.Roll += ((_slide > 0 ? .07f : _stumble > 0 ? -.10f * MathF.Min(1, _stumble / 20f) : 0) - hero.Roll) * .2f;
    }
    public override CameraPose Eyes(World world) => _legs.Eyes(world);
    public override void Draw(Scene scene, World world, in Sight sight) => _legs.Draw(scene, world, sight);
    public override IEnumerable<(string, string)> Prompts(World world) => _legs.Prompts(world);

    // Whoever plays by itself runs along the goal, jumps, slides, keeps to the side that is free, and helps a friend up.
    private Goal? _goal; private int _passed;
    public override PlayerCommand Guide(World world)
    {
        var hero = world.Hero; if (world.Goal is not { At: { } end } goal) return default;
        if (world.Level.Handle("friend") is { } friend && friend.Open(world) && hero.Flat(friend.At) < 5) { var to = Walk.Toward(world, friend.At); return to with { MoveY = hero.Flat(friend.At) > 1.5f ? 1 : 0, Held = PlayerButtons.Interact | (hero.Flat(friend.At) > 3 ? PlayerButtons.Sprint : 0), Pressed = world.Tick % 20 == 0 ? PlayerButtons.Interact : 0 }; }
        if (goal.Handle != null && hero.Flat(end) < 3.2f) { var to = Walk.Toward(world, end); return to with { MoveY = hero.Flat(end) > 1.6f ? 1 : 0, Held = PlayerButtons.Interact, Pressed = world.Tick % 10 == 0 ? PlayerButtons.Interact : 0 }; }
        if (goal != _goal) (_goal, _passed) = (goal, 0); var way = goal.Way ?? []; while (_passed < way.Length && hero.Flat(way[_passed]) < 1.6f) _passed++; var at = _passed < way.Length ? way[_passed] : end; if (_passed >= way.Length && hero.Flat(end) < .4f) return default;
        if (quiet) { var calm = Walk.Toward(world, new(at.X, hero.Eye.Y, at.Z)); var it = world.Find<Shoggoth>("it"); bool low = it != null && Length(it.Feet - hero.Feet) < 8; return calm with { MoveY = 1, Pressed = (hero.Lit && world.Tick % 20 == 0 ? PlayerButtons.Use : 0) | (low != hero.Crouched && world.Tick % 20 == 10 ? PlayerButtons.Crouch : 0) }; }
        PlayerButtons press = 0; double aside = 0;
        foreach (var being in world.Beings) if (being is Reach { Age: >= 0, Foe: true } arm)
        {
            var across = arm.End - arm.Hole; var to = arm.Hole - hero.Feet; var ahead = Direction(hero.Yaw, 0); float far = Dot(to, ahead); if (far < -.3f || far > 7 || MathF.Abs(to.Y) > 4) continue; float speed = MathF.Max(1, hero.Speed), time = far / speed;
            if (arm.Kind == "low") { if (time is < .20f and > .02f && hero.Grounded) press |= PlayerButtons.Jump; } else if (arm.Kind == "high") { if (time < .34f) press |= PlayerButtons.Crouch; }
            else { var right = new Vector3(-ahead.Z, 0, ahead.X); float gap = Dot(arm.End - hero.Feet, right), side = Dot(across, right) > 0 ? 1 : -1; if (gap * side > -.75f) aside = side * .8; }
        }
        var look = Walk.Toward(world, new(at.X, hero.Eye.Y, at.Z)); return look with { MoveX = aside, MoveY = Math.Abs(look.LookX) > .085 ? .5 : 1, Held = PlayerButtons.Sprint, Pressed = press };
    }
}
