using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject;

internal enum Chapter { Litter, Clearing, Trail, Ambush, Den, Judge, Page, Free }
internal enum Verdict { None, Killed, Bound, Settled }

/// <summary>One hunt in grey boxes: wait in the bridal litter, fight, track, name the beast, fight again and decide.</summary>
public sealed partial class ProjectGame : MenuGame
{
    public override string Title => "Night Parade";
    /// <summary>Flat pictures of things that stand far away. `mantis bake` makes them ahead of time, and without it the game does when it starts.</summary>
    public override IEnumerable<ImpostorBake> ImpostorBakes() => Woods.Impostors(Assets.Load(typeof(ProjectGame).Assembly));
    public override GameProfile Profile { get; } = new("night-parade-hunt", version: 1);
    protected override string[] Controls =>
    [
        "[move] | Walk",
        "[run] [low] | Run, or go low and quiet: held down, or a tap",
        "[fire] | Cut. The way you move is the way you cut. Hold it for a heavy one",
        "[guard] or [guard-key] | Guard. In the last moment it turns the blow away",
        "[step] | Step aside",
        "[dog] | The dog. It finds the trail and holds the beast",
        "[look] | Look closer, talk, take, pet the dog",
        "[scroll] | The scroll with the names. In a fight it lets a picture out",
        "[lamp] [bow] | The lantern: a tap, or held up. The hunters' bow",
        "[charm] [rope] | Paper charm, bell rope"
    ];
    public override Replay<PlayerCommand> CommandReplay => Pilot.Recorded;

    internal Hunter Hunter = null!;
    internal Ape Ape = null!;
    /// <summary>Everything that can be fought now, and the one that matters most to blade, dog and music.</summary>
    internal readonly List<Foe> Foes = [];
    internal Foe? Rival { get; private set; }
    internal Dog Dog = null!;
    internal Trail Trail = null!;
    /// <summary>Whom one meets between the signs.</summary>
    internal Asides Asides = null!;
    internal Nature Nature = null!;
    internal Chapter Chapter;
    internal Verdict Verdict;
    /// <summary>What earlier hunts left you: bone for the blade, pictures in the scroll, friends on the mountain.</summary>
    internal int Bones, Pictures;
    /// <summary>Each new friend can help you once, see <see cref="Fallen"/>. Set before <see cref="Helped"/> when a game is loaded.</summary>
    internal int Friends { get; set { if (value > field) Helped = 0; field = value; } }
    internal int Hunt, Named = -1, Charms, Falls, Since, Called, Helped, Focus, Clock, Hits;
    internal bool Reading, Camped, Fire = true, Spoken, Stabbed;
    /// <summary>Ticks since your blade went into it through the slats, or -1. See <see cref="Pierced"/>.</summary>
    internal int Deep = -1;
    private (int Part, Vector3 At, float Far) _deep;
    internal float Taken, Bound;
    internal Vector3 Knelt, KneltTo = new(0, 0, 1);
    internal readonly List<Vector3> Ropes = [];
    /// <summary>Ropes that a blade went through, when, and how far from the middle.</summary>
    internal readonly List<(Vector3 At, long Tick, float Where)> Loose = [];
    internal int Carried;
    /// <summary>The paper that you throw. Set one, and the hand, the flight and the fire follow.</summary>
    internal Charm? Paper;
    internal string Line = "", Voice = "";
    internal int LineTicks, VoiceTicks;
    internal readonly CameraShake Shaking = new();
    private int _stop, _down; private PlayerButtons _pressed;
    /// <summary>A hit holds the world for a few ticks, and only the eyes still turn. Whatever stands still is drawn where it is, never on its way there again.</summary>
    internal bool Frozen { get; private set; }
    /// <summary>Whoever is held looks at what holds them: at which point, before this tick and now, and how far the head has been turned there, from 0 to 1.</summary>
    internal (Vector3 Before, Vector3 At, float ShareBefore, float Share) Gripped { get; private set; }
    private void Grips()
    {
        var g = Gripped; bool held = Hunter.Act == Act.Held && Rival is not Great.Abbot { Soars: true }; var at = held ? (Rival ?? Ape).Head + new Vector3(0, .05f, 0) : g.At;
        Gripped = (held && g.Share == 0 ? at : g.At, at, g.Share, Math.Clamp(g.Share + (held ? .11f : -.07f), 0, 1));
    }
    private JsonObject _check = null!;

    internal int Fee => Math.Max(20, 100 - 15 * Falls);
    internal bool RightName => Named >= 0 && Nature.All[Named] == Nature;

    /// <summary>Which beast waits in which hunt. The first three all differ, and none comes twice in a row.</summary>
    internal static int Kind(int hunt)
    {
        if (hunt < Nature.Real) return hunt;
        int last = Kind(hunt - 1);
        return (last + 1 + (int)(SeededNoise.Hash(hunt, 7) % (Nature.Real - 1))) % Nature.Real;
    }

    /// <summary>The hunt that a new game starts with. NIGHT_HUNT=1 or 2 shows the other beasts to tests and pictures.</summary>
    private static readonly int First = int.TryParse(Environment.GetEnvironmentVariable("NIGHT_HUNT"), out int n) ? n : 0;

    // ---------------------------------------------------------------- beginning, keeping, trying again

