using System.Numerics;
using MantisProject.Skies;
using static MantisProject.Exact;

namespace MantisProject.Blade;

internal enum Asks { Away, Waits, Asks, Lets, Ready, Fights, Beaten, Mourns, Shares, Leaves }
internal enum Bears_ { Stands, Guards, Strikes, Reels, Kneels, Falls }

/// <summary>How a man stands at a moment. Steel is in his own numbers: X to his right, Y from the ground, Z ahead, for somebody a metre and a half tall.</summary>
/// <param name="Bow">How far the back leans forward, in radians.</param><param name="Low">How far the knees are down, 1 is on the ground.</param><param name="Fall">0 stands, 1 lies on the back.</param>
/// <param name="Hands">Where the hands are when they hold no steel: 0 at the sides, 1 at what he carries.</param>
internal readonly record struct ManPose(Vector3 Feet, Vector3 Ahead, Carry Steel, float Bow, float Twist, float Low, float Fall, float Hands, float Tall)
{
    public static ManPose Between(in ManPose a, in ManPose b, float t) { var w = Vector3.Lerp(a.Ahead, b.Ahead, t); return new(Vector3.Lerp(a.Feet, b.Feet, t), w.LengthSquared() > 1e-4f ? Vector3.Normalize(w) : b.Ahead, Carry.Between(a.Steel, b.Steel, t), float.Lerp(a.Bow, b.Bow, t), float.Lerp(a.Twist, b.Twist, t), float.Lerp(a.Low, b.Low, t), float.Lerp(a.Fall, b.Fall, t), float.Lerp(a.Hands, b.Hands, t), b.Tall); }
    public Vector3 World(Vector3 own) => Feet + Scale(Right(Ahead), own.X * Tall) + new Vector3(0, own.Y * Tall, 0) + Scale(Ahead, own.Z * Tall);
}

/// <summary>One stroke of a man who had to learn it from somebody who could do it better.</summary>
internal readonly record struct Hew(int Winds, int Falls, int Rests, Carry Back, Carry Over, Carry End, float Hurts, float Steps);

/// <summary>One of the three. Role 0 talks, 1 holds the lantern, and 2 has never drawn.</summary>
internal sealed class Asker(ProjectGame w, Askers all, int role) : Foe(6)
{
    public const float Long = .72f; public float Tall => role switch { 0 => 1.20f, 1 => 1.01f, _ => .96f }; public const int Skull = 0, Chest = 1, Hips = 2, Legs = 3, Lamp = 4, Steel = 5;
    public static readonly Carry Middle = new(new(.03f, .88f, .34f), new(0, .42f, .90f), new(0, -.9f, .42f)), Down = new(new(.24f, .74f, .16f), new(.10f, -.55f, .82f), new(0, -.82f, -.55f)), Aside = new(new(.40f, 1.02f, .16f), new(.92f, .25f, .10f), new(.1f, -.6f, .8f)), Short_ = new(new(.20f, .92f, .26f), new(-.10f, .30f, .94f), new(0, -.94f, .30f));
    private static readonly Hew[] Hews =
    [
        new(48, 9, 42, new(new(.04f, 1.44f, .06f), new(.05f, .62f, -.78f), new(0, .78f, .62f)), new(new(.02f, 1.28f, .40f), new(0, .62f, .78f), new(0, -.78f, .62f)), new(new(0, .82f, .46f), new(-.05f, -.22f, .97f), new(0, -.97f, -.22f)), 13, 1.5f),
        new(37, 8, 36, new(new(.24f, 1.14f, .10f), new(.28f, .94f, -.18f), new(-.2f, .1f, .97f)), new(new(.14f, 1.08f, .40f), new(.45f, .25f, .86f), new(-.85f, -.3f, .4f)), new(new(-.16f, .92f, .34f), new(-.80f, .02f, .60f), new(-.6f, -.1f, -.8f)), 12, 1.3f),
        // The one with the lantern has only one hand for it, and too much courage at the end of it.
        new(58, 11, 58, new(new(.30f, 1.02f, -.04f), new(-.10f, .20f, .97f), new(0, -.97f, .2f)), new(new(.18f, 1.04f, .30f), new(-.12f, .12f, .98f), new(0, -.98f, .12f)), new(new(.04f, 1.06f, .52f), new(-.10f, .05f, .99f), new(0, -.99f, .05f)), 8, 1.9f),
        // The first one again, but nothing below the arms believes in it. The blade starts and stops. He wants to see what you do.
        new(48, 5, 30, new(new(.04f, 1.44f, .06f), new(.05f, .62f, -.78f), new(0, .78f, .62f)), new(new(.03f, 1.36f, .22f), new(.02f, .85f, .10f), new(0, -.10f, .99f)), new(new(.03f, 1.34f, .24f), new(.02f, .84f, .16f), new(0, -.16f, .99f)), 0, 0),
    ];

