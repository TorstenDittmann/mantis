using System.Numerics;
using Mantis.Core;
using MantisProject.Blade;
using MantisProject.Pass;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>What the lord of the castle does.</summary>
internal enum Order { Gone, Sits, Rises, Walks, Strikes, Shoves, Reels, Snuffs, Breathes, Bursts, Kneels, Falls, Remembers, Commands }

/// <summary>
/// The lord of the castle in the ice. His strokes do not land when he strikes. They hang in the air, see <see cref="IceStroke"/>, and all of them land when the castle breathes: on you, and on him, if he stands in one.
/// No steel goes through the ice on him, but his own strokes do. It bursts in three pieces. After the second the strokes land one after the other, in the order in which he struck them.
/// He comes straight, he goes to fires and puts them out, and close to a fire no stroke lives long.
/// </summary>
internal sealed class Lord : Foe
{
    private const int Edged = 1 << 7; public const int Head_ = 0, Chest = 1, Belly = 2, ArmL = 3, ArmR = 4, LegL = 5, LegR = 6; private const float Size = LordBones.Size, Wide = .55f, Room = 1.75f; public const int Warns = 96, Out = 46;
    private readonly ProjectGame _w; private readonly SeededRandom _dice; public readonly List<IceStroke> Strokes = [];
    public Order Mood { get; private set; } = Order.Gone; public int Ticks { get; private set; } public int Age { get; private set; }
    /// <summary>The pieces of the winter that he still wears: 1 shoulders, 2 breast, 4 helmet. And how many ticks until the castle breathes.</summary>
    public int Ice { get; private set; } = 7; public int Beat { get; private set; } = 700;
    /// <summary>Two pieces have gone. The strokes land in their order now, the fires do not last, and he is quicker.</summary>
    public bool Late => Ice is 4 or 0; private int Every => Late ? 660 : 740;
    /// <summary>For the tests.</summary>
    public readonly LordGuards Guard; private int _ordered = -1;
    public int Own, Landed, Hits, Turned, Melted, Snuffed, Breaths; public (int Tick, Vector3 At, int Seed)? Broke { get; private set; }
    public Cuts Kind { get; private set; } private int _struck, _number, _bare, _fire = -1, _stuck; private float _bled; private bool _cracked, _wary; private int _shoved; private Vector3 _from, _faced = new(0, 0, 1); private bool _met, _cold;
    /// <summary>For whoever has fallen twice: what had burst stays off him, the first piece at least, and he lies open longer.</summary>
    public bool Patient { get; init; }

    public Lord(ProjectGame w, int seed) : base(7) { _w = w; _dice = new SeededRandom(seed, 59); Health = 100; Guard = new(w); }
    public override bool Cuttable => false;
    public override Vector3 Ink => new(.10f, .40f, .88f); public override bool Here => Mood != Order.Gone;
    public override bool Hostile => Mood is not (Order.Gone or Order.Sits or Order.Rises or Order.Kneels or Order.Falls or Order.Remembers);
    public override bool Open => Mood == Order.Bursts || Unguarded > 0; public override bool Dry => Ice != 0 || Mood is Order.Sits; public override bool Hard(int part) => Ice != 0;
    public override float Force => Patient ? .55f : 1;
    /// <summary>A fire is an insult, also one in a hand. He goes straight at it and does not look what hangs in his way.</summary>
    public override Minds Minds => Mood == Order.Walks ? Minds.Comes : Minds.Nothing; public override void Lit() => _w.Once("He wants your light out, and comes straight at it.", 200);
    /// <summary>No steel goes through his ice, but his own strokes do.</summary>
    public override (string Do, Vector3 At)? Helps => Open ? ("[fire] Cut where the ice has burst", Heart) : Mood == Order.Commands ? ("Stand as still as his spears do", Heart) : Ice == 0 ? ("[fire] He has no ice left. Cut him, but not inside his strokes", Heart)
        : Strokes.Where(s => s.Gone < 0).OrderBy(s => Far(s.Middle, Feet)).FirstOrDefault() is { } hangs ? ("Stand behind the stroke that hangs, so that he walks into it", Behind(hangs)) : ("Steel does not go through his ice. Let him strike, and step aside", Heart);
    /// <summary>On the other side of it, seen from him.</summary>
    private Vector3 Behind(IceStroke s) => (s.Middle + Scale(Unit(Flat(s.Middle - Feet)), 1.9f)) with { Y = Feet.Y + .3f };
    public override bool Fills => Mood != Order.Sits;
    public override Vector3 Striker => From(_pose.WristR);
    private Vector3 From(Vector3 p) => Feet + Scale(Right(Ahead), p.X * Size) + new Vector3(0, p.Y * Size, 0) - Scale(Ahead, p.Z * Size);
    public override Vector3 Head => Body[Head_].A; public override Vector3 Heart => Mix(Body[Chest].A, Body[Chest].B, .5f);
    public override string ToString() => $"{Mood} {Ticks} health {Health:F0} ice {Ice} beat {Beat} own {Own} landed {Landed} hits {Hits} turned {Turned} melted {Melted} snuffed {Snuffed} breaths {Breaths} strokes {Strokes.Count} orders {Guard.Orders} caught {Guard.Caught} pierced {Guard.Pierced} awake {Guard.Awake}";
    public void Go(Order mood) => (Mood, Ticks, _met) = (mood, 0, false);
    public void Place(Vector3 at, Vector3 ahead, Order mood) { Feet = at; Ahead = Unit(Flat(ahead)); (_from, _faced) = (Feet, Ahead); Go(mood); Stand(); Array.Copy(Body, Before, Body.Length); }
    /// <summary>He begins to fight, wherever he stands.</summary>
    public void Begins() { if (Patient && Ice == 7) Ice = int.TryParse(_w.Fact("castle.ice"), out int left) ? left : 5; Beat = 700; Go(Order.Walks); }
    private string Fires => _w.Fact("castle.fires");
    /// <summary>A stroke that he has already struck or is about to: where it would hang now.</summary>
    private IceStroke New() => new() { Kind = Kind, Pivot = Feet + new Vector3(0, IceStroke.High(Kind), 0), X = Ahead, Y = IceStroke.Over(Kind, Ahead), Number = ++_number };
    private float Tall => _w.Hunter.Eyes.Y - _w.Hunter.Feet.Y + .10f;
    internal int Winding => Winds; private int Winds => Late ? 40 : 52;

