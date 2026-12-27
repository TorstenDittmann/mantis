using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Somebody who has never seen the game. It fights like <see cref="Pilot"/>, but it reads, looks round at each new place, runs only when the way is long,
/// and plays the whole first hour in one go: the litter, the den, the town, the pond and the road by night. briefs/first-hour.md comes from it.
/// </summary>
internal sealed class Newcomer(ProjectGame game, int seed, float skill, Verdict wish)
{
    private readonly Pilot _hands = new(game, seed, skill, wish) { Further = true };
    private readonly SeededRandom _random = new(seed, 91);
    private string _line = "", _voice = "", _place = "", _sign = "";
    private readonly HashSet<string> _known = [];
    private int _idle, _stuck, _aside, _read, _look, _kitchen; private bool _ran; private Vector3 _was, _crow;
    public bool Done { get; private set; }
    /// <summary>The island is open. This one goes to the pond first, sleeps in the town and gets into the litter only on the second day. For checks: POND=1.</summary>
    internal static readonly bool Pond = Environment.GetEnvironmentVariable("POND") == "1";
    /// <summary>What it wants now, in a word. Empty while it only follows the road.</summary>
    public string Wish { get; private set; } = "";

    public static Replay<PlayerCommand> Record(int most, int seed = 3, float skill = .55f, Verdict wish = Verdict.Settled, Action<ProjectGame, Newcomer>? watch = null)
    {
        var game = new ProjectGame(); game.Reset(); var who = new Newcomer(game, seed, skill, wish); var inputs = new List<ScheduledInput<PlayerCommand>>();
        while (game.Tick < most && !who.Done) { var c = who.Think(); inputs.Add(new(game.Tick + 1, c)); game.StepCommand(c); watch?.Invoke(game, who); }
        return new([.. inputs]);
    }

    /// <summary>Somebody who plays until a tick and then does not know what to do: up and down within a few metres, looking round, with no hand on anything. If it follows, it goes where the dog goes, and nowhere else.</summary>
    public static void Lost(int from, int ticks, int seed, float skill, Verdict wish, Action<ProjectGame, int> watch, bool follow = false)
    {
        var game = new ProjectGame(); game.Reset(); var who = new Newcomer(game, seed, skill, wish); while (game.Tick < from) game.StepCommand(who.Think());
        var home = game.Hunter.Feet; for (int t = 0; t < ticks; t++)
        {
            var h = game.Hunter; var back = home - h.Feet; double yaw = Math.IEEERemainder(Math.Atan2(-back.X, -back.Z) - h.Yaw, Math.Tau); bool far = Far(home, h.Feet) > 5; int turn = t % 420;
            if (follow && game.Reading) { game.StepCommand(new(Pressed: t % 60 == 59 ? Reload : default)); watch(game, t); continue; }
            if (follow && game.Dog.Goes is { } dog) { home = h.Feet; game.StepCommand(Far(dog, h.Feet) > 2 ? who.Walk(dog) : default); watch(game, t); continue; }
            game.StepCommand(far ? new(MoveY: Math.Abs(yaw) < .6 ? 1 : 0, LookX: -Math.Clamp(yaw * .1, -.06, .06)) : new(MoveY: turn is > 60 and < 200 ? 1 : 0, LookX: Math.Round(.014 * Math.Sin(t / 47.0) + (turn < 60 ? .012 : 0), 5), LookY: -h.Pitch * .02)); watch(game, t);
        }
    }

    /// <summary>Somebody who sits down again at a game that was saved and goes on with it.</summary>
    public static void Go(ProjectGame game, int most, int seed, float skill, Verdict wish, Func<ProjectGame, bool> until)
    {
        var who = new Newcomer(game, seed, skill, wish); for (int i = 0; i < most && !who.Done && !until(game); i++) game.StepCommand(who.Think());
    }