    public int Role => role; public Bears_ Mood { get; private set; } = Bears_.Stands; public int Ticks { get; private set; } public int Age { get; private set; }
    public ManPose Pose, Was; public bool Armed { get; private set; } public bool Lies => Mood == Bears_.Falls; public bool Out => Mood is Bears_.Kneels or Bears_.Falls; public float Wounds { get; private set; } public (int Age, Vector3 At) Struck_ = (-999, default);
    /// <summary>Where he wants to stand, how fast he goes there, and what he looks at.</summary>
    public Vector3 Goal; public float Speed = 1.4f; public Vector3 Looks; public float Bows; public int Parried { get; private set; } public int Which { get; private set; }
    public Hew Now => Hews[Which]; public bool Strikes => Mood == Bears_.Strikes; private bool _hit, _quick; private Vector3 _way, _aim;
    /// <summary>Only shown, not meant. Whoever answers it is cut from the other side, and whoever stands still sees him fall over his own arms.</summary>
    public bool Feints => Mood == Bears_.Strikes && Which == Shown; public const int Shown = 3; public bool Sly { get; private set; } private float _twist, _bow, _low, _fall, _hands; private Carry _steel = Down; private float _gone;

    /// <summary>Nobody sees the third one, but the owl does.</summary>
    public override Vector3? Lurks => role == 2 && !Out && all.Mood is Asks.Waits or Asks.Asks ? Feet : null;
    public bool There => all.Mood != Asks.Away; public override bool Here => There && !Out && all.Mood is Asks.Waits or Asks.Asks or Asks.Ready or Asks.Fights or Asks.Lets && There; public override bool Hostile => Here && all.Mood == Asks.Fights;
    public override bool Open => Mood == Bears_.Reels || Unguarded > 0; public override bool Hard(int part) => part is Steel or Skull; public override bool Reachable => Hostile && role != 2; public override Vector3 Head => Body[Skull].A; public override Vector3 Heart => Body[Chest].A;
    public override string ToString() => $"{(role switch { 0 => "Hyogo", 1 => "Denji", _ => "Moku" })} {Mood} {Ticks} health {Health:F0} at {Feet:F1}";
    /// <summary>The middle of the lantern that hangs from the stick in his left hand.</summary>
    public Vector3 Paper => Pose.World(new(-.26f, .78f + .30f * _hands - .4f * _low, .62f));

    public void Go(Bears_ mood) { (Mood, Ticks, _hit) = (mood, 0, false); if (mood != Bears_.Reels) Lost = false; if (mood is Bears_.Kneels or Bears_.Falls) Armed = false; }
    public void Place(Vector3 at, Vector3 ahead) { Feet = Goal = Ground.On(at); Ahead = Unit(Flat(ahead)); Looks = Feet + Scale(Ahead, 5); Health = role == 0 ? 30 : role == 1 ? 18 : 14; (Armed, Parried, Wounds, Bows, Speed) = (false, 0, 0, 0, 1.4f); Sly = _quick = false; (_twist, _bow, _low, _fall, _hands) = (0, 0, 0, 0, role == 1 ? -.85f : 0); _steel = Down; Struck_ = (-999, default); (Lost, _heavy) = (false, -999); Array.Clear(Hurt); Go(Bears_.Stands); Set(); Was = Pose; Array.Copy(Body, Before, Body.Length); if (!w.Foes.Contains(this)) w.Foes.Add(this); }
    /// <summary>Two heavy cuts in a row, and the point of his sword hangs to the ground. For half a second nothing stands between you and him.</summary>
    public bool Lost { get; private set; } private int _heavy = -999;
    public void Leave() { w.Foes.Remove(this); Go(Bears_.Stands); Armed = false; }
    public void Draws() { if (Armed || role == 2) return; Armed = true; _steel = Down; w.Cue("sheath", Feet + new Vector3(0, .9f, 0), role == 0 ? .8f : .5f); }
    public void Lowers() { Armed = false; if (!Out) Go(Bears_.Stands); }
    public void Strike(int which, Vector3 at) { Which = which; _quick = false; Go(Bears_.Strikes); _aim = at; w.Cue("cloth", Feet + new Vector3(0, 1.1f, 0), .6f); }

    private void Set()
    {
        Pose = new(Feet, Ahead, _steel, _bow, _twist, _low, _fall, _hands, Tall); float up = Tall * (1 - .42f * _low); var (s, c) = SinCos(_bow); var (fs, fc) = SinCos(_fall * 1.5708); Vector3 At(float y, float z) { float h = y * up, l = z; if (y > .85f) { float over = (y - .85f) * up; h = .85f * up + over * c; l += over * s; } return Feet + new Vector3(0, .10f + (h - .10f) * fc, 0) + Scale(Ahead, l * fc - h * fs); }
        Body[Skull] = new(At(1.36f, .02f), At(1.44f, .03f), .115f); Body[Chest] = new(At(1.02f, 0), At(1.20f, 0), .165f); Body[Hips] = new(At(.76f, 0), At(.92f, 0), .165f); Body[Legs] = new(At(.12f, .02f), At(.62f, 0), .15f);
        Body[Lamp] = role == 1 && all.Lit ? new(Paper - new Vector3(0, .10f, 0), Paper + new Vector3(0, .10f, 0), .12f) : Body[Legs]; if (Armed) { var hilt = Pose.World(_steel.Hilt); var way = Way(_steel.Point); Body[Steel] = new(hilt + Scale(way, .10f), hilt + Scale(way, role == 1 ? .42f : Long), .02f); } else Body[Steel] = Body[Hips];
    }
    private Vector3 Way(Vector3 own) => Unit(Scale(Right(Ahead), own.X) + new Vector3(0, own.Y, 0) + Scale(Ahead, own.Z));