    public override void Tick()
    {
        Array.Copy(Body, Before, Body.Length); (_from, _faced) = (Feet, Ahead); Ticks++; Age++; if (Mood == Order.Gone) return; var h = _w.Hunter; var you = Flat(h.Feet - Feet); float far = Length(you), speed = 0, turn = .045f; bool retreat = false; var toward = Unit(you); var goal = h.Feet;
        if (Hostile) Counts();
        Hangs(h); Guard.Tick(this, Warm);
        switch (Mood)
        {
            case Order.Sits or Order.Rises or Order.Kneels or Order.Falls or Order.Remembers: turn = Mood == Order.Kneels ? .02f : 0; if (Mood == Order.Rises) Climbs(); if (Ticks == 12 && Mood != Order.Sits) { _w.Cue("armour", Heart, 1); if (Mood != Order.Rises) _w.Quake(Feet, .25f); } if (Mood == Order.Rises && Ticks is 70 or 130) _w.Cue("armour", Heart, .7f); break;
            case Order.Walks:
                int most = (Late ? 4 : 3) - (Warm ? 1 : 0); /* By day he has less winter to strike with. */ bool strikes = _struck < most && Beat > Winds + 40; speed = Late ? 1.75f : 1.35f; if (Late && !strikes) speed = 2.1f; speed *= 1 + .3f * Raised.On(_w, this);
                // The order that he never finished. Once for each breath, when nothing is about to land.
                if (Breaths > 0 && Breaths - _ordered > (Warm ? 3 : 1) && Beat is > 260 and < 600 && Ticks > 6 && far > 1.9f && Guard.Over && Guard.Awake > 1) { _ordered = Breaths; Go(Order.Commands); break; }
                // A fire is an insult. He goes to it before he does anything else.
                if (_fire >= 0) { if (!Fires.Contains((char)('a' + _fire))) _fire = -1; else { goal = Castle.Hall + Castle.Basins[_fire]; if (Far(goal, Feet) < 1.75f && Beat > 70) { Go(Order.Snuffs); break; } speed *= 1.1f + .10f * Fires.Length; } }
                if (_shoved > 0) _shoved--; /* Somebody stands in his way to the fire and does not move. */ if (_fire < 0 || far > 2.3f || Far(Feet, _stood) > .5f) (_blocked, _stood) = (0, Feet); else _blocked++; if (_blocked > 60) goal = h.Feet;
                if (far < (_blocked > 60 ? 2.3f : 1.90f) && _shoved == 0 && Ticks > 10 && Dot(toward, Ahead) > .6f && h.Act is not (Act.Down or Act.Thrown)) { Go(Order.Shoves); break; }
                if (_fire < 0) { if (strikes && far < 3.0f && Ticks > 16) { Kind = _struck == 0 && _dice.Chance(.6f) ? Cuts.Cleave : (Cuts)_dice.Next(0, 3); Go(Order.Strikes); break; } if (far < (strikes ? 2.6f : 2.2f)) speed = 0; }
                // Chest to chest nobody can strike, and nobody can see. After the hilt he takes his distance again.
                bool back = _fire < 0 && far < 2.5f && _shoved > 0; toward = Unit(Flat(goal - Feet)); if (back) { retreat = true; speed = 1.1f; }
                // Once a piece has gone he begins to remember where he struck. Then he looks at it, and goes round. What you have turned he does not know.
                if (_wary && Raised.On(_w, this) < .5f && Beat < 190 && Strokes.FirstOrDefault(s => s.Gone < 0 && !s.Turned && s.Holds(Feet + Scale(toward, .9f), 1.9f, .5f)) is { } wall) { toward = Unit(Flat(Feet - wall.Middle) + Scale(Right(toward), .8f)); speed = MathF.Max(speed, 1.6f); }
                break;
            case Order.Strikes:
                turn = Ticks < Winds - 9 ? .06f : 0; if (Ticks == 6) _w.Cue("armour", Heart, .7f); if (Ticks == Winds - 2) _w.Cue("whoosh-big", Heart, 1); if (Ticks < Winds && far > 2.9f) speed = .7f; if (Blade.Room.Back(far, 2.6f, Winds - Ticks, 2.0f) is > 0 and var goes) { retreat = true; speed = goes; }
                // What he has struck hangs there now, and he takes a step back from it. Then one sees both.
                if (Ticks > Winds + 14 && Blade.Room.Back(far, 2.4f, 60, 1.0f) is > 0 and var leaves) { retreat = true; speed = leaves; }
                if (Ticks == Winds) { Strokes.Add(New()); _struck++; _w.Cue("ice-grow", Strokes[^1].Middle, .8f); } if (Ticks > Winds + (Late ? 34 : 48)) Go(Order.Walks); break;
            // Whoever stands too close gets the hilt, and lands in what hangs behind him.
            case Order.Shoves: turn = Ticks < 20 ? .07f : 0; if (Ticks == 4) _w.Cue("armour", Heart, .7f); if (Ticks == 24) _w.Cue("whoosh", Heart, .9f); if (Ticks is > 25 and < 40 && _met) h.Shove(Scale(Ahead, .15f * (1 - (Ticks - 25) / 16f))); if (Ticks > 66) { _shoved = 150; Go(Order.Walks); } break;
            // He gives it, and stands himself as still as they do.
            case Order.Commands:
                turn = Ticks < 40 ? .03f : 0; if (Ticks == 1) { Guard.Order(); _w.Cue("armour", Heart, .8f); _w.Speak(Guard.Orders % 2 == 1 ? "“Not one step ...”" : "“Whoever moves ...”", 150); _w.Once("Stand as still as they do.", 240); }
                if (Ticks == LordGuards.Warns) _w.Cue("armour-hit", Heart, .9f); if (Ticks > LordGuards.Warns + LordGuards.Steps + 6) Go(Order.Walks); break;
            case Order.Reels: if (Ticks > 64) Go(Order.Walks); break;
            case Order.Snuffs:
                goal = Castle.Hall + Castle.Basins[Math.Max(0, _fire)]; toward = Unit(Flat(goal - Feet)); if (Ticks == 34 && _fire >= 0) { _w.Facts["castle.fires"] = Fires.Replace(((char)('a' + _fire)).ToString(), ""); Snuffed++; _w.Cue("hiss", goal + new Vector3(0, 1.1f, 0), 1.2f); _w.Once("He does not want it to be warm.", 200); _fire = Fires.Length > 1 ? Nearest() : -1; } if (Ticks > 58) Go(Order.Walks); break;
            case Order.Breathes: if (Ticks > Out) Go(Order.Walks); break;
            case Order.Bursts: turn = 0; if (Ticks > (Patient ? 230 : 165)) Go(Order.Walks); break;
        }
        if (turn > 0) Ahead = Turn(Ahead, toward, turn);
        if (speed > 0)
        {
            var step = Scale(Mood == Order.Strikes ? Ahead : toward, (retreat ? -speed : speed) / 60); if (_stuck > 0) { _stuck--; step = Scale(Unit(toward + Scale(Right(toward), 1.6f * (_number % 2 == 0 ? 1 : -1))), speed / 60); } var was = Feet; Feet = Guard.Beside(Ground.Walk(Feet, step, Wide), Wide); if (Far(Feet, was) < speed / 60 * .35f && _stuck == 0) _stuck = 50;
        }
        // Nobody stands so close that his armour is all one sees. You give way to him, and with a wall behind you he does.
        if (Mood is Order.Kneels or Order.Remembers or Order.Falls) Feet = Aftermath.Apart(Feet, Ahead, h, Mood == Order.Kneels ? 2.9f : 3.3f, Mood == Order.Kneels ? 1.7f : 2.8f, Wide, Ticks);
        else if (Mood is not (Order.Sits or Order.Rises) && h.Act != Act.Held)
        {
            var apart = Flat(h.Feet - Feet); float now = Length(apart), missing = Room - now; if (missing > 0) { var off = now > .01f ? Unit(apart) : Ahead; h.Shove(Scale(off, MathF.Min(.06f, missing * .3f))); if (Room - Length(Flat(h.Feet - Feet)) is > .02f and var still) Feet = Ground.Walk(Feet, Scale(off, -MathF.Min(.04f, still * .2f)), Wide); }
        }
        if (Mood is not (Order.Sits or Order.Rises)) Feet = Guard.Beside(Feet, Wide);
        // You cannot go out by the white door, so he does not stand in it either. He knelt there once where no blade reached him.
        if (Mood is not (Order.Sits or Order.Rises) && Feet.Z > Castle.Hall.Z + 15) Feet = Feet with { Z = MathF.Max(Castle.Hall.Z + 15, Feet.Z - .08f) };
        Stand(); Shape();
    }

