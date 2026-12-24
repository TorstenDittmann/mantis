using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Mantis.Transport;

namespace MantisProject;

/// <summary>
/// A round of boules. Everybody throws three boules at once and the closest one to the jack wins. Alone you play three
/// companions. With an invitation the same rules run in a room, see Server/.
/// </summary>
public sealed class ProjectGame : OnlineGame<Round>
{
    public override string Title => "Boules";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Throw";

    public override int Slots => Round.MaxPlayers;
    public override TransportPolicy Policy => Rules.Terms;
    public override IStateCodec<Round> Codec { get; } = new RoundCodec();
    public override Round Start(int seed) => Rules.Start(seed, Round.MaxPlayers);
    public override Round Rule(Round state, int tick, ReadOnlySpan<PlayerCommand> inputs) => Rules.Step(state, tick, inputs);
    public override bool Finished(in Round state) => state.Ended != 0;
    protected override PlayerCommand Companion(in Round state, int tick, int slot) => Rules.Companion(state, tick, slot);

    // Whoever steers or holds the throw button probably goes on doing so.
    protected override PlayerCommand Guess(in Round state, int tick, int slot)
    {
        var hand = state.Hand[slot];
        return new(MoveX: hand.Turn, MoveY: hand.Lift, Held: hand.Charge > 0 && hand.Loose == 0 ? PlayerButtons.Fire : 0);
    }

    public override bool Succeeded => IsComplete && Rules.Score(Confirmed).Player == Slot;

    /// <summary>Balls as drawn on this tick and the one before it.</summary>
    internal readonly Vector3[] Shown = new Vector3[Round.Balls], Last = new Vector3[Round.Balls];
    internal readonly Quaternion[] Spin = new Quaternion[Round.Balls], LastSpin = new Quaternion[Round.Balls];
    /// <summary>What a correction moved, shrinking to nothing so that other players' boules glide instead of jumping.</summary>
    private readonly Vector3[] _slip = new Vector3[Round.Balls];
    internal double Moment(float blend) => TickAt(blend);
    private View? _view;

    protected override void OnReset()
    {
        base.OnReset();
        for (int i = 0; i < Round.Balls; i++)
        {
            Shown[i] = Last[i] = World.Ball[i].At;
            Spin[i] = LastSpin[i] = Quaternion.Identity;
            _slip[i] = default;
        }
    }

