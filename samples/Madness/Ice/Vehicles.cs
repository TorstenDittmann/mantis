using System.Numerics;
using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>Row a small boat between ice floes. A stand-in that glides where the player looks. Ice makes it a boat in water.</summary>
internal sealed class Row(Vector3 shore) : Role
{
    private float _speed;
    public override void Tick(World world, in PlayerCommand command)
    {
        Turn(world, command); var hero = world.Hero; _speed += ((float)command.MoveY * 2.6f - _speed) * .01f; var ahead = hero.Forward; hero.Feet += new Vector3(ahead.X, 0, ahead.Z) * (_speed * World.Dt); hero.Feet = hero.Feet with { Y = 0 }; hero.Eye = hero.Feet + new Vector3(0, 1.1f, 0);
        if (hero.Flat(shore) < 5) { hero.Feet = shore; world.Be(new Walk(), cut: true); }
    }
    public override IEnumerable<(string, string)> Prompts(World world) => [("move", "Row")];
    public override PlayerCommand Guide(World world) => Walk.Toward(world, shore with { Y = world.Hero.Eye.Y }) with { MoveY = 1 };
}

/// <summary>Drive a sledge with dogs. A stand-in that runs where the player looks. Ice makes it a sledge with weight, and Creatures the dogs.</summary>
internal sealed class Sledge(Vector3 end, float speed = 6) : Role
{
    private float _speed;
    public override void Tick(World world, in PlayerCommand command)
    {
        Turn(world, command); var hero = world.Hero; _speed += (Math.Max(0, (float)command.MoveY) * speed - _speed) * .02f; var ahead = hero.Forward; hero.Feet += new Vector3(ahead.X, 0, ahead.Z) * (_speed * World.Dt); hero.Feet = world.Level.Floor(hero.Feet, 3, 8); hero.Eye += (hero.Feet + new Vector3(0, 1.5f, 0) - hero.Eye) * .3f; hero.Speed = _speed;
        if (hero.Flat(end) < 5) world.Be(new Walk());
    }
    public override IEnumerable<(string, string)> Prompts(World world) => [("move", "Drive the dogs")];
    public override PlayerCommand Guide(World world) => Walk.Toward(world, end with { Y = world.Hero.Eye.Y }) with { MoveY = 1 };
}