    /// <summary>The castle counts. Everything that hangs waits for it.</summary>
    private void Counts()
    {
        if (_bare > 0) _bare--; if (Beat == 1 && Mood is Order.Strikes or Order.Snuffs) return; if (--Beat > 0) { if (Beat == Warns) { _w.Cue("ice-swell", _w.Hunter.Eyes + Scale(_w.Hunter.Ahead, 2), 1); _w.Once("The castle breathes in.", 90); } return; }
        Breaths++; _struck = 0; _wary = Ice != 7 && !_wary && _dice.Chance(.75f); Beat = Every; Castle.Breathe(_w); if (Mood is not Order.Bursts) Go(Order.Breathes);
        // As long as he wears his winter, the breath takes whatever is too warm for it. Later six fires at one breath are enough, and there is no winter left in the room.
        if (!Late && Fires.Length > 2) { _w.Facts["castle.fires"] = Fires[..1]; _w.Cue("hiss", Heart, 1.2f); _w.Tell("The breath has taken the fires. It is still too strong.", 280); }
        if (Late && Fires.Length >= 6) { foreach (var s in Strokes) s.Melts = Math.Max(s.Melts, 1); Ice = 0; Broke = (Age, Heart, _number); _w.Cue("icefall", Heart, 1); Yields(); return; }
        int k = 0; foreach (var s in Strokes) if (s.Lands < 0 && s.Gone < 0) s.Lands = 12 + (Late ? 26 * k++ : 2 * k++);
        if (Late && Fires.Length > 0) { _w.Facts["castle.fires"] = Fires[1..]; _w.Cue("hiss", Castle.Hall + Castle.Small, 1); }
        else if (Fires.Length > 0 && (Fires.Length > 2 || _dice.Chance(.55f))) _fire = Nearest();
    }
    private int Nearest() => Fires.Select(c => c - 'a').MinBy(i => Far(Castle.Hall + Castle.Basins[i], Feet));
    private void Yields() { Health = 0; Strokes.RemoveAll(s => s.Gone < 0 && s.Lands < 0 && s.Melts == 0); foreach (var s in Strokes) if (s.Gone < 0) { s.Lands = -1; s.Melts = Math.Max(1, s.Melts); } _w.Hush(); _w.Facts["castle.fires"] = "cf"; _w.Cue("kindle", Castle.Hall + Castle.Basins[2], .8f); Go(Order.Kneels); }