    protected override void OnCommand(PlayerCommand command)
    {
        var before = World;
        base.OnCommand(command);
        for (int i = 0; i < Round.Balls; i++)
        {
            Last[i] = Shown[i];
            LastSpin[i] = Spin[i];
            var ball = World.Ball[i];
            var expected = before.Ball[i].At + before.Ball[i].Velocity / TicksPerSecond;
            var jump = ball.At - expected;
            // A boule that leaves a hand or a small correction in flight. Landings and hits change less than this per tick.
            bool thrown = ball.Thrown && !before.Ball[i].Thrown;
            if (thrown) (_slip[i], Last[i]) = (default, Rules.Place(Round.Owner(i), World.Players));
            else if (Online && jump.LengthSquared() > .03f * .03f) _slip[i] -= jump;
            _slip[i] *= .82f;
            Shown[i] = ball.At + _slip[i];
            var way = Shown[i] - Last[i];
            float length = new Vector2(way.X, way.Z).Length();
            if (!thrown && length > 1e-5f && length < .3f)
                Spin[i] = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.Normalize(new(way.Z, 0, -way.X)),
                    length / (i == 0 ? Rules.JackRadius : Rules.Radius)) * Spin[i]);
        }
    }

    protected override void OnConfirmed(in Round before, in Round after)
    {
        for (int i = 0; i < Round.Balls; i++)
        {
            var (a, b) = (before.Ball[i], after.Ball[i]);
            string name = i == 0 ? "jack" : $"boule-{Round.Owner(i) + 1}-{(i - 1) % Round.Each + 1}";
            if (b.Thrown && !a.Thrown) Emit(new("thrown", name));
            else if (a.Velocity.Y < -.8f && b.Velocity.Y > a.Velocity.Y + .5f) Emit(new("landed", name));
            else if (!a.Moving && b.Moving && a.Thrown) Emit(new("hit", name));
        }
        if (after.Ended != 0 && before.Ended == 0) Emit(new("completed", $"player-{Rules.Score(after).Player + 1}"));
    }

    // Three measured throws. The second one knocks a rival's boule out of the way and the third rolls up to the jack.
    public override Replay<PlayerCommand> CommandReplay { get; } = Recording.Play();

    public override AudioListener Listener => new(new(0, 1, World.Ball[0].At.Z - 2.6f), -Vector3.UnitX);

    public override SpatialSound? SpatialSoundFor(GameEvent item)
    {
        if (item.Kind == "completed") return new(Succeeded ? Sounds.Won : Sounds.Over);
        var parts = item.ObjectId.Split('-');
        int ball = parts.Length < 3 ? 0 : 1 + (int.Parse(parts[1]) - 1) * Round.Each + int.Parse(parts[2]) - 1;
        var at = Confirmed.Ball[ball].At;
        return item.Kind switch
        {
            "landed" => new(Sounds.Gravel, at),
            "hit" => new(ball == 0 ? Sounds.Wood : Sounds.Steel, at),
            "thrown" => new(Sounds.Swing, at, .4f),
            _ => null
        };
    }

    public override void Loops(AudioLoops loops) => loops.Add("garden", new(Sounds.Garden, Volume: .5f));

    public override JsonObject State
    {
        get
        {
            var round = World;
            var (leader, points) = Rules.Score(round);
            var state = new JsonObject
            {
                ["round"] = new JsonObject { ["players"] = round.Players, ["ended"] = round.Ended, ["leader"] = leader + 1, ["points"] = points, ["hash"] = Hash(round) },
                ["jack"] = Place(round.Ball[0])
            };
            for (int p = 0; p < round.Players; p++)
            {
                var hand = round.Hand[p];
                state[$"player-{p + 1}"] = new JsonObject { ["aim"] = hand.Aim, ["loft"] = hand.Loft, ["charge"] = hand.Charge, ["left"] = hand.Left };
                for (int k = 0; k < Round.Each; k++)
                {
                    var ball = round.Ball[1 + p * Round.Each + k];
                    if (ball.Thrown) state[$"boule-{p + 1}-{k + 1}"] = Place(ball);
                }
            }
            return state;
            static JsonObject Place(in Ball ball) => new() { ["x"] = ball.At.X, ["y"] = ball.At.Y, ["z"] = ball.At.Z, ["moving"] = ball.Moving };
        }
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new View()).Draw(this, aspect, blend);
}

/// <summary>The recorded round, written as throws.</summary>
internal static class Recording
{
    public static Replay<PlayerCommand> Play()
    {
        var inputs = new List<ScheduledInput<PlayerCommand>>();
        void Throw(int tick, int turn, int lift, int hold)
        {
            // Steer first, then hold the button for the strength.
            int steer = Math.Max(Math.Abs(turn), Math.Abs(lift));
            for (int i = 0; i < steer; i++)
                inputs.Add(new(tick + i, new(MoveX: i < Math.Abs(turn) ? Math.Sign(turn) : 0, MoveY: i < Math.Abs(lift) ? Math.Sign(lift) : 0)));
            tick += steer + 10;
            for (int i = 0; i <= hold; i++)
                inputs.Add(new(tick + i, new(Held: i < hold ? PlayerButtons.Jump : 0, Pressed: i == 0 ? PlayerButtons.Jump : 0,
                    Released: i == hold ? PlayerButtons.Jump : 0)));
        }
        Throw(40, 75, 0, 32);
        Throw(420, 7, 0, 53);
        Throw(1240, -9, 0, 37);
        inputs.Add(new(1540, default));
        return new([.. inputs]);
    }
}
