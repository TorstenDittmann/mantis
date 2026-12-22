using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Core.Behavior<MantisProject.ProjectGame.Guard>;

namespace MantisProject;

public sealed partial class ProjectGame : Game
{
    public override string Title => "Breakwater";
    public override string ActionLabel => "Interact / Pulse";
    public override bool IsComplete => Victory || Health == 0;
    public override bool Succeeded => Victory;
    public const int Width = 17, Height = 13;
    private const int StartX = 7, StartY = 11, GoalX = 13, GoalY = 2;
    private const int Sight = 5, PulseRadius = 3, Cooldown = 180;
    private static readonly (int X, int Y)[] Directions = [(0, -1), (1, 0), (0, 1), (-1, 0)];
    private static readonly string[] Map =
    [
        "~~~~~~~###~~~~~~~",
        "~~~...##..##..~~~",
        "~~.##........L.~~",
        "~..##..##..##...~",
        "~......##..##.#.~",
        "~.##.#.....#..#.~",
        "~.##.#.##..#..#.~",
        "~....#..#..###..~",
        "~~.#.##.B..#...~~",
        "~~.#....#....##~~",
        "~~...#..###...~~~",
        "~~~.........~~~~~",
        "~~~~~~~..~~~~~~~~"
    ];

    private int X, Y, PreviousX, PreviousY, Facing, MovedAt, Health;
    private bool Breached, HasIntel, Victory;
    private int BreachTick, PulseTick, HitTick, IntelTick, PulseX, PulseY;

    // Patrols advance on their own clocks. Losing sight resets the firing delay.
    public sealed class Guard
    {
        private readonly int _x, _y, _facing, _period;
        private readonly BehaviorTree<Guard> _tree;

        public Guard(string id, int x, int y, int facing, int period)
        {
            (Id, _x, _y, _facing, _period) = (id, x, y, facing, period);
            // The tree decides what a guard does with what it sees. It walks its beat on a clock of its own.
            _tree = new(Selector("guard",
                Sequence("stunned",
                    Condition("caught in the pulse", g => g.Tick < g.StunnedUntil, g => $"until tick {g.StunnedUntil}"),
                    Action("recover", g => g.HoldFire())),
                Sequence("engage",
                    Condition("sees the diver", g => g.SeesPlayer, g => g.Sighting),
                    Action("take aim", g => g.TakeAim())),
                Action("walk the beat", g => g.HoldFire())));
        }

        public readonly string Id;
        public int X, Y, PreviousX, PreviousY, MovedAt, Facing, StunnedUntil, Aim;
        public bool SeesPlayer;
        public int NextMove;
        public int Period => _period;
        public int Tick;
        public string Sighting = "";
        public string? Action => _tree.Active;
        public BehaviorTransition? Decision => _tree.Transition;

        public void Decide(int tick)
        {
            Tick = tick;
            _tree.Tick(this, tick);
        }

        private BehaviorStatus HoldFire()
        {
            Aim = 0;
            return BehaviorStatus.Running;
        }

        private BehaviorStatus TakeAim()
        {
            Aim++;
            return BehaviorStatus.Running;
        }

        public void Reset(int offset)
        {
            PreviousX = X = _x;
            PreviousY = Y = _y;
            Facing = _facing;
            MovedAt = -1000;
            Aim = StunnedUntil = 0;
            NextMove = _period + offset;
            SeesPlayer = false;
            Tick = 0;
            Sighting = "";
            _tree.Reset();
        }
    }

    private readonly Guard[] Guards =
    [
        new("sentry", 9, 6, 2, 36),
        new("courier", 11, 2, 3, 39),
        new("watchman", 4, 5, 2, 43),
        new("warden", 12, 9, 3, 45)
    ];

    protected override void OnReset()
    {
        PreviousX = X = StartX;
        PreviousY = Y = StartY;
        Facing = 2;
        PulseX = PulseY = 0;
        Health = 3;
        MovedAt = BreachTick = PulseTick = HitTick = IntelTick = -1000;
        Breached = HasIntel = Victory = false;
        uint phase = (uint)Seed;
        foreach (var guard in Guards)
        {
            guard.Reset((int)(phase % (uint)guard.Period));
            phase = unchecked(phase * 2654435761u);
        }
    }

    private bool Solid(int x, int y) => x < 0 || y < 0 || x >= Width || y >= Height ||
        Map[y][x] is '~' or '#' || Map[y][x] == 'B' && !Breached;

    private int Distance(int x, int y) => Math.Abs(X - x) + Math.Abs(Y - y);
    private string ContextAction => !Breached && Distance(8, 8) <= 1 ? "BREACH"
        : !HasIntel && Distance(GoalX, GoalY) <= 1 ? "TAKE CASE" : "PULSE";

