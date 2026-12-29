using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The Storm. An island needs medicine, and a helicopter can only pick it up at the bow of the MV Petrel. Her captain
/// carries it there on foot through a hurricane: over the deck, through what the storm has left of her cargo, past burning
/// oil, through a flooded hold and over hatches that every wave runs across.
/// </summary>
public sealed partial class ProjectGame : CommandGame
{
    private const float Moment = 1 / 60f;
    /// <summary>Ticks that the water of a bow in a wave needs to the first stack and to the bridge.</summary>
    private const int Spray = 176;

    public override string Title => "The Storm";
    public override string BindingId => "mantis.storm.4";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Use";
    public override CommandBindings Bindings { get; } = CommandBindings.Default.Remap("KeyE", "KeyF", swap: true);
    /// <summary>Seconds of work at the wheel of the watertight door.</summary>
    public const float Turns = 2.2f;

    /// <summary>A player can start again from the last screen. The demo plays once.</summary>
    public override bool IsComplete => Now.Stage == Stage.Home && Piloted && Now.Clock > Now.HomeAt + 1800;
    public override bool Succeeded => Now.Stage == Stage.Home;

    /// <summary>One key at the start lets the game play itself.</summary>
    public override Replay<PlayerCommand> CommandReplay { get; } = new([
        new(1, new(Pressed: PlayerButtons.Use, Held: PlayerButtons.Use)), new(2, new(Released: PlayerButtons.Use)), new(20000, default)]);

    public Crossing Now, Before;
    public Cargo Cargo { get; } = new();
    /// <summary>What her hull does to the sea around it. Only the picture reads it.</summary>
    public Swash Swash { get; } = new();
    private Pilot _pilot = new();
    private Crossing _saved;
    private Cargo? _savedCargo;
    /// <summary>What splashed, broke or burned lately. The view turns each one into spray, sparks or fire.</summary>
    public List<Mark> Marks { get; } = [];
    private int _marks;
    /// <summary>Grows when the crossing jumps back, so that the view forgets its effects.</summary>
    public int Take { get; private set; }

    /// <summary>The game plays itself until somebody touches the controls.</summary>
    public bool Piloted { get; private set; }

    public SeaState Waves => SeaOf(Now);
    public static SeaState SeaOf(in Crossing now) => new(now.Clock * Moment, now.Strength, now.Lee, now.First, now.Second);
    public ref readonly Ship Ship => ref Now.Ship;

    protected override void OnReset()
    {
        _marks = 0;
        Sail();
    }

    private void Sail()
    {
        Now = new()
        {
            IntroLeft = Crossing.Intro, Power = true, Lever = .85f, Doses = Crossing.Full, Strength = 1, Lee = 1,
            Ship = new() { Ahead = 11, Engine = .85f, Place = new(-60, 0) },
            Unrest = Unrest.Start()
        };
        Now.Walker.Enter(Area.Bridge, Route.Start, .1f);
        Cargo.Load();
        _pilot = new();
        Piloted = false;
        // Let the ship find her place on the waves first.
        for (int i = -360; i < 0; i++)
        {
            var place = Now.Ship.Place;
            Now.Ship.Advance(new(.85f, 0), SeaOf(Now) with { Time = i * Moment }, 0, 1);
            (Now.Ship.Place, Now.Ship.Heading, Now.Ship.Turning) = (place, 0, 0);
        }
        Before = Now;
        Marks.Clear();
        Swash.Forget();
        Take++;
        Save();
    }

    private void Leave(MarkKind kind, Vector3 at, float size, Vector3 way = default) => Marks.Add(new(++_marks, Now.Clock, kind, at, way, size));

    private void Save()
    {
        _saved = Now;
        _savedCargo = Cargo.Copy();
    }

    protected override void OnCommand(PlayerCommand command)
    {
        if (command.Pressed.HasFlag(PlayerButtons.Use)) Piloted = !Piloted;
        else if (command.MoveX != 0 || command.MoveY != 0 || command.Pressed.HasFlag(PlayerButtons.Interact)) Piloted = false;
        if (Piloted) command = _pilot.Play(this);
        Before = Now;
        Now.Clock++;
        while (Marks.Count > 0 && Now.Clock - Marks[0].Clock > 600) Marks.RemoveAt(0);
        if (Now.IntroLeft > 0)
        {
            Now.IntroLeft = (command.Pressed & (PlayerButtons.Interact | PlayerButtons.Jump | PlayerButtons.Fire)) != 0 && Now.IntroLeft > 30 ? 30 : Now.IntroLeft - 1;
            Now.FreeAt = Now.Clock;
        }
        if (Now.Stage == Stage.Home && Now.Clock > Now.HomeAt + Rescue.Island + 120 && command.Pressed.HasFlag(PlayerButtons.Reload))
        {
            Sail();
            Emit(new("again", "petrel"));
            return;
        }
        if (Now.Stage == Stage.Lost)
        {
            if (Now.Clock > Now.StageAt + 90 && (command.Pressed.HasFlag(PlayerButtons.Reload) || Piloted && Now.Clock > Now.StageAt + 240)) Again();
            Move(default);
            return;
        }
        Look(command);
        Use(command);
        Story();
        Walls();
        Move(command);
        // Keep the weight of the tools in the tick state so a seek, a headless run
        // and any number of draws between ticks all produce the same movement.
        var turn = new Vector2(Sea.Wrap(Now.Walker.Yaw - Before.Walker.Yaw), Now.Walker.Pitch - Before.Walker.Pitch);
        Now.LookLag = Before.Walker.Area == Now.Walker.Area
            ? Vector2.Clamp(Before.LookLag * .81f + turn, new(-.36f), new(.36f)) : default;
        Now.Press = Math.Clamp(Before.Press + (Now.Spraying ? .105f : -.064f), 0, 1);
        Weather();
    }

