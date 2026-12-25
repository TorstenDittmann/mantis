using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>On foot on the old bridge in the crack. Its tongue is thin, so whoever knows the way crawls there.</summary>
internal sealed class Careful : Walk
{
    public override PlayerCommand Guide(World world)
    {
        var command = base.Guide(world); var hero = world.Hero; bool thin = hero.Feet.X > Chasm.Tongue - .9f && (hero.Feet.X > Chasm.Tongue || world.Goal?.At is { X: > Chasm.Tongue }); bool out_ = world.Goal?.At is { X: > Chasm.Tongue }, on = hero.Feet.X > Chasm.Tongue - .2f; var gate = Chasm.OnShelf(Chasm.Tongue - .5f, 0); if (out_ != on && MathF.Abs(hero.Feet.Z - gate.Z) > .4f) { var way = Toward(world, gate + new Vector3(0, .9f, 0)); command = way with { MoveY = Math.Abs(way.LookX) > .08 ? 0 : 1, Pressed = way.Pressed | command.Pressed & PlayerButtons.Crouch }; }
        var press = command.Pressed & ~PlayerButtons.Crouch; if (thin != hero.Crouched && world.Tick % 20 == 0) press |= PlayerButtons.Crouch; return command with { Pressed = press, Held = thin ? command.Held & ~PlayerButtons.Sprint : command.Held };
    }
}

/// <summary>The men above pull the player up on the rope. He keeps off the wall with his boots, and sees what he leaves behind.</summary>
internal sealed class Drawn(Vector3 foot, Vector3 top, Vector3 over) : Role
{
    private float _up, _speed, _turn, _was; private int _tick;
    public float Share => _up / MathF.Max(.1f, top.Y - foot.Y);
    public override void Begin(World world) { world.Say("grip", world.Hero.Eye, default, 1, "hero", "rope"); world.Hero.Crouched = false; }
    public override void Tick(World world, in PlayerCommand command)
    {
        var hero = world.Hero; Turn(world, command); _tick++; _was = _up; float beat = _tick % 78 / 78f, want = beat < .55f ? 2.3f : .1f; _speed += (want - _speed) * .10f; _up += _speed * World.Dt; if (_tick % 78 == 1) { world.Say("haul", hero.Eye, Vector3.UnitY, .8f, "hero"); world.Say("rope", hero.Eye, Vector3.UnitY, .8f, "hero", "creak"); }
        if (_tick % 78 == 50) world.Say("step", hero.Feet, new(0, 0, -1), .6f, "hero", "wall"); _turn = .10f * SeededNoise_(_tick * .011f); float deep = top.Y - foot.Y; if (_up >= deep) { hero.Feet = over; world.Say("mantle", hero.Eye, default, 1, "hero"); world.Be(new Walk()); return; }
        var at = foot + new Vector3(_turn, _up, 0); hero.Feet = at; hero.Eye = at + new Vector3(0, 1.45f, -.12f); hero.Roll = _turn * .4f; hero.Speed = 0; hero.Limbs.GripWorld(world, true, Hand(.30f), Vector3.UnitY, new(-.8f, 0, -.6f), "stick", 3); hero.Limbs.GripWorld(world, false, Hand(.02f), Vector3.UnitY, new(.8f, 0, -.6f), "stick", 3);
        Vector3 Hand(float y) => new(top.X + _turn * .8f, at.Y + 1.42f + y, at.Z + .30f);
    }
    private static float SeededNoise_(float t) => Mantis.Core.SeededNoise.Gradient(t, 881);
    public override void End(World world) => world.Hero.Roll = 0;
    public override void Draw(Scene scene, World world, in Sight sight) { world.Hero.Limbs.Draw(scene, world, sight); float y = foot.Y + float.Lerp(_was, _up, sight.Blend); var hand = new Vector3(top.X + _turn * .8f, y + 1.42f, foot.Z + .30f); Cord.Draw(scene, [top + new Vector3(0, .05f, .5f), top + new Vector3(0, .02f, -.05f), hand, hand - new Vector3(.02f, .9f, .05f)], .0085f, -_up); }
    public override PlayerCommand Guide(World world) => Walk.Look(world, 0, -.3);
}