    protected override void Begin(JsonObject? saved)
    {
        Hunt = (int?)saved?["hunt"] ?? First;
        (Bones, Pictures, Friends) = ((int?)saved?["bones"] ?? 0, (int?)saved?["pictures"] ?? 0, (int?)saved?["friends"] ?? 0);
        (Falls, Called, Helped, Clock, Hits, Taken, Bound, Named) = ((int?)saved?["falls"] ?? 0, 0, (int?)saved?["helped"] ?? 0, (int?)saved?["clock"] ?? 0, 0, 0, 0, -1);
        Yokai.MillersDaughter.Forget(this); Yokai.Silk.Forget(this); Prints.Forget(this); Yielding.Forget(this); Yokai.Teahouse.Forget(this); Yokai.LastFlame.Forget(this); Yokai.Otama.Forget(this); Basket.Forget(this); Tale.Again.Forget(this); Upstairs.Forget(this); Folk.Dusk.Forget(this); Evening.Forget(this); Trap.Forget(this); Hounds.Cats.Forget(this); Sites.All.Forget(this); Hounds.Vixen.Forget(this); Hounds.Kuzuha.Forget(this); Hounds.Coldfire.Forget(this); Hounds.Whiteout.Forget(this); Hounds.Tarn.Forget(this); Hounds.Snowed.Forget(this); Hounds.Roadside.Forget(this); Homecoming.Forget(this); Parting.Forget(this); Homes.Kitchen.Forget(this); Pass.Cold.Forget(this); Pass.Breath.Forget(this); Pass.ColdWater.Forget(this); Pass.Neighbours.Forget(this); WayBack.Forget(this); Frogs.Forget(this); Wake.Forget(this);
        Blade.WarmBreath.Forget(this);
        Blade.HalfSecond.Forget(this); Blade.Raised.Forget(this); Blade.Called.Forget(this);
        Hounds.Shoal.Forget(this);
        Heard.Forget(this);
        Seat.Forget(this);
        Parade.Forget(this);
        Remains.Forget(this);
        Count.Forget(this);
        Homes.ThreeYards.Forget(this);
        White.Neighbours.Forget(this);
        // A clock that still stands at the hour of the game before would count a night that nobody has played.
        Skies.Moon.Forget(this); Skies.Year.Forget(this); Skies.Wonders.Forget(this); Tale.Quiet.Forget(this); Coast.Neighbours.Forget(this); Blade.Truce.Forget(this); Blade.LastCut.Forget(this); Blade.Lessons.Forget(this); Island.Orchard.Forget(this); Island.Stranger.Forget(this); Pass.Tunnel.Forget(this); White.Dolls.Forget(this);
        // Whoever begins anew may be somebody else, who has not been told anything yet.
        if (saved == null) { _taught.Clear(); _lessons.Clear(); }
        Remember(saved);
        Nature = Nature.All[Kind(Hunt)];
        Fresh = ""; (Verdict, Reading, Camped, Spoken, Stabbed, Carried, Charms, Deep) = (Verdict.None, false, false, false, false, 0, 0, -1);
        // Versions before the 25th of December wrote the litter for whoever stopped at the painted page. The first hunt is behind them all the same.
        var check = saved?["check"] as JsonObject; if (!Again && (int?)check?["chapter"] == 0 && Fact("hunt.ape") != "") (check, Hour) = (Ridge(), 5.9f);
        Set(check ?? Studio() ?? new JsonObject { ["chapter"] = 0 });
        if (Chapter == Chapter.Free) Charms = (int?)saved?["charms"] ?? Charms;
        Silence();
        (Line, Voice, LineTicks, VoiceTicks) = ("", "", 0, 0);
        Tale.Goals.Begins(this, saved != null);
        if (Chapter == Chapter.Litter) Speak("“Sit still, bride,” says a bearer. Then they put you down and run.", 260);
    }

    /// <summary>The island comes first: it lies open below the ridge in the first light, and the ape is a contract in the town (Tale/Bride.cs). The stage "litter" begins with the hunt.</summary>
    protected override void Anew()
    {
        if ((Staged ?? Show.Stage) != null) return;
        GoOut(); (Voice, VoiceTicks) = ("", 0); Tale.Sixtieth.Begins(this);
    }

    /// <summary>One sits down in the litter, and four men carry it into the forest until it is night.</summary>
    internal void Ride()
    {
        Hour = 22.2f; Here = null; Set(new JsonObject { ["chapter"] = 0 }); Silence(); (LineTicks, VoiceTicks) = (0, 0);
        Speak("“Sit still, bride,” says a bearer. Then they put you down and run.", 260); Cue("cloth", Hunter.Eyes, 1); if (Profile.Enabled) Save();
    }

    protected override JsonObject Keep() => new()
    {
        ["hunt"] = Hunt, ["bones"] = Bones, ["pictures"] = Pictures, ["friends"] = Friends, ["helped"] = Helped, ["falls"] = Falls, ["clock"] = Clock,
        ["hour"] = Chapter == Chapter.Page && !Again ? 5.9 : (double)Hour, ["facts"] = Remembered(), ["charms"] = Charms,
        // Whoever stops at the painted page has the first hunt behind them, and goes on where the island lies open.
        ["check"] = Chapter == Chapter.Free ? Spot() : Chapter != Chapter.Page ? _check.DeepClone() : Again ? new JsonObject { ["chapter"] = 0 } : Ridge()
    };

    /// <summary>Remember this moment. A fall comes back to it.</summary>
    private void Mark()
    {
        var hurt = new JsonArray();
        foreach (float h in Ape.Hurt) hurt.Add((JsonNode)(double)h);
        var read = new JsonArray();
        foreach (var s in Trail.Signs) read.Add((JsonNode)s.Read);
        _check = new()
        {
            ["chapter"] = (int)Chapter, ["x"] = (double)Hunter.Feet.X, ["z"] = (double)Hunter.Feet.Z, ["yaw"] = Hunter.Yaw, ["health"] = (double)Ape.Health, ["hurt"] = hurt, ["read"] = read,
            ["named"] = Named, ["charms"] = Charms, ["ropes"] = Carried, ["camped"] = Camped, ["spoken"] = Spoken, ["called"] = Called, ["helped"] = Helped, ["stabbed"] = Stabbed, ["asked"] = Ape.Asked
        };
        if (Profile.Enabled) Save();
    }

    /// <summary>Where the bearers dropped their lantern. Whoever takes it up keeps it.</summary>
    internal static Vector3 Dropped => Ground.On(new(.6f, 0, -4.2f));

    private void Set(JsonObject from)
    {
        _grip.Loose();
        _check = (JsonObject)from.DeepClone();
        Hunter = new(this); Walker.Reset(); Mikoshi.Reset(); Beans.Reset(); Dog = new(this); Trail = new(this, Nature); Asides = new(this);
        Ape = new(this, Nature, Hunt * 31 + Falls); Foes.Clear(); Foes.Add(Ape); Choose();
        Reading = false; Fresh = ""; Ropes.Clear(); Loose.Clear(); Paper = null; Fire = true; _spring = 0; _stop = _down = 0; _pressed = 0; Shaking.Clear(); Gripped = default;
        Chapter = (Chapter)(int)from["chapter"]!; Since = 0;
        if (Chapter == Chapter.Free) { Roam(from); return; }
        if (Chapter == Chapter.Litter)
        {
            Hunter.Place(Valley.Litter, new(0, 0, -1)); Hunter.Seated = true; Hunter.Lamp.Leave(Dropped);
            Ape.Place(new(-5.6f, 0, -15.6f), Unit(new Vector3(5.6f, 0, 15.6f)), Mood.Prowl);
            _sprung = false; Settle();
            return;
        }
        Ape.Threw = (string?)from["trick"] ?? "";
        for (int i = 0; i < Ape.Hurt.Length; i++) Ape.Hurt[i] = (float)(double)from["hurt"]![i]!;
        Ape.Health = (float)(double)from["health"]!;
        for (int i = 0; i < Trail.Signs.Count; i++) Trail.Signs[i].Read = i < from["read"]!.AsArray().Count && (bool)from["read"]![i]!;
        (Named, Charms, Carried, Camped) = ((int)from["named"]!, (int)from["charms"]!, (int)from["ropes"]!, (bool)from["camped"]!);
        _sprung = Trail.Trick.Read;
        (Spoken, Called, Helped, Stabbed) = ((bool)from["spoken"]!, (int)from["called"]!, (int)from["helped"]!, (bool)from["stabbed"]!);
        double yaw = (double)from["yaw"]!;
        var at = new Vector3((float)(double)from["x"]!, 0, (float)(double)from["z"]!);
        Hunter.Place(at, new(0, 0, -1)); Hunter.Yaw = Hunter.YawBefore = yaw;
        Trail.Reached = Valley.Near(at).Along;
        Dog.Place(at + Scale(Hunter.Ahead, -2), Dogs.Heel);
        if (Chapter == Chapter.Clearing) { Ape.Floor = Ape.Runs; Ape.Place(at + Scale(Hunter.Ahead, 5), Scale(Hunter.Ahead, -1), Mood.Stalk); Dog.Go(Dogs.Fight); }
        else if (Chapter == Chapter.Ambush) { Ape.Floor = Ape.Health - 30; Spring(true); }
        else if (Chapter == Chapter.Den)
        {
            // Who falls in the dark begins again in the dark.
            Sleep(); if (Ape.Health > Ape.Turns + .1f) return;
            Ape.Go(Mood.Stalk); Dog.Go(Dogs.Fight); Fire = false; Ape.Floor = Ape.Last; if (Ape.Health > Ape.Last + .1f) Ape.IntoTheTrees(); else Ape.Cornered(Math.Max(0, (int?)from["asked"] ?? 0));
        }
    }

