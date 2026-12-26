namespace MantisProject;

internal enum Phase { Title, Grid, Race, Escape }

/// <summary>A one-tick notice for sound, rumble and the interface.</summary>
internal readonly record struct Signal(string Kind, string Id = "");

/// <summary>Metal on metal: where and when a shower of sparks starts. Side is -1 on the left.</summary>
internal readonly record struct Strike(int Id, float At, double S, float Z, float Height, float Side, float Force);

/// <summary>
/// The whole race without a screen or a speaker. One call to <see cref="Step"/> is one tick at 60 Hz. The same
/// commands always give the same race.
/// </summary>
internal sealed class Race
{
    public const int Rivals = 5, Field = Rivals + 1, Player = 0, GridTicks = 220, EscapeTicks = 1075;
    /// <summary>The slowest leap that ends the race, in metres per second.</summary>
    public const float Leap = 22;
    public const float StreakWindow = 3.2f;
    public static readonly string[] Names = ["You", "Vesper", "Halogen", "Mako", "Tin Saint", "Okapi"];
    public static readonly string[] Levels = ["Rookie", "Courier", "Outrunner"];
    // How hard each rival rides, at the back of the pack to the front.
    private static readonly float[] Pace = [0, .955f, .97f, .985f, 1, 1.015f];
    private static readonly float[] Handicap = [.89f, .965f, 1];

    public readonly Rider[] Riders = new Rider[Field];
    /// <summary>Race time of each finisher, or 0 on the road.</summary>
    public readonly float[] Finished = new float[Field];
    private readonly float[] _aim = new float[Field];
    public Car[] Cars = [];
    public (double S, float Z)[] Cells = [];
    public bool[] Taken = [];
    private bool[] _passed = [];
    /// <summary>What happened on this tick.</summary>
    public readonly List<Signal> Signals = [];

    public Phase Phase { get; private set; }
    /// <summary>Ticks since the current phase began.</summary>
    public int Ticks { get; private set; }
    /// <summary>Ticks since the title appeared. It never stops, for idle motion.</summary>
    public int Clock { get; private set; }
    public int Level { get; private set; } = 1;
    public int View { get; private set; }
    public bool Paused { get; private set; }
    public bool Done { get; private set; }
    public float Time { get; private set; }
    public float Film { get; private set; }
    public int Lap { get; private set; }
    public float LapStart { get; private set; }
    public float LastLap { get; private set; }
    /// <summary>Near misses in a row, and the seconds left to add one.</summary>
    public int Streak { get; private set; }
    public float StreakTime { get; private set; }
    public int BestStreak { get; private set; }
    public int Crashes { get; private set; }
    public float TopSpeed { get; private set; }
    public float Shake { get; private set; }
    public float Chase { get; private set; }
    public float ChaseHeight { get; private set; }
    /// <summary>The boost as the camera sees it. It swells and fades instead of switching.</summary>
    public float Surge { get; private set; }
    public bool LookBack { get; private set; }
    /// <summary>Bumped when the camera cuts, so that no frame blends across it.</summary>
    public int Cuts { get; private set; }
    /// <summary>The latest contacts, newest last.</summary>
    public readonly Strike[] Strikes = [.. Enumerable.Repeat(new Strike(-1, 0, 0, 0, 0, 0, 0), 8)];
    /// <summary>The latest line for the middle of the screen and the latest small one, with the clock at which they began.</summary>
    public (string Id, int At) Banner { get; private set; } = ("", -10000);
    public (string Id, int At) Note { get; private set; } = ("", -10000);
    private int _strikes, _flash = -10000, _graze = -10000;
    private bool _latched;
    private int _starts;

    public ref Rider You => ref Riders[Player];

    public Race() => Arrange();

    /// <summary>Lay out a new race and put everyone on the grid.</summary>
    private void Arrange()
    {
        int seed = 4807 + 131 * _starts + 17 * Level;
        Cars = Queue.Lay(seed, Level);
        Cells = Queue.Cells(seed);
        Taken = new bool[Cells.Length];
        _passed = new bool[Cars.Length];
        for (int i = 0; i < Field; i++)
        {
            // The player starts at the back.
            int row = i;
            Riders[i] = new() { S = 7.5 * row, Z = i % 2 == 0 ? -1.3f : 1.3f, Charge = i == Player ? .35f : .5f };
            _aim[i] = Riders[i].Z;
        }
        Array.Clear(Finished);
        Time = LapStart = LastLap = StreakTime = Shake = TopSpeed = ChaseHeight = Surge = 0;
        Lap = Streak = BestStreak = Crashes = 0;
        Film = Story.Dormant;
        Chase = You.Z;
        LookBack = false;
        Banner = Note = ("", -10000);
        Cuts++;
    }

