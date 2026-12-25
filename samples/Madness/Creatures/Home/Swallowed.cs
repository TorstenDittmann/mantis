using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>The end of chapter 11. It has the player, it takes the head, and five eyes close one after the other.</summary>
internal sealed class Swallowed(Shoggoth it) : Elder
{
    private int _age; private Vector3 _eye, _from;
    public bool Over => _age > 60 * 7;
    public override void Begin(World world) { _eye = world.Hero.Eye; _from = it.Feet; it.Rest(); it.Act("hunt"); it.Eyes = .8f; world.Say("catch", it.Head, _eye - it.Head, 2, it.Id); }
    public override void Tick(World world, in PlayerCommand command)
    {
        var hero = world.Hero; _age++; var way = (_eye - _from) with { Y = 0 }; float far = MathF.Max(.1f, Length(way)); way = Scale(way, 1 / far); float close = _age < 70 ? MathF.Max(3.4f, far - _age * .05f) : MathF.Max(1.0f, 3.4f - (_age - 70) * .02f); it.Slide((_eye - Scale(way, close)) with { Y = _from.Y }); it.Glare = Math.Clamp((_age - 40) / 90f, 0, .9f);
        // It lifts what it has, to look at it.
        float up = Math.Clamp((_age - 20) / 120f, 0, 1); up = up * up * (3 - 2 * up); var to = Exact.Lerp(it.Feet, it.Head, .62f) - hero.Eye; double yaw = Math.Atan2(to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); hero.Yaw += Math.IEEERemainder(yaw - hero.Yaw, Math.Tau) * .1; hero.Pitch += (pitch - hero.Pitch) * .1; var (shake, _) = SinCos(_age * .8); hero.Eye = _eye + new Vector3(shake * .014f, .75f * up, 0); hero.Feet = hero.Eye - new Vector3(0, Tall, 0); hero.Roll = .20f * up; hero.Speed = 0; hero.Pace = default;
        if (_age == 150) world.Say("engulf", hero.Eye, default, 3, it.Id); Body.Shut = Math.Clamp((_age - 190) / 40f, 0, 5); Body.Tick(world, this);
    }
    public override CameraPose Eyes(World world) { var hero = world.Hero; return new(hero.Eye, hero.Eye + hero.Forward, 1.36f + .12f * Math.Clamp(_age / 200f, 0, 1), hero.Roll); }
    public override IEnumerable<(string, string)> Prompts(World world) => [];
    public override PlayerCommand Guide(World world) => default;
}