    internal void Fallen()
    {
        if (Friends > 0 && Helped == 0 && !Tale.Quiet.Here(this))
        {
            // Somebody up there owes you.
            Helped = 1; Hunter.Health = 55; Hunter.Act = Act.Reel; Hunter.Ticks = 0;
            if (Ape.Mood == Mood.Hold) Ape.Release(true); else if (Chapter != Chapter.Free) Ape.Down(130);
            Speak("Above you, something that you once let go has thrown a stone.", 220);
            Cue("stone", Chapter == Chapter.Free && Rival is { } foe ? foe.Heart : Ape.Head, 1.3f);
            return;
        }
        Falls++; _down = 1; Fell();
        // Whoever falls for the third time in the den keeps what he has done to it, and it begins with the trick that threw him.
        if (Falls >= 3 && Chapter == Chapter.Den && _check != null) { _check["health"] = (double)Ape.Health; var hurt = new JsonArray(); foreach (float x in Ape.Hurt) hurt.Add((JsonNode)(double)x); _check["hurt"] = hurt; _check["trick"] = Hunter.LastBlow; }
        // Nobody reads as well as in the dark after a fall. Whoever does not know yet what would have helped, is told there.
        string text = Hunter.Met(Hunter.LastBlow) ? "" : Answer(Hunter.LastBlow); if (text == "") text = Blade.Lessons.Of(this).After(this); Tell(text != "" ? text : "The village pays less for a hunter that it has to carry.", text != "" ? 230 : 170);
    }

    // ---------------------------------------------------------------- one tick

    private readonly Grip _grip = new();
    protected override void Play(PlayerCommand input)
    {
        _heard.Clear(); Told.Clear(); Frozen = _stop > 0;
        if (LineTicks > 0) LineTicks--;
        if (VoiceTicks > 0) VoiceTicks--;
        Shaking.Tick();
        var look = Look(input); input = _grip.Take(input, Reading);
        Paint();
        // The press that rolls it up belongs to the scroll, or the same press would open it again.
        bool read = Reading; if (read) { Hunter.Look(0, 0); Leaf(input); }
        else Hunter.Look(look.X, look.Y);
        // What the hands press while a hit holds the world is not lost. It comes as soon as the world goes on.
        if (_stop > 0) { _stop--; _pressed |= input.Pressed & (PlayerButtons.Fire | PlayerButtons.Jump); Hunter.Stand(); Hunter.Bow.Stand(); Hunter.Lamp.Before = Hunter.Lamp.At; foreach (var foe in Foes) Array.Copy(foe.Body, foe.Before, foe.Body.Length); Dog.Hold(); Listen(); return; }
        if (_pressed != 0) { input = input with { Pressed = input.Pressed | _pressed }; _pressed = 0; }
        Since++;
        if (Verdict == Verdict.None) Clock++;
        if (_down > 0 && ++_down > 165) { Set(_check); Listen(); return; }
        if (Chapter == Chapter.Page) { Leave(input); Listen(); return; }
        Choose();

        input = Hunter.Lamp.Tick(read ? default : Blade.Called.Of(this).Tick(this, input));
        input = Hunter.Bow.Tick(Hunter.Hook.Tick(read ? default : input));
        var skiff = Coast.Skiff.Of(this); skiff.Tick(this); var mine = Coast.Mine.Of(this); input = mine.Tick(this, read ? default : input); var ferry = Coast.Ferry.Of(this); ferry.Tick(this);
        Hunter.Tick(read ? default : Chapter == Chapter.Judge && _steps ? default : Still(input)); if (Chapter == Chapter.Judge) StepBack(); skiff.Carry(this); mine.Carry(this); ferry.Carry(this);
        if (!read && _down == 0) Hands(input);
        if (Chapter == Chapter.Litter) Prowl(); else for (int i = 0; i < Foes.Count; i++) Foes[i].Lasts();
        for (int i = 0; i < Foes.Count; i++) if (Foes[i].Seized <= 0) Foes[i].Touch();
        Blade.Room.Keep(this); Blade.Raised.Tick(this); Blade.LastCut.Tick(this); Great.Binding.Tick(this);
        if (Chapter != Chapter.Litter && Ape.Here && Ape.Mood is Mood.Reel or Mood.Stalk or Mood.Evade or Mood.Harried) Hunter.Yield(Ape.Head);
        Dog.Tick();
        Fly();
        if (Chapter == Chapter.Free) Wander(); else Story();
        Grips(); Blade.Lessons.Of(this).Tick(this);
        if (Rival == null && Hunter.Act != Act.Down) Hunter.Health = MathF.Min(100, Hunter.Health + .12f);
        Tale.Goals.Tick(this);
        Listen();
    }

