using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Blade;
using static MantisProject.Exact;

namespace MantisProject.Great;

internal enum Hears { Listens, Aside, Strikes, Turned, Startled, Struck, Bitten, Slips, Douses, Kneels, Gone }

/// <summary>
/// Satori, who hears what one thinks. In a first person game that is where one's eyes rest: what stands in the middle of the view for a second, it knows, says and avoids. It also remembers how one has struck.
/// Only what nobody thought of hurts it: bamboo that bursts in the fire when it wants to, snow from a bough, a dog that nobody called. It throws it down, and for that moment steel bites.
/// Halfway it puts out the fire, because that is where accidents come from.
/// </summary>
internal sealed class Satori : Foe
{
    public const int Head_ = 0, Chest = 1, Belly = 2, Legs = 3, Arms = 4;
    private readonly ProjectGame _w; private readonly SeededRandom _dice;
    public Hears Mood { get; private set; } public int Ticks { get; private set; } public int Age { get; private set; }
    /// <summary>What it turned its ear to, and when.</summary>
    public (Vector3 At, int Age) Noise = (default, -9999);
    /// <summary>It has put out the fire.</summary>
    public bool Dark { get; private set; }
    /// <summary>In how many ticks after its last blow the fire that it has blown out catches again. Then one sees who sits there.</summary>
    public const int Kindles = 84;
    public bool Burns => !Dark || Mood == Hears.Kneels && Ticks > Kindles;
    /// <summary>How many accidents have thrown it down.</summary>
    public int Accidents { get; private set; }
    /// <summary>What the player tried in vain, for the tests.</summary>
    public int Evades { get; private set; } public int Known { get; private set; }

    /// <summary>Something that will happen, and nobody knows when. Eyes is how long you have looked at it.</summary>
    internal sealed class Trap(string kind, Vector3 at) { public readonly string Kind = kind; public readonly Vector3 At = at; public Vector3 Onto = at; public int Fuse = -1, Set, Fell = -1; public float Eyes; public bool Known; }
    /// <summary>The bamboo that lies in the fire now.</summary>
    public Trap? Bamboo { get; private set; } public int Stock { get; private set; } = 5;
    /// <summary>Trees with a load of wet snow on them.</summary>
    public readonly List<Trap> Boughs = [];
    private readonly List<Way> _ways = []; private string _said = ""; private int _saidAt = 0, _wait = 150, _side = 1, _idle, _slip, _dogged = 300, _whistled = -9999, _drop = 2600, _log; private float _bled, _dogEyes; private Vector3 _way; private bool _hit, _own, _swung; private Act _act;
    private LampAt _lamp;

