using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// On foot, with a dog that would rather hunt penguins. Whistle, and she stops with her head on one side. Whistle again while she listens, and she comes. Whoever has
/// no patience for that can catch her with his hands.
/// </summary>
/// <param name="post">Where she belongs in front of the sledge.</param>
/// <param name="hunts">The middle of the ground that she runs over.</param>
/// <param name="answers">From where the ice gives the whistle back.</param>
internal sealed class Fetch(Dog dog, Vector3 post, Vector3 hunts, Vector3 answers) : Role
{
    internal enum Mood { Hunts, Listens, Comes, Hears, Home }
    public override bool Stands => true;
    public Mood Now { get; private set; }
    /// <summary>How often the player whistled.</summary>
    public int Calls { get; private set; }
    /// <summary>Ticks from the first note until she has understood, and until the whistle is over.</summary>
    private const int Heard = 62, Whole = 130;
    private readonly Walk _walk = new(); private int _blown = 999, _since; private float _round; private bool _caught;

    public override void Begin(World world) => _walk.Begin(world);
    public override void End(World world) { foreach (var being in world.Beings) if (being is Dog other) other.Watch = null; _walk.End(world); }
    private void Turn(Mood to) { Now = to; _since = 0; }

    public override void Tick(World world, in PlayerCommand command)
    {
        const PlayerButtons call = PlayerButtons.Fire | PlayerButtons.Interact; var hero = world.Hero; _walk.Tick(world, command with { Pressed = command.Pressed & ~call, Held = command.Held & ~call }); _blown++; _since++;
        if ((command.Pressed & call) != 0) { if (Grabs(world)) { world.Say("use", dog.Head, who: dog.Id, what: "take"); _caught = true; Turn(Mood.Comes); dog.Go(6, post); } else if (_blown > Whole && Shown(world)) { _blown = 0; Calls++; world.Say("whistle", hero.Eye, hero.Forward, 1, "hero"); } }
        if (_blown < 74) hero.Limbs.Reach(false, new(.045f, -.165f, -.225f), new(-.55f, .80f, .15f), new(.35f, .1f, -.9f), "flat", 2.4f);
        switch (Now)
        {
            case Mood.Hunts:
                // She runs a crooked ring through them, and each jumps out of her way.
                _round += World.Dt * .92f; var (s, c) = SinCos(_round); var (s2, _) = SinCos(_round * 2.7f); dog.Act(null); dog.Go(5.6f, world.Level.On(hunts.X + (7.5f + 2 * s2) * s, hunts.Z + (4.2f + s2) * c)); if (_since % 95 == 20) world.Say("bark", dog.Head, default, .8f, dog.Id);
                if (_since % 6 == 0) foreach (var being in world.Beings) if (being is Penguin { Dead: false } bird) { var away = bird.Feet - dog.Feet; away.Y = 0; float far = Length(away); if (far is < 2.6f and > .05f) { bird.Act(far < 1.2f ? "slip" : null); bird.Go(1.5f, world.Level.Floor(bird.Feet + Scale(away, 2.4f / far))); if (_since % 18 == 0) world.Say("squawk", bird.Head, default, .7f, bird.Id); } }
                if (_blown == Heard && hero.Flat(dog.Feet) < 70) { dog.Stop(); dog.Act("listen"); dog.Watch = hero.Eye; Turn(Mood.Listens); } break;
            case Mood.Listens:
                dog.Look(hero.Eye - dog.Feet); dog.Watch = hero.Eye; if (_blown == Heard) { dog.Act(null); Turn(Mood.Comes); break; } if (_since > 60 * 6 && _blown > Heard) { dog.Watch = null; Turn(Mood.Hunts); } break;
            case Mood.Comes:
                // "See? She comes to that" is true only now. Whoever has caught her by the collar hears the question alone.
                if (_since == 30) world.Speak(Lines01.Juno.From(_caught ? 4 : 3));
                // She comes to his knee first. Before she is there, the ice whistles, a little too late for an echo.
                if (hero.Flat(dog.Feet) > 2.1f && _since < 60 * 8) { if (_since % 10 == 1) { var way = dog.Feet - hero.Feet; way.Y = 0; dog.Go(7.2f, world.Level.Floor(hero.Feet + Scale(way, 1.7f / Length(way)))); } } else if (_since > 100 && (world.Talk.Hushed || _since > 60 * 14)) { dog.Stop(); Turn(Mood.Hears); world.Say("whistle", answers, default, 1, "gully"); } else dog.Act("greet"); break;
            case Mood.Hears:
                // All seven look at the gully, and none makes a sound.
                foreach (var being in world.Beings) if (being is Dog other) { if (_since == 70) other.Act("listen"); if (_since >= 70) { other.Watch = answers; other.Look(answers - other.Feet); } } if (_since < 70) { dog.Act("greet"); dog.Watch = hero.Eye; }
                if (_since > 60 * 4 + 20) { foreach (var being in world.Beings) if (being is Dog other) other.Act(null); dog.Go(4.4f, post); Turn(Mood.Home); world.Be(new Walk()); } break;
        }
    }
    // Gedney shows it first: nobody whistles into his whistle.
    private bool Shown(World world) => (Calls > 0 || _since > 150) && world.Talk.Now?.Id is not ("c01.juno" or "c01.juno.2");
    private bool Grabs(World world) => Now is Mood.Hunts or Mood.Listens && world.Hero.Flat(dog.Feet) < 1.7f;

    public override CameraPose Eyes(World world) => _walk.Eyes(world);
    public override void Draw(Scene scene, World world, in Sight sight) => _walk.Draw(scene, world, sight);
    public override IEnumerable<(string, string)> Prompts(World world) { if (Now is not (Mood.Hunts or Mood.Listens)) yield break; if (Grabs(world)) yield return ("interact", "Take her by the collar"); else if (_blown > Whole && Shown(world)) yield return ("interact", Now == Mood.Listens ? "Whistle again" : "Whistle for Juno"); }
    public override PlayerCommand Guide(World world) => Walk.Toward(world, Now == Mood.Hears && _since > 80 ? answers : dog.Head) with { MoveY = world.Hero.Flat(post) > 6 && Now is Mood.Hunts or Mood.Listens && world.Hero.Flat(dog.Feet) > 9 ? .6 : 0, Pressed = Now is Mood.Hunts or Mood.Listens && _blown > Whole + 20 ? PlayerButtons.Interact : 0 };
}