    internal void Stop(int ticks) => _stop = Math.Max(_stop, ticks);
    internal void Tell(string text, int ticks = 0) { (Line, LineTicks) = (text, ticks > 0 ? ticks : 110 + text.Length * 3); Tale.Heard.Hear(this, text); }
    private readonly HashSet<string> _taught = [];
    private readonly Dictionary<string, (int Times, long Last)> _lessons = [];
    /// <summary>What answers a blow of the ape, or nothing.</summary>
    internal string Answers_(string blow) => Answer(blow);
    private static string Answer(string blow) => blow switch
        {
            "hook" => "[guard] One arm: turn it away just before it lands", "slam" => "[step] Both arms: no blade stops that", "leap" => "[step] Aside, when it comes down",
            "drop" => "[step] It drops where you stood. Do not stand", "grab" => "[thrust] Open arms: thrust into them, or get away", "throw" or "stone" => "[guard] At the right moment a stone goes back", "backhand" => "[guard] Turn it away just before it lands",
            "kappa-swipe" => "[guard] Turn it away, and its water spills", "kappa-reach" => "[guard] One arm grows while the other shrinks", "kappa-push" => "[step] After the stamp it comes, and no guard holds it",
            "boar" => "[step] Aside, and late: she cannot turn any more", "kappa-leap" => "[step] Aside, when it comes down", "kappa-drag" => "[fire] Stab, or it drags you under",
            "guest-hands" => "[low] Hold your breath: she reaches for what is warm", "guest-ring" => "[step] Away from her, when ice grows round her feet", "guest-breath" => "[step] Aside, out of her breath", _ => ""
        };
    /// <summary>
    /// When a blow comes, a line says what answers it. In the middle of a fight nobody reads everything, so it comes back, up to four times, until that blow has been answered once.
    /// True as long as it is a lesson: then the beast takes its time.
    /// </summary>
    internal bool Teach(string blow)
    {
        if (Running is Tale.Parade) return false; // in the last night nobody teaches any more
        string text = Answer(blow); if (blow == "backhand") return false;
        if (text == "") { text = Yokai.KappaShow.Teach(blow); if (text != "" && _taught.Add(blow)) Tell(text, 200); return false; }
        var (times, last) = _lessons.GetValueOrDefault(blow, (0, -9999)); if (times >= 4 || Hunter.Met(blow == "throw" ? "stone" : blow) || times > 0 && Tick - last < 300) return false;
        _lessons[blow] = (times + 1, Tick); Tell(text, 200); return true;
    }

    /// <summary>Says it only the first time. After that the eyes know it.</summary>
    internal void Once(string text, int ticks = 0) { if (_taught.Add(text)) Tell(text, ticks); }

    /// <summary>Takes this text away while it is still being read, for it is not true any more.</summary>
    internal void Unsay(string text) { if (Line == text) LineTicks = 0; }

    /// <summary>From here on it is silent: no text stands on the picture any more, not even one that somebody is still reading.</summary>
    internal void Hush() => (LineTicks, VoiceTicks, Silent) = (0, 0, Tick);
    internal long Silent { get; private set; } = -1;
    internal void Speak(string text, int ticks) { (Voice, VoiceTicks) = (text, ticks); Tale.Heard.Hear(this, text); }
    internal void Quake(Vector3 at, float strength) => Shaking.AddAt(Hard, at, Hunter.Eyes, 14, MathF.Min(1, strength * .8f));

    private static readonly Shake Hard = Shake.Hit with { Move = Shake.Hit.Move * 2, Turn = Shake.Hit.Turn * 2 };
    private void Jolt(Shake shake, float strength, Vector3 push = default) => Shaking.Add(shake, MathF.Min(1, strength), push);

    private void Enter(Chapter chapter, bool mark = true) { if (Chapter == Chapter.Clearing) Hunter.Lamp.Take(); (Chapter, Since) = (chapter, 0); if (mark) Mark(); }

    /// <summary>The way of the last cut. Whoever leaps onto a foe before their first cut has none yet, and goes straight ahead.</summary>
    private Vector3 Cutting => Hunter.Blows is [.., var blow] ? blow.Way : Hunter.Ahead;
    /// <summary>The hunter's blade met something.</summary>
    internal void Struck(Foe foe, int which, float force, Vector3 at, bool heavy)
    {
        Hits++;
        if (foe != Ape)
        {
            float cost = Running?.Met(this, foe, which, force, at) == true ? 0 : foe.Wound(which, force, at, "blade");
            Cue(Blade.Give.Meets(foe, which), at, heavy ? 1.5f : .7f); bool hard = foe.Hard(which); Stop(hard ? heavy ? 9 : 6 : heavy ? 8 : cost > 9 ? 6 : 4); Jolt(Hard, heavy ? .6f : .28f, Scale(Cutting, heavy ? .035f : .018f));
            return;
        }
        var part = (Part)which;
        if (Chapter == Chapter.Judge) { if (Since > 90) Judge(Verdict.Killed); return; }
        if (Chapter == Chapter.Litter)
        {
            // Who looks at the face stabs the face. Everybody else hits under the collar bone, in the middle of the gap, with both eyes above it.
            var near = Closest(Hunter.Eyes, Hunter.Eyes + Scale(Hunter.Sight, 1.6f), Ape.Body[0].A, Ape.Body[0].B);
            if (near.Distance < .17f) (which, part, at) = (0, Part.Head, Hunter.Eyes + Scale(Hunter.Sight, 1.6f * near.S - .2f)); else at = Mix(Ape.Head, Ape.Heart, .80f) + Scale(Unit(Flat(Hunter.Eyes - Ape.Heart)), .16f);
            Stabbed = true; LineTicks = 0; Ape.Wound(part, 16, at, "stab"); Ape.Hurt[(int)part] += 8; Stop(10); Jolt(Hard, .8f);
            (Deep, _deep) = (0, (which, at - Ape.Body[which].A, Length(Flat(Ape.Feet)))); Hunter.Stick(at); return;
        }
        bool asleep = Ape.Mood == Mood.Rest;
        float done = Ape.Wound(part, asleep ? force * 2.4f : force, at, "blade");
        Stop(Ape.Finished ? 16 : heavy ? 10 : done > 9 ? 8 : 7);
        Jolt(Hard, heavy ? .6f : .28f, Scale(Cutting, heavy ? .035f : .018f));
    }

    /// <summary>An arrow met something. Returns what it cost, or 0 when it did not go in.</summary>
    internal float Shot(Foe foe, int which, float force, Vector3 at)
    {
        Hits++; if (foe != Ape) Cue("arrow", at);
        if (foe != Ape) { float met = Running?.Met(this, foe, which, force, at) == true ? 1 : foe.Wound(which, force, at, "arrow"); if (met > 0) Stop(2); return met; }
        if (Chapter == Chapter.Judge) { if (Since > 90) Judge(Verdict.Killed); return 1; }
        // Who sleeps is hit where it hurts, and who sits in a tree comes down.
        bool high = Ape.Mood is Mood.Perch or Mood.Climb; float cost = Ape.Wound((Part)which, Ape.Mood == Mood.Rest ? force * 2.4f : force, at, "arrow"); if (high && force > 6) Ape.Tumble(110);
        Stop(2); return cost;
    }

