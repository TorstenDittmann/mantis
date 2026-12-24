using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static System.Math;

namespace MantisProject;

/// <summary>
/// Plays the game with the same buttons as a person. It walks the halls, digs along the veins, throws dynamite and brings all
/// three hearts home. The recorded run and the tests come from it.
/// </summary>
internal sealed class Pilot(ProjectGame game)
{
    private static readonly Lazy<Replay<PlayerCommand>> Run = new(() => Record(60 * 60 * 8));
    public static Replay<PlayerCommand> Recorded => Run.Value;

    private double _yaw, _pitch;

    /// <summary>Play a whole game and keep what was pressed.</summary>
    public static Replay<PlayerCommand> Record(int most, Action<ProjectGame>? watch = null)
    {
        var game = new ProjectGame();
        game.Reset();
        var inputs = new List<ScheduledInput<PlayerCommand>>();
        foreach (var command in new Pilot(game).Play())
        {
            if (game.Tick >= most) break;
            inputs.Add(new(game.Tick + 1, command));
            game.StepCommand(command);
            watch?.Invoke(game);
        }
        return new([.. inputs]);
    }

    private static readonly Vector2[] ToHall = [new(0, -6), new(.2f, -11.2f), new(2.2f, -16), new(1, -22.5f), new(0, -28.5f)];
    private static readonly Vector2[] ToGarden = [new(-5, -34), new(-13, -40.5f), new(-20, -40), new(-26, -39.3f), new(-31, -40.4f), new(-36.4f, -40.9f)];
    private static readonly Vector2[] ToGallery = [new(6, -33), new(14.5f, -31.3f), new(20.5f, -28.9f), new(25, -30), new(27, -35), new(25.4f, -41), new(23.4f, -43), new(22.1f, -43.1f)];
    private static readonly Vector2[] ToDeep = [new(3, -59.5f), new(8, -63.5f), new(12.6f, -69), new(14.2f, -74), new(11, -79), new(4.5f, -81), new(1.6f, -82.4f)];

    private IEnumerable<PlayerCommand> Play()
    {
        while (game.Now == Phase.Ride) yield return Turn(new(-1.2f + 2.4f * MathF.Sin(game.Tick * .009f), game.Eye.Y - .2f, -6), 0, .02);
        // Behind the wall of the garden, where the veins lead.
        foreach (var c in Walk(ToHall)) yield return c;
        foreach (var c in Walk(ToGarden[..4])) yield return c;
        foreach (var c in Crack(new(-31, 0, -34), 9)) yield return c;
        foreach (var c in Walk(ToGarden[4..])) yield return c;
        foreach (var c in Tunnel(0)) yield return c;
        foreach (var c in Walk([new(-39, -40.8f), .. ToGarden.Reverse(), new(0, -31)])) yield return c;
        // Down from its pillar.
        foreach (var c in Walk(ToGallery)) yield return c;
        for (int tries = 0; tries < 2 && game.Dynamite > 0 && game.Hearts[1].At.Y > -.5f; tries++)
        {
            foreach (var c in Look(new(12.5f, game.Hearts[1].At.Y + 4.05f, -37.5f), 40)) yield return c;
            yield return Command(0, 0, Use);
            for (int i = 0; i < 230; i++) yield return Turn(new(12.5f, 4.5f, -37.5f), 0);
        }
        foreach (var c in Fetch(1)) yield return c;
        // The shell in the deep hall needs a blast.
        foreach (var c in Walk([new(6, -33), new(0, -33), .. ToHall.Reverse(), new(0, -1.4f)])) yield return c;
        while (game.Carried > 0) yield return Turn(ProjectGame.Lamp, 0);
        for (int i = 0; i < 40; i++) yield return Turn(ProjectGame.Lamp, 0);
        for (int i = 0; i < 300 && game.Dynamite < ProjectGame.MostSticks; i++) yield return Turn(ProjectGame.Box + new Vector3(0, .3f, 0), game.Aimed == Aim.Box ? Interact : 0, move: new(0, .4f));
        foreach (var c in Walk([.. ToHall, new(-4, -36), new(-6, -40), new(-9, -46), new(-10, -54), new(-3, -58.4f), .. ToDeep])) yield return c;
        for (int tries = 0; tries < 3 && game.Dynamite > 0 && game.Hearts[2].State == HeartState.Resting; tries++)
        {
            foreach (var c in Look(Cave.Geode + new Vector3(1.6f, 3.1f, 0), 40)) yield return c;
            yield return Command(0, 0, Use);
            for (int i = 0; i < 90; i++) yield return Turn(Cave.Geode, 0, move: new(0, -1));
            for (int i = 0; i < 110; i++) yield return Turn(Cave.Geode, 0);
            foreach (var c in Tunnel(2, 500)) yield return c;
        }
        foreach (var c in Walk([.. ToDeep.Reverse(), new(-3, -58.4f), new(-10, -54), new(-9, -46), new(-6, -40), new(0, -33), .. ToHall.Reverse(), new(0, -2.4f), new(0, 0)])) yield return c;
        while (game.Placed < 3 && game.Now == Phase.Play) yield return Turn(ProjectGame.Lamp, 0);
        for (int i = 0; i < 50; i++) yield return Turn(ProjectGame.Lamp + new Vector3(0, .1f, 0), 0);
        while (game.Now == Phase.Play) yield return Turn(ProjectGame.Lamp + new Vector3(0, .1f, 0), game.Aimed == Aim.Lever && game.Tick % 20 == 0 ? Interact : 0);
        while (!game.IsComplete) yield return Turn(new(0, game.Eye.Y + 1.6f, -4), 0, .02);
    }

