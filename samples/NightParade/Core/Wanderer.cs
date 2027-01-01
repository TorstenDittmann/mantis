using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Somebody who plays the whole game, from the title to the last night. The first hour is that of <see cref="Newcomer"/>. After it nobody leads any more: this one knows only the places that somebody has named,
/// that stand on a board or a post, or that it has seen from the road, and goes to one of them because it wants to. What it wants and how it learned of it is the whole result. briefs/whole-game.md comes from it.
/// </summary>
internal sealed class Wanderer(ProjectGame game, int seed, Wanderer.Kind kind, bool fool = false)
{
    /// <summary>One who hurries to the next hunt, one who looks at everything, and one who goes round every fight.</summary>
    internal enum Kind { Hurried, Curious, Shy }
    private readonly float _skill = kind == Kind.Hurried ? .75f : .6f;
    private readonly Newcomer _first = new(game, seed, kind switch { Kind.Hurried => .7f, Kind.Curious => .8f, _ => .3f }, Mild(kind));
    private readonly float _able = kind switch { Kind.Hurried => .7f, Kind.Curious => .8f, _ => .3f };
    private readonly Pilot _hands = new(game, seed, kind switch { Kind.Hurried => .7f, Kind.Curious => .8f, _ => .3f }, Mild(kind));
    private readonly SeededRandom _random = new(seed, 77);
    /// <summary>The hurried one kills, the curious one talks, and the shy one paints from as far away as it can.</summary>
    internal static Verdict Mild(Kind kind) => kind switch { Kind.Hurried => Verdict.Killed, Kind.Curious => Verdict.Settled, _ => Verdict.Bound };

    public bool Free { get; private set; }
    /// <summary>Where it goes now, and why. Empty while it knows of nothing that it would want.</summary>
    public string Wish { get; private set; } = "";
    /// <summary>All places that it knows, and how it has learned of them.</summary>
    public readonly SortedDictionary<string, string> Knows = [];
    /// <summary>Those where it has already been long enough.</summary>
    public readonly HashSet<string> Done = [];
    /// <summary>What went wrong: a wall that it could not pass, a thing that it could not reach, a contract that did not go on.</summary>
    public readonly List<string> Trouble = [];
    public string Hands => _hand?.Id ?? "";
    public IEnumerable<string> Wants => Knows.Keys.Where(k => !Done.Contains(k));

    private readonly Dictionary<string, int> _used = []; private readonly HashSet<string> _given = [];
    private string _line = "", _voice = "", _step = "", _place = "", _asks = ""; private int _idle, _stuck, _aside, _stays, _seated, _asked, _tries, _lost, _falls; private long _stepAt; private Vector3 _was, _anchor, _goal; private long _anchorAt; private readonly Dictionary<string, (int Times, long At)> _again = []; private bool Unsolved() => game.Here is { } here && Hunt.All.Any(x => x.Where.Id == here.Id && game.Fact("hunt." + x.Id) == "");
    private string _board = ""; private int _asks_; private long _eve = -999999, _home, _door = -999999, _night = -999999, _mat = -999999, _bowl = -999999, _fan = -999999, _stone = -999999; private readonly Dictionary<string, int> _stayed = []; private List<Vector3> _out = []; private bool _ran_; private Vector3 _flees; private long _fleesAt; private Vector3 _jam; private int _jams; private int _outs, _hearts, _kneels; private List<Vector3> _shrine = []; private bool Foes_() => game.Foes.Any(f => f.Here); private Vector3 _rest; private long _restAt; private int _roam; private float _to; private int _looked; private readonly HashSet<string> _sat = []; private (string Hunt, int Lost, int At, long When) _heavy; private Handle? _hand; private Vector3 _held; private long _heldAt; private bool _ran = true;
    private List<Vector3> _path = []; private int _at; private int _road = -1; private readonly HashSet<int> _roads = [];

    /// <summary>What the foolish one does at the moment, and how often it has done each of these things.</summary>
    public string Folly { get; private set; } = ""; public readonly SortedDictionary<string, int> Follies = [];
    private readonly SeededRandom _whims = new(seed, 911); private long _whim = 60 * 60 * 3; private int _long; private float _whither;
    private static readonly PlayerButtons[] All_ = [Jump, Sprint, Crouch, Prone, Aim, Fire, Interact, Reload, Vault, Use, Inventory];

    /// <summary>A game was opened again: the hunter stands where the save says, and what it was about to do is forgotten.</summary>
    public void Woke()
    {
        _path = []; _out = []; _shrine = []; _down = []; (_at, _road, _goal) = (0, -1, default); _hand = null; _roam = _seated = _asked = 0; _stepAt = game.Tick;
        (_rest, _restAt, _anchor, _anchorAt, _held, _heldAt) = (game.Hunter.Feet, game.Tick, game.Hunter.Feet, game.Tick, game.Hunter.Feet, game.Tick); _falls = game.Falls; _heavy = _heavy with { At = game.Falls };
    }

    public PlayerCommand Think()
    {
        var wise = Sober(); if (!fool || game.Stage != Stage.Play) return wise;
        if (_long == 0)
        {
            // It walks off best while somebody is still talking, and asks for everything twice.
            bool talks = game.Choosing || game.Voice != "" && game.VoiceTicks > 60; if (game.Tick < _whim && !(talks && _whims.Chance(.0008f))) return wise;
            Folly = talks && _whims.Chance(.6f) ? "walks off" : (_whims.Value() * 5) switch { < 1 => "walks off", < 2 => "presses everything", < 3 => "strikes about", < 4 => "takes everything", _ => "stands still" };
            Follies[Folly] = Follies.GetValueOrDefault(Folly) + 1; _long = 60 * (Folly == "walks off" ? 25 : Folly == "stands still" ? 45 : 8); _whither = (float)(_whims.Value() * MathF.Tau);
        }
        if (--_long == 0) { _whim = game.Tick + 60 * (30 + (int)(_whims.Value() * 120)); Folly = ""; if (Free) Woke(); return wise; }
        double turn = Math.Clamp(Math.IEEERemainder(_whither - game.Hunter.Yaw, Math.Tau) * .1, -.1, .1); bool taps = game.Tick % 12 == 0;
        switch (Folly)
        {
            case "walks off": return new(MoveY: 1, LookX: -turn, Held: Sprint | (game.Tick % 90 == 0 ? Jump : None), Pressed: game.Tick % 90 == 0 ? Jump : None);
            case "stands still": return default;
            case "strikes about":
                var one = game.Noticed?.Where(x => x.Id.StartsWith("talk.") || x.Id.StartsWith("soul.")).OrderBy(x => Far(x.At, game.Hunter.Eyes)).FirstOrDefault();
                var blow = new PlayerCommand(MoveY: .6, Held: Fire, Pressed: taps ? Fire : None); return one == null ? blow with { LookX = -turn } : Look(one.At, blow);
            case "takes everything":
                if (game.Noticed is not { Count: > 0 } all) return wise; var next = all.OrderBy(x => x.Id, StringComparer.Ordinal).ElementAt(_long / 90 % all.Count); return Look(next.At, taps ? new(Held: Interact, Pressed: Interact) : default);
            default:
                var b = taps ? All_[(int)(_whims.Value() * All_.Length * .9999f)] : None; return new(MoveX: _whims.Value() * 2 - 1, MoveY: _whims.Value() * 2 - 1, LookX: (_whims.Value() - .5f) * .2f, LookY: (_whims.Value() - .5f) * .1f, Held: b, Pressed: b);
        }
    }