    // ---------------------------------------------------------------- the litter

    /// <summary>When it screams, when it comes at you again, and when it tears itself off the blade and the litter open.</summary>
    internal const int Screams = 34, Comes = 48, Tears = 70;
    /// <summary>How far the head jerks back in the first four ticks, a hand's width.</summary>
    private const float Flinch = .09f;
    /// <summary>
    /// How its left hand takes the blade that is in it: from its own side and from below, with the steel across the palm just outside the bars.
    /// The place of the wrist, where the fingers point, and where the palm looks.
    /// </summary>
    internal (Vector3 Wrist, Vector3 Along, Vector3 Palm) Grip
    {
        get
        {
            var at = Ape.Body[_deep.Part].A + _deep.At; var steel = Unit(Hunter.Blade(Hunter.Hilt, Hunter.Point).Hilt - at);
            var side = Right(Ape.Ahead); side = Unit(side - Scale(steel, Dot(side, steel))); var up = new Vector3(0, 1, 0); up = Unit(up - Scale(steel, Dot(up, steel)) - Scale(side, Dot(up, side)));
            var along = Unit(Scale(side, .90f) + Scale(up, .42f)); var palm = Unit(up - Scale(along, Dot(up, along))); return (at + Scale(steel, .33f) - Scale(along, .075f) - Scale(palm, .075f), along, palm);
        }
    }
    // The blade is in it and holds. For a moment it does not understand. Then it drags you by your own sword.
    private void Pierced()
    {
        Deep++;
        if (Deep == Screams) { Ape.Go(Mood.Reel, 200); Cue("scream", Ape.Head, 1.2f); Jolt(Hard, .9f, Scale(Unit(Flat(Ape.Feet)), .06f)); }
        if (Deep == Comes) { Cue("litter-jerk", Valley.Litter + new Vector3(0, 1, 0)); Jolt(Hard, .7f, Scale(Unit(Flat(Ape.Feet)), -.05f)); }
        float back = Deep < Screams ? Flinch * Easing.OutQuad(Math.Min(1, Deep / 4f)) + .004f * (Deep % 2) : Deep < Comes ? Mix(Flinch, .30f, Easing.OutQuad((Deep - Screams) / (float)(Comes - Screams))) : Deep < Comes + 12 ? Mix(.30f, -.10f, Easing.OutQuad((Deep - Comes) / 12f)) : Mix(-.10f, .55f, Easing.InQuad((Deep - Comes - 12) / (float)(Tears - Comes - 12)));
        var way = Unit(Flat(Ape.Feet)); var at = Ground.On(Scale(way, _deep.Far + back));
        Ape.Feet = at; Ape.Tick(); Ape.Feet = at; Ape.Ahead = Scale(way, -1);
        Hunter.Stick(Ape.Body[_deep.Part].A + _deep.At);
        if (Deep < Tears) return;
        Deep = -1; Hunter.Free(); Tear(true);
    }

    private void Tear(bool hurt)
    {
        Hunter.Seated = false; Hunter.Shake = 1.5f;
        Cue("litter", Valley.Litter + new Vector3(0, 1, 0), 1.3f);
        Jolt(Shake.Blast, .8f);
        var away = Unit(Flat(Ape.Feet));
        Ape.Feet = Ground.On(Scale(away, 3.4f)); Ape.Lift = 0;
        Ape.Floor = Ape.Runs; Ape.Plant();
        if (hurt) { Ape.Go(Mood.Reel, 84); } else Ape.Go(Mood.Stalk);
        Dog.Place(new(5, 0, 17), Dogs.Fight);
        Cue("bark", Dog.Feet, 1.2f);
        Enter(Chapter.Clearing);
    }

    // ---------------------------------------------------------------- the hands

    internal Sign? Near => Ape.Here || Chapter == Chapter.Free ? null : Trail.Signs.Where(s => !s.Read && s.Spoken && Far(s.At, Hunter.Feet) < 2.7f).MinBy(s => Far(s.At, Hunter.Feet));
    /// <summary>One looks at the dog and it is in reach. Nobody is told about it who only looks at the valley.</summary>
    internal bool Petting => Rival == null && Offer == null && Far(Dog.Feet, Hunter.Feet) < 1.7f && Near == null && Dot(Unit(Dog.Feet + new Vector3(0, .5f, 0) - Hunter.Eyes), Hunter.Sight) > .88f;

    private void Hands(PlayerCommand input)
    {
        bool Has(PlayerButtons b) => (input.Pressed & b) != 0;
        if (Has(Vault)) Dog.Call();
        Kindle((input.Held & Interact) != 0);
        if (Chapter == Chapter.Judge) { Decide(input); return; }
        if (Sites.All.Hands(this, input)) return;
        if (Running?.Hands(this, input) == true) return;
        if (Has(Interact))
        {
            if (Near is { } sign) Read(sign);
            else if (Hunter.Lamp.Near) Hunter.Lamp.Take();
            else if (Offer is { } handle) { handle.Use(this); Tale.Goals.Did(this, handle); }
            else if (Petting) { Dog.Go(Dogs.Sit); Dog.Ticks = 0; Cue("pant", Dog.Feet, .8f); }
        }
        if (Has(Hunter.Bow.Owned ? Reload : Reload | Inventory))
        {
            if (!Ape.Here || Chapter == Chapter.Free) Unroll();
            else if (Pictures > 0 && Called == 0 && Ape.Mood is not (Mood.Perch or Mood.Climb or Mood.Rest))
            {
                Called = 1; Pictures--;
                Ape.Wound(Part.Chest, 12, Ape.Heart, "picture"); Ape.Down(200);
                Speak("The picture climbs out of the paper and falls on it with all its old weight.", 200);
                Cue("roar", Ape.Heart, 1.3f); Cue("slam", Ape.Feet, 1.3f); Quake(Ape.Feet, 1.3f);
            }
        }
        if (Has(Use) && Charms > 0 && Paper is null or { Gone: true } && Ape.Here && Chapter != Chapter.Free)
        {
            if (Named < 0) Tell("Blank paper. It needs a name first. [scroll]");
            else
            {
                Charms--;
                Paper = new(Ape, Nature.All[Named].Name, Answers);
            }
        }
        if (Has(Prone) && Carried > 0 && Chapter is Chapter.Den)
        {
            Carried--;
            Ropes.Add(Ground.On(Hunter.Feet + Scale(Hunter.Ahead, 1.1f)));
            Cue("bell", Ropes[^1], .4f);
        }
    }