    private void Enter(Phase phase)
    {
        Phase = phase;
        Ticks = 0;
        Cuts++;
    }

    public void Step(PlayerCommand input)
    {
        Signals.Clear();
        const PlayerButtons go = PlayerButtons.Jump | PlayerButtons.Fire | PlayerButtons.Interact;
        // Not every keyboard has a Pause key, so Tab does it too.
        if ((input.Pressed & (PlayerButtons.Pause | PlayerButtons.Inventory)) != 0 && Phase is Phase.Grid or Phase.Race)
        {
            Paused = !Paused;
            Signals.Add(new("menu"));
        }
        if ((input.Pressed & PlayerButtons.Reload) != 0 && Phase != Phase.Title)
        {
            Paused = false;
            _starts++;
            Arrange();
            Enter(Phase.Grid);
            Signals.Add(new("select"));
            return;
        }
        if (Paused)
        {
            if ((input.Pressed & PlayerButtons.Use) != 0) { Paused = false; Arrange(); Enter(Phase.Title); }
            return;
        }
        Ticks++;
        Clock++;
        if ((input.Pressed & PlayerButtons.Vault) != 0 && Phase == Phase.Race) { View = (View + 1) % 3; Cuts++; }
        bool back = (input.Held & PlayerButtons.Crouch) != 0 && Phase == Phase.Race;
        if (back != LookBack) { LookBack = back; Cuts++; }
        Shake *= .91f;
        Play(input, go);
        foreach (var signal in Signals) Announce(signal);
    }

    private void Announce(Signal signal)
    {
        string banner = signal.Kind switch
        {
            "go" => "go", "grapple" when signal.Id == "track" && Banner.Id != "wake" => "wake", "roar" => "roar", "crash" => "crash", "fall" => "fall",
            "lap" => signal.Id == "last" ? "last" : "awake", "shear" => signal.Id, "snag" => "brace", _ => ""
        };
        if (banner != "") Banner = (banner, Clock);
        string note = signal.Kind switch { "near" => "near", "cell" => "cell", "empty" => "empty", "bump" => "bump", "land" => "land", _ => "" };
        if (note != "") Note = (note, Clock);
    }

    private void Play(PlayerCommand input, PlayerButtons go)
    {
        switch (Phase)
        {
            case Phase.Title:
                int turn = input.MoveX > .5 ? 1 : input.MoveX < -.5 ? -1 : 0;
                if (turn != 0 && !_latched)
                {
                    Level = Math.Clamp(Level + turn, 0, Levels.Length - 1);
                    Signals.Add(new("menu"));
                }
                _latched = turn != 0;
                if ((input.Pressed & go) == 0 || Ticks < 20) return;
                Arrange();
                Enter(Phase.Grid);
                Signals.Add(new("select"));
                return;
            case Phase.Grid:
                if (GridTicks - Ticks is 180 or 120 or 60) Signals.Add(new("count"));
                Follow(.2f);
                if (Ticks < GridTicks) return;
                Phase = Phase.Race;
                Ticks = 0;
                Signals.Add(new("go"));
                return;
            case Phase.Escape:
                if (Ticks == EscapeTicks) Signals.Add(new("end"));
                foreach (var (tick, kind) in Story.Ending)
                    if (tick == Ticks + 3421) Signals.Add(new(kind));
                if (Ticks < 150) return;
                if ((input.Pressed & go) != 0) { _starts++; Arrange(); Enter(Phase.Title); }
                if ((input.Pressed & PlayerButtons.Inventory) != 0) Done = true;
                return;
        }
        Time += Rider.Dt;
        Drive(input);
        for (int i = 1; i < Field; i++) Rival(i);
        Touch();
        Advance();
        Follow(.1f);
        // The leap ends the race. The film takes it from there. A bike that only rolls off the edge has to try again.
        if (You.S >= Course.Finish && You.Speed >= Leap && !You.Fell)
        {
            Finished[Player] = Time;
            Signals.Add(new("finish", Place(Player) == 1 ? "win" : ""));
            Enter(Phase.Escape);
        }
    }

