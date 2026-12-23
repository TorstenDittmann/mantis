using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>A year in the village, played by a pointer that a second copy of the game steers.</summary>
public sealed partial class ProjectGame
{
    private static readonly Lazy<Replay<PlayerCommand>> Year = new(Record);
    public override Replay<PlayerCommand> CommandReplay => Year.Value;

    private static Replay<PlayerCommand> Record()
    {
        var game = new ProjectGame();
        game.Reset();
        List<ScheduledInput<PlayerCommand>> frames = [];
        Vector2 pointer = new(.1f, -.2f);
        void Send(PlayerButtons held = 0, PlayerButtons pressed = 0, PlayerButtons released = 0, double lean = 0, double up = 0, double right = 0)
        {
            var command = new PlayerCommand(right, up, Math.Round(pointer.X, 4), Math.Round(pointer.Y, 4), lean, held, pressed, released, true);
            frames.Add(new(game.Tick + 1, command));
            game.StepCommand(command);
        }
        void Move(Vector2 to, int ticks)
        {
            var from = pointer;
            for (int i = 1; i <= ticks; i++)
            {
                float t = i / (float)ticks;
                pointer = Vector2.Lerp(from, to, t * t * (3 - 2 * t));
                Send();
            }
        }
        void Click()
        {
            Send(PlayerButtons.Fire, PlayerButtons.Fire);
            Send(PlayerButtons.Fire);
            Send(released: PlayerButtons.Fire);
        }
        void Wait(int ticks)
        {
            for (int i = 0; i < ticks && !game.IsComplete; i++) Send();
        }

        Wait(150);
        Click();
        Wait(170);
        while (game._phase == Phase.Build && game.Marigolds < Goal && game.Tick < 12000)
        {
            if (game.Asking)
            {
                Wait(70);
                var choice = Panel.Choice(2);
                Move(new(choice.X, choice.Y), 40);
                Wait(20);
                Click();
                Wait(120);
            }
            var (at, turn, card) = game.Best();
            if (card < 0) break;
            var spot = Panel.Card(card, 3);
            Move(new(spot.X, spot.Y), 26);
            Click();
            while (game._turn != turn) Send(pressed: PlayerButtons.Reload);
            if (game._pieces.Count == 2)
            {
                // One look at a place that cannot be.
                Move(game.Aimed(Hill.Heart + new Vector2(1, 3)), 34);
                Wait(46);
            }
            for (int i = 0; i < 46; i++)
            {
                // Follow the place while the camera settles.
                var goal = game.Aimed(at);
                pointer = Vector2.Lerp(pointer, goal, Min(1, .1f + .02f * i));
                Send();
                if (i > 30 && game._spot is { } here && Vector2.Distance(here, at) < .09f) break;
            }
            Wait(24);
            Click();
            Wait(game._lands > 1 && game.Tick - game.LandTick < 20 ? 280 : 96);
        }
        while (game._phase == Phase.Build && game.Tick < 14000) Send();
        Wait(1700);
        return new([.. frames]);
    }

    /// <summary>The best place on the hill for any of the cards: the most marigolds, then the shortest walk to the old tree.</summary>
    private (Vector2 At, int Turn, int Card) Best()
    {
        (Vector2, int, int) best = (default, 0, -1);
        float most = float.NegativeInfinity;
        for (int card = 0; card < _hand.Length; card++)
        {
            var kind = _hand[card].Kind;
            for (float z = -28; z <= 24; z += 1.3f)
                for (float x = -28; x <= 30; x += 1.3f)
                {
                    Vector2 at = new(x, z);
                    if (Rules.Refuse(kind, at, _lands, _pieces) != null) continue;
                    // Leave some room for a hand that is not exact.
                    bool tight = false;
                    for (int i = 0; i < 4 && !tight; i++) tight = Rules.Refuse(kind, at + new Vector2(i < 2 ? i * .5f - .25f : 0, i < 2 ? 0 : i * .5f - 1.25f), _lands, _pieces) != null;
                    if (tight) continue;
                    // The pointer has to reach it, past the cards and the hill in front.
                    var pointer = Aimed(at);
                    if (pointer.Y is < -.44f or > .82f || Abs(pointer.X) > 1.4f) continue;
                    var (from, ray) = Ray(pointer);
                    if (Hill.Cast(from, ray) is not { } seen || Vector2.Distance(seen, at) > .3f) continue;
                    var way = Hill.Heart - at;
                    int turn = kind == Kind.Field ? 0 : (int)Round(Atan2(way.X, way.Y) / (PI / 4) + 8) % 8;
                    var chance = Finds.Look(kind, at, turn, _pieces, _known);
                    var (low, high) = Rules.Ground(at, Rules.Reach(kind));
                    float points = Rules.Judge(kind, at, _pieces).Marigolds - way.Length() * .06f - (high - low) * .5f + (_hand[card].Gold ? 1 : 0);
                    if (chance is { } found) points += (_known >> (int)found.Find & 1) == 0 ? 1.4f : .2f;
                    // One field after the other makes a dull village.
                    if (_pieces.Count > 0 && _pieces[^1].Kind == kind) points -= 1.2f;
                    points -= _pieces.Count(p => p.Kind == kind) * (kind == Kind.House ? .1f : .55f);
                    if (points > most) (best, most) = ((at, turn, card), points);
                }
        }
        return best;
    }

    /// <summary>Where the pointer has to be to mean a place on the ground.</summary>
    private Vector2 Aimed(Vector2 at)
    {
        var pose = Pose(_look, Tick);
        var ahead = Vector3.Normalize(pose.Target - pose.Eye);
        var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY));
        var way = Hill.On(at) - pose.Eye;
        float far = Vector3.Dot(way, ahead) * Tan(pose.FieldOfView / 2);
        return new(Vector3.Dot(way, right) / far, Vector3.Dot(way, Vector3.Cross(right, ahead)) / far);
    }
}