    private void Read(Sign sign)
    {
        sign.Read = true;
        Cue(sign.Look is "camp" or "jar" ? "wood" : "brush", sign.At, .5f);
        Tell(sign.Text, sign == Trail.Camp ? 380 : 260);
        if (sign == Trail.Camp && !Camped)
        {
            Camped = true; Charms = 3; Carried = 2; Hunter.Bow.Give();
            Unroll();
        }
        if (Chapter == Chapter.Trail) Mark();
    }

    /// <summary>Which leaf of the scroll lies open, and which place on its map is looked at.</summary>
    internal int Leafed, Spotted, Worked;
    /// <summary>The contract that has just ended and is painted on the scroll now, and for how long. See <see cref="Tale.Pages"/>.</summary>
    internal string Fresh = ""; internal int FreshTicks; private int _waits;
    /// <summary>A played recording hunts again and again. Whoever really plays goes out into the world.</summary>
    internal bool Again;
    private void Paint()
    {
        if (Fresh != "" && FreshTicks == 0 && !Leaves.Ended(this).Any(e => e.Hunt == Fresh)) Fresh = ""; // It has no page.
        if (Fresh == "" || Chapter == Chapter.Free && Rival != null) return;
        // The scroll waits until the last words have been read, but not for ever.
        if (FreshTicks == Pages.Lifts - 1 && (VoiceTicks > 0 || LineTicks > 0) && ++_waits < 300) return;
        FreshTicks++; _waits = 0;
        if (FreshTicks == Pages.Lifts) { (Reading, Leafed) = (true, Leaves.Parade); Cue("paper", Hunter.Eyes, .9f); }
        if (FreshTicks <= Pages.Lifts) return;
        if (!Reading) { Fresh = ""; return; }
        if (FreshTicks is >= Pages.Paints and < Pages.Signs && (FreshTicks - Pages.Paints) % 38 == 0) Cue("brush", Hunter.Eyes, .55f);
        // Then the paper rolls on by itself to what the hands have learnt from this one.
        if (FreshTicks == Pages.Learns && Leafed == Leaves.Parade && Blade.Hands.From(this, Fresh)) { Leafed = Leaves.Hands; Cue("paper", Hunter.Eyes, .8f); }
        if (FreshTicks == Pages.Stamps) { Cue("block", Hunter.Eyes, .8f); Jolt(Hard, .35f); }
    }
    private double _leaf;
    internal void Unroll()
    {
        (Reading, Focus) = (true, Math.Max(0, Named)); var seen = Leaves.Known(this); Spotted = Math.Max(0, Array.IndexOf(seen, Leaves.Bound(this, seen) ?? seen.MinBy(p => Far(p.At, Hunter.Feet))));
        if (Leaves.Riddle(this) is { } riddle) (Leafed, Focus) = (Leaves.Names, Math.Clamp(riddle.Written, 0, riddle.Names.Length - 1)); else Leafed = Leaves.Map; Worked = Math.Max(0, Array.FindIndex(Jobs.Of(this), r => r.Id == Jobs.Leads(this)));
        // The first time that the whole island is open, the scroll opens where one chooses.
        if (Leafed == Leaves.Map && Chapter == Chapter.Free && Fact("hunt.home") == "none" && Fact("work.seen") == "") { Facts["work.seen"] = "1"; Leafed = Leaves.Work; }
        Cue("paper", Hunter.Eyes, .8f);
    }
    private void Leaf(PlayerCommand input)
    {
        // Sideways one goes from name to name and then on along the paper. Up and down stays on the same leaf.
        var riddle = Leaves.Riddle(this); int side = input.MoveX < -.5 ? -1 : input.MoveX > .5 ? 1 : 0, down = input.MoveY > .5 ? -1 : input.MoveY < -.5 ? 1 : 0, go = side != 0 ? side * 2 : down;
        if (go != 0 && _leaf == 0)
        {
            int leaf = Leafed, focus = Focus, spot = Spotted, names = riddle?.Names.Length ?? 0;
            if (Leafed == Leaves.Names && (side == 0 || Focus + side >= 0 && Focus + side < names)) Focus = (Focus + side + down + names) % Math.Max(1, names);
            else if (side != 0) Leafed = Math.Clamp(Leafed + side, riddle == null ? Leaves.Map : Leaves.Names, Leaves.End(this));
            else if (Leafed == Leaves.Map && Leaves.Known(this).Length is > 0 and var places) Spotted = (Spotted + down + places) % places;
            else if (Leafed == Leaves.Work && Jobs.Of(this).Length is > 0 and var works) { Worked = (Worked + down + works) % works; if (down != 0) Cue("paper", Hunter.Eyes, .3f); }
            if (leaf != Leafed) Cue("paper", Hunter.Eyes, .8f); else if (focus != Focus || spot != Spotted) Cue("paper", Hunter.Eyes, .3f);
        }
        _leaf = go;
        if ((input.Pressed & (Reload | Inventory | Aim | Crouch)) != 0) { Reading = false; Cue("paper", Hunter.Eyes, .5f); return; }
        if ((input.Pressed & (Interact | Mantis.Game.PlayerButtons.Fire | Jump)) != 0 && Leafed == Leaves.Map && Chapter == Chapter.Free && Leaves.Known(this) is { Length: > 0 } known) Tale.Goals.Picks(this, known[Math.Clamp(Spotted, 0, known.Length - 1)].Id);
        if ((input.Pressed & (Interact | Mantis.Game.PlayerButtons.Fire | Jump)) != 0 && Leafed == Leaves.Work && Jobs.Of(this) is { Length: > 0 } rows) Jobs.Choose(this, rows[Math.Clamp(Worked, 0, rows.Length - 1)].Id);
        if ((input.Pressed & (Interact | Mantis.Game.PlayerButtons.Fire | Jump | Use)) != 0 && Leafed == Leaves.Names && riddle is { Bar: "" }) riddle.Write(Focus);
    }
    internal void Write(int name)
    {
        Named = name; Reading = false;
        Cue("brush", Hunter.Eyes, .8f);
        if (Chapter == Chapter.Trail) Mark();
    }

    private void Fly()
    {
        if (Paper is { } p && !p.Tick(this)) Paper = null;
    }

    // The paper is on it.
    private void Answers()
    {
        if (Paper is { } p) p.Right = RightName;
        Ape.Named(RightName);
        if (RightName) Tell($"{Nature.Name}.", 120);
        else { Cue("burn", Ape.Heart, 1); Tell($"The paper burns. It is no {Nature.All[Named].Name}.", 170); }
    }

    // ---------------------------------------------------------------- the story, which is where you are

