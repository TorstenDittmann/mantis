using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Shoulder against a block: lean in to keep it going, and heave again each time it is about to stop. One heave too early is wasted breath.</summary>
internal sealed class Push(Slab slab) : Role
{
    public Slab Slab { get; } = slab;
    /// <summary>Metres a second.</summary>
    public float Speed { get; private set; }
    /// <summary>From 0 to 1, how much the next heave would give.</summary>
    public float Ready { get; private set; } = 1;
    private Vector3 _from; private double _face; private int _age; private float _lean, _creep;

    public override void Begin(World world)
    {
        var hero = world.Hero; if (world.Level.Handle(Slab.Id) is { } handle) handle.Used = false; _from = hero.Eye; _face = Math.Atan2(Slab.Way.X, -Slab.Way.Z); (hero.Pace, hero.Speed) = (default, 0); world.Say("grip", hero.Eye, default, 1, "hero", "stone");
    }
    public override void Tick(World world, in PlayerCommand command)
    {
        Turn(world, command, -.9f, .9f, (float)_face, 1.1f); _age++; var hero = world.Hero; var needs = world.Needs; bool leans = command.MoveY > .2, heaves = (command.Pressed & (PlayerButtons.Interact | PlayerButtons.Fire)) != 0 && _age > 10; _lean += ((leans ? 1 : 0) - _lean) * .12f; Ready = MathF.Min(1, Ready + World.Dt * 1.5f);
        if (heaves) { float give = Ready * Ready * (needs.Breath > .1f ? 1 : .35f); Speed += 1.15f * give / Slab.Weight; needs.Breath = MathF.Max(0, needs.Breath - .07f); world.Say("heave", hero.Eye, Slab.Way, give, "hero", "stone"); hero.Feel.Push(new(0, -.03f * give, -.04f * give), new(-.05f * give, 0, 0)); Ready = 0; }
        float strong = .3f + .7f * MathF.Min(1, needs.Breath * 3), keeps = leans ? .32f * strong / Slab.Weight : 0; Speed = MathF.Max(keeps * _lean, Speed - (leans ? .5f : 2.2f) * World.Dt); if (leans) needs.Breath = MathF.Max(0, needs.Breath - World.Dt / 9 * 1.05f);
        float before = Slab.Share; Slab.Share = MathF.Min(1, Slab.Share + Speed * World.Dt / Slab.Far); world.Level.Rigid.SetPose(Slab.Body, Slab.At, world.Level.Rigid[Slab.Body].Orientation); _creep += (Slab.Share - before) * Slab.Far;
        var face = Slab.At - Scale(Slab.Way, Slab.Half.Z + .018f); face.Y = MathF.Min(Slab.At.Y + Slab.Half.Y - .16f, hero.Eye.Y - .16f); var across = new Vector3(-Slab.Way.Z, 0, Slab.Way.X); foreach (bool left in (bool[])[true, false]) { float m = left ? -1 : 1; hero.Limbs.Hold(world, left, face + across * (.19f * m), new Vector3(0, 1, 0) - across * (.22f * m), -Slab.Way, "flat"); }
        if (_creep > .22f) { _creep = 0; world.Say("grind", Slab.At, Slab.Way, MathF.Min(1, Speed), Slab.Id, "stone"); hero.Noise = MathF.Max(hero.Noise, 20); }
        var feet = Slab.At - Scale(Slab.Way, Slab.Half.Z + .62f); feet.Y = Slab.At.Y - Slab.Half.Y; feet = world.Level.Floor(feet); float t = MathF.Min(1, _age / 20f); t = t * t * (3 - 2 * t); var eye = feet + new Vector3(0, 1.42f - .12f * _lean, 0) + Scale(Slab.Way, .10f * _lean); hero.Eye = Lerp(_from, eye, t); hero.Feet = feet; hero.Speed = Speed; hero.Grounded = true;
        if (Slab.Share >= 1) { if (world.Level.Handle(Slab.Id) is { } handle) handle.Used = true; world.Say("thud", Slab.At, Slab.Way, 1, Slab.Id, "stone"); Leave(world); } else if (command.MoveY < -.4 && _age > 15) Leave(world);
    }
    public override void Draw(Mantis.Rendering.Scene scene, World world, in Sight sight) => world.Hero.Limbs.Draw(scene, world, sight);
    private void Leave(World world) { var hero = world.Hero; hero.Launch(world, hero.Feet + new Vector3(0, .02f, 0), default); world.Be(new Walk()); }
    public override IEnumerable<(string, string)> Prompts(World world) => [("move", "Lean in"), ("interact", "Heave")];
    public override PlayerCommand Guide(World world) => Walk.Look(world, _face, -.1) with { MoveY = 1, Pressed = Ready >= .98f && world.Needs.Breath > .25f ? PlayerButtons.Interact : 0 };
}