    public override void Tick()
    {
        Array.Copy(Body, Before, Body.Length); Was = Pose; if (!There) return; Ticks++; Age++; var h = w.Hunter; bool asks = all.Mood is Asks.Waits or Asks.Asks or Asks.Lets; float bow = Bows, twist = 0, low = 0, fall = 0, hands = role == 1 ? asks ? -.85f : .4f : role == 2 && all.Mood is Asks.Ready or Asks.Fights ? 1 : 0, quick = .12f; var goal = Goal; float speed = Speed; var want = role == 1 ? Short_ : Middle; bool fights = all.Mood is Asks.Ready or Asks.Fights;
        switch (Mood)
        {
            case Bears_.Stands or Bears_.Guards:
                if (role == 1 && fights) hands = 1; if (fights) low = .10f; if (role == 2 && all.Mood == Asks.Fights) twist = .03f * SinCos(Age * .9).Sin; /* his hands shake */ break;
            case Bears_.Strikes:
            {
                if (Feints)
                {
                    // Raising the blade or jumping aside: that is what he waits for. Then it comes from the side, at once.
                    if (Ticks is > 30 and < 60 && (h.Guarding || h.Dodging)) Quick();
                    else if (Ticks >= 62) { Sly = false; _way = Ahead; w.Cue("road-foot", Feet, 1.6f); Go(Bears_.Reels); break; }
                }
                var b = Now; int t = Ticks; goal = Feet; low = Feints ? 0 : .14f; if (t < b.Winds - 7) _aim = all.Known; Looks = _aim;
                if (t < b.Winds) { (want, quick) = (b.Back, _quick ? .3f : .15f); twist = Which == 1 ? -.45f : Which == 2 ? -.5f : 0; bow = Which == 0 ? -.10f : Feints ? -.24f : 0; }
                else if (t < b.Winds + b.Falls) { float u = (t - b.Winds + 1) / (float)b.Falls; want = u < .5f ? Carry.Between(b.Back, b.Over, u * 2) : Carry.Between(b.Over, b.End, u * 2 - 1); quick = 1; twist = Which == 1 ? .5f * u : Which == 2 ? .35f * u : 0; bow = .26f * u; }
                else { want = b.End; quick = .3f; bow = .26f; twist = Which == 0 ? 0 : .4f; if (t > b.Winds + b.Falls + 16) { want = role == 1 ? Short_ : Middle; quick = .08f; bow = .05f; twist = 0; } }
                if (t == b.Winds && !Feints) w.Cue("whoosh", Feet + Scale(Ahead, .8f) + new Vector3(0, 1.1f, 0), .75f); if (!Feints && t > b.Winds - 6 && t <= b.Winds + b.Falls) { var on = Flat(_aim - Feet); float left = Length(on) - (Which == 2 ? .95f : 1.20f); if (left > 0) { goal = Feet + Scale(Unit(on), left); speed = b.Steps * 4; } }
                if (t > b.Winds + b.Falls + b.Rests) Go(Bears_.Guards); break;
            }
            case Bears_.Reels: want = Lost ? Down : Aside; quick = Lost ? .18f : .32f; bow = -.14f * MathF.Max(0, 1 - Ticks / 46f); twist = .5f * MathF.Max(0, 1 - Ticks / 60f); goal = Feet; if (Ticks is < 11 or > 34 and < 45) Feet = Ground.Walk(Feet, Scale(_way, .024f), .24f); if (Ticks > 64) Go(Bears_.Guards); break;
            case Bears_.Kneels: low = 1; goal = Feet; bow = MathF.Max(Bows, .20f); hands = 0; break;
            case Bears_.Falls: { float t = Math.Clamp((Ticks - 16) / 30f, 0, 1); low = Ticks < 22 ? .8f : .8f * MathF.Max(0, 1 - (Ticks - 22) / 20f); fall = t * t; goal = Feet; hands = 0; if (Ticks == 46) { w.Cue("geta", Feet, .6f); w.Cue("cloth", Feet, 1); } break; }
        }
        var from = Feet; var way = Flat(goal - Feet); float far = Length(way); if (far > .06f && speed > 0) Feet = Ground.Walk(Feet, Scale(way, MathF.Min(speed / 60, far * .2f) / far), .24f); else Feet.Y = Ground.Floor(Feet);
        // Straw sandals. The one behind you is heard before he is seen.
        float before = _gone; _gone += Far(from, Feet) / .42f; if ((int)before != (int)_gone && !Strikes && Mood != Bears_.Reels) { w.Cue("road-foot", Feet, role == 2 ? 1.5f : .8f); if (role == 2 && all.Mood == Asks.Asks) w.Cue("straw", Feet, .35f); }
        if (!Out) { var off = Flat(Feet - h.Feet); float near = Length(off); if (near is > .01f and < .62f) Feet = Ground.Walk(Feet, Scale(off, (.64f - near) * .5f / near), .24f); foreach (var other in all.Men) if (other != this && Far(other.Feet, Feet) is > .01f and < .8f and var tight) Feet = Ground.Walk(Feet, Scale(Flat(Feet - other.Feet), (.8f - tight) * .2f / tight), .24f); }
        var look = Flat(Looks - Feet); if (!Lies && Length(look) > .2f) Ahead = Turn(Ahead, Unit(look), Mood == Bears_.Strikes ? .05f : Mood == Bears_.Reels ? .02f : .09f);
        _steel = Carry.Between(_steel, want, quick); _bow = Mix(_bow, bow, .09f); _twist = Mix(_twist, twist, Mood == Bears_.Strikes ? .25f : .12f); _low = Mix(_low, low, .07f); _fall = fall; _hands = Mix(_hands, hands, .08f); Set();
    }

