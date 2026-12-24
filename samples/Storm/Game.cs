using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The crossing. An autopilot sails the MV Petrel to an island through a hurricane, and her captain is on foot to keep the
/// relief containers on board: lashings work loose, debris burns, the power fails, and waves come over the rail.
/// </summary>
public sealed partial class ProjectGame : CommandGame
{
    private const float Moment = 1 / 60f;
    /// <summary>Ticks that the water of a bow in a wave needs to the first stack and to the bridge.</summary>
    private const int Spray = 176;

    public override string Title => "The Storm";
    public override string BindingId => "mantis.storm.3";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Use";
    public override CommandBindings Bindings { get; } = CommandBindings.Default.Remap("KeyE", "KeyF", swap: true);
    /// <summary>Lashings below this can be made fast again.</summary>
    public const float Slack = .62f;
    /// <summary>Seconds of work for one side of a bay and for the breaker.</summary>
    public const float Pull = 1.3f, Close = 1.4f;

    /// <summary>A player can sail again from the last screen. The demo sails once.</summary>
    public override bool IsComplete => Now.Stage == Stage.Home && Piloted && Now.Clock > Now.HomeAt + 1500;
    public override bool Succeeded => Now.Stage == Stage.Home;

    /// <summary>One key at the start lets the game play itself for the whole crossing.</summary>
    public override Replay<PlayerCommand> CommandReplay { get; } = new([
        new(1, new(Pressed: PlayerButtons.Use, Held: PlayerButtons.Use)), new(2, new(Released: PlayerButtons.Use)), new(30000, default)]);