    /// <summary>Back to the last place, with enough doses to go on.</summary>
    private void Again()
    {
        bool piloted = Piloted;
        Now = _saved;
        Now.Doses = Math.Max(Now.Doses, 60);
        Cargo.Take(_savedCargo!);
        Before = Now;
        Marks.Clear();
        Swash.Forget();
        Take++;
        _pilot = new();
        Piloted = piloted;
        Emit(new("again", "captain"));
    }

    private void Look(PlayerCommand command)
    {
        ref var walker = ref Now.Walker;
        float yaw = (float)command.LookX, pitch = (float)command.LookY;
        walker.Yaw = Sea.Wrap(command.AbsoluteLook ? yaw : walker.Yaw + yaw);
        walker.Pitch = Math.Clamp(command.AbsoluteLook ? pitch : walker.Pitch + pitch, -1.35f, 1.35f);
        if (walker.Down > .3f) walker.Pitch += (.25f - walker.Pitch) * .06f;
    }

    /// <summary>What the captain can reach right now.</summary>
    public enum Reach { Nothing, Case, GoOut, Bottle, Fire, GoBelow, Door, GoUp, Basket }

    public Reach Within
    {
        get
        {
            ref readonly var now = ref Now;
            if (now.Cut > 0 || now.IntroLeft > 0) return Reach.Nothing;
            var feet = now.Walker.Feet;
            return now.Stage switch
            {
                Stage.Bridge when !now.Carrying => Route.Far(feet, Route.Case) < 2.8f ? Reach.Case : Reach.Nothing,
                Stage.Bridge => Route.Far(feet with { Z = MathF.Abs(feet.Z) }, Route.WingDoor) < 1.7f ? Reach.GoOut : Reach.Nothing,
                Stage.Fire when !now.Armed => Route.Far(feet, Route.Bottle) < 1.6f ? Reach.Bottle : Reach.Nothing,
                Stage.Fire => Burning >= 0 ? Reach.Fire : now.Fires[2].Heat <= 0 && Route.Far(feet, Route.Hut) < 1.5f ? Reach.GoBelow : Reach.Nothing,
                Stage.Hold when now.Door < 1 => Route.Far(feet, Route.Bulkhead) < 1.5f ? Reach.Door : Reach.Nothing,
                Stage.Hold => feet.Y > 4 && Route.Far(feet, Route.Ladder) < 1.7f ? Reach.GoUp : Reach.Nothing,
                Stage.Bow => now.BasketDown && Route.Far(feet, Route.Circle) < 2 ? Reach.Basket : Reach.Nothing,
                _ => Reach.Nothing
            };
        }
    }

    /// <summary>The fire that the captain stands before, or -1.</summary>
    public int Burning
    {
        get
        {
            for (int i = 0; i < Fires.Count; i++)
                if (Now.Fires[i].Heat > 0 && Route.Fires[i].X - Now.Walker.Feet.X is > 0 and < 6.5f && Now.Walker.Ahead.X > .35f) return i;
            return -1;
        }
    }

    private void Use(PlayerCommand command)
    {
        ref var now = ref Now;
        now.Spraying = false;
        if (now.Cut > 0)
        {
            if (--now.Cut != 24) return;
            now.Sheet = 0;
            if (now.To == Stage.Cold) now.Walker.Enter(Area.Deck, Route.DeckDoor, .3f);
            else if (now.To == Stage.Hold) now.Walker.Enter(Area.Hold, Route.Landing, .15f);
            else now.Walker.Enter(Area.Deck, Route.Out, 0);
            Emit(new("door", now.To.ToString()));
            Begin(now.To);
            return;
        }
        var reach = Within;
        bool pressed = command.Pressed.HasFlag(PlayerButtons.Interact), held = command.Held.HasFlag(PlayerButtons.Interact) && now.Walker.Down <= 0;
        if (held && reach == Reach.Door)
        {
            if ((int)(now.Door * 6) != (int)((now.Door + Moment / Turns) * 6)) Emit(new("wheel", "bulkhead"));
            now.Door += Moment / Turns;
            if (now.Door >= 1)
            {
                (now.Door, now.DoorAt) = (1, now.Clock);
                Emit(new("open", "bulkhead"));
            }
        }
        if (held && reach == Reach.Fire)
        {
            now.Spraying = true;
            int at = Burning;
            ref var fire = ref now.Fires[at];
            fire.Heat = MathF.Max(0, fire.Heat - .36f * Moment);
            if (fire.Heat <= 0) Emit(new("out", $"fire-{at + 1}"));
        }
        if (!pressed) return;
        switch (reach)
        {
            case Reach.Case:
                now.Carrying = true;
                Emit(new("take", "medicine"));
                Say(Line.Deck);
                break;
            case Reach.Bottle:
                now.Armed = true;
                now.BottleAt = now.Clock;
                Emit(new("take", "extinguisher"));
                break;
            case Reach.GoOut: (now.To, now.Cut) = (Stage.Cold, 60); break;
            case Reach.GoBelow: (now.To, now.Cut) = (Stage.Hold, 60); break;
            case Reach.GoUp: (now.To, now.Cut) = (Stage.Open, 60); break;
            case Reach.Basket:
                now.HomeAt = now.Clock;
                now.Carrying = false;
                Begin(Stage.Home);
                Say(Line.Clipped);
                Emit(new("clip", "medicine"));
                break;
        }
    }