    /// <summary>Ticks until the blow is there.</summary>
    public override Vector3 Striker => Body[Steel].A;
    public override int Soon => Mood == Bears_.Strikes && !Feints && Armed && !_hit && Ticks <= Now.Winds + 5 ? Now.Winds + 5 - Ticks : -1;
    public override int Seems => Feints && Ticks <= Now.Winds + 5 ? Now.Winds + 5 - Ticks : Soon;
    public override string NowComes => Feints ? "" : role == 0 ? "sword" : "short";
    public override void Touch()
    {
        var h = w.Hunter; if (Mood != Bears_.Strikes || Feints || _hit || !Armed || h.Act is Act.Down or Act.Held) return; int t = Ticks - Now.Winds; if (t < 1 || t > Now.Falls) return;
        var (_, _, d) = Closest(Body[Steel].A, Body[Steel].B, h.Feet + new Vector3(0, .35f, 0), h.Feet + new Vector3(0, h.Crouched ? .95f : 1.45f, 0)); var (_, _, before) = Closest(Before[Steel].A, Before[Steel].B, h.Feet + new Vector3(0, .35f, 0), h.Feet + new Vector3(0, h.Crouched ? .95f : 1.45f, 0)); if (MathF.Min(d, before) > .30f) return;
        _hit = true; var answer = h.Struck(_quick ? 6 : Now.Hurts, Feet, true, _quick ? "sword-quick" : role == 0 ? "sword" : "short"); var on = h.Eyes + Scale(Ahead, -.7f); if (answer == Answer.Hit) w.Cue("flesh", h.Feet, .7f); if (answer == Answer.Miss && h.Dodging && !_quick) Sly = role == 0; if (answer != Answer.Parried) return;
        // Beaten aside, his arm goes with the blade. The second time it does not come back.
        w.Cue("clash", on, 1); if (_quick) { Go(Bears_.Guards); return; } Parried++; Sly = role == 0; _way = Scale(Unit(Flat(Feet - h.Feet)), 1); if (Parried >= 2) Loses(); else Go(Bears_.Reels);
    }
    private void Quick() { Which = 1; Ticks = Hews[1].Winds - 16; _hit = false; _quick = true; w.Cue("cloth", Feet + new Vector3(0, 1.1f, 0), .9f); }
    /// <summary>His blade flies out of his hand and lies on the road.</summary>
    private void Loses() { Go(Bears_.Reels); Armed = false; all.Flung(this, Pose.World(_steel.Hilt)); w.Cue("clash", Pose.World(_steel.Hilt), .8f); }

    public override Coat Wears(int part) => part == Skull ? Coat.Hair : part == Lamp && role == 1 && all.Lit ? Coat.Paper : part == Steel ? Coat.None : Coat.Cloth;
    public override void Startles(Vector3 at) { if (!Hostile) return; _way = Unit(Flat(Feet - at)); Go(Bears_.Reels); }
    public override void Anew(int ticks) { if (Open) Ticks = Math.Max(2, Ticks - ticks); }
    public override Minds Minds => Out ? Minds.Nothing : Minds.Dazzled; public override void Lit() => w.Once("The light stings in their eyes. They strike where you stood.", 200);
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        if (!Here) return 0; Struck_ = (Age, at); if (role == 1 && part == Lamp && all.Lit) { all.Darkens(Paper); w.Cue("paper", at, 1); all.Struck(this); return 0; }
        if (part == Steel && Armed) { w.Cue("clash", at, .9f); all.Struck(this); if (Mood == Bears_.Reels && (Parried > 0 || role != 0)) Loses(); return 0; }
        // A quick cut at somebody who stands with his blade before him only meets the blade. He has seen how you do it, and shows you something.
        if (role == 0 && Armed && force <= 9 && (Mood == Bears_.Guards || Feints) && all.Mood == Asks.Fights && Dot(Unit(Flat(w.Hunter.Feet - Feet)), Ahead) > .5f) { w.Cue("clash", at, .9f); Lessons.Of(w).Slid(w, "guard", 3); all.Struck(this); Sly = true; if (Feints) Quick(); return 0; }
        float cost = force * (part == Skull ? 1.5f : part == Legs ? .7f : 1) * (Open ? 1.3f : 1); Wounds += cost; Hurt[part] += cost; Health -= cost; w.Cue("flesh", at, .7f); all.Struck(this); if (Health <= 0) { Health = 0; Go(role == 0 ? Bears_.Falls : Bears_.Kneels); all.Fell(this); return cost; }
        bool again = force > 9 && Age - _heavy < 150; if (force > 9) { _heavy = again ? -999 : Age; w.Cue("stagger", Feet, 1); }
        // The second one in a row takes the line of the sword from him. He has to step back once more, and only then does he find it again.
        if (again && Armed) { _way = Unit(Flat(Feet - w.Hunter.Feet)); Go(Bears_.Reels); (Ticks, Lost) = (34, true); w.Cue("steel-drops", Feet + new Vector3(0, .9f, 0), 1); w.Cue("opening", Feet + new Vector3(0, 1.1f, 0), 1); return cost; }
        if (role == 0 && Mood == Bears_.Reels) { if (force <= 9) Ticks = Math.Max(Ticks, 42); return cost; } if (Mood != Bears_.Strikes || Ticks < Now.Winds - 10 || force > 9) { _way = Unit(Flat(Feet - w.Hunter.Feet)); Go(Bears_.Reels); if (role == 0 && force <= 9) Ticks = 34; } return cost;
    }
}

