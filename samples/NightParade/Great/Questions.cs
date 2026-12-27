using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The ape teaches. It knows three tricks, and each has one answer: one arm is turned away, from both arms one steps aside, into open arms one thrusts.
/// In the clearing it has only the first, and from the middle on the second. The third comes in its den, by the fire. When it is cornered it does not
/// become wilder but calm, and asks for all three, one after the other. What was answered stays answered, what was missed comes again. Cuts between
/// them hurt it and do not end it. Then the first comes once more with everything it has, and whoever turns that away and strikes at once
/// has learnt the round cut (Blade/Round.cs) from it.
/// </summary>
internal sealed partial class Ape
{
    /// <summary>What it asks now: 0 one arm, 1 both arms, 2 open arms, 3 the last blow. -1 as long as it only fights.</summary>
    public int Asked { get; private set; } = -1;
    /// <summary>It is calm. It stands up straight, breathes out, and asks.</summary>
    public bool Calmed => Asked >= 0;
    /// <summary>All three are answered. What comes now is the last blow.</summary>
    public bool Ends => Asked == 3;
    /// <summary>The round cut has gone through it.</summary>
    public bool Finished { get; private set; }
    /// <summary>When it last breathed out before a question, and which one was answered last and when. For the body and the ear.</summary>
    public long Breathed { get; private set; } = -9999;
    public long AnsweredAt { get; private set; } = -9999;
    /// <summary>Ticks in which it falls after the last cut, before it kneels.</summary>
    public const int Sways = 80;

    /// <summary>One arm with everything it has.</summary>
    public static readonly Blow WholeRight = Blow.HookRight with { Windup = 50, Damage = 34, Recover = 40, Lunge = 1.2f, Lean = .7f };
    public static readonly Blow WholeLeft = WholeRight with { Right = false, Left = true };

    /// <summary>For pictures and tests: "ape:clearing", "ape:den", "ape:rope" and "ape:asks:2", where the last number says which question comes.</summary>
    internal static System.Text.Json.Nodes.JsonObject Stage(string what, int asked)
    {
        var at = what == "clearing" ? Valley.Litter + new Vector3(0, 0, -4) : Valley.Den + new Vector3(0, 0, what == "rope" ? 11.5f : 4.5f); var read = new System.Text.Json.Nodes.JsonArray(); for (int i = 0; i < 40; i++) read.Add((System.Text.Json.Nodes.JsonNode)true);
        var hurt = new System.Text.Json.Nodes.JsonArray(); for (int i = 0; i < Bones; i++) hurt.Add((System.Text.Json.Nodes.JsonNode)0.0);
        return new()
        {
            ["chapter"] = (int)(what == "clearing" ? Chapter.Clearing : Chapter.Den), ["x"] = (double)at.X, ["z"] = (double)at.Z, ["yaw"] = 0.0, ["health"] = what == "asks" ? Last : what is "den" or "rope" ? 302.0 : Full, ["hurt"] = hurt, ["read"] = read,
            ["named"] = 0, ["charms"] = 0, ["ropes"] = what == "rope" ? 2 : 0, ["camped"] = true, ["spoken"] = true, ["called"] = 0, ["helped"] = 0, ["stabbed"] = false, ["asked"] = asked
        };
    }

    private int _slams, _grabs, _misses;
    /// <summary>The trick that has thrown the hunter three times. It comes first when he stands again.</summary>
    internal string Threw = "";
    private bool Chapter1 => _game.Hunt == 0 && _game.Chapter == Chapter.Clearing;

    /// <summary>What the first hunt teaches at this moment, or nothing if it may choose.</summary>
    private Blow? Lesson1(float far)
    {
        if (Threw != "" && _game.Chapter == Chapter.Den)
        {
            string trick = Threw; Threw = ""; if (trick is "hook" or "slam" or "grab") return trick switch { "hook" => Blow.HookRight, "slam" => Blow.Slam, _ => Blow.Grab };
        }
        if (Chapter1)
        {
            bool second = Health < (Full + Runs) / 2;
            if (second && _slams == 0 || second && _last != Blow.Slam && _random.Chance(.34f)) { _slams++; return Blow.Slam; }
            return _last == Blow.HookRight ? Blow.HookLeft : Blow.HookRight;
        }
        if (_game.Chapter == Chapter.Den && !Turned && _grabs < 2 && (_grabs == 0 || _last != Blow.Grab) && !Maimed(true) && !Maimed(false)) { _grabs++; return Blow.Grab; }
        return null;
    }

    /// <summary>For the turntable: calm, with a breath that comes after forty ticks, or cut.</summary>
    internal void Pretend(int asked, bool finished) => (Asked, Finished, _pretends) = (asked, finished, finished ? -1 : 0);
    private int _pretends = -1;
    /// <summary>Ticks since the last breath before a question.</summary>
    internal float Breathes => _pretends >= 0 ? Ticks - 44 : _game.Tick - Breathed;

    /// <summary>It has nothing left but itself. It comes down, and does not go away any more.</summary>
    public void Cornered(int answered = 0)
    {
        (Dark, Rage, Turned, Fury, Floor, Finished) = (false, false, true, 0, 1, false); (Asked, _misses, _combo) = (Math.Clamp(answered, 0, 3), 0, 0); Drops(); Stones.Clear();
        _game.Hush(); _game.Cue("breath", Head, 1.3f); Breathed = _game.Tick;
        if (Lift > .5f) Tumble(100); else Go(Mood.Reel, 50);
    }

    /// <summary>It waits until you stand and have your breath, and then asks.</summary>
    private void Ask(float far)
    {
        if (Ticks == 1) _wait = 84;
        if (Ticks == _wait - 44) { Breathed = _game.Tick; _game.Cue("breath", Head, 1.2f); }
        // Too near to ask. It takes the room that it needs.
        if (far < 1.7f && Ticks > 14 && Ticks < _wait) { Go(Mood.Evade); _back = true; return; }
        if (Ticks < _wait || Hunter.Act is Blade.Act.Thrown or Blade.Act.Down) return;
        _misses++;
        bool left = _misses % 2 == 0;
        Reaches(Asked switch { 0 => left ? Blow.HookLeft : Blow.HookRight, 1 => Blow.Slam, 2 => Blow.Grab, _ => left ? WholeLeft : WholeRight }, far);
    }

    /// <summary>How much longer it draws up a question. Open arms are readable only late, so they begin half a second earlier. Whoever missed one three times gets more time for it, and nobody says so.</summary>
    private int Patient(Blow b) => (b == Blow.Grab ? 28 : 6) + Math.Clamp(_misses - 3, 0, 4) * 8;

    private void Answered()
    {
        Asked++; _misses = 0; AnsweredAt = _game.Tick; _game.Cue("grunt", Head, 1.2f);
    }

    /// <summary>Both arms have come down, and nobody was under them.</summary>
    private void Stepped(Blow b, float far) { if (Asked == 1 && b == Blow.Slam && !_landed && (far < 4.2f || Hunter.Dodging)) Answered(); }

    private void Finish(Part part, Vector3 at)
    {
        Finished = true; (Floor, Health) = (0, 0); Hurt[(int)part] += 20; _game.Facts["art.turn"] = "1";
        Motion.Open(part, at, 26, _game.Hunter.Blows.Count > 0 ? _game.Hunter.Blows[^1].Way : default); Flinch(part, at, 24);
        _game.Cue("flesh", at, 1.3f); _game.Cue("pain", Head, 1.3f); Balance = 0; Go(Mood.Fall, 9999);
    }
}