    public Crossing Now, Before;
    public Cargo Cargo { get; } = new();
    private readonly Pilot _pilot = new();
    private readonly float[] _gale = new float[Plan.Bays];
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
    public static SeaState SeaOf(in Crossing now) => new(now.Clock * Moment, 1, now.First, now.Second);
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
            IntroLeft = Crossing.Intro, Hull = 100, Power = true, Lever = .85f,
            Ship = new() { Ahead = 11, Engine = .85f, Place = new(-60, 0) },
            Walker = new() { Feet = Walker.Start }, Unrest = Unrest.Start()
        };
        Cargo.Load();
        Piloted = false;
        // Let the ship find her place on the waves first.
        for (int i = -360; i < 0; i++)
        {
            var place = Now.Ship.Place;
            Now.Ship.Advance(new(.85f, 0), new SeaState(i * Moment, 1, default, default), 0, 1);
            (Now.Ship.Place, Now.Ship.Heading, Now.Ship.Turning) = (place, 0, 0);
        }
        Before = Now;
        Marks.Clear();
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
        if (Now.IntroLeft > 0) Now.IntroLeft = (command.Pressed & (PlayerButtons.Interact | PlayerButtons.Jump | PlayerButtons.Fire)) != 0 && Now.IntroLeft > 30 ? 30 : Now.IntroLeft - 1;
        if (Now.Stage == Stage.Home && Now.Clock > Now.HomeAt + 600 && command.Pressed.HasFlag(PlayerButtons.Reload))
        {
            Sail();
            Emit(new("again", "petrel"));
            return;
        }
        if (Now.Stage == Stage.Lost)
        {
            if (Now.Clock > Now.StageAt + 90 && (command.Pressed.HasFlag(PlayerButtons.Reload) || Piloted && Now.Clock > Now.StageAt + 240)) Again();
            Move(default, default);
            return;
        }

        Look(command);
        Use(command);
        Story();
        Walls();
        Move(command, Steer());
        Weather();
        Danger();
    }

    /// <summary>Back to the last checkpoint.</summary>
    private void Again()
    {
        bool piloted = Piloted;
        Now = _saved;
        // The pumps have had some time, so that nobody is stuck with a hull that cannot make it.
        Now.Hull = MathF.Max(Now.Hull, 45);
        Cargo.Take(_savedCargo!);
        Before = Now;
        Marks.Clear();
        Take++;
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

    private Orders Steer()
    {
        ref var now = ref Now;
        if (now.Stage == Stage.Home)
        {
            // The pilot of the harbour brings her in.
            var to = Harbour.Berth - now.Ship.Place;
            float off = Sea.Wrap(Sea.Angle(to.Y, to.X) - now.Ship.Heading);
            now.Wheel += (Math.Clamp(off * 2 - now.Ship.Turning * 25, -1, 1) - now.Wheel) * .05f;
            now.Lever = to.Length() > 170 ? .42f : -.12f;
            return new(now.Lever, now.Wheel);
        }
        // Without power the rudder stays hard over, and the engine only turns over.
        if (!now.Power) return new(.18f, now.Drift);
        now.Wheel += (Autopilot.Steer(this, ref now) - now.Wheel) * .07f;
        now.Lever = MathF.Min(now.Lever + .45f * Moment, .95f);
        return new(now.Lever, now.Wheel);
    }

    /// <summary>What the captain can reach right now.</summary>
    public enum Reach { Nothing, GoOut, GoIn, Breaker, Lashing, Fire }

    public Reach Within
    {
        get
        {
            ref readonly var w = ref Now.Walker;
            if (Now.Cut > 0 || Now.IntroLeft > 0 || Now.Stage is Stage.Home or Stage.Lost) return Reach.Nothing;
            static bool Near(Vector3 a, Vector3 b, float r) => Vector2.DistanceSquared(new(a.X, a.Z), new(b.X, b.Z)) < r * r;
            if (!w.OnDeck) return Near(w.Feet with { Z = MathF.Abs(w.Feet.Z) }, Walker.WingDoor, 1.7f) ? Reach.GoOut : Reach.Nothing;
            if (!Now.Power && Near(w.Feet, Walker.Breaker, 1.7f)) return Reach.Breaker;
            if (Burning >= 0) return Reach.Fire;
            if (Near(w.Feet, Walker.DeckDoor, 1.2f)) return Reach.GoIn;
            return MathF.Abs(w.Feet.Z) > 12.4f && Cargo.Weakest(Bay, Side) < Slack ? Reach.Lashing : Reach.Nothing;
        }
    }

    /// <summary>The bay and the side of the ship where the captain stands.</summary>
    public int Bay => Math.Clamp((int)MathF.Floor((Now.Walker.Feet.X + 49) / 14.2f + .5f), 0, Plan.Bays - 1);
    public int Side => Now.Walker.Feet.Z < 0 ? -1 : 1;

    /// <summary>The fire that the captain stands before, or -1.</summary>
    public int Burning
    {
        get
        {
            for (int i = 0; i < Fires.Count; i++)
            {
                ref readonly var fire = ref Now.Fires[i];
                if (fire.Heat <= 0) continue;
                Vector2 to = new(fire.Place.X - Now.Walker.Feet.X, fire.Place.Z - Now.Walker.Feet.Z);
                if (to.LengthSquared() < 5.5f * 5.5f && Vector2.Dot(Vector2.Normalize(to), Now.Walker.Ahead) > .35f) return i;
            }
            return -1;
        }
    }

    private void Use(PlayerCommand command)
    {
        ref var now = ref Now;
        ref var walker = ref now.Walker;
        now.Spraying = false;
        if (now.Cut > 0)
        {
            if (--now.Cut == 24)
            {
                (walker.OnDeck, walker.Speed, walker.Down) = (now.To == CutTo.Deck, default, 0);
                walker.Feet = now.To == CutTo.Deck ? Walker.DeckDoor : Walker.WingDoor;
                (walker.Yaw, walker.Pitch) = (now.To == CutTo.Bridge ? -2 : 0, 0);
                now.Sheet = 0;
                if (now.To == CutTo.Deck) (now.NextWave, now.Waves) = (now.Clock + (now.Power ? 420 : 300), 0);
                else now.Falls = 0;
                Emit(new("door", now.To.ToString()));
            }
            return;
        }
        var reach = Within;
        bool pressed = command.Pressed.HasFlag(PlayerButtons.Interact), held = command.Held.HasFlag(PlayerButtons.Interact) && walker.Down <= 0;
        if (reach != Reach.Breaker || !held) now.Breaker = 0;
        if (reach != Reach.Lashing || !held) now.Winch = 0;
        if (held) Work(reach);
        if (!pressed) return;
        if (reach == Reach.GoOut) (now.To, now.Cut) = (CutTo.Deck, 60);
        if (reach == Reach.GoIn) (now.To, now.Cut) = (CutTo.Bridge, 60);
    }

    /// <summary>What takes a while, as long as the captain keeps at it.</summary>
    private void Work(Reach reach)
    {
        ref var now = ref Now;
        switch (reach)
        {
            case Reach.Breaker:
                now.Breaker += Moment;
                if (now.Breaker < Close) return;
                (now.Power, now.PowerAt) = (true, now.Clock);
                Emit(new("power", "breaker"));
                Say(Line.Power);
                break;
            case Reach.Lashing:
                if ((int)(now.Winch * 4) != (int)((now.Winch + Moment) * 4)) Emit(new("winch", "lashing"));
                now.Winch += Moment;
                if (now.Winch < Pull) return;
                now.Winch = 0;
                now.Fastened++;
                Cargo.Fasten(Bay, Side);
                Emit(new("fast", $"bay-{Bay + 1}"));
                break;
            case Reach.Fire:
                now.Spraying = true;
                ref var fire = ref now.Fires[Burning];
                fire.Heat -= .30f * Moment;
                if (fire.Heat > 0) return;
                fire.Heat = 0;
                Emit(new("out", $"bay-{fire.Bay + 1}"));
                Say(Line.Out);
                break;
        }
    }

    private void Ignite(int slot, int bay, int side, float heat)
    {
        Now.Fires[slot] = new() { Bay = Math.Clamp(bay, 0, 7), Side = side, Heat = heat, At = Now.Clock };
        Leave(MarkKind.Bang, Now.Ship.World(Now.Fires[slot].Place), 1);
        Emit(new("ignite", $"bay-{bay + 1}"));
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
        (Now.Stage, Now.StageAt) = (stage, Now.Clock);
        Emit(new("stage", stage.ToString()));
        Now.Falls = 0;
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
            if (!now.Walker.OnDeck) Emit(new("rattle", "windows"));
        }
        now.Unrest.Search(now.Clock, WallBearing);
        if (now.Stage == Stage.Lost) return;
        float x = ship.Place.X, calm = Sea.Smooth(3500, 4100, x);
        float busy = now.Stage switch { Stage.Open => .55f, Stage.Wrecks => .58f, Stage.Spouts => .64f, Stage.Dark => .70f, Stage.Mouth => .64f - .36f * calm, _ => .2f };
        if (Storm.Due(now.Clock, busy) is { } due) Strike(ship.Place + To(ship.Heading + due.Bearing) * (due.Far + 2200 * calm), due.Power * (1 - .35f * calm), due.Hidden);
        if (now.IntroLeft > 0 && now.Clock is 62 or 215) Strike(ship.Place + To(ship.Heading + (now.Clock == 215 ? 2.6f : .25f)) * 620, 1, false);

        // Lightning behind a wall of water shows how high it is.
        Behind(now.First, now.FirstAt, now.Clock);
        Behind(now.Second, now.SecondAt, now.Clock);
        void Behind(in Rogue wall, int at, int clock)
        {
            if (wall.Height <= 0 || at == 0 || Now.Stage == Stage.Dark || clock - at is not (90 or 500 or 930 or 1190)) return;
            float left = Vector2.Dot(wall.Way, ship.Place) - wall.Crest;
            Strike(ship.Place - wall.Way * (MathF.Max(left, 0) + 420) + new Vector2(-wall.Way.Y, wall.Way.X) * (clock - at == 500 ? 190 : -70), 1.1f, false);
        }
        // The waves on deck show twice: far out, and just before they come over the rail.
        if (now.Walker.OnDeck && Swell(now).Height > 0 && (Passes(24) || now.Stage == Stage.Dark && Passes(70))) Strike(ship.Place - Swell(now).Way * 700, 1, false);
        bool Passes(float left) => Vector2.Dot(Swell(Now).Way, Now.Ship.Place) - Swell(Now).Crest < left && Vector2.Dot(Swell(Before).Way, Before.Ship.Place) - Swell(Before).Crest >= left;
        // Behind the nearest waterspout ahead.
        if (now.Stage != Stage.Spouts || (now.Clock - now.StageAt) % 260 != 40) return;
        float best = 700;
        Vector2 to = default;
        for (int i = 0; i < Spouts.Count; i++)
        {
            var off = Spouts.Place(i, now.Clock) - ship.Place;
            if (off.Length() is var d && d < best && Vector2.Dot(off, ship.Way) > .25f * d) (best, to) = (d, off / d);
        }
        if (best < 700) Strike(ship.Place + to * (best + 480), 1, false);

        static Vector2 To(float angle) => new(Sea.Cos(angle), Sea.Sin(angle));
    }

    private void Strike(Vector2 place, float power, bool hidden)
    {
        Now.Struck++;
        Now.Sky[Now.Struck % Storm.Kept] = new(Now.Clock, place, power, Now.Struck, hidden);
    }

    /// <summary>The stages follow the way that the ship has made.</summary>
    private void Story()
    {
        ref var now = ref Now;
        float x = now.Ship.Place.X, since = (now.Clock - now.StageAt) * Moment;
        if (now.Clock == 60) Say(Line.Island);
        if (now.Clock > 60 * 9) Say(Line.Deck);
        if (now.Walker.OnDeck && now.Cut == 0 && now.Clock > now.SaidAt + 60 * 6) Say(Line.Rail);
        if (now.FirstAt == 0 && x > 390) Raise(ref now.First, ref now.FirstAt, .52f, 27, 15, 255, Line.FirstWall);
        if (now.FirstAt > 0 && now.Clock > now.FirstAt + 60 * 36) Say(Line.AfterWall);
        if (now.Stage == Stage.Open && x > 800) { Begin(Stage.Wrecks); Say(Line.Contacts); }
        if (now.Stage == Stage.Wrecks)
        {
            if (x > 1080) Say(Line.Mayday);
            if (now.BlastAt == 0 && x > 1235)
            {
                now.BlastAt = now.Clock;
                Leave(MarkKind.Blast, new(Tanker.Place.X, 26, Tanker.Place.Y), 1);
                Emit(new("blast", "arcturus"));
                Say(Line.Blast);
            }
            if (now.ShockAt > 0 && now.Clock > now.ShockAt + 150) Say(Line.Fire);
            if (x > 1800) { Begin(Stage.Spouts); Say(Line.Spouts); }
        }
        if (now.Stage == Stage.Spouts && x > 2680)
        {
            (now.Power, now.StruckAt, now.Drift) = (false, now.Clock, now.Ship.Place.Y > Harbour.Route(x) ? -.55f : .55f);
            now.Shake = 1;
            now.First = now.Second = default;
            now.NextWave = now.Clock + 420;
            Emit(new("struck", "mast"));
            Begin(Stage.Dark);
            Say(Line.Strike);
        }
        if (now.Stage == Stage.Dark)
        {
            if (now.Walker.OnDeck && MathF.Abs(now.Walker.Feet.X - Walker.Blocks[0].X) < 16 && now.Walker.Feet.Z > 0) Say(Line.Blocked);
            if (now.Power) Begin(Stage.Mouth);
        }
        if (now.Stage == Stage.Mouth)
        {
            since = (now.Clock - now.StageAt) * Moment;
            if (now.Clock == now.StageAt + 60 * 9)
            {
                // The power comes back to a cable that the lightning has cut.
                Ignite(2, Bay < 4 ? Bay + 2 : Bay - 2, Side, .35f);
                Say(Line.Short);
            }
            if (now.SecondAt == 0 && (since > 14 && MathF.Abs(now.Ship.Heading) < .35f || since > 24)) Raise(ref now.Second, ref now.SecondAt, now.Ship.Place.Y > Harbour.Route(x) ? -.45f : .45f, 24, 16, 270, Line.SecondWall);
            if (now.SecondAt > 0 && now.Clock > now.SecondAt + 60 * 33 || x > 3700) Say(Line.Heads);
            if (x > Harbour.Gate + 95 && MathF.Abs(now.Ship.Place.Y) < 200)
            {
                now.HomeAt = now.Clock;
                Begin(Stage.Home);
                Say(Line.Welcome);
                Emit(new("home", "petrel"));
            }
        }
        if (Cargo.Aboard < Cargo.Loaded - 12) Say(Line.Lashings);
    }

    /// <summary>Meters from the advised course.</summary>
    private float Astray => MathF.Max(MathF.Abs(Now.Ship.Place.Y - Harbour.Route(Now.Ship.Place.X)), -Now.Ship.Place.X);

    /// <summary>A wall of water comes from an angle off the mean waves and meets the ship after some seconds.</summary>
    private void Raise(ref Rogue wall, ref int at, float from, float seconds, float height, float length, Line line)
    {
        at = Now.Clock;
        wall = Meet(from, seconds, height, length, 165, 620);
        Say(line);
        Emit(new("wall", line.ToString()));
    }

    private Rogue Meet(float from, float seconds, float height, float wavelength, float length, float width)
    {
        ref readonly var ship = ref Now.Ship;
        Vector2 way = -new Vector2(Sea.Cos(from), Sea.Sin(from)), moves = ship.Way * ship.Ahead, meets = ship.Place + moves * seconds;
        var wall = new Rogue(way, wavelength, height, 0, way.X * meets.Y - way.Y * meets.X, length, width);
        return wall with { Crest = Vector2.Dot(way, meets) - wall.Speed * seconds };
    }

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
        // While the captain is on deck, waves come over the side in a steady rhythm.
        if (!now.Walker.OnDeck || now.Cut > 0 || now.Stage is Stage.Home or Stage.Lost || now.Ship.Place.X > 3650 || now.Clock < now.NextWave) return;
        bool dark = !now.Power;
        // One that is higher than all others gets the sea for itself.
        if (float.IsFinite(WallBearing) || now.FirstAt == 0 && now.Ship.Place.X > 250)
        {
            now.NextWave = now.Clock + 300;
            return;
        }
        // It comes over the rail that the captain walks along.
        float side = (dark ? 1.15f : .95f) * Side;
        Swell(ref now) = Meet(now.Ship.Heading + side, 5, dark ? 11 : 12, 112, 42, 420);
        now.Waves++;
        now.NextWave = now.Clock + 60 * ((dark ? 11 : 17) + (int)((dark ? 3 : 7) * Plan.Chance(now.Waves, 77)));
        Say(Line.WaveNow);
        Emit(new("wave-call", $"wave-{now.Waves}"));
    }

    /// <summary>The wave that is meant for the captain. It borrows the place of the wall of water that is not there now.</summary>
    private static ref Rogue Swell(ref Crossing now) => ref now.Stage < Stage.Dark ? ref now.Second : ref now.First;
    private static Rogue Swell(Crossing now) => Swell(ref now);

    /// <summary>Seconds until the crest of the next wave reaches the captain on deck, or a big number.</summary>
    public float WaveIn => Now.Walker.OnDeck ? MathF.Min(Until(Now.First), Until(Now.Second)) : 99;
    /// <summary>The way in which that wave runs.</summary>
    public Vector2 WaveWay => Until(Now.First) < Until(Now.Second) ? Now.First.Way : Now.Second.Way;

    private float Until(in Rogue wall)
    {
        if (wall.Height <= 0) return 99;
        var at = Now.Ship.World(Now.Walker.Feet);
        float left = (Vector2.Dot(wall.Way, new(at.X, at.Z)) - wall.Crest) / (wall.Speed + 1);
        return left > -1.6f ? left : 99;
    }

    private void Move(PlayerCommand command, Orders orders)
    {
        ref var now = ref Now;
        var sea = Waves;
        // Flooding leans her to starboard. So does the wind of a waterspout, away from it.
        float list = (100 - now.Hull) * .0012f, swept = 0;
        Array.Clear(_gale);
        if (now.Stage is Stage.Wrecks or Stage.Spouts or Stage.Dark)
            for (int i = 0; i < Spouts.Count; i++)
            {
                var at = Spouts.Place(i, now.Clock) - now.Ship.Place;
                if (at.LengthSquared() > 300 * 300) continue;
                float along = Vector2.Dot(at, now.Ship.Way), side = Vector2.Dot(at, now.Ship.Beam);
                for (int b = 0; b < Plan.Bays; b++) _gale[b] = MathF.Max(_gale[b], Spouts.Wind(Distance(along - Plan.Bay(b), side)));
                float near = Spouts.Wind(Distance(along - Math.Clamp(along, -100, 100), side));
                swept += (side < 0 ? 1 : -1) * near;
            }
        static float Distance(float x, float z) => MathF.Sqrt(x * x + z * z);
        float green = Math.Clamp((now.Ship.BowDepth - 17) * .16f, 0, 1.2f);
        now.Ship.Advance(orders, sea, list + swept * .14f, now.Power ? 1 : .55f);
        now.Ship.Place += now.Ship.Beam * (swept * 2.2f * Moment);
        Cargo.Advance(now.Ship, Before.Ship, sea, _gale, green);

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
        int since = now.Clock - now.BowAt;
        // Water on the bridge windows: what the gale carries there from the bow, or what a spout tears up. The spout leaves enough to see it by.
        float hit = Math.Clamp(MathF.Abs(swept) * .6f - .2f, 0, .4f);
        if (now.Green && since == Spray)
        {
            hit = Math.Clamp(.45f + .4f * now.Bow, .5f, 1);
            if (!now.Walker.OnDeck) Emit(new("spray", "bow"));
        }
        if (!now.Walker.OnDeck && hit > .05f && (hit >= .45f || now.Clock - now.SheetAt > 50)) (now.SheetAt, now.SheetPower) = (now.Clock, hit);
        now.Sheet = MathF.Max(now.Sheet - (now.Walker.OnDeck ? .55f : .30f) * Moment, now.Walker.OnDeck ? 0 : hit);
        // Waves that run into her sides climb them.
        var earlier = SeaOf(Before);
        for (int i = 0; i < 8; i++)
        {
            float x = -78 + 42 * (i / 2) + 16 * Plan.Chance(now.Clock / 90, i), s = i % 2 * 2 - 1;
            var at = now.Ship.World(new(x, 0, Plan.Half * s));
            float over = Sea.Height(new(at.X, at.Z), sea) - at.Y;
            if (over < 5) continue;
            at = Before.Ship.World(new(x, 0, Plan.Half * s));
            float before = Sea.Height(new(at.X, at.Z), earlier) - at.Y, speed = (over - before) / Moment;
            if (before >= 5 || speed < 2.5f) continue;
            Leave(MarkKind.Side, now.Ship.World(new(x, 5.5f, (Plan.Half + .5f) * s)), Math.Clamp(speed / 6, .4f, 1.4f), new(now.Ship.Beam.X * s, 0, now.Ship.Beam.Y * s));
            if (speed > 4.4f) Emit(new("slap", s < 0 ? "port" : "starboard"));
        }
        now.Shake = MathF.Max(0, now.Shake - .9f * Moment);
        now.Unrest.Advance(now.Ship, Before.Ship, MathF.Max(0, now.Shake - Before.Shake), out int knocks);
        if (!now.Walker.OnDeck)
            for (int i = 0; i < Unrest.Rovers; i++)
                if ((knocks >> i & 1) != 0) Emit(new("knock", i.ToString()));
        foreach (var blow in Cargo.Blows)
        {
            if (blow.Kind == BlowKind.Hull)
            {
                now.Hull -= 7;
                now.Shake = MathF.Max(now.Shake, .8f);
            }
            Leave(blow.Kind switch { BlowKind.Snap => MarkKind.Snap, BlowKind.Bang => MarkKind.Bang, BlowKind.Splash => MarkKind.Splash, _ => MarkKind.Hull }, blow.At, blow.Size);
            Emit(new(blow.Kind switch { BlowKind.Snap => "snap", BlowKind.Bang => "bang", BlowKind.Splash => "splash", _ => "hull" }, "container"));
        }

        for (int i = 0; i < Fires.Count; i++)
        {
            ref var fire = ref now.Fires[i];
            if (fire.Heat <= 0) continue;
            fire.Heat += .017f * Moment;
            if (fire.Heat < 1) continue;
            fire.Heat = .55f;
            Cargo.Burn(fire.Bay, fire.Side);
        }

        ref var walker = ref now.Walker;
        if (now.Cut > 0 || now.IntroLeft > 0) return;
        bool busy = now.Winch > 0 || now.Breaker > 0;
        walker.Walk(busy ? default : new((float)command.MoveX, (float)command.MoveY), command.Held.HasFlag(PlayerButtons.Sprint),
            (command.Held & (PlayerButtons.Jump | PlayerButtons.Fire)) != 0, new(-Sea.Sin(now.Ship.BowUp), now.Ship.Push), now.StruckAt > 0);
        if ((int)(walker.Stride / .85f) != (int)(Before.Walker.Stride / .85f)) Emit(new("step", walker.OnDeck ? "deck" : "bridge"));
        if (!walker.OnDeck) return;
        Wash(sea);
        // Whoever stands below a stack that comes down is in its way.
        foreach (ref readonly var box in Cargo.Boxes.AsSpan(0, Cargo.Slots))
        {
            if (box.Hold != Hold.Loose || walker.Down > 0 || box.Speed.LengthSquared() < 5) continue;
            var off = Vector3.Transform(walker.Feet + new Vector3(0, 1, 0) - box.At, Quaternion.Conjugate(box.Turn));
            if (MathF.Abs(off.X) > Plan.BoxLength / 2 + .4f || MathF.Abs(off.Y) > Plan.BoxHeight / 2 + 1 || MathF.Abs(off.Z) > Plan.BoxWidth / 2 + .4f) continue;
            walker.Fall(new(walker.Feet.X < box.At.X ? -5 : 5, -2.5f * Side));
            now.Shake = 1;
            Emit(new("hit", "captain"));
        }
    }

    /// <summary>A wave that is higher than the deck takes away everybody who does not hold on.</summary>
    private void Wash(in SeaState sea)
    {
        ref var now = ref Now;
        ref var walker = ref now.Walker;
        var at = now.Ship.World(walker.Feet);
        float over = Sea.Height(new(at.X, at.Z), sea) - at.Y;
        // The wave breaks over the rail a moment before it gets to the captain.
        if (now.Clock - now.RailAt > 150 && MathF.Abs(walker.Feet.Z) > 12.6f && (WaveIn is > 0 and < 1.25f || over > -.8f))
        {
            float s = MathF.Sign(walker.Feet.Z);
            now.RailAt = now.Clock;
            Leave(MarkKind.Rail, now.Ship.World(new(walker.Feet.X, Plan.Deck - .5f, 16.4f * s)), 1, new(-now.Ship.Beam.X * s, 0, -now.Ship.Beam.Y * s));
        }
        // Between the stacks the water has lost its force.
        bool sheltered = walker.Feet.X < -55 || MathF.Abs(walker.Feet.Z) < 12.6f;
        if (over < .25f || sheltered || walker.Down > .4f || now.Sheet > .35f) return;
        bool called = WaveIn < 1.2f || over > 1.6f;
        now.Sheet = 1;
        (now.SheetAt, now.SheetPower) = (now.Clock, called ? .62f : .25f);
        now.Shake = MathF.Max(now.Shake, called ? .7f : .3f);
        // Only a wave that somebody called is strong enough to take the captain along.
        if (walker.Holding || !called)
        {
            Emit(new("drenched", "captain"));
            return;
        }
        now.Falls++;
        now.Swept++;
        Emit(new("swept", "captain"));
        // Into the ship from the windward side and then aft.
        walker.Fall(new(-7.5f, walker.Feet.Z > 0 ? 1.5f : -1.5f));
        if (now.Falls >= 4) Lose(Ending.Overboard);
    }

    /// <summary>Rocks, wrecks, fire, too much water, an empty deck and a wrong course end the crossing.</summary>
    private void Danger()
    {
        ref var now = ref Now;
        if (now.Stage is Stage.Home or Stage.Lost) return;
        Vector2 way = now.Ship.Way, beam = now.Ship.Beam;
        for (int i = 0; i < 9; i++)
        {
            float x = -100 + 25 * i, half = Cargo.Side(x);
            for (int s = -1; s <= 1; s += 2)
            {
                var at = now.Ship.Place + way * x + beam * (half * s);
                if (at.X > 3400 && Harbour.Land(at) > 0) { Lose(Ending.Aground); return; }
                if (at.X is > 1400 and < 1720 && Tanker.Distance(at) < 0) { Lose(Ending.Aground); return; }
                if (now.BlastAt > 0 && Vector2.Distance(at, Tanker.Slick) < Tanker.Oil((now.Clock - now.BlastAt) * Moment)) now.Hull -= .45f * Moment;
            }
        }
        if (now.BlastAt > 0 && now.ShockAt == 0 && (now.Clock - now.BlastAt) * Moment * Storm.Sound >= Vector2.Distance(now.Ship.Place, Tanker.Place))
        {
            // The blast reaches the ship as late as sound does.
            now.ShockAt = now.Clock;
            now.Shake = 1;
            for (int b = 2; b < Plan.Bays; b++)
                for (int r = 0; r < 4; r++) Cargo.Lashing[b * Plan.Rows + r] -= .25f;
            // Burning pieces of the tanker rain down around the captain.
            Ignite(0, Bay < 6 ? Bay + 1 : Bay - 1, Side, .42f);
            Ignite(1, Bay < 4 ? Bay + 3 : Bay - 3, Side, .30f);
            Emit(new("shock", "petrel"));
        }
        if (now.Hull <= 0) Lose(Ending.Sunk);
        else if (MathF.Abs(now.Ship.Heel) > 1.0f) Lose(Ending.Capsized);
        else if (Cargo.Aboard == 0) Lose(Ending.Empty);
        else if (Astray > 1500) Lose(Ending.Astray);
    }

    private void Lose(Ending ending)
    {
        if (Now.Stage == Stage.Lost) return;
        Now.Ending = ending;
        (Now.Stage, Now.StageAt) = (Stage.Lost, Now.Clock);
        Emit(new("lost", ending.ToString()));
    }

    /// <summary>Bearing from the bow to the wall of water that comes, or NaN.</summary>
    public float WallBearing
    {
        get
        {
            var wall = Now.Stage == Stage.Dark ? default : Now.SecondAt > 0 ? Now.Second : Now.FirstAt > 0 && Now.Stage < Stage.Dark ? Now.First : default;
            if (wall.Height <= 0 || wall.Crest - Vector2.Dot(wall.Way, Now.Ship.Place) > 60) return float.NaN;
            return Sea.Wrap(Sea.Angle(-wall.Way.Y, -wall.Way.X) - Now.Ship.Heading);
        }
    }

    public override JsonObject State
    {
        get
        {
            static float R(float v, int digits = 2) => MathF.Round(v, digits) + 0f;
            ref readonly var now = ref Now;
            return new()
            {
                ["crossing"] = new JsonObject
                {
                    ["clock"] = now.Clock, ["stage"] = now.Stage.ToString(), ["ending"] = now.Ending.ToString(), ["piloted"] = Piloted, ["power"] = now.Power, ["radio"] = now.Said.ToString()
                },
                ["ship"] = new JsonObject
                {
                    ["x"] = R(now.Ship.Place.X), ["z"] = R(now.Ship.Place.Y), ["y"] = R(now.Ship.Height), ["heading"] = R(now.Ship.Heading, 3),
                    ["heel"] = R(now.Ship.Heel, 3), ["trim"] = R(now.Ship.BowUp, 3), ["speed"] = R(now.Ship.Ahead), ["hull"] = R(now.Hull, 1)
                },
                ["captain"] = new JsonObject
                {
                    ["x"] = R(now.Walker.Feet.X), ["y"] = R(now.Walker.Feet.Y), ["z"] = R(now.Walker.Feet.Z), ["yaw"] = R(now.Walker.Yaw),
                    ["deck"] = now.Walker.OnDeck, ["falls"] = now.Swept, ["reach"] = Within.ToString(), ["fastened"] = now.Fastened
                },
                ["cargo"] = new JsonObject { ["loaded"] = Cargo.Loaded, ["aboard"] = Cargo.Aboard, ["loose"] = Cargo.Loose, ["lashing"] = R(Cargo.Lashing.Average(), 3), ["heat"] = R(now.Fires[0].Heat + now.Fires[1].Heat + now.Fires[2].Heat, 3) },
                ["unrest"] = new JsonObject { ["strokes"] = now.Struck, ["lamp"] = R(now.Unrest.Lamp.Lean.X, 3), ["sway"] = R(now.Unrest.Sway.Z, 3), ["flask"] = R(now.Unrest.Loose[0].At), ["beam"] = R(now.Unrest.Beam, 3) }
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
        void At(Stage stage, float x, float z, int clock)
        {
            (scout.Now.Stage, scout.Now.Ship.Place, scout.Now.Clock, scout.Now.StageAt, scout.Now.IntroLeft) = (stage, new(x, z), clock, clock - 200, 0);
            scout.Now.First = default;
            scout.Before = scout.Now;
        }
        yield return scout.Draw(is3D, aspect, 0, 1);
        At(Stage.Open, 500, 0, 3000);
        yield return scout.Draw(is3D, aspect, 0, 1);
        At(Stage.Wrecks, 1350, 170, 7000);
        scout.Now.BlastAt = 6800;
        foreach (var kind in Enum.GetValues<MarkKind>()) scout.Marks.Add(new((int)kind + 1, 6970, kind, scout.Now.Ship.World(new(60, 14, -30)), new(0, 0, -1), 1));
        yield return scout.Draw(is3D, aspect, 0, 1);
        yield return scout.Draw(is3D, aspect, 0, 1);
        At(Stage.Spouts, 2150, 60, 10800);
        yield return scout.Draw(is3D, aspect, 0, 1);
        At(Stage.Dark, 2750, 40, 14000);
        (scout.Now.Power, scout.Now.StruckAt, scout.Now.Walker.OnDeck, scout.Now.Walker.Feet, scout.Now.Sheet) = (false, 13998, true, Walker.DeckDoor + new Vector3(4, 0, 1.6f), .6f);
        scout.Before = scout.Now;
        yield return scout.Draw(is3D, aspect, 0, 1);
        At(Stage.Home, 4500, 45, 25300);
        (scout.Now.Power, scout.Now.HomeAt, scout.Now.Walker.OnDeck, scout.Now.Walker.Feet) = (true, 24300, false, Walker.Start);
        scout.Before = scout.Now;
        yield return scout.Draw(is3D, aspect, 0, 1);
        _view.Forget();
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, blend, aspect);
}