/// <summary>
/// Three men without a master, wet, hungry and well brought up. They ask politely for the sword of whoever comes by. One talks, one holds the lantern, and one stands behind you.
/// The one who talks never strikes first. Whoever cuts the lantern fights in the dark, and so do they. If the talker's blade lies on the road, it is over, for the other two only stay for him.
/// </summary>
internal sealed class Askers
{
    private readonly ProjectGame _w; public readonly Asker[] Men; public Asks Mood { get; private set; } = Asks.Away; public int Ticks { get; private set; } public int Age { get; private set; }
    /// <summary>The lantern burns. Then where it fell, and how long ago.</summary>
    public bool Lit { get; private set; } = true; public (Vector3 At, int Age) Fell_ = (default, -9999); public bool Set { get; private set; }
    /// <summary>Where his blade flies to, and when it was beaten out of his hand.</summary>
    public (Vector3 From, Vector3 To, int Age) Thrown = (default, default, -9999); public readonly Vector3[] Roots = new Vector3[2]; public Vector3 Across { get; private set; } = new(1, 0, 0);
    /// <summary>Where they think that you are.</summary>
    public Vector3 Known { get; private set; } public bool Knows { get; private set; }
    public int Road { get; private set; } private float _s; private int _way = 1, _back, _guard, _turn, _wait, _lost, _calls, _stumbled = -999; private float _near; private bool _first, _asked; private Vector3 _along = new(0, 0, 1);
    public Askers(ProjectGame w) { _w = w; Men = [new(w, this, 0), new(w, this, 1), new(w, this, 2)]; }
    private Asker Hyogo => Men[0]; private Asker Denji => Men[1]; private Asker Moku => Men[2];

    private static readonly string[] Says =
    [
        "“Forgive us,” says the one in front, and bows. “We would like your sword, please.”", "“That is a pity,” he says. “Mind the root behind you.”", "“Excuse us,” he says, and they come.", "“Oh,” he says. “Then please take your time.”", "“Hyogo?” somebody asks behind you. “Where are you?”",
        "“Thank you,” says Hyogo. He looks at his hand for a while.", "“He had only asked,” says the one with the lantern.", "“There are three of us,” says Hyogo, and divides it into four.", "“Would they take three?” asks Hyogo.", "“I have sold it,” says Moku. “It had never been out.”"
    ];
    /// <summary>Whose mouth a line comes from, or -1. The last one is said by day.</summary>
    public static int By(string text) => Array.IndexOf(Says, text) switch { -1 => -1, 4 or 9 => 2, 6 => 1, _ => 0 };
    public static string Sold => Says[9];
    private void Speak(int line, int ticks) => _w.Speak(Says[line], ticks);

    public void Go(Asks mood) { (Mood, Ticks) = (mood, 0); if (mood == Asks.Asks) _near = 99; }
    private Vector3 On(float on, float side = 0) => Hounds.Roadside.On(Road, _s + _way * on, _way * side);
    public void Place(int road, float s, int way)
    {
        (Road, _s, _way, Lit, Set, _first, _asked) = (road, s, way, true, false, true, false); (_back, _guard, _turn, _wait, _lost, _calls) = (0, 0, 0, 0, 0, 0); Fell_ = (default, -9999); Thrown = (default, default, -9999); var to = On(-5) - On(0); _along = Unit(Flat(to)); Across = Right(_along);
        Hyogo.Place(On(0, .2f), to); Denji.Place(On(.7f, 1.4f), to); Moku.Place(On(-9, -4.6f), Flat(On(0) - On(-9))); (Roots[0], Roots[1]) = (On(-7.6f), On(7.6f)); Known = _w.Hunter.Feet; Go(Asks.Waits);
    }
    public void Leave() { Go(Asks.Away); foreach (var m in Men) m.Leave(); }
    /// <summary>For pictures: how it is after something has happened.</summary>
    public void Skip(string how) { Go(Asks.Asks); Ticks = 200; _asked = true; Moku.Place(_w.Hunter.Feet - Scale(_w.Hunter.Ahead, 3.2f), _w.Hunter.Ahead); if (how == "fight") Begins(); else if (how == "dark") { Begins(); Darkens(Denji.Paper); } else if (how == "beaten") { Begins(); Hyogo.Draws(); Flung(Hyogo, Hyogo.Feet + new Vector3(0, 1, 0)); } else if (how == "mourn") { Begins(); Hyogo.Draws(); Hyogo.Wound(Asker.Chest, 99, Hyogo.Heart, "blade"); } else if (how == "rice") Shares(); }