    private void Say(Line line)
    {
        uint bit = 1u << (int)line;
        if ((Now.Heard & bit) != 0) return;
        Now.Heard |= bit;
        (Now.Said, Now.SaidAt) = (line, Now.Clock);
        Emit(new("radio", line.ToString()));
    }

    private void Begin(Stage stage)
    {
        ref var now = ref Now;
        (now.Stage, now.StageAt) = (stage, now.Clock);
        Emit(new("stage", stage.ToString()));
        switch (stage)
        {
            case Stage.Cold: now.NextWave = now.Clock + 100; break;
            case Stage.Fallen:
                // They wait to starboard, and leave with the next roll.
                (now.SlideA, now.SlideB) = (new() { Z = 10 }, new() { Z = 9.5f });
                break;
            case Stage.Fire:
                now.BlastAt = now.Clock;
                Leave(MarkKind.Blast, new(now.Tanker.X, 26, now.Tanker.Y), 1);
                Emit(new("blast", "arcturus"));
                break;
            case Stage.Hold:
                (now.Power, now.StruckAt, now.SurgeAt) = (false, now.Clock + 50, now.Clock + 560);
                now.First = now.Second = default;
                break;
            case Stage.Open:
                now.NextWave = now.Clock + 110;
                (now.SpoutsAt, now.Spouts) = (now.Clock, now.Ship.Place);
                break;
            case Stage.Bow:
                // The last one is higher than all others and comes from ahead.
                Raise(.10f, 11, 28, 200, 90, 620);
                break;
        }
        if (stage != Stage.Home) Save();
    }

    /// <summary>Lightning falls, and thunder arrives as late as its distance asks.</summary>
    private void Weather()
    {
        ref var now = ref Now;
        var ship = now.Ship;
        for (int i = 0; i < Storm.Kept; i++)
        {
            var stroke = now.Sky[i];
            if (!Storm.Arrives(stroke, now.Clock, Before.Ship.Place, ship.Place)) continue;
            Emit(new("thunder", $"stroke-{stroke.Shape}"));
            // Close ones go through the ship.
            float near = Sea.Smooth(950, 300, Vector2.Distance(stroke.Place, ship.Place));
            if (near <= 0 || stroke.Hidden) continue;
            now.Shake = MathF.Max(now.Shake, .55f * near);
            if (now.Walker.Area == Area.Bridge) Emit(new("rattle", "windows"));
        }
        now.Unrest.Search(now.Clock, WallBearing);
        if (now.Stage == Stage.Lost) return;
        if (now.Clock == now.StruckAt)
        {
            now.Shake = 1;
            Emit(new("struck", "mast"));
        }
        float busy = now.Stage switch { Stage.Bridge => .55f, Stage.Cold => .5f, Stage.Fallen => .66f, Stage.Fire => .5f, Stage.Hold => 0, Stage.Open => .85f, Stage.Bow => now.CalmAt > 0 ? .2f : .7f, _ => .1f };
        if (Storm.Due(now.Clock, busy) is { } due) Strike(ship.Place + To(ship.Heading + due.Bearing) * (due.Far + (now.CalmAt > 0 ? 2200 : 0)), due.Power * (now.CalmAt > 0 ? .65f : 1), due.Hidden);
        if (now.IntroLeft > 0 && now.Clock is 62 or 215) Strike(ship.Place + To(ship.Heading + (now.Clock == 215 ? 2.6f : -1.9f)) * 620, 1, false);

        // Lightning behind the last wall of water shows how high it is.
        if (now.Stage == Stage.Bow && now.CalmAt == 0 && now.Clock - now.StageAt is 40 or 280 or 452)
            Strike(ship.Place - Latest(now).Way * (MathF.Max(Vector2.Dot(Latest(now).Way, ship.Place) - Latest(now).Crest, 0) + 420), 1.15f, false);
        // The waves on deck show twice: far out, and just before they come over the rail.
        if (now.Stage is Stage.Cold or Stage.Open && Latest(now).Height > 0 && (Passes(26) || Passes(62))) Strike(ship.Place - Latest(now).Way * 700, 1, false);
        bool Passes(float left) => Vector2.Dot(Latest(Now).Way, Now.Ship.Place) - Latest(Now).Crest < left && Vector2.Dot(Latest(Before).Way, Before.Ship.Place) - Latest(Before).Crest >= left;

        static Vector2 To(float angle) => new(Sea.Cos(angle), Sea.Sin(angle));
    }

    private void Strike(Vector2 place, float power, bool hidden)
    {
        Now.Struck++;
        Now.Sky[Now.Struck % Storm.Kept] = new(Now.Clock, place, power, Now.Struck, hidden);
    }