    // Keyboard and stick steer. Forward, or the right trigger, is the throttle.
    private void Drive(PlayerCommand input)
    {
        ref var me = ref You;
        float gas = Max(0, (float)input.MoveY), brake = Max(0, -(float)input.MoveY);
        if ((input.Held & PlayerButtons.Fire) != 0) gas = 1;
        if ((input.Held & PlayerButtons.Aim) != 0) brake = 1;
        bool boost = (input.Held & (PlayerButtons.Jump | PlayerButtons.Sprint)) != 0;
        bool burning = me.Burning, air = me.Air;
        Ride(Player, new((float)input.MoveX, gas, brake, boost));
        if (me.Burning && !burning) Signals.Add(new("boost"));
        if (!me.Burning && burning && me.Charge <= 0) Signals.Add(new("empty"));
        if (me.Air && !air) { Signals.Add(new("launch")); Shake = .3f; }
        if (me.Air) me.Charge = Min(1, me.Charge + .16f * Rider.Dt);
        me.Charge = Min(1, me.Charge + .012f * Rider.Dt);
        TopSpeed = Max(TopSpeed, me.Speed);
        if ((StreakTime -= Rider.Dt) <= 0) Streak = 0;
        Tow();
        Traffic();
    }

    private void Ride(int i, Controls input)
    {
        ref var a = ref Riders[i];
        bool down = a.Down > 0;
        a.Move(input, Film);
        if (a.Down > 0 && !a.Fell && Clock % 9 == 0 && a.Speed > 9) Spark(a.S + .5, a.Z, .1f, 0, .5f);
        a.Safe = Max(0, a.Safe - Rider.Dt);
        float hit = a.Land(Film);
        if (hit > 0 && i == Player) { Signals.Add(new("land")); Shake = .16f * hit; }
        if (Abs(a.Z) > Course.Rail)
        {
            a.Z = Math.Clamp(a.Z, -Course.Rail, Course.Rail);
            float side = Abs(a.Drift);
            a.Drift *= -.28f;
            a.Lean *= -.3f;
            if (a.Down <= 0) a.Speed *= 1 - Min(.16f, .016f * side);
            if (i == Player && side > 2.5f) { Signals.Add(new("scrape", a.Z < 0 ? "left" : "right")); Shake = Max(Shake, .09f * side); }
            if (side > 2.5f) Spark(a.S + .6, a.Z, .7f, Sign(a.Z), .1f * side);
        }
        if (a.Air && a.Y < -5 && !a.Fell)
        {
            a.Fell = true;
            a.Down = 1.35f;
            if (i == Player) { Crashes++; Signals.Add(new("fall")); Streak = 0; }
        }
        if (!down || a.Down > 0) return;
        // Back on the road, rolling, with a moment to find a gap.
        if (a.Fell) a.S = a.S >= Course.Finish ? Course.Finish - 140 : Course.At(Course.Lap(a.S), 44);
        a.Z = a.Fell ? 0 : Math.Clamp(a.Z, -3.7f, 3.7f);
        a.Fell = a.Air = false;
        a.Y = Course.Deck(a.X, Film) ?? 0;
        a.Rise = a.Drift = a.Lean = a.Nose = a.Bars = 0;
        a.Speed = 32;
        a.Down = 0;
        a.Safe = 2.4f;
        a.Charge = Max(a.Charge, .2f);
        if (i == Player) { Cuts++; Signals.Add(new("respawn")); }
    }

    private void Crash(int i)
    {
        ref var a = ref Riders[i];
        a.Down = i == Player ? 1.5f : 1.1f;
        a.Slide = 0;
        if (i != Player) return;
        Crashes++;
        Streak = 0;
        Shake = 1.6f;
        Spark(a.S + 1, a.Z, .5f, 0, 1.3f);
        Signals.Add(new("crash"));
    }

    // Riding close behind anything big saves drag and charges the boost.
    private void Tow()
    {
        ref var me = ref You;
        float tow = 0;
        void Behind(ref Rider me, double s, float z, float width, float length)
        {
            float gap = (float)(s - me.S) - length;
            if (gap is < 1 or > 22 || Abs(z - me.Z) > width) return;
            tow = Max(tow, 1 - gap / 26);
        }
        foreach (var car in Cars)
        {
            if (Math.Abs(car.Start + car.Speed * Time - me.S) > 200 && car.Stop - me.S > 200) continue;
            var (s, z, _) = car.At(Time);
            Behind(ref me, s, z, car.Width + .15f, car.HalfLength);
        }
        for (int i = 1; i < Field; i++) Behind(ref me, Riders[i].S, Riders[i].Z, .75f, 1.6f);
        if (me.Speed < 25 || me.Down > 0) tow = 0;
        me.Tow = tow == 0 && me.Tow < .001f ? 0 : me.Tow + (tow - me.Tow) * .1f;
        me.Charge = Min(1, me.Charge + .13f * me.Tow * Rider.Dt);
    }