    internal PlayerCommand Think()
    {
        if (game.Stage == Stage.Title) return game.Tick == 480 ? new(Held: Jump, Pressed: Jump) : default;
        bool quiet = game.Rival == null && game.Hunter.Act != Act.Down && game.Chapter is not (Chapter.Litter or Chapter.Judge or Chapter.Clearing or Chapter.Ambush) && game.Running?.Asks(game) != true;
        if (game.Chapter == Chapter.Page && game.Since < 660) return default;
        if (game.Fresh != "" && game.Chapter == Chapter.Free && game.FreshTicks < Tale.Pages.Stamps + 150) return default;
        if (quiet)
        {
            // A new sentence is read, standing still for half of it. A new place gets a look round.
            if (game.LineTicks > 0 && game.Line != _line) { _line = game.Line; Pause(_line); }
            if (game.VoiceTicks > 0 && game.Voice != _voice) { _voice = game.Voice; Pause(_voice); }
            if (game.Arrived is { } p && p.Id != _place) { _place = p.Id; _idle = Math.Max(_idle, 210); }
            string sign = game.Near?.Text ?? ""; if (sign != _sign) { _sign = sign; if (sign != "") _idle = Math.Max(_idle, 70); }
            if (Tale.WayBack.Crow(game) is { } crow && Far(crow.At, game.Hunter.Feet) < 16 && Far(crow.At, _crow) > 3) { _crow = crow.At; _idle = Math.Max(_idle, 120); }
            string offer = game.Offer?.Id ?? ""; if (offer != "" && _known.Add(offer)) { _idle = Math.Max(_idle, 40); }
            if (_idle > 0) { _idle--; return new(LookX: game.Offer != null ? 0 : Math.Round(.012 * Math.Sin(game.Tick / 32.0), 5)); }
        }
        var c = Errand() ?? Round() ?? _hands.Think();
        if (!quiet) return c;
        // It runs for a while, stops running to look, and runs again.
        if (_random.Chance(.004f)) _ran = !_ran;
        return _ran && Tale.WayBack.LightAt(game) == null ? c : c with { Held = c.Held & ~Sprint };
    }
    // The guide of the first evening walks straight to the stair. Whoever stands before a wall for some seconds looks for the way round it, or out of the kitchen again.
    private List<Vector3> _out = []; private Vector3 _rest; private long _restAt;
    private PlayerCommand? Round()
    {
        var h = game.Hunter; var foot = Homes.Loft.Foot; if (game.Running is not Tale.Upstairs || game.Fact("hunt.night") != "stair" || game.Rival != null || h.Feet.Y > foot.Y + .3f || Far(h.Feet, foot) < 1) { _out = []; (_rest, _restAt) = (h.Feet, game.Tick); return null; }
        if (Far(_rest, h.Feet) > 3 && _out.Count == 0) (_rest, _restAt) = (h.Feet, game.Tick);
        if (_out.Count == 0 && game.Tick - _restAt > 60 * 10 && game.Tick % 60 == 0) { _out = Wanderer.Out(game, foot); _restAt = game.Tick; }
        if (_out.Count > 0 && Far(_out[0], h.Feet) < .35f) _out.RemoveAt(0); if (_out.Count > 0 && game.Tick - _restAt > 60 * 40) _out = [];
        return _out.Count > 0 ? Walk(_out[0]) : null;
    }
    private void Pause(string text) => _idle = Math.Max(_idle, 20 + text.Split(' ').Length * 8);