    /// <summary>The story follows the captain. Each place begins where they step into it.</summary>
    private void Story()
    {
        ref var now = ref Now;
        var feet = now.Walker.Feet;
        int since = now.Clock - now.StageAt;
        if (now.Clock == 40) Say(Line.Island);
        switch (now.Stage)
        {
            case Stage.Bridge:
                if (now.IntroLeft <= 0 && !now.Carrying && now.Clock > now.SaidAt + 330) Say(Line.Take);
                break;
            case Stage.Cold:
                // The way back is gone.
                if (feet.X > -40.5f && Before.Walker.Feet.X <= -40.5f && (now.Heard & 1u << (int)Line.Stairs) == 0) Cargo.Shed(0, Plan.Rows - 1);
                if (feet.X > -36) Say(Line.Stairs);
                if (feet.Y > 12.3f) Begin(Stage.Fallen);
                break;
            case Stage.Fallen:
                now.Tanker = Tanker.Beside(now.Ship, since * Moment);
                if (feet.Z < 6 && since > 120) Say(Line.Mayday);
                if (feet.X > -16.5f) Say(Line.Slide);
                if (feet.X > Route.Lane && feet.Z < -12.3f) Begin(Stage.Fire);
                break;
            case Stage.Fire:
                if (now.ShockAt == 0 && since * Moment * Storm.Sound >= Vector2.Distance(now.Ship.Place, now.Tanker))
                {
                    // The blast reaches the ship as late as sound does.
                    now.ShockAt = now.Clock;
                    now.Shake = 1;
                    for (int i = 0; i < Fires.Count; i++) Ignite(i, Fires.First(i));
                    for (int r = 0; r < 3; r++) Cargo.Shed(6, r);
                    Emit(new("shock", "petrel"));
                    Say(Line.Blast);
                }
                if (now.BurstAt == 0 && feet.X > 17.4f)
                {
                    // A tank behind the captain goes up.
                    now.BurstAt = now.Clock;
                    now.Shake = 1;
                    now.Walker.Speed += new Vector2(7, 0);
                    Leave(MarkKind.Burst, now.Ship.World(new(9.5f, 14.5f, -14.5f)), 1);
                    Cargo.Shed(4, 0);
                    Emit(new("burst", "tank"));
                }
                for (int i = 0; i < Fires.Count; i++) if (now.Fires[i].Heat > 0 && now.Fires[i].Wet == now.Clock) Emit(new("hiss", $"fire-{i + 1}"));
                if (now.ShockAt > 0 && now.Fires[2].Heat <= 0) Say(Line.Below);
                break;
            case Stage.Hold:
                if (since == 110) Say(Line.Strike);
                if (now.DoorAt > 0) Say(Line.Door);
                if (now.Clock > now.SurgeAt - 150) Say(Line.Surge);
                break;
            case Stage.Open:
                now.Spouts = now.Ship.Place;
                if (since > 60 * 9) Say(Line.Spout);
                if (feet.X > 77.15f) Begin(Stage.Bow);
                break;
            case Stage.Bow:
                if (since == 1) Say(Line.Last);
                if (now.CalmAt == 0 && since > 60 && WaveIn > 90)
                {
                    now.CalmAt = now.Clock;
                    Say(Line.Rescue);
                    Emit(new("calm", "sea"));
                }
                if (now.BasketDown) Say(Line.Basket);
                break;
            case Stage.Home:
                // The machines have power again, and the ship shines while the helicopter leaves.
                if (since == Rescue.Leaves - 20) now.Power = true;
                if (since != Rescue.Island) break;
                // The picture leaves the ship. Off the island she lies in the lee.
                (now.Ship.Place, now.Lee) = (new(3560, 210), Sea.Sheltered);
                Say(Line.Thanks);
                Emit(new("home", "medicine"));
                break;
        }
        if (now.CalmAt > 0) now.Strength = MathF.Max(.45f, now.Strength - .045f * Moment);
        // The wreck of the tanker lies in the wind of the ship and keeps the worst of the sea off the fires.
        else now.Strength += Math.Clamp((now.Stage == Stage.Fire || now.Stage == Stage.Fallen && feet.X > -11 ? .5f : 1) - now.Strength, -.13f * Moment, .13f * Moment);
        now.Light += Math.Clamp(MathF.Min((float)now.Stage, (float)Stage.Home) + (now.CalmAt > 0 && now.Stage == Stage.Bow ? .6f : 0) - now.Light, -.4f * Moment, .4f * Moment);
    }

    private void Ignite(int slot, float heat)
    {
        Now.Fires[slot] = new() { Heat = heat, At = Now.Clock };
        Leave(MarkKind.Bang, Now.Ship.World(Route.Fires[slot]), 1);
        Emit(new("ignite", $"fire-{slot + 1}"));
    }

