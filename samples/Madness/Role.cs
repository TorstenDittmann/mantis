using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// What the player is doing right now. A role reads the buttons, moves the <see cref="Hero"/> and is the camera. Walking is one, and so are flying,
/// rowing, driving dogs, living in a memory, or a job for two hands. <see cref="World.Be"/> changes it.
/// </summary>
internal abstract class Role
{
    public virtual void Begin(World world) { }
    public abstract void Tick(World world, in PlayerCommand command);
    public virtual void End(World world) { }
    /// <summary>The camera after this tick. The game blends between the last two.</summary>
    public virtual CameraPose Eyes(World world) { var hero = world.Hero; return new(hero.Eye + new Vector3(0, hero.Feel.Bob, 0), hero.Eye + new Vector3(0, hero.Feel.Bob, 0) + hero.Forward, world.Settings.Field, hero.Roll + hero.Feel.Tilt); }
    /// <summary>The player stands or walks on his own feet in it, so he has legs and a shadow.</summary>
    public virtual bool Stands => false;
    /// <summary>Hands, tools, a cockpit: whatever belongs to the one who looks.</summary>
    public virtual void Draw(Scene scene, World world, in Sight sight) { }
    /// <summary>The buttons that do something now, for the bottom of the picture. The key is an action of <see cref="PlayerButtons"/> or "move" or "look".</summary>
    public virtual IEnumerable<(string Key, string Text)> Prompts(World world) => [];
    /// <summary>What the goal is about, when it names no place itself: the thing that one has to reach, to strike or to bring somewhere. It is marked in the picture.</summary>
    public virtual IEnumerable<Vector3> Marks(World world) => [];
    /// <summary>What somebody who knows the way would press now. This plays the game for tests, so every role must be able to do it.</summary>
    public virtual PlayerCommand Guide(World world) => default;

    /// <summary>Look around with the mouse or the stick.</summary>
    protected static void Turn(World world, in PlayerCommand command, float least = -1.45f, float most = 1.45f, float middle = 0, float reach = 0)
    {
        var hero = world.Hero; hero.Yaw = command.AbsoluteLook ? command.LookX : hero.Yaw + command.LookX; hero.Pitch = Math.Clamp(command.AbsoluteLook ? command.LookY : hero.Pitch + command.LookY, least, most);
        if (reach > 0) hero.Yaw = Math.Clamp(hero.Yaw, middle - reach, middle + reach);
    }
}

/// <summary>Sit or stand somewhere and look around, for example as a passenger or while something happens that the player should see.</summary>
/// <param name="at">Where the eyes are, or null for where they are now. It may move.</param>
/// <param name="reach">How far the head turns to each side, in radians. Zero is all around.</param>
internal class Look(Func<World, Vector3>? at = null, float reach = 0) : Role
{
    private double _middle;
    public override void Begin(World world) => _middle = world.Hero.Yaw;
    public override void Tick(World world, in PlayerCommand command) { Turn(world, command, middle: (float)_middle, reach: reach); if (at != null) world.Hero.Eye = at(world); }
}

/// <summary>Closed eyes: the picture is black, and one only hears.</summary>
internal sealed class Shut : Look;

/// <summary>A job at one place that takes a while, such as drilling. Hold the use button. A stand-in for the real thing, which has a rhythm and can go wrong.</summary>
internal sealed class Job(string text, Vector3 at, float seconds, string cue) : Role
{
    public float Share { get; private set; }
    private int _held;
    public override void Tick(World world, in PlayerCommand command)
    {
        Turn(world, command);
        if ((command.Held & (PlayerButtons.Interact | PlayerButtons.Fire)) != 0) { Share = ++_held / (seconds * 60); if (_held % 30 == 0) world.Say(cue, at, Vector3.UnitY, Share, "hero"); }
        if (Share >= 1) world.Be(new Walk());
    }
    public override IEnumerable<(string, string)> Prompts(World world) => [("interact", $"{text}  {(int)(Share * 100)} %")];
    public override PlayerCommand Guide(World world) => Walk.Toward(world, at) with { Held = PlayerButtons.Interact };
}