    private int _ties;
    private PlayerCommand Sober()
    {
        game.Noticed ??= []; Learn();
        // A dog that sits down before one with a paper on its collar comes before everything else.
        if (game.Running == null && game.Rival == null && game.Noticed.FirstOrDefault(x => x.Id == "sixty.paper") is { } tied && ++_ties < 900) return game.Offer?.Id == tied.Id && game.Tick % 24 == 0 ? Look(tied.At, new(Held: Interact, Pressed: Interact)) : Far(tied.At, game.Hunter.Feet) > 1.6f ? Walk(tied.At, false) with { LookY = Pitch(tied.At) } : Look(tied.At, default);
        if (!Free) { bool over = game.Fact("hunt.mill") is "killed" or "bound" or "settled" && game.Fact("hunt.night") == "none" && game.Running is null or Tale.Parting; if (!over) { var c = _first.Think();
            if (!_first.Done) return c; } Free = true; _anchor = game.Hunter.Feet; _anchorAt = game.Tick; }
        if (game.Reading || game.Chapter != Chapter.Free) return _hands.Think();
        if (game.Hunter.Act == Act.Down) return default;
        // With the rope in the hands one gets no further than it is long. After a few seconds it lets go, on the ground and in the air.
        if (game.Hunter.Roped) { (_anchor, _anchorAt) = (game.Hunter.Feet, game.Tick); return game.Hunter.Ties > 60 * 6 && game.Tick % 30 == 0 ? game.Hunter.Hanging ? new(Held: Jump, Pressed: Jump) : new(Held: Crouch, Pressed: Crouch) : default; }
        if (game.Falls > _falls) { _lost += game.Falls - _falls; _falls = game.Falls; _path = []; }
        if (game.Fresh != "" && game.FreshTicks < Tale.Pages.Stamps + 150) return default;
        // What one has done is news for everybody whom one has talked to before.
        if (_ran_ && game.Running == null) foreach (var id in _used.Keys.ToArray()) if (id.StartsWith("talk.") || id.StartsWith("soul.")) { _used.Remove(id); _given.Remove(id); } _ran_ = game.Running != null;
        // On the light tower it climbs on to where it began to go, has enough of the view after a while, and comes down again by the ladder.
        if (Homes.LightTower.Climbs(game) is { } climbs and not 0) { _anchor = game.Hunter.Feet; _anchorAt = game.Tick; return new(MoveY: climbs); }
        if (!Homes.LightTower.Above(game)) _high = 0;
        else if (++_high > 60 * 50)
        {
            _anchor = game.Hunter.Feet; _anchorAt = game.Tick; if (game.Hunter.Seated) return new(MoveY: -1); var to = Homes.LightTower.Leaves(game, out bool there); return game.Offer?.Id == "tower.down" ? game.Tick % 24 == 0 ? Look(to, new(Held: Interact, Pressed: Interact)) : Look(to, default) : there ? Look(to, new(MoveY: Far(to, game.Hunter.Feet) > 1 ? 1 : 0)) : Look(to with { Y = game.Hunter.Eyes.Y }, new(MoveY: 1));
        }
        if (game.Running is { } hunt)
        {
            // Whoever has lost four times in the same contract has had enough of it for today and walks away, as people do.
            if (game.Falls > _heavy.At) _heavy = (hunt.Id, _heavy.Hunt == hunt.Id ? _heavy.Lost + 1 : 1, game.Falls, game.Tick);
            if (_heavy.Hunt == hunt.Id && _heavy.Lost >= 4)
            {
                if (game.Tick - _heavy.When == 60 * 60 * 5) Trouble.Add($"cannot get away from the contract '{hunt.Id}', at {game.Hunter.Feet:0}"); if (game.Tick - _heavy.When == 1) { _path = []; _given.Add(hunt.Where.Id); Done.Add(hunt.Where.Id); }
                if (game.Hunter.Seated || game.Hunter.Act == Act.Held) return _hands.Think(); return Go();
            }
            // The signs of a contract that leads along a whole coast lie at three places, and one walks there by the road.
            if (hunt is Coast.Lend && Coast.Lend.Goal(game) is { } goal && Far(goal, game.Hunter.Feet) > 5 && !game.Foes.Any(f => f.Here && Far(f.Feet, game.Hunter.Feet) < 40))
            {
                if (goal != _goal || _at >= _path.Count) { var foot = Coast.Lend.Shore; bool here = Coast.Lend.Out(game.Hunter.Feet), there = Coast.Lend.Out(goal); (_path, _at, _goal) = (here == there ? Way(game.Hunter.Feet, goal) : there ? [.. Way(game.Hunter.Feet, foot), Coast.Lend.Boards, goal] : [Coast.Lend.Boards, foot, .. Way(foot, goal)], 0, goal); } while (_at < _path.Count - 1 && Far(_path[_at], game.Hunter.Feet) < .8f) _at++; Wish = hunt.Id; (_anchor, _anchorAt) = (game.Hunter.Feet, game.Tick);
                // Out of a house, or round what stands on the pier, it looks for the way on foot.
                if (Far(_rest, game.Hunter.Feet) > 3) (_rest, _restAt) = (game.Hunter.Feet, game.Tick); else if (game.Tick - _restAt > 60 * 8 && _out.Count == 0 && game.Tick % 60 == 0) { _out = Out(_path[_at]); _outs = 0; }
                if (_out.Count > 0) { if (Far(_out[0], game.Hunter.Feet) < .4f) _out.RemoveAt(0); if (++_outs > 60 * 25) _out = []; if (_out.Count > 0) return Walk(_out[0], false); (_rest, _restAt) = (game.Hunter.Feet, game.Tick); }
                return Walk(_path[_at], true);
            }
            string step = hunt.Id + " " + game.Fact("hunt." + hunt.Id); if (step != _step) (_step, _stepAt) = (step, game.Tick); _path = [];
            if (game.Tick - _stepAt == 60 * 60 * 14) Trouble.Add($"the contract '{step}' has not gone on for 14 minutes, at {game.Hunter.Feet:0}");
            // The guide of a contract knows its own way in. When it stands before a wall, the eyes look for the door.
            if (Far(_held, game.Hunter.Feet) > 4 || _stepAt == game.Tick) (_held, _heldAt) = (game.Hunter.Feet, game.Tick);
            if (game.Tick - _heldAt > 60 * 60 && !game.Hunter.Seated && !game.Foes.Any(f => f.Here) && !hunt.Asks(game) && Hand() is { } own) return own;
            // Its guide walks straight at things. Whoever stands before a wall for a while strolls about and tries it from somewhere else.
            if (game.Hunter.Seated || game.Hunter.Act == Act.Held || game.Reading || Coast.Skiff.Of(game).Aboard || Foes_() || Far(_rest, game.Hunter.Feet) > 5) (_rest, _restAt) = (game.Hunter.Feet, game.Tick);
            else if (game.Tick - _restAt > 60 * 60) { _roam = 60 * 20; _restAt = game.Tick - 60 * 45; _rest = game.Hunter.Feet; _to = (float)(_random.Value() * MathF.Tau); }
            if (_roam > 0 && !Sites.All.Asks(game) && !Foes_())
            {
                _roam--; if (Far(hunt.Where.At, game.Hunter.Feet) is > 35 and < 200 && hunt.Id is "water" or "bath" or "seat") return Walk(hunt.Where.At, false);
                if (Hand() is { } does) return does; return Walk(game.Hunter.Feet + new Vector3(MathF.Cos(_to), 0, MathF.Sin(_to)) * 5, false);
            }
            // Nobody makes the same mistake for ever. Every fall in the same contract teaches a little.
            _hands.Learns(MathF.Min(.85f, _able + .19f * game.Lost));
            Wish = hunt.Id; (_anchor, _anchorAt) = (game.Hunter.Feet, game.Tick); var plain = _hands.Think(); return Tools() ?? plain;
        }
        if (Sites.All.Asks(game)) return Answer();
        _asked = 0;
        // Whoever has been running from the same corner for half a minute goes on with what he wanted.
        if (game.Rival is { } foe && (foe.Hostile || Far(foe.Feet, game.Hunter.Feet) < 6))
        {
            if (Far(_flees, game.Hunter.Feet) > 6 || game.Tick - _fleesAt > 60 * 90) (_flees, _fleesAt) = (game.Hunter.Feet, game.Tick);
            if (kind != Kind.Shy && _lost <= 3) return Tools() ?? Fight(foe); if (game.Tick - _fleesAt < 60 * 30) return Flee(foe);
        }
        if (game.Rival == null) _lost = 0;
        if (Pause() is { } waits) return waits;
        if (game.Hunter.Seated)
        {
            // Sitting one looks at everything that lies within reach, and at last for the way out.
            // On the ladder of its own roof it works as long as there is a hole, and then climbs down.
            if (game.Noticed?.FirstOrDefault(x => x.Id == "own.roof") is { } hole) { _onRoof = game.Tick; return Look(hole.At, game.Offer?.Id == hole.Id && game.Tick % 40 == 0 ? new(Held: Interact, Pressed: Interact) : default); }
            if (Homes.Own.Yours(game) && Far(game.Hunter.Feet, Mountain.Hermit.Home.At) < 14 && game.Tick - _onRoof < 60 * 6) return Homes.Own.Tight(game) ? new(MoveY: 1) : default;
            if (Coast.Choir.Of(game).Sits) { _anchorAt = game.Tick; return Look(Coast.Sunken.On(Coast.Sunken.Drum.X, Coast.Sunken.Drum.Y + .25f, Coast.Sunken.Drum.Z), Coast.Choir.Of(game).Lifts && game.Tick % 9 == 0 ? new(Held: Interact, Pressed: Interact) : default); }
            _seated++; _anchorAt = game.Tick; if (_seated > 60 * 300 && _seated % 36000 == 0) Trouble.Add($"cannot stand up at {game.Hunter.Feet:0}, offered is '{game.Offer?.Text}'");
            bool Out(Handle x) => x.Id.EndsWith("out") || x.Id.EndsWith("up"); bool enough = _seated > (kind == Kind.Hurried ? 60 * 12 : 60 * 60);
            var at = (game.Noticed ?? []).Where(x => Out(x) ? enough : !enough && _seated > 60 && !_sat.Contains(x.Id + x.Text)).OrderBy(x => Far(x.At, game.Hunter.Eyes)).FirstOrDefault() ?? (enough && _seated / 300 % 2 == 1 ? game.Noticed?.FirstOrDefault() : null);
            if (at == null) return enough && game.Tick % 40 == 0 ? new(MoveY: 1, Held: Jump, Pressed: Jump) : default;
            if (game.Offer?.Id == at.Id && game.Tick % 40 == 0) { if (!Out(at)) _sat.Add(at.Id + at.Text); return new(Held: Interact, Pressed: Interact); }
            if (++_looked > 300) { _looked = 0; if (!Out(at)) _sat.Add(at.Id + at.Text); } return Look(at.At, default);
        }
        _seated = 0; _sat.Clear();
        if (Reels() is { } reels) { (_anchor, _anchorAt) = (game.Hunter.Feet, game.Tick); _stays = 0; return reels; }
        if (Chops() is { } chop) { (_anchor, _anchorAt) = (game.Hunter.Feet, game.Tick); return chop; }
        if (Hand() is { } hand) { (_anchor, _anchorAt) = (game.Hunter.Feet, game.Tick); return hand; }
        return Go();
    }

