using System.Numerics;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>A man who does not want to go, taken by the arm and pulled along. He goes backwards, with his eyes on what he cannot leave.</summary>
internal partial class Walk
{
    private sealed record Pulling(Person Man, string Id, string Text, float Metres, Action<World> Done)
    {
        public bool Held, Over; public int Age, Digs; public float Gone, Next = 2.2f; public Vector3 Was; public Goal? Goal;
    }
    private Pulling? _pull;
    /// <summary>He has somebody by the arm and pulls him along.</summary>
    public bool Pulls => _pull is { Held: true };

    /// <summary>
    /// Pull a man along by the arm for so many metres. The left hand holds him, so the right one can still shoot. He digs his heels in now and then. The
    /// use button lets go of him, and then he stands there until somebody takes him again.
    /// </summary>
    /// <param name="text">What the hand is offered when he was let go, such as "Drag him on".</param>
    /// <param name="done">He goes by himself from here.</param>
    public static void Pull(World world, Person man, string id, string text, float metres, Action<World> done)
    {
        var pull = new Pulling(man, id, text, metres, done); if (world.Level.Handle(id) is { } old) world.Level.Handles.Remove(old);
        world.Level.Add(new(id, man.Head, text, w => { if (w.Role is Walk walk) walk.Take(w, pull); }) { Again = true, Grip = "pull", Reach = 2.6f, When = _ => pull is { Held: false, Over: false } });
        if (world.Role is Walk now) now.Take(world, pull);
    }
    private void Take(World world, Pulling pull)
    {
        _pull = pull; (pull.Held, pull.Age, pull.Was) = (true, 0, pull.Man.Feet); pull.Man.Backs = pull.Man.Pulled = true; pull.Man.Follow(() => Beside(world), .12f, 2.8f); world.Say("pull", pull.Man.Head, default, 1, "hero"); if (pull.Goal is { } goal) world.Aim(goal.Text, goal.At, goal.Handle, goal.Way ?? []); pull.Goal = null;
    }
    private void Free(World world)
    {
        if (_pull is not { Held: true } pull) return; pull.Held = false; _pull = null; pull.Man.Stop(); pull.Man.Backs = pull.Man.Pulled = false; if (pull.Over) return;
        // He stands where he was left, and the hand finds him there.
        if (world.Level.Handle(pull.Id) is { } handle) handle.At = pull.Man.Head - new Vector3(0, .35f, 0); pull.Goal = world.Goal; if (world.Goal is { } goal) world.Aim(goal.Text, handle: pull.Id);
    }
    // Half a step ahead on the left, where the arm reaches him and the eyes see his face.
    private static Vector3 Beside(World world) { var (s, c) = SinCos(world.Hero.Yaw); var pace = world.Hero.Pace * .32f; return world.Hero.Feet + new Vector3(s * .60f - c * .50f + pace.X, 0, -c * .60f - s * .50f + pace.Y); }

    /// <summary>How fast one gets on with him.</summary>
    private float Tugs(World world, in PlayerCommand command, float top)
    {
        if (_pull is not { Held: true } pull) return top; pull.Age++; var man = pull.Man; var hero = world.Hero; var step = man.Feet - pull.Was; step.Y = 0; float went = Length(step); pull.Was = man.Feet; if (went < .5f) pull.Gone += went;
        if (pull.Age > 30 && (command.Pressed & PlayerButtons.Interact) != 0 && Aimed == null || man.Down || man.Dead || man.Ally is { Held: not null } || world.Fray.Held != null || hero.Flat(man.Feet) > 3.4f) { Free(world); return top; }
        if (pull.Gone >= pull.Metres) { pull.Over = true; Free(world); pull.Done(world); return top; }
        if (pull.Digs > 0) pull.Digs--; else if (pull.Gone > pull.Next) { pull.Next = pull.Gone + 2.6f; pull.Digs = 40; world.Say("pull", man.Head, default, .8f, "hero"); hero.Feel.Push(new(-.03f, 0, .05f), new(.03f, .06f, .05f)); }
        // Whoever has just turned round waits until the arm has him beside it.
        return MathF.Min(top, pull.Digs > 0 || Length((Beside(world) - man.Feet) with { Y = 0 }) > .75f ? .25f : 1.45f);
    }
}