    /// <summary>Follow points on the floor. What is in the way gets a jump first and then the pick.</summary>
    private IEnumerable<PlayerCommand> Walk(IEnumerable<Vector2> points)
    {
        foreach (var point in points)
        {
            var was = game.Feet;
            int stuck = 0;
            for (int i = 0; i < 1500; i++)
            {
                var way = point - new Vector2(game.Feet.X, game.Feet.Z);
                if (way.Length() < .9f) break;
                if (i % 12 == 0) (stuck, was) = (Vector3.Distance(was, game.Feet) < .25f && i > 0 ? stuck + 1 : Max(0, stuck - 1), game.Feet);
                var ahead = new Vector3(point.X, game.Eye.Y - .25f, point.Y);
                if (way.Length() < 2) ahead = game.Eye + new Vector3(way.X, -.1f * way.Length(), way.Y);
                if (stuck > 3 && game.RockHeld > 1.5f)
                {
                    // Out of a pit: rock under the feet, again and again.
                    for (int k = 0; k < 44; k++) yield return Turn(game.Feet + Vector3.Normalize(new(way.X, 0, way.Y)) * .5f, k > 18 ? PlayerButtons.Aim : 0, .2);
                    for (int k = 0; k < 34; k++) yield return Turn(ahead, 0, .15, new(0, 1), k == 8 ? Jump : 0);
                    (i, stuck) = (i + 60, stuck - 1);
                    continue;
                }
                if (stuck > 3) ahead = game.Eye + Vector3.Normalize(new(way.X, 0, way.Y)) * 2 + new Vector3(0, i / 34 % 2 == 0 ? .7f : -.25f, 0);
                yield return Turn(ahead, stuck > 3 ? Fire : 0, .11, new(0, 1), stuck > 0 && (stuck < 3 || i % 36 == 1) && i % 12 == 1 ? Jump : 0, runs: stuck == 0);
            }
        }
    }

    /// <summary>Dig toward a heart until a hand can take it.</summary>
    private IEnumerable<PlayerCommand> Tunnel(int which, int most = 2400)
    {
        for (int i = 0; i < most && game.Hearts[which].State == HeartState.Resting; i++)
        {
            var at = game.Hearts[which].At;
            if (game.Aimed == Aim.Heart) { yield return Turn(at, i % 20 == 0 ? Interact : 0); continue; }
            var way = at - game.Eye;
            // High and low by turns, so that the hole is big enough to walk through.
            float swing = (game.Aimed == Aim.Nothing ? i / 40 : game.Swings) % 4 switch { 0 => 0, 1 => -.75f, 2 => .25f, _ => -1.15f };
            var ahead = game.Eye + Vector3.Normalize(way with { Y = way.Y * .5f }) * 2.4f + new Vector3(0, swing, 0);
            bool rock = game.Aimed is Aim.Rock or Aim.Cluster;
            if (!rock && Vector3.Distance(at, game.Eye) < 3.1f) ahead = at;
            yield return Turn(ahead, rock ? Fire : 0, .16, new(0, rock ? .35f : .8f), i % 90 == 60 ? Jump : 0);
        }
    }

    private IEnumerable<PlayerCommand> Fetch(int which)
    {
        foreach (var c in Walk([new(25.5f, -40), new(26, -31), new(20.5f, -28.9f), new(14.5f, -31.3f), new(11, -33.6f)])) yield return c;
        foreach (var c in Tunnel(which)) yield return c;
    }

    /// <summary>Break the crystals next to the way.</summary>
    private IEnumerable<PlayerCommand> Crack(Vector3 near, float reach)
    {
        for (int n = 0; n < 2; n++)
        {
            var cluster = game.Clusters.Where(c => !c.Broken && Vector3.Distance(c.Sprout.At, near) < reach && c.Sprout.At.Y - game.Feet.Y < 2.4f).OrderBy(c => Vector3.Distance(c.Sprout.At, game.Feet)).FirstOrDefault();
            if (cluster == null) yield break;
            for (int i = 0; i < 700 && !cluster.Broken; i++)
            {
                var at = cluster.Sprout.At + cluster.Sprout.Out * .3f * cluster.Sprout.Size;
                bool close = game.Aimed == Aim.Cluster;
                yield return Turn(at, close ? Fire : 0, .12, new(0, close ? 0 : .9f), i % 50 == 40 && !close ? Jump : 0);
            }
            for (int i = 0; i < 75; i++) yield return Turn(cluster.Sprout.At, 0, move: new(0, i > 25 && i < 55 ? .7f : 0));
        }
    }

    private IEnumerable<PlayerCommand> Look(Vector3 at, int ticks)
    {
        for (int i = 0; i < ticks; i++) yield return Turn(at, 0, .14);
    }

    private PlayerCommand Turn(Vector3 at, PlayerButtons held, double speed = .1, Vector2 move = default, PlayerButtons pressed = 0, bool runs = false)
    {
        var to = at - game.Eye;
        double flat = Sqrt(to.X * to.X + to.Z * to.Z), aim = Atan2(to.X, -to.Z), tilt = Atan2(to.Y, flat);
        aim += Round((_yaw - aim) / Tau) * Tau;
        double off = Abs(aim - _yaw);
        _yaw += Clamp((aim - _yaw) * speed, -.09, .09);
        _pitch += Clamp((tilt - _pitch) * speed, -.06, .06);
        // It does not walk where it does not look.
        if (off > .9) move *= .15f;
        return Command(move.X, move.Y, pressed | (held & Interact), (held & ~Interact) | (runs && off < .5 ? Sprint : 0));
    }

    private PlayerCommand Command(float x, float y, PlayerButtons pressed, PlayerButtons held = 0) =>
        new(Round(x, 3), Round(y, 3), Round(_yaw, 4), Round(_pitch, 4), 0, held | pressed, pressed, pressed, AbsoluteLook: true);
}