    private void Begins() { if (Mood == Asks.Fights) return; Go(Asks.Fights); Hyogo.Draws(); Denji.Draws(); foreach (var m in Men) if (!m.Out && m.Mood != Bears_.Reels) m.Go(Bears_.Guards); _wait = 40; _turn = 0; }
    /// <summary>One of them was struck, or his steel.</summary>
    public void Struck(Asker who) { if (Mood is Asks.Asks or Asks.Waits or Asks.Ready or Asks.Lets) { _first = false; Begins(); _wait = 70; } Known = _w.Hunter.Feet; }
    public void Darkens(Vector3 at) { if (!Lit) return; Lit = false; Fell_ = (Ground.On(at) + new Vector3(0, .12f, 0), Age); _calls = 120; }
    public void Flung(Asker who, Vector3 from)
    {
        var to = Ground.On(who.Feet + Scale(Right(who.Ahead), 2.1f) + Scale(who.Ahead, .4f)); if (who == Hyogo) { Thrown = (from, to, Age); Ends(Asks.Beaten); } else who.Go(Bears_.Kneels);
    }
    public void Fell(Asker who) { if (who != Hyogo) return; Thrown = (who.Feet + new Vector3(0, .9f, 0), Ground.On(who.Feet + Scale(Right(who.Ahead), .9f) - Scale(who.Ahead, .3f)), Age); Ends(Asks.Mourns); }
    private void Ends(Asks how) { Go(how); _w.Hush(); _w.Facts["road.three"] = how switch { Asks.Beaten => "beaten", Asks.Mourns => "dead", _ => "rice" }; Denji.Lowers(); Moku.Lowers(); if (how == Asks.Beaten) Hyogo.Lowers(); }
    private void Shares() { Ends(Asks.Shares); Hyogo.Lowers(); }