    /// <summary>A wall of water that meets the ship after some seconds. It comes from an angle off her bow, with starboard positive.</summary>
    private void Raise(float from, float seconds, float height, float wavelength, float length, float width)
    {
        ref var now = ref Now;
        float bearing = now.Ship.Heading + from;
        Vector2 way = -new Vector2(Sea.Cos(bearing), Sea.Sin(bearing)), meets = now.Ship.Place + now.Ship.Way * (now.Ship.Ahead * seconds);
        var wall = new Rogue(way, wavelength, height, 0, way.X * meets.Y - way.Y * meets.X, length, width);
        now.Waves++;
        Latest(ref now) = wall with { Crest = Vector2.Dot(way, meets) - wall.Speed * seconds };
        Emit(new("wave-call", $"wave-{now.Waves}"));
    }

    /// <summary>The wave that was called last. Two take turns, so that one can roll away while the next one comes.</summary>
    private static ref Rogue Latest(ref Crossing now) => ref (now.Waves & 1) == 0 ? ref now.First : ref now.Second;
    private static Rogue Latest(Crossing now) => Latest(ref now);

    private void Walls()
    {
        ref var now = ref Now;
        Run(ref now.First, now.Ship);
        Run(ref now.Second, now.Ship);
        static void Run(ref Rogue wall, in Ship ship)
        {
            if (wall.Height <= 0) return;
            wall = wall.After(Moment);
            if (wall.Crest - Vector2.Dot(wall.Way, ship.Place) > 1100) wall = default;
        }
        if (now.Cut > 0) return;
        if (now.Stage == Stage.Hold && now.Clock >= now.SurgeAt + Bilge.Every - 1) now.SurgeAt += Bilge.Every;
        if (now.Clock < now.NextWave) return;
        if (now.Stage == Stage.Cold && now.Walker.Feet.Y < 10.3f)
        {
            Raise(.95f, 5, 12, 112, 42, 420);
            now.NextWave = now.Clock + 60 * 11;
            Say(Line.FirstWave);
        }
        if (now.Stage == Stage.Open && now.Walker.Feet.X < 70)
        {
            Raise(1.25f, 4.6f, 13, 112, 42, 420);
            now.NextWave = now.Clock + 60 * 8;
            Say(Line.Open);
        }
    }

    /// <summary>Seconds until water reaches the captain, or a big number. On the stairs and between the stacks nobody has to care.</summary>
    public float WaveIn
    {
        get
        {
            ref readonly var now = ref Now;
            var feet = now.Walker.Feet;
            if (now.Cut > 0 || now.Stage is Stage.Home or Stage.Lost) return 99;
            if (now.Walker.Area == Area.Hold)
            {
                float left = (now.SurgeAt - now.Clock) * Moment + (Bilge.Front - feet.X) / Bilge.Speed;
                if (left < -.6f) left += Bilge.Every * Moment;
                return feet.Y > 1 || left > 6 ? 99 : left;
            }
            if (now.Walker.Area == Area.Bridge || now.Stage is Stage.Fallen or Stage.Fire || now.Stage == Stage.Cold && feet.Y > 10.8f) return 99;
            // Its front is so steep that the water is there before the crest.
            return Until(Latest(now), feet) - (now.Stage == Stage.Bow ? 1 : 0);
        }
    }

    private float Until(in Rogue wall, Vector3 local)
    {
        if (wall.Height <= 0) return 99;
        var at = Now.Ship.World(local);
        float left = (Vector2.Dot(wall.Way, new(at.X, at.Z)) - wall.Crest) / (wall.Speed + 1);
        return left > -1.2f ? left : 99;
    }

    /// <summary>Bearing from the bow to the last wall of water while it comes, or NaN.</summary>
    public float WallBearing
    {
        get
        {
            if (Now.Stage != Stage.Bow || Now.CalmAt > 0) return float.NaN;
            var wall = Latest(Now);
            return Sea.Wrap(Sea.Angle(-wall.Way.Y, -wall.Way.X) - Now.Ship.Heading);
        }
    }