    private void Story()
    {
        Asides.Tick(); Offer = Rival == null ? Reach() : null;
        switch (Chapter)
        {
            case Chapter.Clearing:
                if (Since == 330 && Dog.Ready) Tell("[dog] It waits for your call", 170);
                if (Ape.Mood != Mood.Flee && Ape.Health <= Ape.Floor && Ape.Mood is not (Mood.Hold or Mood.Gone))
                {
                    Ape.Goal = default; Ape.Go(Mood.Flee); Cue("scream", Ape.Head);
                }
                if (Ape.Mood == Mood.Gone) { Enter(Chapter.Trail); Dog.Go(Dogs.Lead); }
                break;
            case Chapter.Trail:
                float left = Far(Hunter.Feet, Valley.DeadEnd);
                if (!Trail.Trick.Read && Trail.Reached < 150 && left < 10 && Dog.Mood != Dogs.Warn)
                {
                    Dog.Eye = Valley.DeadEnd + new Vector3(12, 0, 3); Dog.Go(Dogs.Warn);
                    // Nobody says what the dog sees. One has to look at it.
                }
                if (Trail.Lies.Turned && !_sprung) { Outwitted(); break; }
                if (Trail.Trick.Read && !_sprung) { _sprung = true; _spring = 70; }
                if (_spring > 0 && --_spring == 0) { Ape.Floor = Ape.Health - 30; Enter(Chapter.Ambush); Spring(); }
                if (!Spoken && Far(Hunter.Feet, Valley.Way[12]) < 7)
                {
                    Spoken = true; Speak(Nature.Voice, 330);
                    Cue(Nature.Laughs ? "laugh" : "breath", Ground.On(Valley.Den, 2), 1.2f);
                }
                if (Dog.Mood == Dogs.Heel && Dog.Ticks > 400 && Trail.Scent(Dog.Feet, Hunter.Feet).Next != null) Dog.Go(Dogs.Lead);
                if (Far(Hunter.Feet, Valley.Den) < 25) { Ape.Health = MathF.Min(Ape.Full, Ape.Health + Ape.Licked); Sleep(); Enter(Chapter.Den); }
                break;
            case Chapter.Ambush:
                _sprung = true;
                if (Since == 260) Once("It is above you. Look where the dog looks.", 200);
                if (Ape.Leaves)
                {
                    // It loses more blood on the way than you see it bleed here.
                    Ape.Away(new(20, 0, -150)); Cue("scream", Ape.Head);
                }
                if (Ape.Mood == Mood.Gone) { Ape.Health = Ape.Floor; Ape.Calm(); Enter(Chapter.Trail); Dog.Go(Dogs.Lead); }
                break;
            case Chapter.Den: Lair(); break;
        }
    }

    private bool _sprung;
    private int _spring;

    /// <summary>It is no longer where its trail ends. It is above you. See Great/Hunts.cs.</summary>
    private void Spring(bool again = false) { Ape.Hunt(again); if (Dog.Mood != Dogs.Away) { Dog.Place(Dog.Feet, Dogs.Above); Cue("growl", Dog.Feet, 1.2f); } }

    /// <summary>Somebody walked past its trap. It leans too far out of its tree to see where he goes, and comes down with the bough.</summary>
    private void Outwitted()
    {
        _sprung = true; Ape.Floor = Ape.Health - 30; Enter(Chapter.Ambush);
        var back = Unit(Flat(Valley.DeadEnd - Hunter.Feet)); Ape.Calm(); Ape.Place(Ground.Walk(Hunter.Feet + Scale(back, 6.5f), default, Ape.Radius), Scale(back, -1), Mood.Fall); Ape.Falls(190);
        Cue("trunk", Ape.Feet, 1.4f); Cue("bar-break", Ape.Feet, 1.2f); Cue("slam", Ape.Feet, 1.3f); Quake(Ape.Feet, 1.1f); Dog.Place(Dog.Feet, Dogs.Fight); Cue("bark", Dog.Feet, 1.2f);
    }

    private void Sleep()
    {
        Ape.Calm(); Ape.Floor = Ape.Turns;
        Ape.Place(Valley.Den, new(0, 0, -1), Mood.Rest);
        Dog.Go(Dogs.Heel);
    }

    private void Lair()
    {
        if (Since == 20) Tell(Carried > 0 ? "[rope] Lay your ropes before it wakes" : "[low] Go low, or it hears you", 220);
        float far = Far(Hunter.Feet, Ape.Feet);
        if (Ape.Mood == Mood.Rest)
        {
            if (Dog.Mood is Dogs.Lead or Dogs.Point) Dog.Go(Dogs.Heel);
            bool heard = far < (Nature.Hears ? 9 : 3 * Hunter.Lamp.Seen + Hunter.Noise * 9) && far < 13;
            if (!heard) return;
            Ape.Go(Mood.Stalk); Cue("roar", Ape.Head, 1.3f);
            Dog.Go(Dogs.Fight);
            if (Nature.Hears) Speak("“I have heard you think since the river.”", 200);
            return;
        }
        if (Dog.Mood is Dogs.Heel or Dogs.Lead or Dogs.Point or Dogs.Sit) Dog.Go(Dogs.Fight);
        for (int i = Ropes.Count - 1; i >= 0; i--)
        {
            if (Ape.Lift > .3f || Far(Ape.Feet, Ropes[i]) > .95f || Ape.Mood is Mood.Fall or Mood.Stuck) continue;
            if (Nature.Hears) { if (Ape.Ticks % 60 == 0) Speak("“A rope,” it says, and steps over it.", 120); continue; }
            Blade.BellRope.Fell(this, Ropes[i], .5f);
            Ropes.RemoveAt(i);
            Ape.Down(190); Ape.Wound(Part.Chest, 4, Ape.Heart, "fall");
        }
        if (!Ape.Turned && Ape.Health <= Ape.Turns && Ape.Mood is not (Mood.Hold or Mood.Harried))
        {
            Ape.Floor = Ape.Last;
            Ape.IntoTheTrees(); Mark();
        }
        else if (Ape.Dark && Ape.Health <= Ape.Last && Ape.Mood is not (Mood.Hold or Mood.Harried or Mood.Climb)) { Ape.Cornered(); Mark(); }
        // What it has been answered stays answered, also when one falls.
        else if (Ape.Calmed && !Ape.Finished && Ape.Asked > ((int?)_check["asked"] ?? -1) && Hunter.Act != Act.Down) Mark();
        if (Ape.Health > 0 || Hunter.Round > 0 || Ape.Finished && Ape.Mood == Mood.Fall && Ape.Ticks < Ape.Sways) return;
        if (Ape.Mood == Mood.Hold) Ape.Release(true);
        if (Ape.Lift > .05f) return;
        Ape.Feet = Ground.On(Ape.Feet); Ape.Stones.Clear(); Ape.Go(Mood.Kneel);
        Cue("whimper", Ape.Head, 1.2f);
        Dog.Go(Dogs.Sit);
        Enter(Chapter.Judge, false);
        // You step back from it, the short way round to where nothing stands between the two of you and the brides have room to come past you out of the dark.
        var now = Unit(Flat(Hunter.Feet - Ape.Feet)); var open = Far(Valley.Den, Ape.Feet) < 1.5f ? now : Unit(Flat(Valley.Den - Ape.Feet)); var back = now; float least = 1e9f;
        for (int i = 0; i < 24; i++)
        {
            var (s, c) = SinCos(i * Math.Tau / 24); var way = Scale(now, c) + Scale(Right(now), s); float cost = 1 - c + .5f * (1 - Dot(way, open));
            for (float off = 1.2f; off < 7; off += .6f) if (!Free(Ape.Feet + Scale(way, off))) cost += off < 3.2f ? 10 : .5f;
            if (cost < least) (least, back) = (cost, way);
        }
        (Knelt, KneltTo) = (Ape.Feet, back); _steps = true;
    }