    public void Tick()
    {
        Age++; Ticks++; if (Mood == Asks.Away) return; var h = _w.Hunter; float far = Far(h.Feet, Hyogo.Feet); var to = Unit(Flat(Hyogo.Feet - h.Feet)); float facing = Dot(to, h.Ahead); foreach (var m in Men) { m.Bows = 0; m.Speed = 1.4f; m.Looks = h.Feet; }
        if (_calls > 0 && --_calls == 0 && !Moku.Out) { Speak(4, 200); } foreach (var root in Roots) Stumbles(h, root); if (Mood is not (Asks.Fights or Asks.Leaves) && far > (Mood == Asks.Waits ? 190 : 75) || !Air.Dark(_w) && far > 40) { if (_w.Fact("road.three") == "" && _asked) _w.Facts["road.three"] = "passed"; Leave(); return; }
        switch (Mood)
        {
            case Asks.Waits: Denji.Goal = On(.7f, 1.4f); if (far > 30) foreach (var m in Men) m.Looks = On(-20); if (far < 6.6f && facing > .2f) Go(Asks.Asks); else if (far < 4) Go(Asks.Asks); break;
            case Asks.Asks:
            {
                Hyogo.Bows = Ticks is > 14 and < 84 ? .55f : .10f; Denji.Bows = Ticks is > 22 and < 150 ? 1.25f : .22f; /* too deep, and too long */ if (Ticks == 34) { Speak(0, 270); _asked = true; } Behind(h, to); if (Ticks == 150) _w.Cue("branch", Moku.Feet, .22f);
                _guard = h.Guarding || h.Act is Act.Draw or Act.Cut ? _guard + 1 : 0; if (_guard > 16) { Go(Asks.Ready); Speak(3, 220); Hyogo.Draws(); foreach (var m in Men) m.Go(Bears_.Guards); _guard = 0; break; }
                // Whoever shows them the back in the first moments has said something that he did not want to say.
                _back = Ticks > 60 && facing < -.35f && far < 11 ? _back + 1 : Math.Max(0, _back - 2); if (_back > 26 && Ticks < 900) { Speak(2, 170); Begins(); _wait = 80; break; } _near = MathF.Min(_near, far); if (Ticks > 60 && far > _near + 2.7f && far > 4.6f) { Go(Asks.Lets); if (_asked) Speak(1, 210); } break;
            }
            case Asks.Lets: { foreach (var m in Men) m.Bows = Ticks is > 20 and < 80 ? .4f : 0; Moku.Goal = On(-.3f, -1.5f); Moku.Speed = 1.6f; if (far < 4.4f && facing > .3f && Ticks > 200) { Go(Asks.Asks); Ticks = 300; } break; }
            case Asks.Ready:
                // He means it. Nobody strikes before you do.
                Behind(h, to); Hyogo.Goal = far > 3.4f ? h.Feet - Scale(to, 3.0f) : far < 2.2f ? Hyogo.Feet + Scale(to, .5f) : Hyogo.Feet; Denji.Goal = Hyogo.Feet + Scale(to, 1.2f) + Scale(Right(to), 1.7f); if (h.JustSwung && far < 4.5f) { _first = false; Begins(); _wait = 66; } else if (far > 9 && Ticks > 90) { foreach (var m in Men) m.Lowers(); Go(Asks.Lets); Speak(1, 210); } break;
            case Asks.Fights: Fights(h, far, to); break;
            case Asks.Beaten: Hyogo.Goal = Hyogo.Feet; Gathers(); if (Ticks == 70 && Hyogo.Wounds < 1) Speak(5, 220); if (Ticks < 330) Hyogo.Looks = Hyogo.Feet + Hyogo.Ahead; foreach (var m in Men) m.Bows = Ticks is > 340 and < 420 ? .7f : 0; break;
            case Asks.Mourns:
                foreach (var m in Men) if (m.Role > 0 && !m.Out) { m.Goal = Hyogo.Feet + Scale(Right(Hyogo.Ahead), m.Role == 1 ? .95f : -.95f) - Scale(Hyogo.Ahead, .55f); m.Speed = 2.2f; m.Looks = Hyogo.Feet - Scale(Hyogo.Ahead, .5f); if (Far(m.Feet, m.Goal) < .22f && Ticks > 60) { m.Go(Bears_.Kneels); if (m.Role == 1 && Lit) { Set = true; Fell_ = (Ground.On(m.Feet + Scale(m.Ahead, .5f) + Scale(Right(m.Ahead), -.35f)) + new Vector3(0, .15f, 0), Age); _w.Cue("wood", m.Feet, .3f); } } }
                    else if (m.Role > 0) { m.Bows = .55f; m.Looks = Hyogo.Feet - Scale(Hyogo.Ahead, .5f); } if (Ticks == 330) Speak(6, 220); break;
            case Asks.Shares: Hyogo.Goal = Hyogo.Feet; foreach (var m in Men) { if (m.Role > 0) { m.Goal = Hyogo.Feet + Scale(Hyogo.Ahead, .75f) + Scale(Right(Hyogo.Ahead), m.Role == 1 ? .95f : -.95f); m.Speed = 1.9f; } m.Looks = Cloth; if (!m.Out && Ticks > 60 && (m.Role == 0 || Far(m.Feet, m.Goal) < .25f)) m.Go(Bears_.Kneels); } if (Ticks == 96) Speak(7, 230); if (Ticks == 20) _w.Cue("cloth", Hyogo.Feet, .7f); break;
            case Asks.Leaves: { foreach (var m in Men) if (!m.Out) { if (Ticks < 0) { m.Bows = Ticks is > -120 and < -50 ? .6f : 0; m.Goal = m.Feet; continue; } m.Goal = On((Hounds.Roadside.Along(Road, m.Feet).S - _s) * _way + 5, (m.Role - 1) * .8f); m.Speed = 1.5f; m.Looks = m.Goal; } if (far > 70) Leave(); break; }
        }
    }
    /// <summary>The cloth on which it is divided.</summary>
    public Vector3 Cloth => Ground.On(Hyogo.Feet + Scale(Hyogo.Ahead, .72f)); public int Eaten { get; private set; }

    /// <summary>The third one comes out from the trees and stands where one does not see him.</summary>
    private void Behind(Hunter h, Vector3 to) { var goal = h.Feet - Scale(to, 3.3f); if (Far(Moku.Goal, goal) > 1.2f) Moku.Goal = goal; if (Mood == Asks.Asks && Far(Moku.Feet, h.Feet) < 2.6f) Moku.Goal = Moku.Feet; Moku.Speed = 1.7f; }
    private void Gathers() { Denji.Goal = Hyogo.Feet - Scale(Hyogo.Ahead, .5f) + Scale(Right(Hyogo.Ahead), 1.3f); Moku.Goal = Hyogo.Feet - Scale(Hyogo.Ahead, .3f) - Scale(Right(Hyogo.Ahead), 1.4f); Moku.Speed = 1.8f; if (Denji.Out && Ticks == 150) Denji.Go(Bears_.Stands); if (Moku.Out && Ticks == 150) Moku.Go(Bears_.Stands); }
    private void Stumbles(Hunter h, Vector3 root)
    {
        var went = Flat(h.Feet - h.FeetBefore); if (Age - _stumbled < 90 || Length(went) < .012f || Dot(Unit(went), h.Ahead) > -.2f) return; var off = Flat(h.Feet - root); if (MathF.Abs(Dot(off, _along)) > .22f || MathF.Abs(Dot(off, Across)) > 1.5f) return;
        _stumbled = Age; h.Shake = MathF.Max(h.Shake, 1.1f); h.Shove(Scale(Unit(went), .12f)); _w.Cue("branch", h.Feet, .5f); _w.Cue("step", h.Feet, 1);
    }