    private void Traffic()
    {
        ref var me = ref You;
        for (int i = 0; i < Cars.Length; i++)
        {
            var car = Cars[i];
            if (car.Start > me.S + 60 || Math.Min(car.Stop, car.Start + Car.Cruise * Time + 1) < me.S - 60) continue;
            var (s, z, halt) = car.At(Time);
            float ahead = (float)(s - me.S) - .72f, side = Abs(z - me.Z);
            if (!_passed[i] && ahead < 0)
            {
                _passed[i] = true;
                float gap = side - car.Width - .3f;
                if (gap < .95f && me.Speed > 36 && me.Down <= 0 && me.Safe <= 0)
                {
                    Streak = StreakTime > 0 ? Streak + 1 : 1;
                    BestStreak = Math.Max(BestStreak, Streak);
                    StreakTime = StreakWindow;
                    me.Charge = Min(1, me.Charge + .075f + .02f * Math.Min(Streak, 5));
                    Signals.Add(new("near", z < me.Z ? "left" : "right"));
                }
                else if (gap < 3.5f && me.Speed - car.Speed > 12) Signals.Add(new("pass", z < me.Z ? "left" : "right"));
            }
            if (me.Down > 0 || me.Safe > 0 || me.Y > 1.4f) continue;
            float along = car.HalfLength + 1.05f - Abs(ahead), across = car.Width + .3f - side;
            if (along <= 0 || across <= 0) continue;
            float carSpeed = car.Speed * (1 - halt) * (1 - halt), closing = me.Speed - carSpeed;
            if (across < .42f || closing < 9)
            {
                // A glancing blow. Slide off its flank, and pay for it once.
                float away = me.Z >= z ? 1 : -1;
                bool fresh = Clock - _graze > 20;
                _graze = Clock;
                if (across >= .42f && ahead > 0) me.Speed = Min(me.Speed, carSpeed);
                else me.Z += away * across;
                me.Drift = away * Max(2.4f, Abs(me.Drift) * .5f);
                me.Lean = 0;
                if (!fresh) continue;
                me.Speed = Max(Min(me.Speed, carSpeed), me.Speed * .88f);
                Shake = Max(Shake, .5f);
                Spark(me.S + .8, me.Z, .6f, -away, .8f);
                Signals.Add(new("scrape", away > 0 ? "left" : "right"));
            }
            else Crash(Player);
        }
        foreach (var (at, radius, _) in Wreckage())
        {
            if (me.Down > 0 || me.Safe > 0 || Course.Lap(me.S) < 1) break;
            if (at.Y > radius + 1 || Abs(at.X - me.X - .72f) > radius + .8f || Abs(at.Z - me.Z) > radius + .1f) continue;
            Crash(Player);
        }
        for (int i = 0; i < Cells.Length; i++)
        {
            if (Taken[i] || Math.Abs(Cells[i].S - me.S - .7) > 1.3 || Abs(Cells[i].Z - me.Z) > 1.05f) continue;
            Taken[i] = true;
            me.Charge = Min(1, me.Charge + .11f);
            Signals.Add(new("cell"));
        }
    }

    /// <summary>What the mantis has thrown on the road, where it is now and the tick on which it lands.</summary>
    public (Vector3 At, float Radius, float Lands)[] Wreckage() =>
    [
        (Drum.Position(Film), Drum.Radius, Drum.LandAt), (Shield.Position(Film), Shield.Radius, Shield.LandAt),
        (Brace(Film), 1.75f, Hit)
    ];

    private void Rival(int i)
    {
        ref var a = ref Riders[i];
        if (Finished[i] > 0) return;
        if ((Clock + i) % 5 == 0) _aim[i] = Pilot.Lane(this, i, _aim[i]);
        // Keep the pack together without anyone seeing the string.
        float lead = (float)(a.S - You.S);
        float pace = Pace[i] * Handicap[Level] * (1 - Math.Clamp((lead - 25) / 700, -.085f, .1f));
        float limit = Rider.Top * pace;
        bool boost = a.Charge > .7f && lead < 60 && Pilot.Clear(this, i, 120);
        float steer = Pilot.Steer(a, _aim[i]);
        a.Charge = Min(1, a.Charge + .035f * Rider.Dt);
        bool sprint = a.Burning ? a.Charge > .05f : boost;
        var room = Pilot.Brake(this, i);
        Ride(i, new(steer, a.Speed < limit || sprint ? 1 : 0, room, sprint));
        if (a.Air && a.Rise > 0 && a.Rise < 5.9f && a.Y > -.1f && a.X < 2) a.Rise = 5.9f;
        if (a.S < Course.Finish) return;
        Finished[i] = Time;
        Signals.Add(new("away", Names[i]));
    }