    protected override void OnTick(GameInput input)
    {
        if (input == GameInput.Use) Interact();
        else if (input != GameInput.None)
        {
            Facing = (int)input - 1;
            var delta = Directions[Facing];
            int x = X + delta.X, y = Y + delta.Y;
            if (Solid(x, y)) Emit(new("blocked", "player", (x, y) == (8, 8) ? "barricade" : "terrain"));
            else
            {
                PreviousX = X;
                PreviousY = Y;
                X = x;
                Y = y;
                MovedAt = Tick;
                Emit(new("moved", "player"));
            }
        }

        if (HasIntel && (X, Y) == (StartX, StartY))
        {
            Victory = true;
            Emit(new("extracted", "mission"));
            return;
        }
        foreach (var guard in Guards) Patrol(guard);
        if (Health == 0) Emit(new("captured", "mission"));
    }

    private void Interact()
    {
        switch (ContextAction)
        {
            case "BREACH":
                Breached = true;
                BreachTick = Tick;
                Emit(new("breached", "barricade"));
                break;
            case "TAKE CASE":
                HasIntel = true;
                IntelTick = Tick;
                Emit(new("intel-secured", "mission"));
                break;
            default:
                if (Tick - PulseTick < Cooldown)
                {
                    Emit(new("pulse-blocked", "player", "recharging"));
                    return;
                }
                PulseX = X;
                PulseY = Y;
                PulseTick = Tick;
                Emit(new("pulse", "player"));
                foreach (var guard in Guards)
                    if (Distance(guard.X, guard.Y) <= PulseRadius)
                    {
                        guard.StunnedUntil = Tick + 135;
                        guard.NextMove = guard.StunnedUntil + guard.Period;
                        Emit(new("stunned", guard.Id));
                    }
                break;
        }
    }

    private void Patrol(Guard guard)
    {
        bool stunned = Tick < guard.StunnedUntil;
        if (!stunned && Tick >= guard.NextMove)
        {
            var dir = Directions[guard.Facing];
            if (Solid(guard.X + dir.X, guard.Y + dir.Y)) guard.Facing ^= 2;
            else
            {
                guard.PreviousX = guard.X;
                guard.PreviousY = guard.Y;
                guard.X += dir.X;
                guard.Y += dir.Y;
                guard.MovedAt = Tick;
            }
            guard.NextMove = Tick + (HasIntel ? guard.Period * 2 / 3 : guard.Period);
        }

        var sight = Directions[guard.Facing];
        bool seen = false;
        for (int i = 0; !stunned && i <= Sight; i++)
        {
            int x = guard.X + sight.X * i, y = guard.Y + sight.Y * i;
            if (Solid(x, y)) break;
            if (X == x && Y == y) { seen = true; break; }
        }
        if (seen && !guard.SeesPlayer) Emit(new("spotted", guard.Id));
        guard.SeesPlayer = seen;
        guard.Sighting = seen ? $"diver at ({X}, {Y}), {Distance(guard.X, guard.Y)} m" : $"nobody within {Sight} m";
        guard.Decide(Tick);
        if (guard.Aim >= 35 && Tick - HitTick >= 80)
        {
            HitTick = Tick;
            guard.Aim = 0;
            Health--;
            Emit(new("hit", "player"));
        }
    }

    public override JsonObject State
    {
        get
        {
            var state = new JsonObject
            {
                ["player"] = new JsonObject
                {
                    ["x"] = X, ["y"] = Y, ["health"] = Health, ["facing"] = Facing, ["action"] = ContextAction,
                    ["pulseAt"] = PulseTick, ["hitAt"] = HitTick
                },
                ["barricade"] = new JsonObject { ["solid"] = !Breached, ["breachedAt"] = BreachTick },
                ["mission"] = new JsonObject { ["hasIntel"] = HasIntel, ["extracted"] = Victory, ["intelAt"] = IntelTick }
            };
            foreach (var guard in Guards)
                state[guard.Id] = new JsonObject
                {
                    ["x"] = guard.X, ["y"] = guard.Y, ["facing"] = guard.Facing,
                    ["stunnedUntil"] = guard.StunnedUntil, ["seesPlayer"] = guard.SeesPlayer,
                    ["aim"] = guard.Aim, ["nextMove"] = guard.NextMove,
                    // Changes only with the action, so `inspect` can say why a guard did what it did.
                    ["decision"] = guard.Decision is not { } made ? null : new JsonObject
                    {
                        ["tick"] = made.Tick, ["from"] = made.From, ["to"] = made.To, ["rule"] = made.Rule,
                        ["observations"] = new JsonArray([.. made.Checks.Select(c => (JsonNode)c.ToString())])
                    }
                };
            return state;
        }
    }

    public override Replay<GameInput> Replay { get; } = Route();

    private static Replay<GameInput> Route()
    {
        // Cross the locked shortcut, collect the case and loop back along the eastern quay.
        string moves = "NNNE!EE!NNNNNNEEEE!!WWWSSSSSSSESSWWWW";
        return new(moves.Select((move, i) => new ScheduledInput<GameInput>(45 + i * 19, move switch
        {
            'N' => GameInput.North, 'E' => GameInput.East, 'S' => GameInput.South, 'W' => GameInput.West,
            _ => GameInput.Use
        })).ToArray());
    }
}