    private void Move(PlayerCommand command)
    {
        ref var now = ref Now;
        var sea = Waves;
        // On the third and fourth hatch the ship rolls worst, but never so far that she looks like a toy. The wind of a waterspout leans her away from it.
        float list = now.Stage == Stage.Fallen ? .20f * Sea.Smooth(.30f, .17f, MathF.Abs(now.Ship.Heel)) * Sea.Sin((now.Clock - now.StageAt) * Moment * Sea.Turn / 12.6f - .6f) : 0, blown = 0;
        if (now.SpoutsAt > 0)
            for (int i = 0; i < Spouts.Count; i++) blown = MathF.Max(blown, Spouts.Wind(Vector2.Distance(Spouts.Place(i, now), now.Ship.Place + now.Ship.Way * 50)));
        now.Lever = now.Stage == Stage.Home && now.Clock > now.HomeAt + Rescue.Island ? .3f : .85f;
        now.Wheel += (Autopilot.Steer(now.Ship, WallBearing) - now.Wheel) * .07f;
        now.Ship.Advance(new(now.Lever, now.Wheel), sea, list + blown * .08f, 1);
        float green = Math.Clamp((now.Ship.BowDepth - 17) * .16f, 0, 1.2f);
        Cargo.Advance(now.Ship, Before.Ship, sea);
        Swash.Advance(now.Ship, sea);

        if (Before.Ship.BowDepth < 11 && now.Ship.BowDepth >= 11 && now.Ship.BowSpeed > 1.5f)
        {
            // The bow goes in and throws water to both sides.
            (now.BowAt, now.Bow, now.Green) = (now.Clock, Math.Clamp(now.Ship.BowSpeed / 7, .4f, 1.5f), false);
            Leave(MarkKind.Slam, now.Ship.World(new(103, 11, 0)), now.Bow, new(now.Ship.Way.X, 0, now.Ship.Way.Y));
        }
        if (Before.Ship.BowDepth < 16 && now.Ship.BowDepth >= 16)
        {
            Emit(new("slam", "bow"));
            now.Shake = MathF.Max(now.Shake, .5f);
            now.Green = true;
        }
        bool bridge = now.Walker.Area == Area.Bridge;
        // Water on the bridge windows: what the gale carries there from the bow.
        float hit = 0;
        if (now.Green && now.Clock - now.BowAt == Spray)
        {
            hit = Math.Clamp(.45f + .4f * now.Bow, .5f, 1);
            if (bridge) Emit(new("spray", "bow"));
        }
        if (bridge && hit > .05f) (now.SheetAt, now.SheetPower) = (now.Clock, hit);
        now.Sheet = MathF.Max(now.Sheet - (bridge ? .30f : .55f) * Moment, bridge ? hit : 0);
        // Waves that run into her sides climb them.
        var earlier = SeaOf(Before);
        for (int i = 0; i < 8; i++)
        {
            float x = -78 + 42 * (i / 2) + 16 * Plan.Chance(now.Clock / 90, i), s = i % 2 * 2 - 1;
            bool burning = now.Stage == Stage.Fire && s < 0 && x is > -10 and < 40;
            var at = now.Ship.World(new(x, 0, Plan.Half * s));
            float over = Sea.Height(new(at.X, at.Z), sea) - at.Y, high = burning ? 3.6f : 5;
            if (over < high) continue;
            at = Before.Ship.World(new(x, 0, Plan.Half * s));
            float before = Sea.Height(new(at.X, at.Z), earlier) - at.Y, speed = (over - before) / Moment;
            if (before >= high || speed < 2.5f) continue;
            float size = Math.Clamp(speed / 6, .4f, 1.4f);
            if (burning)
            {
                // The stacks above lean out here and keep most of it off the walk. What gets in beats the flames down.
                size *= .2f;
                for (int f = 0; f < Fires.Count; f++)
                    if (now.Fires[f].Heat > 0 && MathF.Abs(Route.Fires[f].X - x) < 11 && now.Clock > now.Fires[f].Wet + 150) now.Fires[f].Wet = now.Clock + 45;
            }
            Leave(MarkKind.Side, now.Ship.World(new(x, 5.5f, (Plan.Half + .5f) * s)), size, new(now.Ship.Beam.X * s, 0, now.Ship.Beam.Y * s));
            if (speed > 4.4f) Emit(new("slap", s < 0 ? "port" : "starboard"));
        }
        now.Shake = MathF.Max(0, now.Shake - .9f * Moment);
        now.Unrest.Advance(now.Ship, Before.Ship, MathF.Max(0, now.Shake - Before.Shake), out int knocks);
        if (bridge)
            for (int i = 0; i < Unrest.Rovers; i++)
                if ((knocks >> i & 1) != 0) Emit(new("knock", i.ToString()));
        foreach (var blow in Cargo.Blows)
        {
            Leave(blow.Kind switch { BlowKind.Snap => MarkKind.Snap, BlowKind.Bang => MarkKind.Bang, _ => MarkKind.Splash }, blow.At, blow.Size);
            Emit(new(blow.Kind switch { BlowKind.Snap => "snap", BlowKind.Bang => "bang", _ => "splash" }, "container"));
        }
        if (now.Stage is Stage.Fallen or Stage.Fire) Slide();
        if (now.Cut > 0 || now.IntroLeft > 0 || now.Stage == Stage.Home) return;

        ref var walker = ref now.Walker;
        Span<Block> moving = stackalloc Block[Fires.Count + 3];
        int count = 0;
        if (now.Stage is Stage.Fallen or Stage.Fire)
            for (int i = 0; i < 2; i++)
            {
                var (x, z) = (i == 0 ? Route.FirstSlide : Route.SecondSlide, (i == 0 ? now.SlideA : now.SlideB).Z);
                moving[count++] = new(x - Route.SlideHalf, z - 1.22f, x + Route.SlideHalf, z + 1.22f, Plan.Hatch, Plan.Hatch + 2.6f);
            }
        for (int i = 0; i < Fires.Count; i++)
            if (now.Fires[i].Heat > 0 && now.Stage == Stage.Fire) moving[count++] = new(Route.Fires[i].X - 1.5f, -16, Route.Fires[i].X + 30, -12, Plan.Deck, Plan.Hatch);
        if (now.Door < 1) moving[count++] = new(41.9f, 2, 42.1f, 4, 0, 3);
        bool busy = command.Held.HasFlag(PlayerButtons.Interact) && Within == Reach.Door;
        walker.Walk(busy ? default : new((float)command.MoveX, (float)command.MoveY), command.Held.HasFlag(PlayerButtons.Sprint), (command.Held & (PlayerButtons.Jump | PlayerButtons.Fire)) != 0,
            new(-Sea.Sin(now.Ship.BowUp), now.Ship.Push), walker.Area == Area.Hold && walker.Feet.Y < .3f ? Bilge.Level(now) : 0, moving[..count]);
        if ((int)(walker.Stride / .85f) != (int)(Before.Walker.Stride / .85f)) Emit(new("step", walker.Area == Area.Hold && walker.Feet.Y < .3f ? "water" : walker.Area.ToString()));
        Wash();
    }