    // What nobody has told it, but what the town offers: the board, the paper, the way to the pond and back by night.
    private PlayerCommand? Errand()
    {
        Wish = ""; if (game.Chapter != Chapter.Free || game.Reading || game.Rival != null) return null;
        // A door stands open on the way home, and there is light in it.
        if (Homes.Kitchen.Next(game, seed % 2 == 1) is { } door && ++_kitchen < 3000) return Far(Flat(game.Hunter.Feet), Flat(door.Stand)) > .3f ? Walk(door.Stand) : Look(door.Look, door.Id != "" && game.Offer?.Id == door.Id && game.Tick % 24 == 0 ? new(Held: Interact, Pressed: Interact) : default);
        // Down the stair again, when something in the street has woken it.
        if (game.Running is not Tale.Upstairs && game.Hunter.Feet.Y > Homes.Loft.Foot.Y + .4f && Far(game.Hunter.Feet, Homes.Loft.Foot) < 6.5f)
        {
            // Through the door first, and down only when the wall of the room is behind it.
            var h = game.Hunter.Feet; bool high = h.Y > Homes.Loft.Middle.Y - .5f; float past = Dot(Flat(h - Homes.Loft.Doorway), Unit(Flat(Homes.Loft.Landing - Homes.Loft.Doorway)));
            return Walk(!high || past > .30f ? Homes.Loft.Foot : past > -.2f && Far(h, Homes.Loft.Doorway) < .4f ? Homes.Loft.Landing : Homes.Loft.Doorway);
        }
        if (game.Running != null) { Wish = game.Running.Id; return null; }
        bool pond = Pond && game.Fact("hunt.night") != "none";
        if (!pond && Tale.Bride.Next(game) is { } bride) { Wish = "bride"; return Far(bride.At, game.Hunter.Feet) > (bride.Id == "" ? 0 : 1.7f) ? Walk(bride.At) : Look(bride.At, game.Offer?.Id == bride.Id && game.Tick % 40 == 0 ? new(Held: Interact, Pressed: Interact) : default); }
        // “Say it in the bath,” somebody has said, and there is steam behind the fence.
        if (Tale.Evening.Next(game) is { } bath) { Wish = "bath"; return Walk(bath); }
        if (Tale.Seat.Next(game) is { } seat) { Wish = "seat"; return Walk(seat); }
        string mill = game.Fact("hunt.mill");
        if (!pond && game.Fact("hunt.wake") != "none") return null;
        if (!pond && game.Fact("hunt.home") != "none") { Wish = "town"; return Walk(Tale.Wake.On(14, 0)); }
        if (mill == "")
        {
            if (game.Fact("mill.terms") == "")
            {
                Wish = "board"; var at = Tale.Town.Board(0, 1.5f); if (Far(at, game.Hunter.Feet) > 1.7f) return Walk(at);
                return Look(at, game.Offer?.Id == "board.mill" && game.Tick % 40 == 0 ? new(Held: Interact, Pressed: Interact) : default);
            }
            if (game.Fact("otama") == "") { Wish = "board"; var at = Tale.Town.Board(-.10f, 1.8f); if (Far(at, game.Hunter.Feet) > 1.7f) return Walk(at); if (game.Offer?.Id == "board.face" || ++_read < 200) return Look(at, game.Offer?.Id == "board.face" && game.Tick % 40 == 0 ? new(Held: Interact, Pressed: Interact) : default); }
            _read = 0; Wish = "mill"; return Road(Isle.Of("mill").At);
        }
        if (game.Fact("hunt.lantern") is "killed" or "bound" or "settled") { if (++_read > 900) Done = true; return default(PlayerCommand); }
        Wish = "back"; bool over = game.Fact("hunt.night") == "none" && game.Fact("rest.otama") == ""; if (over && ++_read > 600) { Done = true; return default(PlayerCommand); }
        if (!over && Tale.Trap.Next(game, seed % 3 != 0, seed % 2 == 1) is { } eel) return Far(Flat(game.Hunter.Feet), Flat(eel.Stand)) > .7f ? Walk(eel.Stand) : Look(eel.Look, eel.Now && game.Offer?.Id == eel.Id && game.Tick % 12 == 0 ? new(Held: Interact, Pressed: Interact) : default);
        if (!over && seed % 4 != 0 && (Tale.WayBack.Shown(game) || Tale.WayBack.Follow(game) != null)) return Tale.WayBack.Follow(game) is { } light ? Walk(light) : Look(Tale.Bed.At.Value + new Vector3(0, .3f, 0), default);
        if (!over && Tale.WayBack.Next(game, seed % 2 == 1) is { } next && ++_look < 900) return Far(Flat(game.Hunter.Feet), Flat(next.Stand)) > .7f ? Walk(next.Stand) : Look(next.Look, game.Offer?.Id == next.Id && game.Tick % 24 == 0 ? new(Held: Interact, Pressed: Interact) : default);
        return over ? default(PlayerCommand) : Road(Tale.Wake.On(14, 0));
    }

    private PlayerCommand Road(Vector3 to)
    {
        // Out from under the eaves first.
        var street = game.Hunter.Feet - Tale.Wake.On(0, 0); float u = Dot(street, Tale.Wake.Along), v = Dot(street, Right(Tale.Wake.Along)); if (u is > 0 and < 24 && Math.Abs(v) is > 2 and < 8 && _aside == 0) return Walk(Tale.Wake.On(u, 0));
        var on = Yokai.Walker.On(game.Hunter.Feet); if (on.Off > 3 && Far(to, game.Hunter.Feet) > 20) return Walk(Yokai.Walker.At(on.S));
        float s = on.S, end = Yokai.Walker.On(to).S;
        return Walk(Math.Abs(end - s) < 6 ? to : Yokai.Walker.At(s + 4 * Math.Sign(end - s)));
    }
    private PlayerCommand Look(Vector3 at, PlayerCommand c)
    {
        var to = at - game.Hunter.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z));
        return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - game.Hunter.Yaw, Math.Tau) * .1, -.08, .08), LookY = Math.Clamp((pitch - game.Hunter.Pitch) * .1, -.08, .08) };
    }
    private PlayerCommand Walk(Vector3 to)
    {
        var h = game.Hunter; _stuck = Far(_was, h.Feet) < .012f ? _stuck + 1 : Math.Max(0, _stuck - 1); _was = h.Feet;
        if (_stuck > 25) { _stuck = 0; _aside = (int)((_random.Value() - .5f) * 300); }
        double side = Math.Sign(_aside); _aside -= Math.Sign(_aside);
        return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0, Held: Sprint));
    }
}