    public Satori(ProjectGame w, int seed) : base(5)
    {
        _w = w; _dice = new SeededRandom(seed, 33); Health = 100; _log = 900 + _dice.Next(0, 500); _lamp = w.Hunter.Lamp.Where; var fire = Charcoal.Fire; var seen = new HashSet<Vector3>();
        for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++) foreach (var p in Ground.Around(fire + new Vector3(i * 14, 0, k * 14))) if (p.Radius is > .16f and < 1 && p.Height > 3 && Far(p.Foot, fire) is > 5 and < 24 && seen.Add(p.Foot)) Boughs.Add(new("bough", p.Foot));
        Boughs.Sort((a, b) => Far(a.At, fire).CompareTo(Far(b.At, fire))); if (Boughs.Count > 9) Boughs.RemoveRange(9, Boughs.Count - 9);
    }

    public override bool Here => Mood != Hears.Gone;
    public override bool Hostile => Mood is not (Hears.Gone or Hears.Kneels);
    public override bool Open => Mood is Hears.Startled or Hears.Struck or Hears.Bitten or Hears.Turned || Unguarded > 0;
    public override bool Reachable => Hostile; public override bool Bitten => Mood == Hears.Bitten;
    /// <summary>It hears every cut. What it does not hear is what lies in the fire, and what lies on the boughs.</summary>
    public override (string Do, Vector3 At)? Helps
    {
        get
        {
            var h = _w.Hunter; if (Open) return ("[fire] Cut now, it does not hear you", Heart); if (Repairs.Loud(_w)) return ("[fire] Cut it while the kiln is loud. It does not hear you", Heart);
            if (Bamboo is { } laid) return laid.Known ? ("It knows about the fire. Wait until the bamboo has burst", Heart) : ("Stay at the fire and look only at it, until the bamboo bursts", Heart);
            if (!Dark && Stock > 0) return ("[look] It hears every cut. Lay bamboo into the fire", Charcoal.Fire + new Vector3(0, .15f, 0));
            if (Repairs.AtKiln(_w).FirstOrDefault() is { } kiln) return ("[look] Pull the moss out of the kiln, so that it hears nothing", kiln.At);
            return Boughs.Where(b => b.Fell < 0 && !b.Known).OrderBy(b => Far(b.At, h.Feet)).FirstOrDefault() is { } tree ? ("[fire] Stand at this tree and cut past it into the trunk. Do not look up", tree.At + new Vector3(0, 1.3f, 0)) : null;
        }
    }
    /// <summary>One sees the lifted hand. After that a guard helps as against anybody.</summary>
    public override int Soon => Mood == Hears.Strikes && Ticks < 41 ? 41 - Ticks : -1; public override string NowComes => Mood == Hears.Strikes ? "nails" : "";
    public override bool Fills => true; public override Vector3 Striker => Body[Arms].B; public override Vector3 Head => Body[Head_].A; public override Vector3 Heart => Mix(Body[Chest].A, Body[Chest].B, .5f);
    public override string ToString() => $"{Mood} {Ticks} health {Health:F0} accidents {Accidents} evades {Evades} known {Known}{(Dark ? " dark" : "")} at {Feet:0.0} wait {_wait} open {Open}";
    public void Go(Hears mood) { (Mood, Ticks, _hit) = (mood, 0, false); }
    public void Place(Vector3 at, Vector3 ahead) { Feet = Ground.On(at); Ahead = Unit(Flat(ahead)); Go(Hears.Listens); Stand(); Array.Copy(Body, Before, Body.Length); }

    /// <summary>It never says more than six words, and never two things at once.</summary>
    private bool Says(string text, int rest = 200) { if (Age - _saidAt < rest || text == _said) return false; (_said, _saidAt) = (text, Age); _w.Speak(text, 100 + text.Length * 3); return true; }

    // ---------------------------------------------------------------- what it hears

    /// <summary>Green bamboo into the embers. It bursts in eight to twenty seconds.</summary>
    public void Put() { if (Dark || Bamboo != null || Stock <= 0) return; Stock--; Bamboo = new("fire", Charcoal.Fire) { Fuse = 480 + _dice.Next(0, 720), Set = Age }; _w.Cue("wood", Charcoal.Fire, .6f); }

    /// <summary>Whether your eyes rest on a thing, and not on the beast in front of it.</summary>
    private bool Rests(Vector3 at, float narrow) { var h = _w.Hunter; float there = Dot(Unit(at - h.Eyes), h.Sight); return there > narrow && there > Dot(Unit(Heart - h.Eyes), h.Sight) + .004f; }

    private void Listen()
    {
        var h = _w.Hunter; Evening(); if (Repairs.Loud(_w)) { if (_w.Tick % 150 == 0) _w.Cue("kiln-roars", Repairs.Mouth, .8f); if (_loud++ == 40) { _saidAt = -999; Says("“Too loud. Where are you?”"); } } else { if (_loud > 0) _w.Tell("The kiln is quiet. It hears you again.", 200); _loud = 0; }
        if (Bamboo is { } b)
        {
            // Whoever has just laid it there may look at it for a moment.
            if (Age - b.Set > 100 && !b.Known) { b.Eyes = MathF.Max(0, b.Eyes + (Rests(b.At + new Vector3(0, .15f, 0), .966f) ? 1 : -.25f)); if (b.Eyes > 60) { b.Known = true; Known++; _saidAt = -999; Says("“The fire. You think of it.”"); } }
            if (--b.Fuse <= 0) { Bamboo = null; _w.Cue("branch", b.At, 1.3f); _w.Cue("wood", b.At, 1); Burst = _w.Tick; Accident(b, 4.4f, 9); }
        }
        foreach (var bough in Boughs)
        {
            if (bough.Fell >= 0) { bough.Fell++; if (bough.Fell == 46) { _w.Cue("thud", bough.At, 1); _w.Cue("brush", bough.At, 1.2f); Accident(bough, 3.0f, 9); } continue; }
            if (!bough.Known && Far(bough.At, h.Feet) < 14) { bough.Eyes = MathF.Max(0, bough.Eyes + (Rests(bough.At + new Vector3(0, 4.0f, 0), .966f) ? 1 : -.25f)); if (bough.Eyes > 50) { bough.Known = true; Known++; _saidAt = -999; Says("“The bough. You look up.”"); } }
            if (bough.Fuse > 0 && --bough.Fuse == 0) { bough.Fell = 0; bough.Onto = Far(Feet, bough.At) < 3.4f ? Feet : bough.At; _w.Cue("branch", bough.At + new Vector3(0, 3, 0), .8f); }
        }
        // A cut that ends in a trunk, as if it had missed.
        if (h.Act == Act.Cut && _act != Act.Cut)
            foreach (var bough in Boughs) if (bough.Fuse < 0 && bough.Fell < 0 && Far(bough.At, h.Feet) < 1.75f && Dot(Unit(Flat(bough.At - h.Feet)), h.Ahead) > .1f)
            {
                bough.Fuse = 14 + _dice.Next(0, 26); _w.Cue("wood", bough.At + new Vector3(0, 1.2f, 0), 1);
                // Whoever hews at a tree with nobody before him has thought about it.
                if (Dot(Unit(Flat(Feet - h.Feet)), h.Ahead) < .45f || Far(Feet, h.Feet) > 5) { bough.Known = true; Known++; Says("“You cut a tree. Why?”", 60); }
                break;
            }
        // Wet snow does not ask anybody. Sooner or later a bough lets go, and the longer it takes the nearer it is.
        if (--_drop <= 0 && Boughs.Where(t => t.Fuse < 0 && t.Fell < 0).OrderBy(t => Far(t.At, Feet)).FirstOrDefault() is { } next && Far(next.At, Feet) < (_drop < -600 ? 9 : 2.4f)) { _drop = 2300 + _dice.Next(0, 900); next.Fuse = 1; next.Known = false; }
        // The first accident may be one that nobody has laid.
        if (!Dark && --_log == 0) { _w.Cue("branch", Charcoal.Fire, .9f); Burst = _w.Tick; if (Accidents == 0) Accident(new("log", Charcoal.Fire), 5, 14); }
        // Your lantern, thrown or left behind, makes a noise where nobody stands.
        if (h.Lamp.Where != _lamp) { _lamp = h.Lamp.Where; if (_lamp == LampAt.Ground && Far(h.Lamp.At, h.Feet) > 2.5f) Hark(h.Lamp.At); }
        Dogs_(h); _act = h.Act;
    }
    /// <summary>Whoever puts out a fire in the woods lets the evening in.</summary>
    private void Evening() { if (!Dark || ++_night > 1500) return; if (_night == 1) _dusk = _w.Hour; if (_w.Hour is > 12 and < 19.1f) _w.Hour = MathF.Max(_w.Hour, _dusk + (19.1f - _dusk) * Easing.Smooth(_night / 1500f)); }
    private int _night, _loud; private float _dusk;
    /// <summary>How far the evening has come, from 0 to 1.</summary>
    public float Late => Easing.Smooth(MathF.Min(1, _night / 1500f));
    /// <summary>The tick in which something burst in the fire, for the picture.</summary>
    public long Burst { get; private set; } = -9999;

    private void Dogs_(Hunter h)
    {
        var dog = _w.Dog; if (dog.Mood is not (Dogs.Fight or Dogs.Spring)) return; bool springs = dog.Mood == Dogs.Spring; _dogEyes = MathF.Max(0, _dogEyes + (Rests(dog.Feet + new Vector3(0, .4f, 0), .95f) ? 1 : -.4f));
        if (springs && !_own) { if (_whistled < Age - 200) _whistled = Age; return; } if (springs) return; _own = false;
        if (_dogEyes > 70) { _dogEyes = 0; _dogged = Math.Max(_dogged, Age - 500); if (Says("“You hope for the dog.”")) Known++; }
        // It bites when it wants to, if nobody has asked it for a while.
        if (Mood == Hears.Listens && Age - _dogged > 2100 && Age - _whistled > 700 && dog.Ready && Ticks % 60 == 30 && _dice.Chance(.35f)) { (_own, _dogged) = (true, Age); dog.Go(Dogs.Spring); }
    }
    public override bool Bite()
    {
        if (!_own) { Evades++; Says("“You whistled. I heard you.”", 60); Slip(1); return false; }
        if (Mood is not (Hears.Listens or Hears.Turned)) return false; Accidents++; _bled = 0; Go(Hears.Bitten); return true;
    }
    /// <summary>Its eyes are blind. It only hears that somebody holds up a light.</summary>
    public override Blade.Minds Minds => Blade.Minds.Stares; public override void Lit() { _saidAt = -999; Says(Dark ? "“Your light. It shows you, not me.”" : "“You lift a light. It is for you.”"); }
    public override void Gnaw() { Lose(1.2f, false); Hurt[Legs] += 1.2f; }

    private void Hark(Vector3 at) { Noise = (at, Age); if (Mood is Hears.Listens or Hears.Strikes) { _bled = Most - 6; Go(Hears.Turned); } }

    /// <summary>Something happens that nobody has thought.</summary>
    private void Accident(Trap trap, float near, float loud)
    {
        if (!Hostile || Mood is Hears.Struck or Hears.Bitten or Hears.Douses) return; float far = Far(trap.At, Feet); if (far > loud) return;
        if (trap.Known) { if (far < near + 1) { Evades++; Slip(1); } return; }
        Noise = (trap.At, Age); if (far > near) { Hark(trap.At); return; }
        Accidents++; _bled = 0; Lose(3, false); if (!Hostile) return; _bled = 0; _way = far > .2f ? Unit(Flat(Feet - trap.At)) : Scale(Ahead, -1); Go(Hears.Struck); _w.Hush(); _w.Cue("breath", Head, 1.3f); if (trap.Kind == "bough") Hurt[Head_] += 3;
        if (Accidents == 1) _w.Once("It did not know that. Now.", 100);
    }

    // ---------------------------------------------------------------- what it does

    public override void Tick()
    {
        Array.Copy(Body, Before, Body.Length); Ticks++; Age++; if (Mood == Hears.Gone) return; var h = _w.Hunter;
        if (Hostile) { Listen(); Guess(h); }
        var to = Flat(h.Feet - Feet); float far = Length(to), speed = 0; var toward = Unit(to); var way = toward; bool face = true; var old = Feet;
        switch (Mood)
        {
            case Hears.Listens:
                // Always a little too near. It never comes to the fire while it knows what lies in it.
                if (_dice.Chance(.006f)) _side = -_side; float keep = Bamboo is { Known: true } ? 3.4f : 2.1f; way = Unit(Scale(Right(toward), .8f * _side) + Scale(toward, far > keep + .5f ? 1.3f : far < keep - .3f ? -1.3f : 0)); speed = far > 6 ? 4.4f : far > keep + .5f || far < keep - .3f ? 2.5f : .7f;
                if (Bamboo is { Known: true } b && Far(Feet, b.At) < 5.6f) { way = Unit(Flat(Feet - b.At)); speed = 2.8f; }
                if (!Dark && Health <= 52 && Age - Noise.Age > 100) { Go(Hears.Douses); break; }
                if (--_wait <= 0 && far < 3.2f && h.Act != Act.Down) { _w.Cue("breath", Head, .6f); Go(Hears.Strikes); break; }
                Idle(); break;
            case Hears.Strikes:
                // It lifts one long hand, as if to bless you. The nails come down from above.
                speed = Ticks < 34 && far > 1.35f ? 3.2f : Ticks is > 38 and < 45 && far > .9f ? 4.5f : 0; if (Ticks == 40) _w.Cue("whoosh", Head, .9f); face = Ticks < 40; if (Ticks > 84) Rest(); break;
            case Hears.Aside: way = _way; speed = Ticks < 14 ? 7.4f : 0; if (Ticks > 24) { var left = _wait; Go(Hears.Listens); _wait = Math.Max(40, left); } break;
            case Hears.Slips: way = _way; speed = Ticks < 22 ? 7.0f : 0; if (Ticks > 40) Rest(); break;
            // One ear goes to the noise, and it stays there while it wonders.
            case Hears.Turned: face = false; Ahead = Turn(Ahead, Unit(Flat(Noise.At - Feet)), .09f); if (Ticks > 110) { Rest(); Says("“What was that?”"); } break;
            case Hears.Startled: face = false; if (Ticks > 70) Rest(); break;
            case Hears.Struck: face = false; way = _way; speed = Ticks < 16 ? 3.6f : 0; if (Ticks > 190) { Rest(); Says(Accidents % 3 == 1 ? "“Nobody thought that.”" : Accidents % 3 == 2 ? "“Who did that?”" : "“That was not you.”", 0); } break;
            case Hears.Bitten: face = false; if (Ticks > 130) { Slip(1); Says("“Even she did not know.”"); } break;
            case Hears.Douses:
                // It carries snow in both arms.
                var fire = Charcoal.Fire; float left_ = Far(Feet, fire); way = Unit(Flat(fire - Feet)); face = false; Ahead = Turn(Ahead, way, .15f); if (left_ > 1.0f && Ticks < 400) { speed = 4.2f; if (Ticks > 60 && left_ < 1.6f) speed = 2; } else if (_slip == 0) { _slip = Ticks; _w.Cue("brush", Feet, 1); }
                if (_slip > 0 && Ticks == _slip + 26) { Dark = true; Bamboo = null; Doused = _w.Tick; _w.Cue("blow", fire, 1.3f); _w.Cue("breath", fire, 1); _saidAt = -999; Says("“Now nothing cracks.”"); } if (_slip > 0 && Ticks > _slip + 60) { Rest(); _wait = 170; } break;
            case Hears.Kneels: if (Dark && Ticks == Kindles) { _w.Cue("kindle", Charcoal.Fire, 1.2f); _w.Cue("branch", Charcoal.Fire, .8f); } face = far < 6; Feet = Aftermath.Apart(Feet, Ahead, h, 2.5f, 1.2f, .26f, Ticks); break;
        }
        if (face && far > .2f) Ahead = Turn(Ahead, toward, .10f); 
        // A slip can end between stems that let nobody out again. After four seconds on one spot it climbs over them.
        if (Mood == Hears.Listens && far > 4) { if (Ticks % 240 == 0) { _over = Ticks > 0 && Far(_spot, Feet) < .6f; _spot = Feet; } } else _over = false;
        if (_over) { way = toward; speed = 3; }
        if (speed > 0) Feet = _over ? Ground.On(Feet + Scale(way, speed / 60)) : Ground.Walk(Feet, Scale(way, speed / 60 * (speed > 5 ? 1 : h.Snow.Slows(_w, Feet))), .26f);
        if (Hostile && far < .65f) Feet = Ground.Walk(Feet, Scale(far > .01f ? Scale(toward, -1) : Ahead, (.7f - far) * .5f), .26f);
        if (Mood == Hears.Listens && Far(old, Feet) < .002f && Ticks % 40 == 39) _side = -_side; Went = Far(old, Feet); Stand(); Shape();
    }
    private bool _over; private Vector3 _spot;
    public float Went { get; private set; } public long Doused { get; private set; } = -9999;

    private void Rest() { Go(Hears.Listens); _wait = (Dark ? 90 : 130) + _dice.Next(0, 110); }
    private void Slip(int how) { var h = _w.Hunter; var away = Unit(Flat(Feet - h.Feet)); _way = Unit(Scale(away, .9f) + Scale(Right(away), .7f * _side)); /* It does not let itself be driven out of its wood. */ var home = Flat(Charcoal.Fire - Feet); if (Length(home) > 13) _way = Unit(Unit(home) + Scale(Right(away), .5f * _side)); Go(Hears.Slips); }

    /// <summary>It knows how you strike. Twice the same, and the third time it stands beside the blow.</summary>
    private void Guess(Hunter h)
    {
        if (!h.JustSwung) { if (h.Act != Act.Draw) _swung = false; else if (h.Heavy && !_swung && !Repairs.Loud(_w) && Mood == Hears.Listens && Far(Feet, h.Feet) < 3.4f) { _swung = true; Evade(h, "“You take so long.”"); } return; }
        // Beside a kiln that roars it hears nothing of you, and guesses as you do.
        bool loud = Repairs.Loud(_w); Way? guess = null; int n = _ways.Count; if (loud) { } else if (n >= 2 && _ways[^1] == _ways[^2]) guess = _ways[^1]; else if (n >= 3) for (int i = n - 2; i >= 1 && guess == null; i--) if (_ways[i] == _ways[^1] && _ways[i - 1] == _ways[^2]) guess = _ways[i + 1];
        _ways.Add(h.Way); if (n > 12) _ways.RemoveAt(0); if (Mood != Hears.Listens || Far(Feet, h.Feet) > 3.2f) return;
        // Even what it has not guessed it hears two times out of three.
        if (guess == h.Way) Evade(h, h.Way switch { Way.Left => "“From the left.”", Way.Right => "“From the right.”", Way.Down => "“From above, you think.”", _ => "“Straight ahead. As always.”" }); else if (_dice.Chance(loud ? .40f : .62f)) Evade(h, "");
    }
    private void Evade(Hunter h, string says)
    {
        Evades++; var away = Unit(Flat(Feet - h.Feet)); float side = h.Way == Way.Left ? 1 : h.Way == Way.Right ? -1 : _side; _way = Unit(Scale(Right(h.Ahead), side * .9f) + Scale(away, .75f)); Go(Hears.Aside);
        // Whoever only cuts is told so, in its own way.
        if (Accidents == 0 && Evades is 5 or 11) { _saidAt = -999; Says(Dark ? "“You cut. I know already.”" : "“Only the fire surprised me.”"); } else if (says != "") Says(says, 110);
    }

    private static readonly string[] Quiet = ["“It is good that the kiln sleeps.”", "“You are cold.”", "“You think I am lonely.”", "“You count your breaths.”", "“You want to go home.”", "“Nobody taught you this.”", "“You wonder who I was.”"], Night = ["“It is quiet in here.”", "“Do not think so loud.”", "“You listen for the bell.”", "“You are afraid of nothing. Nearly.”"];
    private void Idle() { if (Age - _saidAt > 560) { var from = Dark ? Night : Quiet; Says(from[_idle++ % from.Length]); } }

    // ---------------------------------------------------------------- blows

    public override void Touch()
    {
        var h = _w.Hunter; if (Mood != Hears.Strikes || _hit || Ticks is < 41 or > 49 || h.Act is Act.Down or Act.Held) return; var to = Flat(h.Feet - Feet); if (Length(to) > 1.75f || Dot(Unit(to), Ahead) < .5f) return;
        var answer = h.Struck(Dark ? 31 : 26, Feet, true, "nails"); if (answer == Answer.Miss) return; _hit = true;
        // The last tenth of a second is no thought.
        if (answer == Answer.Parried) { _bled = Most - 3; Go(Hears.Startled); Noise = (h.Eyes, Age); } else if (answer == Answer.Hit) _w.Cue("flesh", h.Feet, .7f);
    }

    /// <summary>What one opening may cost it. Then it slips out of it.</summary>
    private const float Most = 9;
    private float Lose(float cost, bool slips) { cost = MathF.Min(cost, Most - _bled); if (!Dark) cost = MathF.Min(cost, Health - 48); if (cost <= 0) cost = .4f; _bled += cost; Health -= cost; if (Health <= 0) { Health = 0; _w.Hush(); Go(Hears.Kneels); _w.Cue("breath", Head, 1); _saidAt = -999; Says("“You do not want this.”"); } else if (slips && _bled >= Most - .1f) Slip(1); return cost; }
    public override Blade.Coat Wears(int part) => Blade.Coat.Hair; public override Blade.Drift? Drifts => Blade.Drift.Bamboo; public override float Recoils => .7f;
    public override void Topples(Vector3 at) { _bled = 0; _way = Unit(Flat(Feet - at)); Go(Hears.Struck); Ticks = 60; _w.Cue("breath", Head, 1.3f); }
    public override void Anew(int ticks) { if (Open) (_bled, Ticks) = (0, Math.Max(2, Ticks - ticks)); }
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        if (!Hostile) return 0; float cost = force * (part == Head_ ? 1.25f : part >= Legs ? .8f : 1); Hurt[part] += cost; _w.Cue("cut", at, .9f); _w.Cue("flesh", at, .6f);
        if (Open || Mood == Hears.Strikes && Ticks > 50) return Lose(cost, true);
        // What it does not hear coming goes deep.
        if (Repairs.Loud(_w)) { if (Mood == Hears.Listens) _bled = 0; float deep = Lose(cost * .22f, false); if (Hostile) Slip(1); return deep; }
        // A light cut in passing. It alone never brings it down.
        cost *= .32f; if (Health - cost < 60 || Dark && Health - cost < 14) cost = .1f; Health -= cost; Slip(1); return cost;
    }
    /// <summary>It has no name that anybody still knows. It hears that you have made one up.</summary>
    public override void Named(bool right) { _saidAt = -999; Says("“That is nobody's name.”"); }

    // ---------------------------------------------------------------- the body

    /// <summary>At the end it stands bent, with its hands on its knees. It does not sit down, or the ferns would hide it.</summary>
    private const float Bent = .34f;
    /// <summary>How far it sits down, from 0 to 1.</summary>
    public float Low { get; private set; }
    private void Stand()
    {
        Feet.Y = Ground.Floor(Feet); Low = Mix(Low, Mood is Hears.Struck ? 1 : Mood is Hears.Bitten ? .45f : Mood is Hears.Kneels ? Bent : 0, .16f);
        Vector3 P(float x, float y, float z) => Feet + Scale(Right(Ahead), x) + new Vector3(0, y, 0) + Scale(Ahead, z); float hip = Mix(.90f, .25f, Low), lean = Mix(.08f, .16f, Low);
        Body[Belly] = new(P(0, hip, -.05f), P(0, hip + .24f, lean - .04f), .15f); Body[Chest] = new(P(0, hip + .26f, lean), P(0, hip + .44f, lean + .06f), .17f); Body[Head_] = new(P(0, hip + .62f, lean + .10f), P(0, hip + .70f, lean + .10f), .11f);
        Body[Legs] = new(P(0, .08f, Mix(0, .06f, Low)), P(0, hip - .06f, Mix(0, .10f, Low)), Mix(.15f, .20f, Low)); Body[Arms] = new(P(-.24f, hip + .36f, lean), P(.24f, hip + .36f, lean), .08f);
    }

    /// <summary>What only the picture knows: how it holds itself.</summary>
    private readonly SatoriMotion _motion = new(); private readonly SkinPose?[] _poses = new SkinPose?[3]; private SatoriPose _pose = SatoriPose.Stand; private int _posed = -1;
    /// <summary>One tick of the picture. Nothing in the rules reads it.</summary>
    private void Shape()
    {
        if (_posed == Age) return; bool cut = _posed < 0; _posed = Age; var p = SatoriPose.Mix(SatoriPose.Stand, SatoriPose.Squat, Mood is Hears.Struck ? 1 : Mood == Hears.Bitten ? .4f : Mood == Hears.Kneels ? Bent : 0); float quick = .17f; var want = _motion.Want; Array.Clear(want); void Face(string shape, float much) => want[Array.IndexOf(SatoriFace.Shapes, shape)] = much;
        float rock = MathF.Sin(Age * .023f); _motion.Gaze = new(.2f, .1f); (_motion.EarL, _motion.EarR) = (.25f, .05f);
        float step = Math.Clamp(Went * 60 / 2.4f, 0, 1.5f); if (Mood is not (Hears.Struck or Hears.Kneels)) { p.Hips.Y -= .03f * step; p.WristL.Z += _soles.Arms * .10f * step; p.WristR.Z -= _soles.Arms * .10f * step; }
        switch (Mood)
        {
            case Hears.Listens: p.Tilt = .26f + .06f * rock; var h = _w.Hunter; if (h.Act != Act.Ready || h.Guarding) { Face("brow", .8f); Face("squint", .4f); } else if (h.SinceHurt < 90) { Face("worry", .9f); Face("sulk", .4f); } else { Face("smile", .5f); Face("lift", .2f); } break;
            case Hears.Aside or Hears.Slips: p.Spine += new Vector3(.25f * _side, 0, .1f); p.Tilt = .1f; Face("smile", .8f); quick = .30f; break;
            case Hears.Strikes:
                float up = Easing.Smooth(Ticks / 34f) * (Ticks < 41 ? 1 : 0), down = Ticks < 41 ? 0 : 1 - Easing.Smooth((Ticks - 56) / 26f); p.WristR = Vector3.Lerp(Vector3.Lerp(p.WristR, new(.20f, 1.72f, -.12f), up), new(-.02f, .92f, -.62f), down); p.AlongR = Vector3.Lerp(Vector3.Lerp(p.AlongR, new(0, 1, -.2f), up), new(-.1f, -.75f, -.8f), down); p.PalmR = Vector3.Lerp(p.PalmR, new(-.1f, -.3f, -1), MathF.Max(up, down)); p.CurlR = .25f + .2f * down; p.Spine += new Vector3(0, .1f, .25f * up - .35f * down); Face("brow", up); Face("bare", down); p.Mouth = .25f * down; quick = Ticks is > 40 and < 50 ? .5f : .18f; break;
            case Hears.Turned or Hears.Startled:
                var to = Noise.At - Feet; float x = Dot(to, Right(Ahead)), z = Dot(to, Ahead); float side = x < 0 ? 1 : -1, ear = Easing.Smooth((Ticks - 6) / 14f);
                // The ear goes there, so the face goes away from it.
                p.Front = Vector3.Lerp(p.Front, new(.80f * side, -.15f, -.6f), ear); p.Tilt = -.3f * side * ear; _motion.EarL = _motion.EarR = .9f * MathF.Min(1, Ticks / 4f); p.Lids = 1; Face("lift", 1); Face("worry", .5f); float jump = MathF.Max(0, 1 - Ticks / 40f); p.WristL = Vector3.Lerp(p.WristL, new(-.30f, 1.15f, -.28f), jump); p.WristR = Vector3.Lerp(p.WristR, new(.30f, 1.20f, -.26f), jump); p.AlongL = Vector3.Lerp(p.AlongL, new(-.2f, 1, -.1f), jump); p.AlongR = Vector3.Lerp(p.AlongR, new(.2f, 1, -.1f), jump); p.Mouth = .25f * jump; quick = .30f; break;
            case Hears.Struck:
                // Both hands over the moss in its ears.
                float shake = .012f * MathF.Sin(Age * .9f); p.WristL = new(-.155f + shake, .80f, -.20f); p.WristR = new(.155f + shake, .80f, -.20f); p.AlongL = new(.25f, 1, .15f); p.AlongR = new(-.25f, 1, .15f); p.PalmL = new(1, -.2f, 0); p.PalmR = new(-1, -.2f, 0); p.CurlL = p.CurlR = .25f; p.Front = new(0, -.45f, -.9f); p.Tilt = 0; p.Lids = .1f; Face("worry", 1); Face("bare", .7f); p.Mouth = .3f; quick = .26f; break;
            case Hears.Bitten: p.Front = new(.5f, -.7f, -.5f); p.Spine += new Vector3(.2f, 0, 0); Face("bare", .9f); Face("worry", .6f); p.Mouth = .35f; p.Lids = 1; break;
            case Hears.Douses: p.Spine += new Vector3(0, -.1f, -.35f); p.WristL = new(-.14f, .72f, -.42f); p.WristR = new(.14f, .72f, -.42f); p.AlongL = new(.6f, 0, -.8f); p.AlongR = new(-.6f, 0, -.8f); p.PalmL = p.PalmR = new(0, 1, -.1f); if (_slip > 0) { float t = Math.Clamp((Ticks - _slip) / 26f, 0, 1); p.WristL.Y += .3f * t - .5f * t * t; p.WristR.Y += .3f * t - .5f * t * t; } Face("squint", .7f); break;
            case Hears.Kneels: p.Front = new(.1f, -.10f, -1); p.Tilt = .35f; p.WristL = new(-.17f, .66f, -.27f); p.WristR = new(.17f, .66f, -.27f); p.Spine += new Vector3(0, 0, -.35f); Face("worry", .7f); Face("smile", .35f); quick = .08f; break;
        }
        // The burnt arm stays at its body, and later it drags a leg.
        if (_lost > 0 && Mood is Hears.Listens or Hears.Aside or Hears.Slips) { p.Spine.X -= .10f; if (_lost > 1) { float drags = MathF.Max(0, _soles.Arms) * MathF.Min(1, step); p.WristL = new(-.10f, 1.02f, -.17f); p.AlongL = new(.9f, .25f, -.2f); p.PalmL = new(0, 0, 1); p.Hips.Y -= .05f + .09f * drags; p.Hips.X += .05f; p.Spine += new Vector3(.16f + .12f * drags, 0, -.18f); p.Tilt += .10f; } }
        _pose = cut ? p : SatoriPose.Mix(_pose, p, quick); var q = _pose; _soles.Step(ref q, Feet, Ahead, cut); _motion.Lost = _lost = Toll.Of(_lost, Health); _motion.Tick(q, cut);
    }
    private readonly Soles _soles = new(1); private int _lost;
    /// <summary>The snow that it carries to the fire.</summary>
    public bool Carries => Mood == Hears.Douses && (_slip == 0 || Ticks < _slip + 20);

    public override void Draw(Canvas canvas)
    {
        if (Mood == Hears.Gone || !canvas.Sees(Feet, 2, 160)) return; var ahead = Unit(Ahead); SatoriLook.Draw(canvas, _motion, _poses, canvas.Between(FeetBefore, Feet), MathF.Atan2(-ahead.X, -ahead.Z));
        // When it has sat down, one must find it, also between ferns and by night.
        if (Mood == Hears.Kneels) Abbot.Moon(canvas, canvas.Between(FeetBefore, Feet) - new Vector3(0, .5f, 0), 2.2f * MathF.Min(1, Ticks / 40f) * MantisProject.Skies.Air.Night(_w));
    }
    private Vector3 FeetBefore => Feet - (Body[Legs].A - Before[Legs].A);
}