    // What somebody has named stands on the map. What one can see from the road one also knows.
    private void Learn()
    {
        if (game.Tick % 30 != 0 || game.Chapter != Chapter.Free) return;
        foreach (var p in Isle.Places) if (!Knows.ContainsKey(p.Id) && game.Fact("told." + p.Id) is { Length: > 0 } note) Knows[p.Id] = "told: " + note.Replace("\n", " ");
        foreach (var p in Isle.Places) if (!Knows.ContainsKey(p.Id) && (game.Fact("seen." + p.Id) != "" || Far(p.At, game.Hunter.Feet) < p.Radius + (p.Kind is "town" or "village" or "great" ? 70 : 32))) Knows[p.Id] = "saw it from the road";
    }

    private PlayerCommand? Pause()
    {
        void Reads(string text) => _idle = Math.Max(_idle, (kind == Kind.Hurried ? 10 : 20) + text.Split(' ').Length * (kind == Kind.Hurried ? 4 : 8));
        if (game.LineTicks > 0 && game.Line != _line) { _line = game.Line; Reads(_line); } if (game.VoiceTicks > 0 && game.Voice != _voice) { _voice = game.Voice; Reads(_voice); }
        if (_idle <= 0) return null; _idle--; return default(PlayerCommand);
    }

    /// <summary>Somebody asks, and up to three keys answer. It thinks for two seconds.</summary>
    private PlayerCommand Answer()
    {
        var all = Sites.All.Choices(game); string asks = string.Join("|", all?.Select(a => a.Do) ?? []); if (asks != _asks) (_asks, _asked) = (asks, 0);
        if (++_asked < 130 || _asked % 50 != 0) return default; if (_asked > 60 * 90) { if (_asked % 3000 == 0) Trouble.Add($"nobody can answer '{asks}' at {game.Hunter.Feet:0}"); return new(MoveY: 1); }
        // Carried, one says where one wants to go.
        if (Island.EmptyLitter.Asks(game) && Wish != "" && _path.Count > 0) { var says = Island.EmptyLitter.Names(game, _path[^1]) ? Interact : Reload | Inventory; return new(Held: says, Pressed: says); }
        int pick = ((int)_random.Range(0f, 2.99f) + _asked / 50) % Math.Max(1, all?.Length ?? 1); var key = pick switch { 0 => Interact, 1 => Reload | Inventory, _ => Use }; return new(Held: key, Pressed: key);
    }

    // ---------------------------------------------------------------- hands