    private bool _steps;
    /// <summary>After the last blow the feet go back by themselves, around it to its face, and the eyes stay on it. No cut, and nobody decides before it kneels.</summary>
    private void StepBack()
    {
        if (!_steps) return; var from = Flat(Hunter.Feet - Ape.Feet); float far = Length(from), rise = Math.Min(1, Since / 18f);
        var at = Turn(Unit(from), KneltTo, .032f * rise); float left = 3.1f - far; far += Math.Clamp(left * .09f, -.05f, .05f) * rise;
        Hunter.Feet = Ground.Walk(Hunter.Feet, Flat(Ape.Feet + Scale(at, far) - Hunter.Feet), .34f);
        var eyes = Mix(Ape.Head, Ape.Heart, .4f) - Hunter.Eyes; double yaw = Math.Atan2(-eyes.X, -eyes.Z) - Hunter.Yaw; yaw -= Math.Round(yaw / Math.Tau) * Math.Tau;
        Hunter.Yaw = Math.Round(Hunter.Yaw + yaw * .09 * rise, 4); Hunter.Pitch = Math.Round(Hunter.Pitch + (-.22 - Hunter.Pitch) * .05 * rise, 4);
        if (Since > 130 || Math.Abs(left) < .04f && Dot(at, KneltTo) > .9995f) _steps = false;
    }

    private static bool Free(Vector3 at) => Far(Ground.Walk(at, default, .34f), at) < .01f;

    // ---------------------------------------------------------------- the end of it

    /// <summary>First it is quiet, then it whimpers, and then somebody speaks for it.</summary>
    internal const int Pleads = 155;
    private void Decide(PlayerCommand input)
    {
        if (Since == Pleads) Speak(Nature.Plea, 520);
        if (Since < 90) return;
        if ((input.Held & (Reload | Inventory)) != 0)
        {
            Bound += 1 / 75f;
            if (Bound < 1) return;
            Bound = 0;
            if (RightName) Judge(Verdict.Bound); else Tell(Named < 0 ? "The paper stays empty. You never gave it a name." : $"The paper stays empty. It is no {Nature.All[Named].Name}.");
        }
        else Bound = 0;
        if ((input.Pressed & Interact) == 0 || Far(Hunter.Feet, Ape.Feet) > 4) return;
        if (RightName) Judge(Verdict.Settled); else Tell("You ask what it wants. It does not answer to the name you use.");
    }

    private void Judge(Verdict verdict)
    {
        Verdict = verdict; VoiceTicks = 0;
        switch (verdict)
        {
            case Verdict.Killed: Bones++; Ape.Go(Mood.Dead); Cue("flesh", Ape.Heart, 1.3f); Cue("whimper", Ape.Head); break;
            case Verdict.Bound: Pictures++; Ape.Go(Mood.Gone); Cue("bound", Ape.Heart, 1.2f); break;
            case Verdict.Settled: Friends++; Ape.Go(Mood.Stalk); Ape.Goal = new(Valley.Cave.X + 9, 0, Valley.Cave.Z); Ape.Go(Mood.Flee); break;
        }
        Facts["ape.name"] = Nature.Name; (Fresh, FreshTicks) = ("ape", 0);
        Facts["hunt.ape"] = verdict.ToString().ToLowerInvariant();
        Hunt++; Enter(Chapter.Page, false);
        if (Profile.Enabled) Save();
    }

    private void Leave(PlayerCommand input)
    {
        Ape.Tick();
        Hunter.Tick(Since < 150 ? input with { Pressed = None, Held = None } : default);
        Dog.Tick(); Great.Binding.Tick(this);
        if (Since <= 200) return;
        // The first press lets the brush hurry, the next one leads out into the world.
        if (Fresh != "" && FreshTicks < Pages.Stamps && !Again) { if (input.Pressed != None) FreshTicks = Pages.Stamps - 1; return; }
        if ((input.Pressed & (Jump | Mantis.Game.PlayerButtons.Fire | Interact | Use)) != 0) GoOut();
        else if (Again && (input.Pressed & (Reload | Inventory)) != 0) { var kept = Keep(); kept["falls"] = 0; kept["clock"] = 0; Begin(kept); }
    }

    protected override JsonObject World => new()
    {
        ["hunt"] = Hunt, ["chapter"] = Chapter.ToString(), ["verdict"] = Verdict.ToString(), ["falls"] = Falls, ["named"] = Named, ["right"] = RightName, ["hits"] = Hits,
        ["signs"] = Trail.Signs.Count(s => s.Read), ["clock"] = Clock,
        ["hunter"] = new JsonObject { ["x"] = Math.Round(Hunter.Feet.X, 3), ["y"] = Math.Round(Hunter.Feet.Y, 3), ["z"] = Math.Round(Hunter.Feet.Z, 3), ["health"] = Math.Round(Hunter.Health, 2), ["act"] = Hunter.Act.ToString() },
        ["lamp"] = new JsonObject { ["where"] = Hunter.Lamp.Where.ToString(), ["lit"] = Hunter.Lamp.Lit, ["x"] = Math.Round(Hunter.Lamp.At.X, 3), ["y"] = Math.Round(Hunter.Lamp.At.Y, 3), ["z"] = Math.Round(Hunter.Lamp.At.Z, 3) },
        ["ape"] = new JsonObject { ["x"] = Math.Round(Ape.Feet.X, 3), ["z"] = Math.Round(Ape.Feet.Z, 3), ["health"] = Math.Round(Ape.Health, 2), ["mood"] = Ape.Mood.ToString() },
        ["hour"] = Math.Round(Hour, 3), ["place"] = Here?.Id, ["contract"] = Running?.Id, ["step"] = Running == null ? null : Fact("hunt." + Running.Id),
        ["dog"] = new JsonObject { ["x"] = Math.Round(Dog.Feet.X, 3), ["z"] = Math.Round(Dog.Feet.Z, 3), ["mood"] = Dog.Mood.ToString() }
    };
}