    // Riders lean on each other. The heavier drift wins the line.
    private void Touch()
    {
        for (int i = 0; i < Field; i++)
            for (int j = i + 1; j < Field; j++)
            {
                ref var a = ref Riders[i];
                ref var b = ref Riders[j];
                float along = (float)(b.S - a.S), across = b.Z - a.Z;
                if (Abs(along) > 1.95f || Abs(across) > .8f || Abs(a.Y - b.Y) > 1 || a.Down > 0 || b.Down > 0) continue;
                if (a.Safe > 0 || b.Safe > 0 || Finished[j] > 0 || Finished[i] > 0) continue;
                float side = across >= 0 ? 1 : -1, push = (.8f - Abs(across)) * .5f;
                a.Z -= side * push;
                b.Z += side * push;
                float closing = (a.Drift - b.Drift) * side;
                if (closing <= 0) continue;
                float swap = closing * .85f * side;
                a.Drift -= swap;
                b.Drift += swap;
                if (i != Player || closing < 1.5f) continue;
                // A good shove costs the other rider speed and their line.
                if (closing > 5) { b.Speed *= .9f; You.Charge = Min(1, You.Charge + .08f); }
                Shake = Max(Shake, .25f);
                Spark(a.S + .7, (a.Z + b.Z) * .5f, .6f, side, .5f);
                Signals.Add(new("bump", side > 0 ? "right" : "left"));
            }
    }

    private void Advance()
    {
        float before = Film;
        Film = Story.Step(Film, You.S);
        if (before < 35 && Film >= 35.4f)
        {
            _flash = Clock;
            Signals.Add(new("thunder", "sky"));
        }
        else if (Film > before)
            foreach (var (tick, kind, id) in Story.Beats)
            {
                float at = tick / 60f;
                if (at <= before || at > Film) continue;
                Signals.Add(new(kind, id));
                Shake = Max(Shake, kind switch { "roar" => 1.1f, "break" or "snag" or "impact" => .8f, "stride" => .32f, "ricochet" => .5f, _ => 0 });
            }
        int lap = Math.Max(0, Course.Lap(You.S));
        if (lap <= Lap) return;
        Lap = lap;
        LastLap = Time - LapStart;
        LapStart = Time;
        Cuts++;
        Signals.Add(new("lap", lap == Course.Laps - 1 ? "last" : "next"));
    }

    // The camera hangs back a little from the rider's line and from the leap.
    private void Follow(float rate)
    {
        ref var me = ref You;
        Chase += (me.Z - Chase) * rate;
        ChaseHeight += (Max(me.Y, -2.5f) - ChaseHeight) * .16f;
        Surge += ((me.Burning ? 1 : 0) - Surge) * .04f;
    }

    private void Spark(double s, float z, float height, float side, float force)
    {
        Array.Copy(Strikes, 1, Strikes, 0, Strikes.Length - 1);
        Strikes[^1] = new(_strikes++, Clock / 60f, s, z, height, side, Min(1.5f, force));
    }

    /// <summary>Brightness of a lightning stroke that began this many seconds ago.</summary>
    public static float Flicker(float age) => age < 0 ? 0 : Exp(-6 * age) * (.7f + .3f * Cos(43 * age));
    /// <summary>The bolt that hides the machine's change of pose on lap one.</summary>
    public float Flash(float seconds) => 1.6f * Flicker(seconds - _flash / 60f);

    public int Place(int rider)
    {
        int place = 1;
        for (int i = 0; i < Field; i++)
            if (i != rider && (Finished[i] > 0 ? Finished[rider] == 0 || Finished[i] < Finished[rider]
                : Finished[rider] == 0 && Riders[i].S > Riders[rider].S)) place++;
        return place;
    }

    /// <summary>Seconds a rival crossed, or is expected to cross, behind the player.</summary>
    public float Split(int rider) => Finished[rider] > 0 ? Finished[rider] - Finished[Player]
        : (float)(Course.Finish - Riders[rider].S) / 54;
}