    private bool Warm => !Favour.None && Castle.Day(_w) > .5f;
    /// <summary>What hangs in the light has half melted when it lands.</summary>
    private bool Thaws(Vector3 at) => Warm && Castle.Falls(at);
    private int _sun; private int _dripped = -999;
    /// <summary>The day comes through the west windows. Where it falls on him his winter gets a crack, and then one of his own strokes is enough for that piece. He never stays in it longer than he must.</summary>
    private void Sun()
    {
        if (!Warm || !Hostile || Ice == 0 || _cracked) { _sun = 0; return; }
        if (/* While he gives his order he stands long enough for it to find him. */ Mood != Order.Commands && !Castle.Falls(Feet + new Vector3(0, 1.5f, 0)) && !Castle.Falls(Feet + new Vector3(0, .4f, 0))) { if (_sun > 0) _sun--; return; }
        if (Age - _dripped > 50) { _dripped = Age; _w.Cue("hiss", Heart, .4f); } if (++_sun < 45) return;
        _sun = 0; _cracked = true; _w.Cue("ice-crack", Heart, 1.2f); _w.Once("The sun has stood on him, and his ice has a crack.", 300);
    }

    private void Hangs(Hunter h)
    {
        Sun();
        for (int i = Strokes.Count - 1; i >= 0; i--)
        {
            var s = Strokes[i]; s.Age++; if (s.Gone >= 0) { if (++s.Gone > 80) Strokes.RemoveAt(i); continue; }
            // The blade goes through whoever stands there, and nothing happens. Not yet.
            if (s.Age == 5 && Mood == Order.Strikes && s.Holds(h.Feet, Tall, .36f) && h.Act is not (Act.Down or Act.Held))
            {
                if (h.Guarding && h.Struck(4, Feet, true, "order") == Answer.Parried) { Turned++; s.Turns(); _w.Once("You have turned it. Now it hangs over him.", 200); Go(Order.Reels); } else if (!_cold) { _cold = true; _w.Tell("It went through you, and nothing has happened. Not yet.", 240); _w.Cue("still-fingers", h.Eyes, 1); }
            }
            if (s.Lands < 0 && Castle.Basins.Where((_, k) => Fires.Contains((char)('a' + k))).Any(b => Far(Castle.Hall + b, s.Middle) < IceStroke.Heat) || s.Melts > 0) { if (s.Melts++ == 0) _w.Cue("hiss", s.Middle, .5f); if (s.Melts > IceStroke.Lost) { Melted++; Strokes.RemoveAt(i); continue; } }
            if (s.Lands < 0 || --s.Lands >= 0) continue; s.Gone = 0; Landed++; _w.Cue("ice-burst", s.Middle, 1); _w.Quake(s.Middle, .25f);
            if (s.Holds(h.Feet, Tall, .34f)) { var a = h.Struck((Late ? 18 : 21) * (Thaws(s.Middle) ? .3f : 1), h.Feet + s.N, false, "order.lands"); if (a != Answer.Miss) { Hits++; _w.Once("What he has struck lands when the castle breathes.", 260); } }
            if (Hostile && _bare == 0 && (s.Holds(Feet, 1.9f, .62f) || s.Holds(Heart, .62f))) Struck(s);
        }
    }

    /// <summary>His own stroke has found him.</summary>
    private void Struck(IceStroke s)
    {
        Own++; _bare = Late ? 330 : 60; int piece = (Ice & 2) != 0 ? 2 : (Ice & 1) != 0 ? 1 : Ice & 4; _bled = 0; _w.Stop(5);
        // Each piece cracks at first, and bursts the second time.
        if (piece != 0 && !_cracked) { _cracked = true; _w.Cue("ice-crack", Heart, 1.4f); _w.Quake(Feet, .5f); Health = MathF.Max(20, Health - 3); if (Own == 1) _w.Tell("His own stroke has met him. The ice on him has a crack.", 260); Go(Order.Reels); return; }
        _cracked = false; Broke = (Age, piece == 4 ? Head : piece == 1 ? Mix(Body[ArmL].A, Body[ArmR].A, .5f) : Heart, _number); Ice &= ~piece; _w.Facts["castle.ice"] = Ice.ToString(); _w.Cue("ice-break", Heart, 1.3f); _w.Quake(Feet, .8f); Health = MathF.Max(1, Health - 6);
        if (piece == 1) _w.Tell("The small door stands open. Now they land one after the other, as he struck them.", 340); Go(Order.Bursts);
    }