    private static bool Tells(string id) => id.StartsWith("soul.") || id.StartsWith("talk.") || id.StartsWith("board.") || id.StartsWith("post.") || id.Contains("notice") || id.Contains("asked") || id.StartsWith("hermit.stroke");
    private int Most(string id) => id.StartsWith("own.") ? id is "own.look" or "own.sleep" ? 1 : 20 : id.StartsWith("soul.") || id.StartsWith("talk.") || id.Contains(".talk") ? kind == Kind.Hurried ? 2 : 4 : 1;
    private PlayerCommand? Hand()
    {
        var h = game.Hunter;
        if (_hand is { } now && (now.Id == "tea.bed" || (now = game.Noticed!.FirstOrDefault(x => x.Id == now.Id && Far(x.At, now.At) < 3)!) == null)) { _hand = null; _tries = 0; }
        if (_hand == null)
        {
            _hand = game.Noticed!.Where(x => x.Id != "tea.bed" && !(x.Id.StartsWith("temple.") && game.Fact("temple") == "") && !(x.Id == "own.sleep" && Tale.Eve.Called(game)) && !(x.Id == "own.order" && Tale.Town.Mon(game) < Homes.Own.Price) && !(x.Id is "own.paper" or "own.seed" or "own.cotton" or "own.plank" or "own.hoops" && Tale.Town.Mon(game) < (x.Id switch { "own.cotton" => 10, "own.plank" => 18, "own.hoops" => 24, _ => 8 })) && !_given.Contains(x.Id) && _used.GetValueOrDefault(x.Id) < Most(x.Id) && MathF.Abs(x.At.Y - h.Eyes.Y) < 2.6f && (kind != Kind.Hurried || Tells(x.Id) || x.Id is "sarugami.kneel" or "fan.take" or "fan.back" or "wind.mat" or "wind.wait" or "wind.sit" || x.Id.StartsWith("stones.") || x.Id is "castle.door" or "castle.knock" || x.Id.StartsWith("gate.") || x.Id.StartsWith("own.") || x.Id.StartsWith("hermit.") && Tale.Eve.Called(game) || Unsolved()) && (kind != Kind.Shy || !x.Id.Contains("say.dig"))).MinBy(x => Far(x.At, h.Feet)); _tries = 0;
            if (_hand == null) return null;
        }
        else _hand = game.Noticed!.First(x => x.Id == _hand.Id && Far(x.At, _hand.At) < 3);
        var to = _hand; if (++_tries > 60 * 22) { _given.Add(to.Id); if (_used.GetValueOrDefault(to.Id) == 0) Trouble.Add($"cannot reach '{to.Id}: {to.Text}' at {to.At:0.0}, stands at {h.Feet:0.0}"); _hand = null; return null; }
        if (game.Offer?.Id == to.Id) { if (game.Tick % 24 != 0) return Look(to.At, default); _used[to.Id] = _used.GetValueOrDefault(to.Id) + 1; _hand = null; _idle = 30; _stays = 0; return Look(to.At, new(Held: Interact, Pressed: Interact)); }
        float far = Length(to.At - h.Eyes); return far > to.Reach * .72f ? Walk(Round(to), false) with { LookY = Pitch(to.At) } : Look(to.At, _tries % 200 > 150 ? new(MoveX: _tries / 200 % 2 == 0 ? 1 : -1) : default);
    }

