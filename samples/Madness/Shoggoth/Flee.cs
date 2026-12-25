using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Running for one's life. Walking, with fear on top: it gives breath, a blow or a fall slows the legs for a moment, the ground shakes under every grip of what
/// comes behind, and the feet find their hold where they would slip on any other day.
/// </summary>
/// <param name="quiet">Only for whoever plays by itself: put out the light and creep.</param>
internal sealed class Flee(bool quiet = false) : Role
{
    public override bool Stands => true;
    private readonly Walk _legs = new() { Slips = .7f }; private int _stumble; private float _dip, _jolt; private readonly Dictionary<string, int> _met = [];
    /// <summary>Ticks for which the legs do not do what they should.</summary>
    public void Stumble(World world, int ticks) { _stumble = Math.Max(_stumble, ticks); world.Say("stumble", world.Hero.Feet, Vector3.UnitY, ticks / 60f, "hero"); }

    public override void Begin(World world) { _legs.Begin(world); }
    public override void End(World world) => _legs.End(world);
    public override void Tick(World world, in PlayerCommand command)
    {
        var hero = world.Hero; var now = command;
        if (_stumble > 0) { _stumble--; now = now with { MoveX = now.MoveX * .5, MoveY = now.MoveY * .6, Held = now.Held & ~(PlayerButtons.Sprint | PlayerButtons.Jump), Pressed = now.Pressed & ~PlayerButtons.Jump }; }
        _legs.Behind = world.Find<Shoggoth>("it") is { Foe: true } it ? it.Feet + new Vector3(0, 2.1f, 0) : null; world.Needs.Breath = MathF.Max(world.Needs.Breath, .35f); _legs.Tick(world, now);
        for (int i = 0; i < world.Cues.Count; i++) if (world.Cues[i] is { Name: "grip" } grip) _jolt = MathF.Max(_jolt, grip.Strength * grip.Strength);
        _dip += ((_stumble > 0 ? .22f : 0) - _dip) * .16f; _jolt *= .84f; float down = _dip + _jolt * .035f; if (down > .002f) hero.Eye -= new Vector3(0, down, 0); if (_stumble > 0) hero.Roll += (-.10f * MathF.Min(1, _stumble / 20f) - hero.Roll) * .2f;
    }
    public override CameraPose Eyes(World world) => _legs.Eyes(world);
    public override void Draw(Scene scene, World world, in Sight sight) => _legs.Draw(scene, world, sight);
    // The first two arms of a kind say how one gets past them. After that one knows.
    public override IEnumerable<(string, string)> Prompts(World world)
    {
        foreach (var prompt in _legs.Prompts(world)) yield return prompt;
        foreach (var being in world.Beings) if (being is Reach { Age: >= 0, Foe: true, Kind: "low" or "high" } arm && Dot(arm.Hole - world.Hero.Feet, Direction(world.Hero.Yaw, 0)) is > 0 and < 9)
        {
            if (!_met.ContainsKey(arm.Id)) _met[arm.Id] = _met.Keys.Count(id => world.Find<Reach>(id)?.Kind == arm.Kind); if (_met[arm.Id] < 2) { yield return arm.Kind == "low" ? ("jump", "Jump over it") : ("crouch", "Slide under it"); yield break; }
        }
    }

    // Whoever plays by itself runs along the goal, jumps, slides, keeps to the side that is free, and helps a friend up.
    private Goal? _goal; private int _passed;
    private int _rose = -9999;
    public override PlayerCommand Guide(World world)
    {
        var hero = world.Hero; if (world.Goal is not { At: { } end } goal) return default;
        if (world.Level.Handle("friend") is { } friend && friend.Open(world) && hero.Flat(friend.At) < 5) { var to = Walk.Toward(world, friend.At); return to with { MoveY = hero.Flat(friend.At) > 1.5f ? 1 : 0, Held = PlayerButtons.Interact | (hero.Flat(friend.At) > 3 ? PlayerButtons.Sprint : 0), Pressed = world.Tick % 20 == 0 ? PlayerButtons.Interact : 0 }; }
        // While he gets up. Later it would turn round and round with him who only wants to walk behind.
        if (world.Find<Person>("danforth") is { Doing: "kneel" }) _rose = world.Tick;
        if (world.Find<Person>("danforth") is { } up && (up.Doing == "kneel" && hero.Flat(up.Feet) < 2.5f || !quiet && world.Tick - _rose < 90 && up.Doing == null && up.Speed < 2.5f && hero.Flat(up.Feet) < 1.4f && hero.Speed < 1.5f)) return Walk.Toward(world, up.Feet + new Vector3(0, 1.1f, 0));
        float reach = goal.Handle is { } id && world.Level.Handle(id) is { Reach: > 5 } wide ? wide.Reach - 1 : 1.6f; if (goal.Handle != null && hero.Flat(end) < reach + 1.6f) { var to = Walk.Toward(world, end); return to with { MoveY = hero.Flat(end) > reach ? 1 : 0, Held = PlayerButtons.Interact, Pressed = world.Tick % 10 == 0 ? PlayerButtons.Interact : 0 }; }
        if (goal != _goal) (_goal, _passed) = (goal, 0); var way = goal.Way ?? []; while (_passed < way.Length && (hero.Flat(way[_passed]) < 1.6f || _passed + 1 < way.Length && hero.Flat(way[_passed + 1]) < Length((way[_passed + 1] - way[_passed]) with { Y = 0 }) - .5f)) _passed++; var at = _passed < way.Length ? way[_passed] : end; if (_passed >= way.Length && hero.Flat(end) < .4f) return default;
        if (quiet) { var calm = Walk.Toward(world, new(at.X, hero.Eye.Y, at.Z)); var it = world.Find<Shoggoth>("it"); bool low = it != null && Length(it.Feet - hero.Feet) < 8; return calm with { MoveY = 1, Pressed = (hero.Lit && world.Tick % 20 == 0 ? PlayerButtons.Use : 0) | (low != hero.Crouched && world.Tick % 20 == 10 ? PlayerButtons.Crouch : 0) }; }
        PlayerButtons press = 0; double aside = 0;
        foreach (var being in world.Beings) if (being is Reach { Age: >= 0, Foe: true } arm)
        {
            var across = arm.End - arm.Hole; var to = arm.Hole - hero.Feet; var ahead = Direction(hero.Yaw, 0); float far = Dot(to, ahead); if (far < -.3f || far > 7 || MathF.Abs(to.Y) > 4) continue; float speed = MathF.Max(1, hero.Speed), time = far / speed;
            if (arm.Kind == "low") { if (time is < .34f and > .02f && hero.Grounded) press |= PlayerButtons.Jump; } else if (arm.Kind == "high") { if (time < .34f) press |= PlayerButtons.Crouch; }
            else if (arm.Kind == "gap") { var right = new Vector3(-ahead.Z, 0, ahead.X); aside = Math.Clamp(Dot(Lerp(arm.Hole, arm.End, arm.Slit) - hero.Feet, right) * 1.6, -.8, .8); }
            else { var right = new Vector3(-ahead.Z, 0, ahead.X); float gap = Dot(arm.End - hero.Feet, right), side = Dot(across, right) > 0 ? 1 : -1; if (gap * side > -.75f) aside = side * .8; }
        }
        var look = Walk.Toward(world, new(at.X, hero.Eye.Y, at.Z)); return look with { Lean = Studio.Glances(world.Tick) ? 1 : 0, MoveX = aside, MoveY = Math.Abs(look.LookX) > .085 ? .5 : 1, Held = PlayerButtons.Sprint, Pressed = press };
    }
}