    private void Fights(Hunter h, float far, Vector3 to)
    {
        // By lantern light everybody sees everybody. Without it they see whoever carries a light himself, hear whoever runs or strikes, and else only know where you were.
        bool mine = h.Lamp.Lit && h.Lamp.Yours; float near = 99; foreach (var m in Men) if (!m.Out) near = MathF.Min(near, Far(m.Feet, h.Feet)); Knows = Lit || mine || near < 1.5f || h.Noise > .4f && near < 9 || h.Act is Act.Cut && near < 7; bool dazzled = false; foreach (var m in Men) if (!m.Out && m.Armed && Raised.On(_w, m) > .5f) dazzled = true; if (dazzled) _lost = 0; /* They strike where you stood when it blinded them. */ else if (Knows) { Known = h.Feet; _lost = 0; } else _lost++;
        bool alone = Denji.Out; int striking = 0; foreach (var m in Men) if (m.Strikes) striking++; if (_wait > 0) _wait--; var from = Unit(Flat(Hyogo.Feet - Known) + new Vector3(.001f, 0, 0)); float gap = Far(Hyogo.Feet, Known);
        foreach (var m in Men) m.Looks = Known; Hyogo.Speed = 2.3f; Hyogo.Goal = gap > 3.0f ? Known + Scale(from, 2.6f) : gap < 1.9f ? Hyogo.Feet + Scale(from, .6f) : Hyogo.Feet + Scale(Right(from), Age / 240 % 2 == 0 ? .5f : -.5f);
        var side = Unit(Scale(from, .35f) + Right(from)); Denji.Speed = 2.1f; if (!Denji.Out) Denji.Goal = Known + Scale(side, 3.1f);
        // He takes hold of the grip and comes a step. Then he sees what he holds, and goes back again.
        int think = Age % 420; if (!Moku.Out) { var back = Unit(Flat(Moku.Feet - Known) + new Vector3(0, 0, .001f)); Moku.Speed = think < 150 ? 1.3f : 1.9f; Moku.Goal = Known + Scale(back, think is > 60 and < 150 ? 2.3f : 4.4f); if (think == 62) _w.Cue("sheath", Moku.Feet, .16f); }
        if (_wait == 0 && striking == 0 && Hyogo.Mood == Bears_.Guards && h.Act is not (Act.Down or Act.Thrown))
        {
            // The first stroke is never his. When they come by themselves it is the lantern that comes first.
            bool denji = !alone && Denji.Mood == Bears_.Guards && Far(Denji.Feet, Known) < 4.2f && (_first || _turn % 3 == 2); if (_first && !denji && !alone && Ticks < 360) { } else if (denji) { Denji.Strike(2, Known); _first = false; _turn++; _wait = Lit ? 60 : 110; } else if (gap < 3.4f) { Hyogo.Strike(Hyogo.Sly ? Asker.Shown : _turn % 2 == 0 ? 0 : 1, Known); _first = false; _turn++; _wait = Lit ? 34 : 80; }
        }
        // In the dark one can also simply not be there.
        if (_lost > 420 && !Lit || h.Act == Act.Down && Ticks > 200 || far > 34) { _w.Facts["road.three"] = h.Act == Act.Down || far > 34 ? "passed" : "dark"; foreach (var m in Men) m.Lowers(); if (Denji.Out) Denji.Go(Bears_.Stands); Go(Asks.Leaves); _w.Hush(); }
    }

    /// <summary>What one can give them, before a blade is out or when it lies on the road.</summary>
    public IEnumerable<Handle> Handles()
    {
        var h = _w.Hunter; bool may = Mood == Asks.Asks && Ticks > 200 || Mood == Asks.Beaten && Ticks > 240; if (may && Far(h.Feet, Hyogo.Feet) < 3.4f)
        {
            yield return new("three.rice", Hyogo.Feet + new Vector3(0, 1.05f, 0) + Scale(Right(Hyogo.Ahead), .25f), "Give them your rice", _ => Shares()) { Reach = 3.2f };
            if (_w.Fact("seen.salt") != "") yield return new("three.salt", Hyogo.Head + new Vector3(0, .1f, 0), "Tell them of the salt pans", g => { Ends(Asks.Shares); Hyogo.Lowers(); g.Facts["road.three"] = "salt"; Speak(8, 200); Go(Asks.Leaves); Ticks = -240; foreach (var m in Men) { m.Goal = m.Feet; } }) { Reach = 3.2f };
        }
        if (Mood == Asks.Shares && Ticks > 200 && _w.Fact("road.fourth") == "") yield return new("three.fourth", Cloth + new Vector3(0, .1f, 0), "Take the fourth part", g => { g.Facts["road.fourth"] = "1"; g.Hunter.Health = MathF.Min(100, g.Hunter.Health + 35); g.Cue("chew", g.Hunter.Eyes, .8f); }) { Reach = 2.8f };
    }
}