    /// <summary>Two containers are loose on the fourth hatch. They run downhill whenever the ship rolls.</summary>
    private void Slide()
    {
        ref var now = ref Now;
        Run(ref now.SlideA, .050f, 2.3f, Route.FirstSlide, "first", now.Ship.Push);
        Run(ref now.SlideB, .075f, 1.9f, Route.SecondSlide, "second", now.Ship.Push);
        void Run(ref Slider box, float stick, float ease, float x, string name, float pull)
        {
            // At rest it needs more of a push, and the kerb holds it on the low side.
            if (box.Speed == 0 && (MathF.Abs(pull) < stick * 1.4f || MathF.Abs(box.Z) >= Slider.End && pull * box.Z > 0)) return;
            float slow = stick * Sea.Gravity * ease * Moment, fast = box.Speed + pull * Sea.Gravity * ease * Moment;
            float before = box.Speed;
            box.Speed = fast > slow ? fast - slow : fast < -slow ? fast + slow : 0;
            if (before == 0 && box.Speed != 0) Emit(new("slide", name));
            box.Z += box.Speed * Moment;
            if (MathF.Abs(box.Z) > Slider.End)
            {
                if (MathF.Abs(box.Speed) > 1.5f)
                {
                    Leave(MarkKind.Bang, Now.Ship.World(new(x, Plan.Hatch + .2f, MathF.Sign(box.Z) * 12)), .8f);
                    Emit(new("stop", name));
                    Now.Shake = MathF.Max(Now.Shake, .35f);
                }
                box.Speed = MathF.Abs(box.Speed) > 1.5f ? box.Speed * -.12f : 0;
                box.Z = MathF.CopySign(Slider.End, box.Z);
            }
            // Whoever stands in its way is thrown into the nearest safe lane.
            ref var walker = ref Now.Walker;
            if (walker.Down > 0 || MathF.Abs(box.Speed) < 1.2f || MathF.Abs(walker.Feet.X - x) > Route.SlideHalf + .25f || MathF.Abs(walker.Feet.Z - box.Z) > 1.22f + .45f || walker.Feet.Z < -12) return;
            float lane = x == Route.FirstSlide && walker.Feet.X < x ? -13.3f : Route.Lane;
            Hurt("hit", 20, new((lane - walker.Feet.X) * 2.4f, box.Speed * .7f));
        }
    }

    /// <summary>Water that reaches the captain takes away everybody who does not hold on.</summary>
    private void Wash()
    {
        ref var now = ref Now;
        ref var walker = ref now.Walker;
        var feet = walker.Feet;
        var wall = Latest(now);
        // A wave breaks over the rail a moment before it gets to the captain.
        if (walker.OnDeck && now.Stage != Stage.Bow && now.Clock - now.RailAt > 150 && WaveIn < 4 && Until(wall, new(feet.X, Plan.Deck, 16.4f)) < .35f)
        {
            now.RailAt = now.Clock;
            Leave(now.Stage == Stage.Cold ? MarkKind.Rail : MarkKind.Over, now.Ship.World(new(feet.X, Plan.Deck - .5f, 16.4f)), 1, new(-now.Ship.Beam.X, 0, -now.Ship.Beam.Y));
        }
        int wave = walker.Area == Area.Hold ? 10000 + now.SurgeAt : now.Waves;
        if (walker.Down > 0 || now.Served == wave || WaveIn > (walker.Area == Area.Hold ? .05f : now.Stage switch { Stage.Cold => .45f, Stage.Bow => 1.5f, _ => .15f })) return;
        if (now.Stage == Stage.Bow && now.Ship.World(feet) is var at && Sea.Height(new(at.X, at.Z), Waves) < at.Y + .7f) return;
        now.Served = wave;
        if (walker.Area == Area.Hold)
        {
            Emit(new("surge", "hold"));
            now.Shake = MathF.Max(now.Shake, .4f);
            if (!walker.Holding) Hurt("swept", 10, new(-6.5f, 0));
            else (now.SheetAt, now.SheetPower) = (now.Clock, .3f);
            return;
        }
        now.Sheet = 1;
        (now.SheetAt, now.SheetPower) = (now.Clock, .62f);
        now.Shake = MathF.Max(now.Shake, .7f);
        if (walker.Holding)
        {
            Emit(new("drenched", "captain"));
            return;
        }
        Hurt("swept", 20, now.Stage switch { Stage.Cold => new(-7.5f, 1.5f), Stage.Open => new(-3.5f, -8), _ => new(-8, 1) });
    }

    /// <summary>The captain falls, and glass breaks in the case.</summary>
    private void Hurt(string what, int doses, Vector2 push)
    {
        ref var now = ref Now;
        now.Walker.Fall(push);
        now.Shake = 1;
        now.Falls++;
        (now.Dropped, now.DroppedAt) = (Math.Min(doses, now.Doses), now.Clock);
        now.Doses -= now.Dropped;
        Emit(new(what, "captain"));
        if (now.Doses > 0) return;
        (now.Stage, now.StageAt) = (Stage.Lost, now.Clock);
        Emit(new("lost", "medicine"));
    }