    /// <summary>Ticks until the blow is there.</summary>
    public override int Soon => Mood == Order.Shoves && !_met && Ticks <= 26 ? 26 - Ticks : Mood == Order.Strikes && Ticks <= Winds ? Winds - Ticks : Guard.Soon;
    public override string NowComes => Mood == Order.Shoves ? "order.shove" : "";
    /// <summary>His hilt, a spear that comes for you, and of all that hangs only what you stand in while the castle breathes in: from within one does not see the ice. Never more than one: what you stand in comes before what is beside you, and then whichever is there first.</summary>
    public override Lands? Marks
    {
        get
        {
            Lands? best = Mood == Order.Shoves && !_met && Ticks <= 29 ? Blade.Lands.Fan(Feet, Ahead, 2.35f, .5f, 26 - Ticks, 26, Tone.Frost, 3) : Guard.Marks; int left = best?.In ?? 999, hangs = 0; bool under = best != null;
            foreach (var s in Strokes)
            {
                if (s.Gone >= 0 || s.Melts > 0) continue; int comes = s.Lands >= 0 ? s.Lands : Beat <= Warns ? Beat + 12 + (Late ? 26 : 2) * hangs++ : 999; if (comes > Warns) continue;
                var mark = s.Marks(_w.Hunter.Feet, comes); float out_ = mark.Leave(_w.Hunter.Feet).Out; if (out_ < .45f && (out_ < 0 && !under || out_ < 0 == under && comes < left)) (best, left, under) = (mark, comes, out_ < 0);
            }
            return best;
        }
    }
    public override void Touch()
    {
        var h = _w.Hunter; if (Mood != Order.Shoves || _met || Ticks is < 25 or > 29) return; var to = Flat(h.Feet - Feet); if (Length(to) > 2.35f || Dot(Unit(to), Ahead) < .5f) return; var a = h.Struck(11, Feet, true, "order.shove"); if (a == Answer.Miss) return; if (a == Answer.Parried) { _shoved = 200; Go(Order.Reels); } else { _met = true; Hits++; }
    }

    private void Climbs()
    {
        // From his board down to the floor, one step for each year.
        float k = Easing.Smooth((Ticks - 70) / 70f); if (Ticks > 70) { var seat = Castle.Hall + Castle.Seat; Feet = Mix(new Vector3(seat.X, Castle.Hall.Y + .28f, seat.Z + .45f), new Vector3(seat.X, Castle.Hall.Y, seat.Z + 3.1f), k); Feet.Y = MathF.Max(Castle.Hall.Y, Feet.Y); }
    }