    private readonly Dictionary<string, (List<Vector3> Way, long At)> _rounds = [];
    /// <summary>Round the walls and through the doors to where the eyes are near enough. Straight on if there is no such way.</summary>
    private Vector3 Round(Handle to)
    {
        var feet = game.Hunter.Feet; if (!_rounds.TryGetValue(to.Id, out var known) || game.Tick - known.At > 400) _rounds[to.Id] = known = (Search(feet, to), game.Tick);
        while (known.Way.Count > 1 && Far(known.Way[0], feet) < .35f) known.Way.RemoveAt(0); return known.Way.Count > 0 ? known.Way[0] : to.At;
    }
    private List<Vector3> Search(Vector3 from, Handle to)
    {
        const float Cell = .45f; const int Wide = 34; var seen = new Dictionary<(int, int), (Vector3 At, (int, int) Before)> { [(0, 0)] = (from, (0, 0)) }; var queue = new Queue<(int, int)>(); queue.Enqueue((0, 0));
        while (queue.TryDequeue(out var at))
        {
            var p = seen[at].At; if (Length(to.At - p - new Vector3(0, 1.55f, 0)) < to.Reach * .70f) { var way = new List<Vector3>(); while (at != (0, 0)) { way.Add(seen[at].At); at = seen[at].Before; } way.Reverse(); return way; }
            foreach (var (x, z) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
            {
                var key = (at.Item1 + x, at.Item2 + z); if (Math.Abs(key.Item1) > Wide || Math.Abs(key.Item2) > Wide || seen.ContainsKey(key)) continue; var goal = new Vector3(from.X + key.Item1 * Cell, p.Y, from.Z + key.Item2 * Cell); var q = p;
                for (int i = 0; i < 6; i++) { var by = Flat(goal - q); if (Length(by) < .02f) break; q = Ground.Walk(q, Scale(Unit(by), MathF.Min(.09f, Length(by))), .3f); q = q with { Y = Ground.Floor(q) }; } if (Far(q, goal) > .12f || Barred(p, q)) continue; seen[key] = (q, at); queue.Enqueue(key);
            }
        }
        return [];
    }

    // ---------------------------------------------------------------- the next wish

    private float Pull(string id)
    {
        float far = Far(Isle.Of(id).At, game.Hunter.Feet), pays = game.Fact("told.last") == id ? 260 : 0; if (id == "yunomori" && game.Fact("paper.yunomori") != "" || id == "orchard" && game.Fact("orchard.asked") != "" || id == "amagaura" && game.Fact("paper.amagaura") != "") pays += 700;
        if (Isle.Of(id).Kind == "great") pays += kind == Kind.Shy ? -400 : 350; return far - pays * (kind == Kind.Hurried ? 1.6f : .6f);
    }
    // A log stands on the block before the hut. One blow of the sword for each.
    private int _high; private long _onRoof = -9999, _own = -999999; private Vector3 _block; private int _chops;
    private PlayerCommand? Chops()
    {
        if (game.Noticed?.FirstOrDefault(x => x.Id == "own.log") is { } log) _block = log.At; if (game.Fact("own.log") == "" || _block == default || Far(_block, game.Hunter.Feet) > 12) { _chops = 0; return null; }
        if (++_chops > 60 * 40) { if (_chops == 60 * 40 + 1) Trouble.Add($"cannot split the log at {_block:0.0}, stands at {game.Hunter.Feet:0.0}"); return null; }
        return Far(_block, game.Hunter.Feet) > 1.5f ? Walk(_block, false) : Look(_block, game.Hunter.Act == Act.Ready && _chops % 60 == 0 ? new(Held: Fire, Pressed: Fire) : default);
    }
    /// <summary>Where its own house needs it: "hermit" for what can be done there, "momiji" for the straw, or nothing.</summary>
    private Vector3 _shop; private int Number(string fact) => int.TryParse(game.Fact(fact), out int n) ? n : 0;
    private string Chore()
    {
        if (!Homes.Own.Yours(game) || game.Running != null) return ""; string straw = game.Fact("own.straw");
        if (!Homes.Own.Burns(game) || game.Fact("own.alcove") != "6" || straw != "" && !Homes.Own.Tight(game) || game.Fact("own.step") != "") return "hermit";
        // Paper for the door and seed for the garden cost less than the straw. Whoever has them goes home and uses them.
        int door = Number("own.door"), garden = Number("own.garden"), mon = Tale.Town.Mon(game); if (door < 8 && (door > 0 || game.Fact("own.paper") != "") || garden < 6 || garden == 6 && game.Fact("own.seed") != "") return "hermit";
        int bath = Number("own.bath"), den = Number("own.den"), rack = Number("own.rack"); if (bath == 0 || bath < 7 && (bath > 3 || game.Fact("own.hoops") != "") || den < 2 || den == 2 && game.Fact("own.cotton") != "" || rack < 5 && game.Fact("own.plank") != "") return "hermit";
        _shop = straw == "" && mon >= Homes.Own.Price ? Tale.Wake.On(17.4f, 4.7f) : door == 0 && mon >= 8 ? Homes.Own.Paper.Value : garden == 6 && mon >= 6 ? Homes.Own.Seed.Value : den == 2 && mon >= 10 ? Homes.Own.Cotton.Value : rack == 0 && straw != "" && mon >= 18 ? Tale.Wake.On(17.4f, 4.7f) : bath < 4 && mon >= 24 ? Homes.Own.Hoops.Value : default; return _shop != default ? "momiji" : "";
    }
    // The dog stops and looks into the wood. Whoever is curious goes along as far as it goes, and whoever is shy only where nothing growls.
    private List<Vector3> _down = []; private int _led; private string _lead = "";
    private PlayerCommand? Follow()
    {
        if (kind == Kind.Hurried || game.Dog.Showing is not { } lead || kind == Kind.Shy && lead.Mood == Hounds.Moods.Danger) { _led = 0; return null; }
        if (_lead != lead.Name) (_lead, _led) = (lead.Name, 0); if (++_led > 60 * 180) return null; var feet = game.Hunter.Feet; _path = []; (_anchor, _anchorAt) = (feet, game.Tick); if (_led < 90) return default;
        if (Far(feet, lead.To) < 1.6f) return default; float s = Hounds.Astray.Along(lead, feet).S; return Walk(s > lead.Length - 2.5f ? lead.To : Hounds.Astray.Point(lead, s + 2.5f), false);
    }
    // The drowned temple. Somebody pulls the board, waits until the water is out, goes down, lays an ear against the bell, and unties it. Whoever is shy sits down in the empty place instead and strikes the drum.
    private int _below; private bool _word; private long _light = -999999;
    private PlayerCommand? Below()
    {
        if (!(game.Here?.Id == "temple" || Coast.Sunken.Near(game.Hunter.Feet) && game.Hunter.Feet.Y < Coast.Sunken.Middle.Y + Coast.Sunken.Brim - .5f) || Done.Contains("temple") || game.Fact("temple") != "" || _below > 60 * 420) return null; var h = game.Hunter; var choir = Coast.Choir.Of(game); var on = Coast.Sunken.In(h.Feet); _below++; _stays = 0; (_anchor, _anchorAt) = (h.Feet, game.Tick);
        PlayerCommand Use(string id, Vector3 at, float near) => Far(at, h.Feet) > near ? Walk(at, false) : Look(at, game.Offer?.Id == id && game.Tick % 24 == 0 ? new(Held: Interact, Pressed: Interact) : default);
        bool down = on.Z < Coast.Sunken.StairTop - 1; Vector3 top = Coast.Sunken.On(0, Coast.Sunken.Brim, Coast.Sunken.StairTop + 1.2f), foot = Coast.Sunken.On(0, on.Y, on.Z - 2.2f), rise = Coast.Sunken.On(0, on.Y, on.Z + 2.2f);
        if (choir.Now != Coast.Choir.Tide.Out) return down ? Walk(rise, false) : choir.Now == Coast.Choir.Tide.Full ? Use("temple.pull", Coast.Sunken.On(Coast.Sunken.Board.X, Coast.Sunken.Brim + 1.05f, Coast.Sunken.Board.Z), 2) : Far(top, h.Feet) > 1 ? Walk(top, false) : default(PlayerCommand);
        if (on.Z > Coast.Sunken.StairFoot) return down || Far(top, h.Feet) < 1.4f ? Walk(foot, false) : Walk(top, false);
        if (kind == Kind.Shy) return on.Z > -2.4f && MathF.Abs(on.X) < 2 ? Walk(Coast.Sunken.On(2.4f, Coast.Sunken.Floor, on.Z > 1 ? .5f : -3), false) : Use("temple.sit", Coast.Sunken.On(Coast.Sunken.Seat.X, Coast.Sunken.Floor + .2f, Coast.Sunken.Seat.Z), 1.5f);
        if (game.Fact("temple.heard") == "") return Use("temple.listen", Coast.Sunken.On(0, Coast.Sunken.Floor + 1.1f, 1.1f), 1.5f);
        return on.Z > 0 && on.X < 1.5f ? Walk(Coast.Sunken.On(2.2f, Coast.Sunken.Floor, .5f), false) : Use("temple.untie", Coast.Sunken.On(Coast.Sunken.Knot.X, Coast.Sunken.Knot.Y + .1f, Coast.Sunken.Knot.Z), 1.3f);
    }
    // The lady of the silk house. The hurried one lays the threads over the nearest thing that holds, the curious one over the heaviest, and the shy one goes in at the back.
    private Yokai.SilkGuide? _silk; private int _reels;
    private PlayerCommand? Reels()
    {
        if (game.Fact("silk") != "" && (_silk == null || Yokai.Silk.In(game.Hunter.Feet).Z > 10)) { _silk = null; return null; }
        if (game.Here?.Id != "silk" && _silk == null) return null; if (game.Rival != null || Done.Contains("silk") || ++_reels > 60 * 600 || Far(Isle.Of("silk").At, game.Hunter.Feet) > 45) { _silk = null; return null; }
        return (_silk ??= new(kind switch { Kind.Hurried => "post", Kind.Curious => "roller", _ => "sneaks" })).Press(game);
    }
    private Vector3? Heart(string id) => id switch
    {
        "castle" when !_used.ContainsKey("castle.door") && !_used.ContainsKey("castle.knock") => MantisProject.Pass.Castle.Threshold,
        // The woman who counts sits high up inside the bath, and the paper that names her says "by day".
        "yunomori" when game.Fact("water.asked") == "" && game.Fact("hunt.water") == "" && MantisProject.Pass.Rooms.Counts(game) && Far(MantisProject.Pass.Rooms.Shino, game.Hunter.Feet) > 1.7f => MantisProject.Pass.Rooms.Shino,
        _ => null
    };
    private long _litter, _slid = -999999; private int _waits;
    private PlayerCommand Go()
    {
        var h = game.Hunter;
        if (game.Here is { } now && now.Id != _place) { _hearts = 0; if (_place != "") _stayed[_place] = _stays; _place = now.Id; _stays = _stayed.GetValueOrDefault(now.Id); }
        // It stays at a place for as long as there is something for its hands, and half a minute longer.
        // Two places have their heart behind walls. It looks for the way to it before it looks at anything else.
        if (game.Here is { } hall && !Done.Contains(hall.Id) && Heart(hall.Id) is { } heart && _hearts < 60 * 150)
        {
            _hearts++; if (_out.Count == 0 && game.Tick % 120 == 0) { _out = Out(heart); _outs = 0; } if (_out.Count > 0) { if (Far(_out[0], h.Feet) < .4f) _out.RemoveAt(0); if (++_outs > 60 * 25) _out = []; if (_out.Count > 0) return Walk(_out[0], false); } return default;
        }
        if (Below() is { } below) return below;
        if (Follow() is { } goes) return goes;
        // Down into the hall of roots leads one way between two roots, and from the road one only sees a hole.
        if (game.Here is { Id: "roots" } && !Done.Contains("roots") && game.Fact("roots.read") == "" && _hearts < 60 * 150)
        {
            _hearts++; if (_down.Count == 0) _down = [.. MantisProject.Pass.Roots.WayIn]; while (_down.Count > 1 && Far(_down[0], h.Feet) < 1.2f) _down.RemoveAt(0); if (Far(_down[^1], h.Feet) > 1.5f) return Walk(_down[0], false);
        }
        // The shrine of the orchard lies up behind it, and only by night is there anything to wait for. Whoever has read the lid walks there, and does not look at the trees again.
        if (Wish == "orchard" && game.Running == null && Far(Great.Shrine.Seat, h.Feet) is > 1.6f and < 120 && game.Fact("orchard.asked") != "" && game.Fact("hunt.sarugami") == "" && game.Hour is (> 18.3f or < 3) && _kneels < 60 * 120)
        {
            _kneels++; Done.Remove("orchard"); if (_shrine.Count == 0) _shrine = [Ground.On(Great.Shrine.On(0, -22)), Ground.On(Great.Shrine.On(0, -8)), Great.Shrine.Seat]; if (_shrine.Count > 1 && Far(_shrine[0], h.Feet) < 1.5f) _shrine.RemoveAt(0); return Walk(_shrine[0], false);
        }
        if (game.Here is { } here && !Done.Contains(here.Id)) { bool town = here.Kind is "town" or "village"; if (++_stays > (kind == Kind.Hurried ? 60 * 8 : 60 * 25) * (town ? 5 : here.Id == "hermit" && (Tale.Eve.Called(game) || Tale.Eve.Cut(game) && game.Fact("parade.end") == "") ? 12 : 1)) { Done.Add(here.Id); _path = []; } else if (Far(here.At, h.Feet) > here.Radius * .45f || _stays % 600 < 300) { float a = _stays / (town ? 700f : 330f) + seed, r = town ? .25f + .45f * (_stays / 1400 % 2) : .4f; return Walk(here.At + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * here.Radius * r, false); } }
        if (_path.Count == 0 || _at >= _path.Count)
        {
            // Where something is still unsolved it comes back at another time of the day, three times at most.
            foreach (var hunt in Hunt.All) if (hunt.Id is not ("ape" or "parade") && game.Fact("hunt." + hunt.Id) == "" && Knows.ContainsKey(hunt.Where.Id) && Done.Contains(hunt.Where.Id) && _again.GetValueOrDefault(hunt.Where.Id) is var g && g.Times < 3 && game.Tick - g.At > 9000 * 9)
                { _again[hunt.Where.Id] = (g.Times + 1, game.Tick); Done.Remove(hunt.Where.Id); _given.Remove(hunt.Where.Id); foreach (var id in _used.Keys.ToArray()) if (!Tells(id)) _used.Remove(id); }
            string? next = Wants.Where(k => !_given.Contains(k)).OrderBy(Pull).FirstOrDefault(); _road = -1; void Fresh(string place, string hands) { Done.Remove(place); _given.Remove(place); _stayed.Remove(place); if (_place == place) _stays = 0; foreach (var id in _used.Keys.ToArray()) if (id.StartsWith(hands)) { _used.Remove(id); _given.Remove(id); } next = place; }
            // Somebody has said that there is light in the old hut, and in the evening one goes to see.
            if ((Tale.Eve.Cut(game) && game.Fact("parade.end") == "" || Tale.Eve.Called(game)) && (Tale.Eve.Cut(game) || game.Fact("letter") == "has" || next == null || game.Facts.Keys.Any(k => k is "eve.jinbei" or "eve.suma" or "eve.kichi")) && (game.Hour is > 17.5f or < 1 || (next == null || game.Fact("letter") == "has") && !Tale.Eve.Cut(game) && game.Hour > 6) && game.Tick - _eve > 9000 * 8) { _eve = game.Tick; Knows.TryAdd("hermit", "told: there is light in the old hut"); Fresh("hermit", "hermit."); }
            // Ten mats in the yard of the monks, and one that nobody has knelt on. By lamplight somebody sits down there.
            // Somebody has thought of the second bowl, or carries a fan that belongs on a peg.
            else if (game.Fact("charcoal.dusk") != "" && game.Fact("hunt.satori") == "" && game.Hour is > 19 and < 23.5f && game.Tick - _bowl > 9000 * 20) { _bowl = game.Tick; Fresh("charcoal", "satori."); }
            else if (game.Fact("fan.sky") == "has" && game.Tick - _fan > 9000 * 6) { _fan = game.Tick; Fresh("monastery", "fan."); }
            else if (game.Fact("fan.dusk") != "" && game.Fact("wind.lesson") == "" && game.Tick - _mat > 9000 * 5) { _mat = game.Tick; Fresh("monastery", "wind."); }
            else if ((game.Fact("wind.mat") != "" || game.Fact("fan.sky") == "back") && game.Fact("wind.lesson") == "" && game.Hour is > 17.2f and < 22.5f && game.Tick - _mat > 9000 * 20) { _mat = game.Tick; Fresh("monastery", "wind."); }
            // Two doors where somebody asks for the same word. Whoever has stood before one of them and has it thinks of the other.
            else if (game.Fact("orchard.asked") != "" && game.Fact("hunt.sarugami") == "" && game.Hour is > 18.5f and < 23 && game.Tick - _night > 9000 * 20) { _night = game.Tick; Knows.TryAdd("orchard", "told: one night, for fruit"); _kneels = 0; _shrine = []; Fresh("orchard", "sarugami."); }
            // The light that went home without somebody has its nail at the teahouse on the mill road.
            else if (game.Fact("lantern.led") != "" && game.Fact("hunt.lantern") == "" && game.Fact("lantern.tonight") == "" && game.Hour is > 19 or < 1 && game.Tick - _light > 9000 * 20) { _light = game.Tick; Fresh("teahouse", "lantern."); }
            else if (game.Fact("said.castle.door") != "" && game.Fact("castle.end") == "" && (game.Tick - _door > 9000 * 6 || !_word && game.Fact("gate.word") != "")) { _door = game.Tick; _hearts = 0; _word = game.Fact("gate.word") != ""; Fresh(game.Fact("gate.word") == "" ? "gatehouse" : "castle", game.Fact("gate.word") == "" ? "gate." : "castle."); }
            // A paper of the headman hangs on the board, and somebody on the road has said so.
            else if (game.Fact("told.board") is { Length: > 0 } board && board != _board) { _board = board; if (Tale.Town.Papers.Any(p => p.Id == board && p.Hangs(game))) Fresh("momiji", "board."); }
            // Somebody has answered on the board, and one knows where it stands now. That is worth a way as long as nothing lies nearer.
            else if (Tale.Stones.Calls(game) is { } board_ && game.Tick - _stone > 9000 * 3 && (next == null || Far(Isle.Of(board_).At, h.Feet) < Far(Isle.Of(next).At, h.Feet) * 1.3f)) { _stone = game.Tick; Knows.TryAdd(board_, "told: a thing under a cup"); Fresh(board_, "stones."); }
            // The roof over the own bed. It waits until nothing else calls.
            else if (next == null && Chore() is { Length: > 0 } chore && game.Tick - _own > 9000 * 4) { _own = game.Tick; Fresh(chore, "own."); }
            // Who knows of nothing goes home and asks what is new, as long as that was not today.
            else if (next == null && game.Tick - _home > 9000 * 12) { _home = game.Tick; Fresh("momiji", "soul."); Fresh("momiji", "board."); }
            // Whoever has taken a paper goes where it says, a few times at most.
            if (_asks_ < 12 && Hunt.All.FirstOrDefault(x => game.Fact(x.Id) == "asked" && game.Fact("hunt." + x.Id) == "") is { } asked && Far(asked.Where.At, h.Feet) > 4)
            {
                _asks_++; Wish = ""; _path = [.. Way(h.Feet, asked.Where.At), asked.Where.At]; _at = 0; (_anchor, _anchorAt) = (h.Feet, game.Tick); return default;
            }
            if (next != null) { Wish = next; _path = Way(h.Feet, Isle.Of(next).At); if (next == "castle") _path.Add(MantisProject.Pass.Castle.Threshold); if (next == "momiji" && _own == game.Tick) _path.Add(_shop); if (_stone == game.Tick) _path.Add(Ground.On(Tale.Stones.Everywhere.First(s => s.Id == next).Eye)); if (next == "orchard" && game.Fact("orchard.asked") != "" && game.Hour is > 18 or < 3) { _path.Add(Ground.On(Great.Shrine.On(0, -22))); _path.Add(Ground.On(Great.Shrine.On(0, -8))); _path.Add(Great.Shrine.Seat); } }
            else
            {
                // Nothing calls. It takes the nearest road that it has not walked, as somebody does who is about to stop playing.
                Wish = ""; var beds = Isle.Beds.ToArray(); _road = Enumerable.Range(0, beds.Length).Where(i => !_roads.Contains(i)).OrderBy(i => beds[i].Min(p => Far(p, h.Feet))).DefaultIfEmpty(-1).First(); if (_road < 0) { _roads.Clear(); return default; }
                _roads.Add(_road); var bed = beds[_road]; var end = Far(bed[0], h.Feet) > Far(bed[^1], h.Feet) ? bed[0] : bed[^1]; _path = Way(h.Feet, end);
            }
            _at = 0; (_anchor, _anchorAt) = (h.Feet, game.Tick);
        }
        if (Wish != "" && Done.Contains(Wish)) { _path = []; return default; }
        // Something new that somebody has just named is worth turning round for, if one is only wandering.
        if (_road >= 0 && Wants.Any(k => !_given.Contains(k))) { _path = []; return default; }
        while (_at < _path.Count && Far(_path[_at], h.Feet) < (Far(_path[_at], Isle.Of("gatehouse").At) < 16 ? 1.2f : 3.2f)) _at++;
        if (_out.Count > 0) { if (Far(_out[0], h.Feet) < .35f) _out.RemoveAt(0); if (_out.Count > 0 && ++_outs < 60 * 40) return Walk(_out[0], false); _out = []; }
        if (_at >= _path.Count) { if (Wish != "" && game.Here?.Id != Wish) { if (Far(Isle.Of(Wish).At, h.Feet) > 6) return Walk(Isle.Of(Wish).At, false); Done.Add(Wish); } _path = []; return default; }
        // Who was carried a long way looks for the road again. And who has far to go and sees the empty litter gets in.
        if (Far(_anchor, h.Feet) > 60) { _path = Way(h.Feet, _path[^1]); _at = 0; (_anchor, _anchorAt) = (h.Feet, game.Tick); return default; }
        if (Wish != "" && game.Tick > _litter && Island.EmptyLitter.Toward(game, _path[^1]) is { } litter)
        {
            if (++_waits > 60 * 25) (_waits, _litter) = (0, game.Tick + 9000 * 2); (_anchor, _anchorAt) = (h.Feet, game.Tick);
            if (game.Offer?.Id == "empty.sit") { if (game.Tick % 24 != 0) return Look(litter + new Vector3(0, .9f, 0), default); (_waits, _litter) = (0, game.Tick + 9000); return Look(litter + new Vector3(0, .9f, 0), new(Held: Interact, Pressed: Interact)); }
            return Far(litter, h.Feet) > 1.7f ? Walk(litter, false) with { LookY = Pitch(litter + new Vector3(0, .9f, 0)) } : Look(litter + new Vector3(0, .9f, 0), default);
        }
        if (Far(_anchor, h.Feet) > 9) (_anchor, _anchorAt) = (h.Feet, game.Tick);
        if (game.Tick - _anchorAt == 60 * 8) { _path = Way(h.Feet, _path[^1]); _at = 0; return default; }
        // Who has shut the door behind him opens it again to get out. If that was no help, it was the door of somebody else's house, and he looks for a way round.
        if (game.Tick - _anchorAt == 60 * 12 && game.Tick - _slid > 60 * 120 && game.Noticed!.Where(x => x.Text.StartsWith("Slide the door open", StringComparison.Ordinal)).MinBy(x => Far(x.At, h.Feet)) is { } door) { _slid = game.Tick; _hand = door; _tries = 0; return default; }
        if (game.Tick - _anchorAt == 60 * 18) { _out = Out(_path[_at]); _outs = 0; }
        if (game.Tick - _anchorAt > 60 * 60) { Trouble.Add($"does not get on at {h.Feet:0.0} on the way to {(Wish == "" ? "road " + _road : Wish)}"); _jams = Far(_jam, h.Feet) < 12 ? _jams + 1 : 1; _jam = h.Feet; _at = Math.Min(_path.Count - 1, _at + 3 * _jams); var on = _path[_at]; h.Feet = h.FeetBefore = Ground.On(on); _anchorAt = game.Tick; }
        if (kind != Kind.Hurried && _random.Chance(.003f)) _ran = !_ran; return Walk(_path[_at], _ran || kind == Kind.Hurried);
    }

    private static readonly Lazy<(Vector3[] At, List<(int To, float Far)>[] Next)> Roads = new(() =>
    {
        var at = new List<Vector3>(); var next = new List<List<(int, float)>>(); void Join(int a, int b) { float far = Far(at[a], at[b]); next[a].Add((b, far)); next[b].Add((a, far)); }
        var ends = new List<int>(); foreach (var bed in Isle.Beds) { int first = at.Count; foreach (var p in bed) { at.Add(p); next.Add([]); if (at.Count - 1 > first) Join(at.Count - 2, at.Count - 1); } ends.Add(first); ends.Add(at.Count - 1); }
        foreach (int e in ends) for (int i = 0; i < at.Count; i++) if (i != e && Far(at[e], at[i]) < 5 && !next[e].Any(n => n.Item1 == i)) Join(e, i);
        return ([.. at], [.. next]);
    });
    /// <summary>The gate in the pass is shut, and everybody goes round it, in both directions.</summary>
    private static List<Vector3> Gate(Vector3 from, List<Vector3> way)
    {
        var all = new List<Vector3>(); var gate = Isle.Of("gatehouse").At; foreach (var p in way) { if (Far(p, gate) < 11.5f && p != way[^1]) continue; if (MantisProject.Pass.ShutGate.Around(from, p) is { Length: > 0 } round) { all.RemoveAll(q => Far(q, round[4 % round.Length]) < 11); all.AddRange(round); } all.Add(p); from = p; } return all;
    }
    /// <summary>The leaves of the gate are no wall for the ground, only for whoever walks against them.</summary>
    private bool Barred(Vector3 from, Vector3 to) => Barred(game, from, to);
    internal static bool Barred(ProjectGame game, Vector3 from, Vector3 to) { if (Far(from, Isle.Of("gatehouse").At) > 4 || game.Fact("gate.end") == "open") return false; Vector2 a = MantisProject.Pass.ShutGate.In(from), b = MantisProject.Pass.ShutGate.In(to); return a.Y > 0 != b.Y > 0 && MathF.Abs(a.X) < 2.1f; }
    /// <summary>Out of a house or round a wall: the reachable spot nearest to where it wants to go, and the way there.</summary>
    private List<Vector3> Out(Vector3 to) => Out(game, to);
    internal static List<Vector3> Out(ProjectGame game, Vector3 to)
    {
        const float Cell = .45f; const int Wide = 34; var from = game.Hunter.Feet; var seen = new Dictionary<(int, int), (Vector3 At, (int, int) Before)> { [(0, 0)] = (from, (0, 0)) }; var queue = new Queue<(int, int)>(); queue.Enqueue((0, 0)); 
        // A corner of the same room is often nearest to where one wants to go. The door is what one looks for, so a place on the bare ground counts for more.
        float Left(Vector3 p) => Far(p, to) + (p.Y > Ground.Height(p.X, p.Z) + .15f && Far(p, to) > 2 ? 24 : 0); var best = (0, 0); float least = Left(from);
        while (queue.TryDequeue(out var at))
        {
            var p = seen[at].At; if (Left(p) < least) (least, best) = (Left(p), at);
            foreach (var (x, z) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
            {
                var key = (at.Item1 + x, at.Item2 + z); if (Math.Abs(key.Item1) > Wide || Math.Abs(key.Item2) > Wide || seen.ContainsKey(key)) continue; var goal = new Vector3(from.X + key.Item1 * Cell, p.Y, from.Z + key.Item2 * Cell); var q = p;
                for (int i = 0; i < 6; i++) { var by = Flat(goal - q); if (Length(by) < .02f) break; q = Ground.Walk(q, Scale(Unit(by), MathF.Min(.09f, Length(by))), .3f); q = q with { Y = Ground.Floor(q) }; } if (Far(q, goal) > .12f || Barred(game, p, q)) continue; seen[key] = (q, at); queue.Enqueue(key);
            }
        }
        var way = new List<Vector3>(); while (best != (0, 0)) { way.Add(seen[best].At); best = seen[best].Before; } way.Reverse(); return way;
    }
    /// <summary>Along the roads, and over the grass only for the first and the last steps.</summary>
    internal static List<Vector3> Way(Vector3 from, Vector3 to)
    {
        var (at, next) = Roads.Value; int start = Enumerable.Range(0, at.Length).MinBy(i => Far(at[i], from)), end = Enumerable.Range(0, at.Length).MinBy(i => Far(at[i], to)); if (Far(from, to) < 60) return Gate(from, [to]);
        var far = Enumerable.Repeat(float.MaxValue, at.Length).ToArray(); var before = new int[at.Length]; var queue = new PriorityQueue<int, float>(); far[end] = 0; before[end] = -1; queue.Enqueue(end, 0);
        while (queue.TryDequeue(out int i, out float d)) { if (d > far[i]) continue; if (i == start) break; foreach (var (n, l) in next[i]) if (d + l < far[n]) { far[n] = d + l; before[n] = i; queue.Enqueue(n, d + l); } }
        var way = new List<Vector3>(); for (int i = start; i >= 0; i = before[i]) way.Add(at[i]); way.Add(to); return Gate(from, way);
    }

    // ---------------------------------------------------------------- the body

    // Whoever is curious or in a hurry shoots and throws the lantern, as a person with a full belt does. Who is foolish or shy has the blade at most.
    private readonly Blade.Handy? _handy = kind is Kind.Curious or Kind.Hurried && Environment.GetEnvironmentVariable("BLADE") == null ? new(seed) : null;
    private PlayerCommand? Tools() => _handy != null && game.Stage == Stage.Play ? _handy.Press(game, game.Foes.Where(f => f.Hostile && f.Here && Far(f.Feet, game.Hunter.Feet) < 26).MinBy(f => Far(f.Feet, game.Hunter.Feet))) : null;

    /// <summary>It turns blows away as often as it can, without knowing which one comes. In a contract the guide of that contract fights.</summary>
    private PlayerCommand Fight(Foe foe)
    {
        var h = game.Hunter; float far = Far(foe.Feet, h.Feet); if (h.Act == Act.Held) return new(Held: game.Tick % 16 == 0 ? Fire : None, Pressed: game.Tick % 16 == 0 ? Fire : None);
        int beat = (int)(game.Tick % 90); bool guards = beat < 90 * (1 - _skill); if (far > 2.2f) return Look(foe.Heart, new(MoveY: 1, Held: far > 6 ? Sprint : None)); if (guards && !foe.Open) return Look(foe.Heart, new(Held: PlayerButtons.Aim));
        return Look(foe.Heart, game.Tick % 26 == 0 ? new(Held: Fire, Pressed: Fire) : new(MoveY: far > 1.4f ? .4 : 0));
    }
    private PlayerCommand Flee(Foe foe) { var h = game.Hunter; var on = _path.Count > _at ? _path[_at] : h.Feet + Scale(Unit(Flat(h.Feet - foe.Feet)), 8); if (Dot(Unit(Flat(on - h.Feet)), Unit(Flat(foe.Feet - h.Feet))) > .5f) on = h.Feet + Scale(Unit(Flat(h.Feet - foe.Feet)), 8); return Walk(on, true); }

    private double Pitch(Vector3 at) { var to = at - game.Hunter.Eyes; return Math.Clamp((Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)) - game.Hunter.Pitch) * .12, -.08, .08); }
    private PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - game.Hunter.Eyes; return c with { LookX = -Math.Clamp(Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - game.Hunter.Yaw, Math.Tau) * .12, -.09, .09), LookY = Pitch(at) }; }
    private PlayerCommand Walk(Vector3 to, bool runs)
    {
        var h = game.Hunter; _stuck = Far(_was, h.Feet) < .012f ? _stuck + 1 : Math.Max(0, _stuck - 1); _was = h.Feet; if (_stuck > 25) { _stuck = 0; _aside = (int)((_random.Value() - .5f) * 340); }
        double side = Math.Sign(_aside); _aside -= Math.Sign(_aside); return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0, Held: runs ? Sprint : None));
    }
}