    public override JsonObject State
    {
        get
        {
            static float R(float v, int digits = 2) => MathF.Round(v, digits) + 0f;
            ref readonly var now = ref Now;
            return new()
            {
                ["crossing"] = new JsonObject { ["clock"] = now.Clock, ["stage"] = now.Stage.ToString(), ["piloted"] = Piloted, ["radio"] = now.Said.ToString(), ["waves"] = now.Waves, ["strokes"] = now.Struck },
                ["ship"] = new JsonObject
                {
                    ["x"] = R(now.Ship.Place.X), ["z"] = R(now.Ship.Place.Y), ["y"] = R(now.Ship.Height), ["heading"] = R(now.Ship.Heading, 3), ["heel"] = R(now.Ship.Heel, 3), ["trim"] = R(now.Ship.BowUp, 3), ["speed"] = R(now.Ship.Ahead)
                },
                ["captain"] = new JsonObject
                {
                    ["area"] = now.Walker.Area.ToString(), ["x"] = R(now.Walker.Feet.X), ["y"] = R(now.Walker.Feet.Y), ["z"] = R(now.Walker.Feet.Z), ["yaw"] = R(now.Walker.Yaw), ["reach"] = Within.ToString(), ["holding"] = now.Walker.Holding
                },
                ["medicine"] = new JsonObject { ["carried"] = now.Carrying, ["doses"] = now.Doses, ["falls"] = now.Falls },
                ["deck"] = new JsonObject
                {
                    ["aboard"] = Cargo.Aboard, ["loose"] = Cargo.Loose, ["first"] = R(now.SlideA.Z), ["second"] = R(now.SlideB.Z), ["heat"] = R(now.Fires[0].Heat + now.Fires[1].Heat + now.Fires[2].Heat, 3), ["door"] = R(now.Door)
                },
                ["unrest"] = new JsonObject { ["lamp"] = R(now.Unrest.Lamp.Lean.X, 3), ["sway"] = R(now.Unrest.Sway.Z, 3), ["flask"] = R(now.Unrest.Loose[0].At), ["beam"] = R(now.Unrest.Beam, 3) },
                ["swash"] = new JsonObject { ["up"] = R(Swash.Highest), ["down"] = R(Swash.Lowered), ["white"] = R(Swash.White, 3) }
            };
        }
    }

    private View? _view;

    /// <summary>What the crossing shows for the first time on its way. Hosts prepare these while loading.</summary>
    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        _view ??= new();
        _view.Prepare();
        // Another crossing on the same view, set down at each place.
        var scout = new ProjectGame { _view = _view, Output = Output };
        scout.Reset();
        yield return scout.Draw(is3D, aspect, 0, 1);
        foreach (var stage in Enum.GetValues<Stage>())
        {
            if (stage == Stage.Lost) continue;
            scout.Visit(stage);
            // Every kind of water and fire, old enough that all of it is in the air.
            if (stage == Stage.Fire) foreach (var kind in Enum.GetValues<MarkKind>()) scout.Marks.Add(new(++scout._marks, scout.Now.Clock - 60, kind, scout.Now.Ship.World(new(60, 14, -30)), new(0, 0, -1), 1));
            yield return scout.Draw(is3D, aspect, 0, 1);
            yield return scout.Draw(is3D, aspect, 0, 1);
        }
        _view.Forget();
    }

    /// <summary>Sets the captain down at a place as if they had walked there.</summary>
    private void Visit(Stage stage)
    {
        ref var now = ref Now;
        (now.IntroLeft, now.Clock, now.Carrying, now.Light, now.Sheet) = (0, 2000 * (int)stage + 1000, true, (float)stage, .4f);
        var (area, feet) = stage switch
        {
            Stage.Bridge => (Area.Bridge, Route.Start), Stage.Cold => (Area.Deck, Route.DeckDoor), Stage.Fallen => (Area.Deck, new(-20.9f, Plan.Hatch + .15f, 4)), Stage.Fire => (Area.Deck, new(4, Plan.Deck, -14)),
            Stage.Hold => (Area.Hold, Route.Landing), Stage.Open => (Area.Deck, Route.Out), _ => (Area.Deck, new Vector3(82, Plan.Fore, 0))
        };
        now.Walker.Enter(area, feet, 0);
        now.Tanker = Tanker.Beside(now.Ship, 60);
        Begin(stage);
        (now.StageAt, now.Armed, now.Spraying) = (now.Clock - 200, stage == Stage.Fire, stage == Stage.Fire);
        if (stage == Stage.Fire) for (int i = 0; i < Fires.Count; i++) now.Fires[i] = new() { Heat = .8f, At = now.Clock - 100 };
        if (stage == Stage.Open) now.SpoutsAt = now.Clock - 900;
        if (stage >= Stage.Bow) (now.CalmAt, now.Second) = (now.Clock - Rescue.Down - 100, default);
        if (stage == Stage.Home) (now.HomeAt, now.Ship.Place, now.Lee) = (now.Clock - Rescue.Island - 200, new(3560, 210), Sea.Sheltered);
        Before = now;
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, blend, aspect);
}