    public override Blade.Coat Wears(int part) => Ice != 0 ? Blade.Coat.Ice : Blade.Coat.Plate; public override Blade.Drift? Drifts => Blade.Drift.Rime; public override float Recoils => .9f;
    private int _blocked; private Vector3 _stood;
    public override void Anew(int ticks) { if (Open) (_bled, Ticks) = (0, Math.Max(2, Ticks - ticks)); }
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        if (!Hostile) return 0; if (!Open && Ice != 0) { _w.Cue("ice-chip", at, 1); _w.Once("No blade goes through this ice.", 200); return .1f; }
        float cost = force * (part is Head_ or Chest or Belly ? .62f : .45f) * (Open ? 1 : .42f); if (Open) { cost = MathF.Min(cost, (Patient ? 20 : 11.5f) - _bled); _bled += MathF.Max(0, cost); } if (cost <= 0) return .1f; if (Ice != 0) cost = MathF.Min(cost, Health - 20); if (cost <= 0) return .1f;
        Hurt[part] += cost; Health -= cost; _w.Cue("armour-hit", at, 1); if (Health <= 0) Yields(); return MathF.Max(.1f, cost);
    }

    // ---------------------------------------------------------------- the body

    private float _low;
    private void Stand()
    {
        _low = Mix(_low, Mood is Order.Kneels or Order.Remembers ? .8f : Mood is Order.Falls ? 1 : Mood == Order.Bursts && Ticks < 130 ? .45f : Mood == Order.Sits ? .55f : 0, .12f); Vector3 P(float x, float y, float z) => Feet + Scale(Right(Ahead), x * Size) + new Vector3(0, y * Size, 0) + Scale(Ahead, z * Size); float hip = Mix(.90f, .34f, _low), lean = .16f * _low;
        Body[Head_] = new(P(0, hip + .66f, lean + .04f), P(0, hip + .58f, lean + .02f), .26f); Body[Chest] = new(P(0, hip + .24f, lean * .6f), P(0, hip + .46f, lean), .38f); Body[Belly] = new(P(0, hip, -.04f), P(0, hip + .22f, lean * .4f), .36f);
        foreach (int s in (int[])[0, 1]) { float x = s == 0 ? -1 : 1; Body[ArmL + s] = new(P(.24f * x, hip + .44f, lean), P(.26f * x, hip + .16f, .12f + lean), .17f); Body[LegL + s] = _low > .4f ? new(P(.14f * x, .08f, .20f), P(.13f * x, hip, 0), .20f) : new(P(.13f * x, .05f, 0), P(.12f * x, hip, 0), .20f); }
    }

    /// <summary>What only the picture knows.</summary>
    private readonly LordMotion _motion = new(); private readonly Soles _soles = new(Size); private SatoriPose _pose = LordPose.Stand; private int _posed = -1; private bool _walked = true; private float _eyes, _eyesWas, _thaw; public float Wakes;
    private void Shape()
    {
        if (_posed == Age) return; bool cut = _posed < 0; _posed = Age; var h = _w.Hunter; static float S(float x) => Easing.Smooth(x); float t = Ticks, quick = .11f, breath = MathF.Sin(Age * .022f); bool steps = true; var p = LordPose.Stand;
        Vector3 Gaze(Vector3 at) { var o = at - Feet; o = new Vector3(Dot(Flat(o), Right(Ahead)), o.Y, -Dot(Flat(o), Ahead)) / Size - (p.Hips + new Vector3(0, .64f, -.05f)); o = Unit(o); return new(Math.Clamp(o.X, -.7f, .7f), Math.Clamp(o.Y, -.7f, .35f), -MathF.Max(.45f, MathF.Abs(o.Z))); }
        p.Hips.Y += .004f * breath; float eyes = .7f;
        switch (Mood)
        {
            case Order.Sits: p = LordPose.Sit; p.Front = Vector3.Lerp(p.Front, Gaze(h.Eyes), Wakes); steps = false; quick = .03f; eyes = .8f * Wakes; break;
            case Order.Rises: float up = S((t - 20) / 70); p = SatoriPose.Mix(LordPose.Sit, LordPose.Stand, up); p.Spine.Z -= .55f * MathF.Sin(MathF.PI * Math.Clamp((t - 16) / 70, 0, 1)); p.Hips.Z -= .10f * MathF.Sin(MathF.PI * up); p.Front = Gaze(h.Eyes); steps = t > 100; quick = .12f; eyes = 1; break;
            case Order.Walks: float lit = Raised.On(_w, this); eyes += .3f * lit; p.Front = Gaze(lit > .5f ? h.Lamp.At : _wary && Strokes.FirstOrDefault(s => s.Gone < 0) is { } seen ? seen.Middle : h.Eyes); p.Twist = .10f * _soles.Arms; p.Hips.X += .018f * _soles.Arms; break;
            case Order.Strikes: p = Swing(p, t); quick = t < Winds - 6 ? .15f : .75f; eyes = t < Winds + 10 ? 1 : .4f; break;
            case Order.Snuffs: var over = S(t / 28) * (1 - S((t - 32) / 10)); p = LordPose.Held(p, new(.04f, 1.06f + .34f * over, -.38f), new(-.1f, -.35f + 1.2f * over, -1), new(0, -1, .1f)); p.Spine = new(0, 1, -.08f - .25f * S((t - 32) / 8) * (1 - S((t - 48) / 18))); quick = .25f; break;
            // He puts his head back, and it comes out of the iron mouth.
            case Order.Breathes: float puff = S(t / 14) * (1 - S((t - 30) / 16)); p.Spine = new(0, 1, .10f * puff); p.Front = new(0, .15f * puff - .05f, -1); p.Hips.Y -= .02f * (1 - puff); eyes = 1; break;
            case Order.Shoves: float draw = S(t / 20), out_ = S((t - 22) / 5) * (1 - S((t - 36) / 26)); p = LordPose.Held(p, new(.10f, 1.18f + .06f * draw, -.22f - .30f * out_ + .06f * draw), new(.75f, .62f, -.10f), new(0, .1f, -1)); p.Spine = new(0, 1, .12f * draw * (1 - out_) - .34f * out_); p.Hips.Z += .05f * draw - .16f * out_; p.Twist = -.35f * out_; quick = t < 20 ? .16f : .5f; break;
            // The sword goes up while the spears come down. Then it comes down to the floor, and nothing in him moves.
            case Order.Commands: float lifts = S(t / 50), falls = S((t - LordGuards.Warns + 6) / 7); p = LordPose.Held(p, new(.02f, 1.10f + .62f * lifts - .74f * falls, -.34f + .10f * lifts - .10f * falls), new(0, 1 - 1.95f * falls, .10f - .5f * falls), new(0, 0, -1)); p.Spine = new(0, 1, .12f * lifts - .22f * falls); quick = falls > 0 ? .5f : .14f; eyes = 1; break;
            case Order.Reels: float push = S(t / 8) * (1 - S((t - 26) / 34)); p = LordPose.Held(p, new(.22f, 1.35f, -.26f), new(.55f, .75f, .15f), new(0, .3f, -1)); p.Spine = new(.10f * push, 1, .26f * push); p.Hips.Z += .10f * push; quick = .3f; break;
            // It has struck him: down on one knee, his weight on the sword.
            case Order.Bursts: float down = S(t / 12) * (1 - S((t - 120) / 44)); p = SatoriPose.Mix(LordPose.Stand, LordPose.Knee, down); p.Spine.X += .03f * MathF.Sin(t * .09f); p.Front.Y -= .15f * MathF.Max(0, MathF.Sin(t * .07f)); steps = down < .2f; quick = .22f; eyes = .1f; break;
            case Order.Kneels: p = LordPose.Knee; p.Front = Vector3.Lerp(p.Front, Gaze(h.Eyes), S((t - 60) / 80)); p.Spine.Z -= .03f * breath; steps = false; quick = .06f; eyes = .25f; break;
            case Order.Falls: float sink = S(t / 70); p = LordPose.Knee; p.Spine = Vector3.Lerp(p.Spine, new(.10f, .35f, -1), sink); p.Waist = Vector3.Lerp(p.Waist, new(.05f, .6f, -1), sink); p.Front = new(0, -1, -.35f); steps = false; quick = .05f; eyes = 0; break;
            // The word. He says it to the small door, and looks after whoever goes.
            case Order.Remembers: p = LordPose.Knee; p.Front = Vector3.Lerp(Gaze(h.Eyes), Gaze(Castle.Hall + Castle.Small + new Vector3(0, 1.5f, 0)), S((t - 90) / 60)); p.Waist = new(0, 1, -.08f); p.Spine = new(0, 1, -.12f); steps = false; quick = .05f; eyes = .15f; break;
        }
        _pose = cut ? p : LordPose.Toward(_pose, p, quick); _eyesWas = _eyes; _eyes = cut ? eyes : float.Lerp(_eyes, eyes, .1f); _thaw = Mood is Order.Kneels or Order.Remembers or Order.Falls && Ice == 0 ? MathF.Min(1, _thaw + .006f) : _thaw;
        var q = _pose; if (steps) { _soles.Step(ref q, Feet, Ahead, cut || !_walked); if (_soles.Down >= 0 && Far(Feet, _from) > .006f) { _w.Cue("armour-step", _soles.At(_soles.Down), .7f); _w.Quake(_soles.At(_soles.Down), .06f); } } _walked = steps; Flinches(ref q); _motion.Tick(q, cut);
    }
    /// <summary>The hands go round the same shoulder as the stroke that they leave behind.</summary>
    private SatoriPose Swing(in SatoriPose stand, float t)
    {
        static float S(float x) => Easing.Smooth(x); var (from, to) = IceStroke.Arc(Kind); float turn = MathF.Sign(to - from), back = S(t / (Winds - 12f)), go = Math.Clamp((t - Winds) / IceStroke.Cut, 0, 1), home = S((t - Winds - 18) / 26); float a = from - turn * .30f * back * (1 - S((t - Winds + 5) / 5)); a = go > 0 ? float.Lerp(from, to + turn * .18f, 1 - (1 - go) * (1 - go) * .6f - .4f * (1 - go)) : a;
        // He draws it back over the right shoulder with its flat side toward you, and turns the edge only when he strikes. Otherwise one would see a thin line over his helmet.
        float shows = back * (1 - S((t - Winds + 7) / 7)); if (Kind == Cuts.Cleave && go <= 0) a = float.Lerp(a, 1.50f, shows);
        var y = Kind switch { Cuts.Cleave => Vector3.Normalize(new(1.15f * shows, 1, 0)), Cuts.Sweep => Vector3.Normalize(new(1, .10f, 0)), _ => Vector3.Normalize(new(-.62f, .78f, 0)) }; var x = -Vector3.UnitZ; var (sin, cos) = MathF.SinCos(a); var way = x * cos + y * sin; if (Kind != Cuts.Cleave) way = Vector3.Normalize(Vector3.Lerp(way, Kind == Cuts.Sweep ? new(.96f, .22f, .10f) : new(.80f, -.52f, .12f), shows)); /* Each of the three begins somewhere else: over the shoulder, level at his side, low at his hip. */ var edge = (y * cos - x * sin) * turn; if (shows > 0) { var (rs, rc) = MathF.SinCos(1.05f * shows); edge = edge * rc + Vector3.Cross(way, Vector3.Normalize(edge - way * Vector3.Dot(way, edge))) * rs; } var pivot = new Vector3(0, IceStroke.High(Kind) / Size, 0); if (Kind == Cuts.Cleave) pivot += new Vector3(.16f, .06f, -.05f) * shows; else pivot += new Vector3(-.10f, Kind == Cuts.Sweep ? 0 : -.10f, -.16f) * shows;
        var p = LordPose.Held(stand, pivot + way * .46f + x * .06f, way, edge); float hits = S((t - Winds + 2) / 6) * (1 - home); p.Hips = stand.Hips + new Vector3(0, -.05f * hits, .06f * back * (1 - hits) - .10f * hits); p.Spine = new(0, 1, .10f * back * (1 - hits) - .26f * hits); p.Twist = Kind switch { Cuts.Cleave => .10f, Cuts.Sweep => .55f, _ => -.45f } * (back * (1 - hits) - hits * (Kind == Cuts.Cleave ? 0 : 1)); p.Front = new(0, -.12f, -1); p.ElbowL = new(-1, -.2f, .1f); p.ElbowR = new(1, -.2f, .1f); return LordPose.Toward(LordPose.Toward(stand, p, S(t / 16), 9), stand, home, 9);
    }

    // The same that people do when they are cut, see Blade.Flinch, in iron: the helmet goes with the steel, one foot goes back and catches him, and after a heavy cut the left hand leaves the hilt and goes to the breast. While the ice still holds him up it is only his head.
    private void Flinches(ref SatoriPose p)
    {
        if (!Hostile || _w.Hunter.Latest(this) is not { } b || b.Hard && !b.Heavy || _w.Tick - b.Tick is not (>= 0 and < 84 and var age)) return; static float S(float x) => Easing.Smooth(Math.Clamp(x, 0, 1));
        var side = Right(Ahead); var from = Flat(Feet - _w.Hunter.Feet); var blow = Flat(b.Way); var go = Unit((Length(blow) > .01f ? Unit(blow) : default) + Scale(Unit(from), .75f)); var way = new Vector3(Dot(go, side), 0, -Dot(go, Ahead));
        float much = (b.Heavy ? 1 : .6f) * (Open ? 1 : .45f), head = much * S((age + 1) / 3f) * (1 - S((age - 5) / 22f)), step = Open && _low < .2f ? much * S((age - 2) / 9f) * (1 - S((age - 44) / 18f)) : 0, hand = Open && b.Heavy ? S((age - 7) / 9f) * (1 - S((age - 56) / 26f)) : 0;
        p.Front += new Vector3(way.X * .75f * head, (way.Z > 0 ? .55f : -.55f) * MathF.Abs(way.Z) * head - .30f * hand, 0); p.Tilt += way.X * .45f * head + .10f * hand; p.Spine += way * (.26f * head) + new Vector3(0, 0, -.20f * hand); p.Twist += way.X * .30f * head; p.Hips += way * (.07f * step) - new Vector3(0, .045f * step, 0);
        var back = way * (.24f * step); if (way.X < 0) p.FootL += back; else p.FootR += back; if (hand <= 0) return;
        p.WristL = Vector3.Lerp(p.WristL, p.Hips + new Vector3(-.06f, .34f, -.27f), hand); p.AlongL = Vector3.Lerp(p.AlongL, new(.9f, .15f, -.1f), hand); p.PalmL = Vector3.Lerp(p.PalmL, new(.1f, 0, 1), hand); p.ElbowL = Vector3.Lerp(p.ElbowL, new(-1, -.5f, .1f), hand); p.CurlL = float.Lerp(p.CurlL, .35f, hand);
    }

    public override void Draw(Canvas canvas)
    {
        if (Mood == Order.Gone) return; if (!(Mood is Order.Falls or Order.Remembers && Ticks >= 330)) Guard.Draw(canvas); var ahead = Vector3.Normalize(Vector3.Lerp(_faced, Ahead, canvas.Blend)); int first = canvas.Scene.Batches.Count; LordLook.Draw(canvas, _motion, canvas.Between(_from, Feet), Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-ahead.X, -ahead.Z)), Ice, float.Lerp(_eyesWas, _eyes, canvas.Blend), _thaw);
        // A cold edge along the helmet and the shoulders, from behind him wherever one stands. It is for him alone, or the wall behind him would be as bright.
        var all = canvas.Scene.Batches; for (int i = first; i < all.Count; i++) all[i] = all[i] with { Layers = all[i].Layers | Edged }; var neck = canvas.Between(_from, Feet) + new Vector3(0, 1.62f * Size, 0); var away = Vector3.Normalize((neck - canvas.Eye) with { Y = 0 } + new Vector3(0, 0, .001f)); var beside = new Vector3(-away.Z, 0, away.X);
        foreach (int side in (int[])[-1, 1]) canvas.Lights.Add(Mantis.Rendering.LocalLight.Point(neck + (away * .85f + beside * (side * 1.0f) + new Vector3(0, .55f, 0)) * Size, (side < 0 ? new Vector3(.40f, .86f, 1) : new(.66f, .60f, 1)) * (side < 0 ? 5.0f : 3.4f) * Size * Size, 3.4f * Size) with { Scatter = 0, Specular = .5f, Layers = Edged, ShadowLayers = 0 });
        // The hall is dark, and he is black. What little light the ice has lies round him, and every stroke that hangs has some of its own.
        // The fires he has always blown out are allowed to shine on him now.
        if (_thaw > 0 && Mood is Order.Kneels or Order.Remembers or Order.Falls) canvas.Lights.Add(Mantis.Rendering.LocalLight.Point(Feet + Ahead * 1.7f + Vector3.Cross(Ahead, Vector3.UnitY) * 1.3f + new Vector3(0, 1.7f, 0), new Vector3(1, .56f, .24f) * (1.25f + .10f * MathF.Sin(canvas.Time * 7.3f) * MathF.Sin(canvas.Time * 3.1f)) * _thaw, 5.5f, false) with { Falloff = 1.2f, Scatter = 0 });
        Abbot.Moon(canvas, canvas.Between(_from, Feet), Mood == Order.Sits ? 1.2f : Mood == Order.Rises ? 3.6f : Mood is Order.Kneels or Order.Falls or Order.Remembers ? 3.4f : 2.7f - .7f * Math.Min(1, Strokes.Count), true);
        float near = Hostile && Beat < Warns ? Easing.Smooth(1 - (Beat - canvas.Blend) / Warns) : 0; foreach (var s in Strokes) { s.Draw(canvas, near); float glow = s.Gone >= 0 ? 5 * MathF.Exp(-s.Gone * .22f) : (.45f + 1.3f * near) * Math.Clamp(s.Age / 9f, 0, 1) * (1 - s.Melts / (float)IceStroke.Lost); if (glow > .03f) canvas.Lights.Add(Mantis.Rendering.LocalLight.Point(s.Middle + s.N * (Dot(s.N, canvas.Eye - s.Middle) > 0 ? .9f : -.9f) + new Vector3(0, .5f, 0), new Vector3(.38f, .68f, 1) * glow * .5f, 7, false) with { Scatter = .12f }); } if (Broke is { } b && Age - b.Tick < 220) IceStroke.Burst(canvas, b.At, Ahead, Age - b.Tick - 1 + canvas.Blend, b.Seed);
    }
}
