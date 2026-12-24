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
    public override GameProfile Profile { get; } = new("night-parade-hunt", version: 1);
    protected override string[] Controls =>
    [
        "Move, look     W A S D, mouse       Run  Shift      Sneak  C",
        "Cut            Left mouse. The way you move is the way you cut. Hold for a heavy one",
        "Guard          Right mouse. In the last moment it turns the blow away",
        "Step aside     Space with a direction",
        "Dog            Q    finds the trail, holds the beast",
        "Look closer    E    signs, camp, the dog",
        "Scroll         R    names. With a picture in it: let it out in a fight",
        "Paper charm    F    Bell rope  G"
    ];
    public override Replay<PlayerCommand> CommandReplay => Pilot.Recorded;

    internal Hunter Hunter = null!;
    internal Ape Ape = null!;
    /// <summary>Everything that can be fought now, and the one that matters most to blade, dog and music.</summary>
    internal readonly List<Foe> Foes = [];
    internal Foe? Rival { get; private set; }
    internal Dog Dog = null!;
    internal Trail Trail = null!;
    internal Nature Nature = null!;
    internal Chapter Chapter;
    internal Verdict Verdict;
    /// <summary>What earlier hunts left you: bone for the blade, pictures in the scroll, friends on the mountain.</summary>
    internal int Bones, Pictures, Friends;
    internal int Hunt, Named = -1, Charms, Falls, Since, Called, Helped, Focus, Clock, Hits;
    internal bool Reading, Camped, Fire = true, Spoken, Stabbed;
    /// <summary>Ticks since your blade went into it through the slats, or -1. See <see cref="Pierced"/>.</summary>
    internal int Deep = -1;
    private (int Part, Vector3 At, float Far) _deep;
    internal float Taken, Bound;
    internal Vector3 Knelt, KneltTo = new(0, 0, 1);
    internal readonly List<Vector3> Ropes = [];
    internal int Carried;
    internal (Vector3 From, Vector3 To, int Ticks, bool Right)? Paper;
    internal string Line = "", Voice = "";
    internal int LineTicks, VoiceTicks;
    internal readonly CameraShake Shaking = new();
    private int _stop, _down;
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
        (Falls, Called, Helped, Clock, Hits, Taken, Bound, Named) = ((int?)saved?["falls"] ?? 0, 0, 0, (int?)saved?["clock"] ?? 0, 0, 0, 0, -1);
        Remember(saved);
        Nature = Nature.All[Kind(Hunt)];
        (Verdict, Reading, Camped, Spoken, Stabbed, Carried, Charms, Deep) = (Verdict.None, false, false, false, false, 0, 0, -1);
        Set(saved?["check"] as JsonObject ?? Studio() ?? new JsonObject { ["chapter"] = 0 });
        _heard.Clear(); _takes.Reset();
        (Line, Voice, LineTicks, VoiceTicks) = ("", "", 0, 0);
        if (Chapter == Chapter.Litter) Speak("“Sit still, bride,” says a bearer. Then they put you down and run.", 260);
    }

    protected override JsonObject Keep() => new()
    {
        ["hunt"] = Hunt, ["bones"] = Bones, ["pictures"] = Pictures, ["friends"] = Friends, ["falls"] = Falls, ["clock"] = Clock,
        ["hour"] = (double)Hour, ["facts"] = Remembered(),
        ["check"] = Chapter == Chapter.Free ? Spot() : Verdict == Verdict.None ? _check.DeepClone() : new JsonObject { ["chapter"] = 0 }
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
            ["named"] = Named, ["charms"] = Charms, ["ropes"] = Carried, ["camped"] = Camped, ["spoken"] = Spoken, ["called"] = Called, ["helped"] = Helped, ["stabbed"] = Stabbed
        };
        if (Profile.Enabled) Save();
    }

    private void Set(JsonObject from)
    {
        _check = (JsonObject)from.DeepClone();
        Hunter = new(this); Dog = new(this); Trail = new(Nature);
        Ape = new(this, Nature, Hunt * 31 + Falls); Foes.Clear(); Foes.Add(Ape); Choose();
        Ropes.Clear(); Paper = null; Fire = true; _spring = 0; _stop = _down = 0; Shaking.Clear();
        Chapter = (Chapter)(int)from["chapter"]!; Since = 0;
        if (Chapter == Chapter.Free) { Roam(from); return; }
        if (Chapter == Chapter.Litter)
        {
            Hunter.Place(Valley.Litter, new(0, 0, -1)); Hunter.Seated = true;
            Ape.Place(new(-3, 0, -17), new(0, 0, 1), Mood.Prowl);
            _sprung = false;
            return;
        }
        for (int i = 0; i < Ape.Hurt.Length; i++) Ape.Hurt[i] = (float)(double)from["hurt"]![i]!;
        Ape.Health = (float)(double)from["health"]!;
        for (int i = 0; i < Trail.Signs.Count; i++) Trail.Signs[i].Read = (bool)from["read"]![i]!;
        (Named, Charms, Carried, Camped) = ((int)from["named"]!, (int)from["charms"]!, (int)from["ropes"]!, (bool)from["camped"]!);
        _sprung = Trail.Trick.Read;
        (Spoken, Called, Helped, Stabbed) = ((bool)from["spoken"]!, (int)from["called"]!, (int)from["helped"]!, (bool)from["stabbed"]!);
        double yaw = (double)from["yaw"]!;
        var at = new Vector3((float)(double)from["x"]!, 0, (float)(double)from["z"]!);
        Hunter.Place(at, new(0, 0, -1)); Hunter.Yaw = Hunter.YawBefore = yaw;
        Trail.Reached = Valley.Near(at).Along;
        Dog.Place(at + Scale(Hunter.Ahead, -2), Dogs.Heel);
        if (Chapter == Chapter.Clearing) { Ape.Floor = Ape.Runs; Ape.Place(at + Scale(Hunter.Ahead, 5), Scale(Hunter.Ahead, -1), Mood.Stalk); Dog.Go(Dogs.Fight); }
        else if (Chapter == Chapter.Ambush) { Ape.Floor = Ape.Health - 30; Spring(); }
        else if (Chapter == Chapter.Den) Sleep();
    }

    internal void Fallen()
    {
        if (Friends > 0 && Helped == 0)
        {
            // Somebody up there owes you.
            Helped = 1; Hunter.Health = 55; Hunter.Act = Act.Reel; Hunter.Ticks = 0;
            if (Ape.Mood == Mood.Hold) Ape.Release(true); else Ape.Down(130);
            Speak("A stone hits it from above. Something up the slope that you let go is watching.", 220);
            Cue("stone", Ape.Head, 1.3f);
            return;
        }
        Falls++; _down = 1;
        Tell("It breaks you. The village pays less for a hunter it has to carry.", 170);
    }

    // ---------------------------------------------------------------- one tick

    protected override void Play(PlayerCommand input)
    {
        _heard.Clear();
        if (LineTicks > 0) LineTicks--;
        if (VoiceTicks > 0) VoiceTicks--;
        Shaking.Tick();
        var look = Look(input);
        if (Reading) { Hunter.Look(0, 0); Leaf(input); }
        else Hunter.Look(look.X, look.Y);
        if (_stop > 0) { _stop--; Hunter.Stand(); foreach (var foe in Foes) Array.Copy(foe.Body, foe.Before, foe.Body.Length); Dog.Hold(); Listen(); return; }
        Since++;
        if (Verdict == Verdict.None) Clock++;
        if (_down > 0 && ++_down > 165) { Set(_check); Listen(); return; }
        if (Chapter == Chapter.Page) { Leave(input); Listen(); return; }
        Choose();

        Hunter.Tick(Reading ? default : input);
        if (!Reading && _down == 0) Hands(input);
        if (Chapter == Chapter.Litter) Prowl(); else for (int i = 0; i < Foes.Count; i++) Foes[i].Tick();
        for (int i = 0; i < Foes.Count; i++) Foes[i].Touch();
        Dog.Tick();
        Fly();
        if (Chapter == Chapter.Free) Wander(); else Story();
        if (Rival == null && Hunter.Act != Act.Down) Hunter.Health = MathF.Min(100, Hunter.Health + .12f);
        Listen();
    }

    internal void Stop(int ticks) => _stop = Math.Max(_stop, ticks);
    internal void Tell(string text, int ticks = 0) => (Line, LineTicks) = (text, ticks > 0 ? ticks : 110 + text.Length * 3);
    private readonly HashSet<string> _taught = [];
    /// <summary>The first time that a blow comes, and only then, a line says what answers it.</summary>
    internal void Teach(string blow)
    {
        string text = blow switch
        {
            "hook" => "One arm goes back. Raise your guard just before it lands. [guard]", "slam" => "Both arms: no blade stops that. Step to the side. [step]", "leap" => "It leaps. Step aside when it comes down. [step]",
            "grab" => "Open arms. Thrust into them [thrust] or get away.", "throw" => "A stone. Your guard, at the right moment, sends it back. [guard]", _ => Yokai.KappaShow.Teach(blow)
        };
        if (text != "" && _taught.Add(blow)) Tell(text, 200);
    }

    internal void Speak(string text, int ticks) => (Voice, VoiceTicks) = (text, ticks);
    internal void Quake(Vector3 at, float strength) => Shaking.AddAt(Hard, at, Hunter.Eyes, 14, MathF.Min(1, strength * .8f));

    private static readonly Shake Hard = Shake.Hit with { Move = Shake.Hit.Move * 2, Turn = Shake.Hit.Turn * 2 };
    private void Jolt(Shake shake, float strength, Vector3 push = default) => Shaking.Add(shake, MathF.Min(1, strength), push);

    private void Enter(Chapter chapter, bool mark = true) { (Chapter, Since) = (chapter, 0); if (mark) Mark(); }

    /// <summary>The hunter's blade met something.</summary>
    internal void Struck(Foe foe, int which, float force, Vector3 at, bool heavy)
    {
        Hits++;
        if (foe != Ape)
        {
            float cost = Running?.Met(this, foe, which, force, at) == true ? 0 : foe.Wound(which, force, at, "blade");
            Stop(heavy ? 7 : cost > 9 ? 6 : 4); Jolt(Hard, heavy ? .6f : .28f, Scale(Hunter.Blows[^1].Way, heavy ? .035f : .018f));
            return;
        }
        var part = (Part)which;
        if (Chapter == Chapter.Judge) { Judge(Verdict.Killed); return; }
        if (Chapter == Chapter.Litter) { Stabbed = true; Ape.Wound(part, 16, at, "stab"); Ape.Hurt[(int)part] += 8; Stop(10); Jolt(Hard, .8f); (Deep, _deep) = (0, (which, at - Ape.Body[which].A, Length(Flat(Ape.Feet)))); Hunter.Stick(at); return; }
        bool asleep = Ape.Mood == Mood.Rest;
        float done = Ape.Wound(part, asleep ? force * 2.4f : force, at, "blade");
        if (asleep) Tell("It never heard you.");
        Stop(heavy ? 10 : done > 9 ? 8 : 7);
        Jolt(Hard, heavy ? .6f : .28f, Scale(Hunter.Blows[^1].Way, heavy ? .035f : .018f));
    }

    // ---------------------------------------------------------------- the litter

    internal Vector3 Sniff(int n)
    {
        // Not from where you expect it, and never the same three sides in the next hunt.
        int turn = (int)(SeededNoise.Hash(Hunt, Falls, 5) % 2) == 0 ? 1 : -1;
        var (s, c) = SinCos(n switch { 0 => -.75 * turn, 1 => 1.15 * turn, _ => -.1 });
        return new(s, 0, -c);
    }

    private void Prowl()
    {
        if (Deep >= 0) { Pierced(); return; }
        // It comes out of the wood, noses round the litter and stops three times. Then it has had enough.
        int stop = Since < 520 ? 0 : Since < 830 ? 1 : 2;
        bool near = Since is > 330 and < 500 || Since is > 640 and < 810 || Since > 960;
        var side = Sniff(stop);
        var now = Unit(Flat(Ape.Feet));
        float far = Length(Flat(Ape.Feet)), want = near ? 2.05f : 2.7f;
        var way = Exact.Turn(now, side, .016f);
        far = far > 2.8f ? far - (Since > 90 ? .058f : 0) : Mix(far, want, .06f);
        var old = Ape.Feet;
        Ape.Feet = Ground.On(Scale(way, far));
        Ape.Tick();
        Ape.Ahead = Scale(way, -1);
        if (Far(old, Ape.Feet) > .012f && Since % 24 == 0) Cue("tread", Ape.Feet, .8f);
        if (near && Since % 48 == 0) Cue("breath", Ape.Head, 1);
        if (Since == 300) Tell("It is looking for the bride. Stab when you can see it. [fire]", 300);
        // A blade through the slats that finds nothing tells it enough.
        if (Hunter.Act == Act.Recover && Hunter.Ticks == 2 && !Stabbed) { Cue("roar", Ape.Head); Tear(false); }
        else if (Since > 1200) { Hunter.Health -= 15; Cue("roar", Ape.Head, 1.2f); Tear(false); Tell("You waited too long."); }
    }

    /// <summary>When it screams, when it comes at you again, and when it tears itself off the blade and the litter open.</summary>
    internal const int Screams = 16, Comes = 30, Tears = 52;
    // The blade is in it and holds. For a moment it does not understand. Then it drags you by your own sword.
    private void Pierced()
    {
        Deep++;
        if (Deep == Screams) { Ape.Go(Mood.Reel, 200); Cue("scream", Ape.Head, 1.2f); Jolt(Hard, .9f, Scale(Unit(Flat(Ape.Feet)), .06f)); }
        if (Deep == Comes) { Cue("litter", Valley.Litter + new Vector3(0, 1, 0), .6f); Jolt(Hard, .7f, Scale(Unit(Flat(Ape.Feet)), -.05f)); }
        float back = Deep < Screams ? .004f * (Deep % 2) : Deep < Comes ? .30f * Easing.OutQuad((Deep - Screams) / (float)(Comes - Screams)) : Deep < Comes + 12 ? Mix(.30f, -.10f, Easing.OutQuad((Deep - Comes) / 12f)) : Mix(-.10f, .55f, Easing.InQuad((Deep - Comes - 12) / (float)(Tears - Comes - 12)));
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
        Ape.Floor = Ape.Runs;
        if (hurt) { Ape.Go(Mood.Reel, 84); } else Ape.Go(Mood.Stalk);
        Dog.Place(new(5, 0, 17), Dogs.Fight);
        Cue("bark", Dog.Feet, 1.2f);
        Enter(Chapter.Clearing);
        Tell(hurt ? "Deep. It will feel that all night." : "It tears the litter open.");
    }

    // ---------------------------------------------------------------- the hands

    internal Sign? Near => Ape.Here || Chapter == Chapter.Free ? null : Trail.Signs.Where(s => !s.Read && Far(s.At, Hunter.Feet) < 2.7f).MinBy(s => Far(s.At, Hunter.Feet));
    internal bool Petting => Rival == null && Offer == null && Far(Dog.Feet, Hunter.Feet) < 1.7f && Near == null;

    private void Hands(PlayerCommand input)
    {
        bool Has(PlayerButtons b) => (input.Pressed & b) != 0;
        if (Has(Vault)) Dog.Call();
        if (Chapter == Chapter.Judge) { Decide(input); return; }
        if (Running?.Hands(this, input) == true) return;
        if (Has(Interact))
        {
            if (Near is { } sign) Read(sign);
            else if (Offer is { } handle) handle.Use(this);
            else if (Petting) { Dog.Go(Dogs.Sit); Dog.Ticks = 0; Cue("pant", Dog.Feet, .8f); Tell("Good dog.", 70); }
        }
        if (Has(Reload | Inventory))
        {
            if (!Ape.Here) { Reading = true; Focus = Named < 0 ? 0 : Named; Cue("paper", Hunter.Eyes, .8f); }
            else if (Pictures > 0 && Called == 0 && Ape.Mood is not (Mood.Perch or Mood.Climb or Mood.Rest))
            {
                Called = 1; Pictures--;
                Ape.Wound(Part.Chest, 12, Ape.Heart, "picture"); Ape.Down(200);
                Speak("The picture climbs out of the paper and falls on it with all its old weight.", 200);
                Cue("roar", Ape.Heart, 1.3f); Cue("slam", Ape.Feet, 1.3f); Quake(Ape.Feet, 1.3f);
            }
        }
        if (Has(Use) && Charms > 0 && Paper == null && Ape.Here)
        {
            if (Named < 0) Tell("Blank paper. It needs a name first.");
            else
            {
                var to = Ape.Heart - Hunter.Eyes;
                bool on = Length(to) < 15 && Dot(Unit(to), Hunter.Sight) > .86f;
                Charms--;
                Paper = (Hunter.Eyes, on ? Ape.Heart : Hunter.Eyes + Scale(Hunter.Sight, 12), 0, on);
                Cue("paper", Hunter.Eyes, 1);
            }
        }
        if (Has(Prone) && Carried > 0 && Chapter is Chapter.Den)
        {
            Carried--;
            Ropes.Add(Ground.On(Hunter.Feet + Scale(Hunter.Ahead, 1.1f)));
            Cue("bell", Ropes[^1], .4f);
            Tell("A rope, knee high to a giant.", 90);
        }
    }

    private void Read(Sign sign)
    {
        sign.Read = true;
        Cue(sign.Look is "camp" or "jar" ? "wood" : "brush", sign.At, .5f);
        Tell(sign == Trail.Trick ? sign.Text + " ..." : sign.Text, 260);
        if (sign == Trail.Camp && !Camped)
        {
            Camped = true; Charms = 3; Carried = 2;
            (Reading, Focus) = (true, 0);
            Cue("paper", Hunter.Eyes, 1);
        }
        if (Chapter == Chapter.Trail) Mark();
    }

    private double _leaf;
    private void Leaf(PlayerCommand input)
    {
        int go = input.MoveY > .5 || input.MoveX < -.5 ? -1 : input.MoveY < -.5 || input.MoveX > .5 ? 1 : 0;
        if (go != 0 && _leaf == 0) { Focus = (Focus + go + Nature.All.Length) % Nature.All.Length; Cue("paper", Hunter.Eyes, .4f); }
        _leaf = go;
        if ((input.Pressed & (Reload | Inventory | Aim | Crouch)) != 0) { Reading = false; Cue("paper", Hunter.Eyes, .5f); return; }
        if ((input.Pressed & (Interact | Mantis.Game.PlayerButtons.Fire | Jump | Use)) == 0) return;
        if (!Camped) { Tell("No brush yet. Read what it leaves behind.", 120); return; }
        if (Charms < 3 && Named >= 0) { Tell("The ink is dry."); return; }
        Named = Focus; Reading = false;
        Cue("brush", Hunter.Eyes, .8f);
        Tell($"You write {Nature.All[Named].Name} on three strips of paper.");
        if (Chapter == Chapter.Trail) Mark();
    }

    private void Fly()
    {
        if (Paper is not { } p) return;
        p.Ticks++;
        if (p.Right) p.To = Ape.Heart;
        Paper = p;
        if (p.Ticks < 14) return;
        Paper = null;
        if (!p.Right || !Ape.Here) return;
        Ape.Named(RightName);
        if (RightName) Tell($"{Nature.Name}. The name holds it.", 150);
        else { Cue("burn", Ape.Heart, 1); Tell($"The paper burns. It is no {Nature.All[Named].Name}, and now it is angry.", 200); }
    }

    // ---------------------------------------------------------------- the story, which is where you are

    private void Story()
    {
        switch (Chapter)
        {
            case Chapter.Clearing:
                if (Since == 330 && Dog.Ready) Tell("The dog waits for your call. [dog]", 170);
                if (Ape.Mood != Mood.Flee && Ape.Health <= Ape.Floor && Ape.Mood is not (Mood.Hold or Mood.Gone))
                {
                    Ape.Goal = default; Ape.Go(Mood.Flee); Cue("scream", Ape.Head);
                    Tell("It runs. It bleeds.");
                }
                if (Ape.Mood == Mood.Gone) { Enter(Chapter.Trail); Dog.Go(Dogs.Lead); Tell("Blood on the leaves. The dog has it already.", 200); }
                break;
            case Chapter.Trail:
                float left = Far(Hunter.Feet, Valley.DeadEnd);
                if (!Trail.Trick.Read && Trail.Reached < 150 && left < 10 && Dog.Mood != Dogs.Warn)
                {
                    Dog.Eye = Valley.DeadEnd + new Vector3(12, 0, 3); Dog.Go(Dogs.Warn);
                    Tell("The dog stares at the trees behind you.", 150);
                }
                if (Trail.Trick.Read && !_sprung) { _sprung = true; _spring = 70; }
                if (_spring > 0 && --_spring == 0) { Ape.Floor = Ape.Health - 30; Enter(Chapter.Ambush); Spring(); }
                if (!Spoken && Far(Hunter.Feet, Valley.Way[12]) < 7)
                {
                    Spoken = true; Speak(Nature.Voice, 330);
                    Cue(Nature.Laughs ? "laugh" : "breath", Ground.On(Valley.Den, 2), 1.2f);
                }
                if (Dog.Mood == Dogs.Heel && Dog.Ticks > 400 && Trail.Scent(Dog.Feet, Hunter.Feet).Next != null) Dog.Go(Dogs.Lead);
                if (Far(Hunter.Feet, Valley.Den) < 25) { Sleep(); Enter(Chapter.Den); }
                break;
            case Chapter.Ambush:
                _sprung = true;
                if (Ape.Mood != Mood.Flee && Ape.Mood is not (Mood.Hold or Mood.Gone) && (Ape.Health <= Ape.Floor || Since > 1500 && Ape.Mood == Mood.Stalk))
                {
                    Ape.Goal = new(20, 0, -150); Ape.Go(Mood.Flee); Cue("scream", Ape.Head);
                    Tell("It laid that trail for you.");
                }
                if (Ape.Mood == Mood.Gone) { Enter(Chapter.Trail); Dog.Go(Dogs.Lead); }
                break;
            case Chapter.Den: Lair(); break;
        }
    }

    private bool _sprung;
    private int _spring;

    private void Spring()
    {
        var back = Unit(Flat(new Vector3(4, 0, 6)));
        Ape.Calm();
        Ape.Place(Ground.Walk(Hunter.Feet + Scale(back, 8), default, Ape.Radius), Scale(back, -1), Mood.Attack);
        Ape.Begin(Blow.Leap);
        Dog.Place(Dog.Feet, Dogs.Fight); Cue("bark", Dog.Feet, 1.2f);
    }

    private void Sleep()
    {
        Ape.Calm(); Ape.Floor = Ape.Turns;
        Ape.Place(Valley.Den, new(0, 0, -1), Mood.Rest);
        Dog.Go(Dogs.Heel);
    }

    private void Lair()
    {
        if (Since == 20) Tell(Carried > 0 ? "There it is, licking its wounds by the fire. Lay your ropes [rope] before it wakes." : "There it is, licking its wounds by the fire.", 260);
        float far = Far(Hunter.Feet, Ape.Feet);
        if (Ape.Mood == Mood.Rest)
        {
            if (Dog.Mood is Dogs.Lead or Dogs.Point) Dog.Go(Dogs.Heel);
            bool heard = far < (Nature.Hears ? 9 : 3 + Hunter.Noise * 9) && far < 13;
            if (!heard) return;
            Ape.Go(Mood.Stalk); Cue("roar", Ape.Head, 1.3f);
            Dog.Go(Dogs.Fight);
            Tell(Nature.Hears ? "“I have heard you think since the river.”" : "It has heard you.");
            return;
        }
        if (Dog.Mood is Dogs.Heel or Dogs.Lead or Dogs.Point or Dogs.Sit) Dog.Go(Dogs.Fight);
        for (int i = Ropes.Count - 1; i >= 0; i--)
        {
            if (Ape.Lift > .3f || Far(Ape.Feet, Ropes[i]) > .95f || Ape.Mood is Mood.Fall or Mood.Stuck) continue;
            if (Nature.Hears) { if (Ape.Ticks % 60 == 0) Speak("“A rope,” it says, and steps over it.", 120); continue; }
            Cue("bell", Ropes[i], 1.2f);
            Ropes.RemoveAt(i);
            Ape.Down(190); Ape.Wound(Part.Chest, 4, Ape.Heart, "fall");
            Tell("The rope takes its legs.");
        }
        if (!Ape.Turned && Ape.Health <= Ape.Turns && Ape.Mood is not (Mood.Hold or Mood.Harried))
        {
            Fire = false; Ape.Floor = 0; Cue("burn", Valley.Den, 1.3f);
            Ape.ToTheRocks();
            Tell("It kicks the fire out and takes to the rocks. Turn its stones back.", 260);
        }
        if (Ape.Health > 0) return;
        if (Ape.Mood == Mood.Hold) Ape.Release(true);
        if (Ape.Lift > .05f) return;
        Ape.Feet = Ground.On(Ape.Feet); Ape.Stones.Clear(); Ape.Go(Mood.Kneel);
        Cue("whimper", Ape.Head, 1.2f);
        Dog.Go(Dogs.Sit);
        Enter(Chapter.Judge, false);
        // You step back from it into the open middle of its den, and see who comes past you out of the dark.
        var back = Unit(Flat(Valley.Den - Ape.Feet));
        if (Far(Valley.Den, Ape.Feet) < 1.5f) back = Unit(Flat(Hunter.Feet - Ape.Feet));
        // Where no boulder stands between the two of you.
        for (int i = 0; i < 12; i++)
        {
            if (Free(Ape.Feet + Scale(back, 1.2f)) && Free(Ape.Feet + Scale(back, 1.8f)) && Free(Ape.Feet + Scale(back, 2.4f)) && Free(Ape.Feet + Scale(back, 3.1f))) break;
            back = Unit(back + Scale(Right(back), .58f));
        }
        Hunter.Feet = Ground.Walk(Ape.Feet + Scale(back, 3.1f), default, .34f); Ape.Ahead = back; Hunter.Face(Ape.Feet);
        (Knelt, KneltTo) = (Ape.Feet, back);
        Speak(Nature.Plea, 520);
    }

    private static bool Free(Vector3 at) => Far(Ground.Walk(at, default, .34f), at) < .01f;

    // ---------------------------------------------------------------- the end of it

    private void Decide(PlayerCommand input)
    {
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
        Verdict = verdict;
        switch (verdict)
        {
            case Verdict.Killed: Bones++; Ape.Go(Mood.Dead); Cue("flesh", Ape.Heart, 1.3f); Cue("whimper", Ape.Head); break;
            case Verdict.Bound: Pictures++; Ape.Go(Mood.Gone); Cue("bound", Ape.Heart, 1.2f); break;
            case Verdict.Settled: Friends++; Ape.Go(Mood.Stalk); Ape.Goal = new(Valley.Cave.X + 9, 0, Valley.Cave.Z); Ape.Go(Mood.Flee); break;
        }
        Facts["hunt.ape"] = verdict.ToString().ToLowerInvariant();
        Hunt++; Enter(Chapter.Page, false);
        if (Profile.Enabled) Save();
    }

    private void Leave(PlayerCommand input)
    {
        Ape.Tick();
        Hunter.Tick(Since < 150 ? input with { Pressed = None, Held = None } : default);
        Dog.Tick();
        if (Since <= 200) return;
        // Out into the world, or once more with another beast.
        if ((input.Pressed & (Jump | Mantis.Game.PlayerButtons.Fire | Interact | Use)) != 0) GoOut();
        else if ((input.Pressed & (Reload | Inventory)) != 0) { var kept = Keep(); kept["falls"] = 0; kept["clock"] = 0; Begin(kept); }
    }

    protected override JsonObject World => new()
    {
        ["hunt"] = Hunt, ["chapter"] = Chapter.ToString(), ["verdict"] = Verdict.ToString(), ["falls"] = Falls, ["named"] = Named, ["right"] = RightName, ["hits"] = Hits,
        ["signs"] = Trail.Signs.Count(s => s.Read), ["clock"] = Clock,
        ["hunter"] = new JsonObject { ["x"] = Math.Round(Hunter.Feet.X, 3), ["y"] = Math.Round(Hunter.Feet.Y, 3), ["z"] = Math.Round(Hunter.Feet.Z, 3), ["health"] = Math.Round(Hunter.Health, 2), ["act"] = Hunter.Act.ToString() },
        ["ape"] = new JsonObject { ["x"] = Math.Round(Ape.Feet.X, 3), ["z"] = Math.Round(Ape.Feet.Z, 3), ["health"] = Math.Round(Ape.Health, 2), ["mood"] = Ape.Mood.ToString() },
        ["hour"] = Math.Round(Hour, 3), ["place"] = Here?.Id, ["contract"] = Running?.Id, ["step"] = Running == null ? null : Fact("hunt." + Running.Id),
        ["dog"] = new JsonObject { ["x"] = Math.Round(Dog.Feet.X, 3), ["z"] = Math.Round(Dog.Feet.Z, 3), ["mood"] = Dog.Mood.ToString() }
    };
}
