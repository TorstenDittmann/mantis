using System.Numerics;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Somebody who knows nothing of the game but the mark in the world and the line at the top of the picture (Tale/Goals.cs). It walks to the mark, and there it presses the key that the line names. It never looks for anything itself.
/// Only the hands of a fight are borrowed from <see cref="Pilot"/>, and so is the way round a wall, which a person sees. Where it stands for two minutes without a step there is a fault in the goal, and it says so in <see cref="Faults"/>.
/// After such a fault it borrows the guide of the contract, so that one run finds all the gaps.
/// </summary>
internal sealed class Follower(ProjectGame game, int seed)
{
    private readonly Pilot _hands = new(game, seed, .75f, (seed % 3) switch { 0 => Verdict.Settled, 1 => Verdict.Killed, _ => Verdict.Bound }) { Further = true };
    private readonly Mantis.Core.SeededRandom _random = new(seed, 91);
    public List<string> Faults { get; } = []; public string Now { get; private set; } = "";
    private int _falls, _saw; private Blade.LeapGuide? _leap; private Vector3 _was_; private int _stood; private readonly Dictionary<string, int> _often = []; private string _to = ""; private float _best; private long _bestAt; private long _still, _helped; private int _aside, _stuck, _outs, _asked; private Vector3 _was; private List<Vector3> _out = []; private string _step = "", _last = "";

    /// <summary>What counts as a step: another goal, a line of a contract, a word that was said, or thirty metres of road.</summary>
    private string Step(Tale.Goal? goal) => $"{goal?.Id}|{goal?.Do}|{game.Running?.Id}|{(game.Running is { } r ? game.Fact("hunt." + r.Id) : "")}|{(int)(Tale.Goals.Left(game) / 30)}|{game.Facts.Count}|{game.Falls}|{game.Voice}|{(int)((game.Rival?.Health ?? 0) / 8)}";

    public PlayerCommand Think()
    {
        game.Noticed ??= []; if (game.Stage != Stage.Play || game.Chapter == Chapter.Page) return _hands.Think();
        if (game.Falls > _falls) { _falls = game.Falls; _hands.Learns(Math.Min(.97f, .75f + .06f * _falls)); } var goal = Tale.Goals.Current(game); string step = Step(goal); if (step != _step || game.Hunter.Act == Act.Down) (_step, _still) = (step, game.Tick);
        // Round and round is also a fault.
        if (goal != null && goal.Id != _last) { _last = goal.Id; if (goal.At != null && game.Rival == null && !Coast.Skiff.Of(game).Aboard && (_often[_last] = _often.GetValueOrDefault(_last) + 1) == 14 && !goal.Do.StartsWith("[guard]") && !_last.StartsWith("stones")) Faults.Add($"{game.Tick / 3600.0:0.0} min {game.Hour:0.0} h: asked for the 14th time {_last}: {goal.Do}"); }
        Now = goal == null ? "-" : $"{goal.Id}: {goal.Do}{(goal.At == null ? " (no mark)" : "")}";
        if (game.Tick - _still > 60 * 120) { Faults.Add($"{game.Tick / 3600.0:0.0} min {game.Hour:0.0} h: two minutes without a step at {game.Hunter.Feet:0} [{game.Running?.Id} {(game.Running is { } x ? game.Fact("hunt." + x.Id) : "")}] {Now}, {Tale.Goals.Left(game):0} m, offered: {game.Offer?.Id}, foe {game.Foes.FirstOrDefault()}"); _still = game.Tick; _helped = game.Tick + 60 * 100; }
        if (game.Hunter.Act == Act.Down || game.Fresh != "" && game.FreshTicks < Tale.Pages.Stamps + 150) return default;
        if (game.Tick < _helped && (game.Running != null || game.Chapter != Chapter.Free)) return _hands.Think();
        if (goal?.Id == "ape.above" && game.Hunter.Act == Act.Ready) return goal.At is { } eyes ? Look(eyes, default) : default; // Stand still, and keep the eyes on it: it does what the line says, and nothing cleverer.
        if (game.Reading) return Scroll(goal); if (game.Running == null && goal?.Id.StartsWith("open.") == true && Blade.Nights.Of(game).Lost.Mood == Blade.Alone.Drills) return Does(goal); if (game.Rival is { Hostile: true } || game.Hunter.Act == Act.Held && game.Rival != null) return _hands.Think();
        if (game.Hunter.Bow.Out && game.Rival == null && game.Tick % 40 == 0) return new(Held: Aim, Pressed: Aim); // The bow is put away when nothing is there to shoot at.
        if (game.Chapter is Chapter.Judge || game.Running?.Asks(game) == true && (game.Running.Choices(game) is not { } ends || ends[0].Do.StartsWith("[fire]"))) return _hands.Think(); if (game.Choosing) return Answer(); _asked = 0; if (goal == null) return default;
        if (goal.Do.StartsWith("Keep still while")) return default; return Does(goal);
    }

    /// <summary>The scroll is open: the hands go through it as the hint under it says. Otherwise it is rolled up again.</summary>
    private PlayerCommand Scroll(Tale.Goal? goal) => goal?.Do.StartsWith("[scroll]") == true ? _hands.Think() : game.Tick % 40 == 0 ? new(Held: Reload, Pressed: Reload) : default;

    /// <summary>Somebody asks. It thinks for two seconds and takes one of the three keys.</summary>
    private PlayerCommand Answer()
    {
        if (++_asked < 130 || _asked % 50 != 0) return default; var key = (int)_random.Range(0f, 2.99f) switch { 0 => Interact, 1 => Reload | Inventory, _ => Use }; return new(Held: key, Pressed: key);
    }

    private PlayerCommand Does(Tale.Goal goal)
    {
        var h = game.Hunter; int beat = (int)(game.Tick % 30); int open = goal.Do.IndexOf('['); string key = open >= 0 ? goal.Do[(open + 1)..goal.Do.IndexOf(']')] : ""; PlayerButtons press = key switch { "look" => Interact, "scroll" => Reload, "fire" => Fire, "dog" => Vault, "charm" => Use, "rope" or "lamp" => Prone, "low" => Crouch, "guard" when goal.Do.Contains("hold ") => Aim, _ => goal.Do.Contains(" low") ? Crouch : None };
        PlayerCommand Press(PlayerCommand c) => press == None ? c : press == Crouch || goal.Do.Contains("Hold") || key == "guard" && goal.Do.Contains("hold ") ? c with { Held = c.Held | press, Pressed = goal.Do.Contains("Hold") && game.Tick % 240 == 0 ? press : c.Pressed } : beat == 0 ? c with { Held = c.Held | press, Pressed = c.Pressed | press } : c;
        if (goal.Id == "temple.strike") { bool lifts = Coast.Choir.Of(game).Lifts; if (!lifts) _saw = 0; else if (++_saw == 14) return new(Held: Interact, Pressed: Interact); return default; } // It sees the bell lift.
        if (key == "leap") { if (Far(h.Feet, _was_) > .3f || h.Leaping) (_was_, _stood) = (h.Feet, 0); else if (++_stood > 90) { if (_stood > 420) { _stood = 0; _leap = null; } return _stood < 130 ? new(MoveY: -1) : default; } return (_leap ??= new()).Press(game); } _leap = null; // It runs at the edge and lets go. Out of breath, it steps back and waits.
        // On the rope it looks up and climbs. Whoever wants to go somewhere else lets go of it.
        if (h.Roped) { if (!goal.Id.StartsWith("try-rope")) return beat == 0 ? new(Held: Jump, Pressed: Jump) : default; var up = Look(goal.At ?? h.Eyes, default); return key == "look" && game.Offer?.Id == "roots.threads" ? Press(up) : up with { MoveY = h.Pitch > .55 || h.Hanging && h.Pitch > .4 ? 1 : 0, LookY = Math.Clamp((.9 - h.Pitch) * .12, -.08, .08) }; }
        if (key == "guard" && Coast.Skiff.Of(game).Aboard) return _hands.Think(); // The boat hook needs hands that see a ladle come up.
        if (Coast.Mine.Of(game) is { Aboard: true } mine) return Sculls(goal, mine, Press);
        if (goal.At is not { } at) return Press(default); float far = Far(at, h.Feet); bool offers = game.Offer != null || game.Near != null;
        var low = goal.Do.Contains(" low") || goal.Do.Contains("Crouch") ? new PlayerCommand(Held: Crouch) : default; // It stays low as long as the line says so.
        if (goal.Id.StartsWith("refuge") && far < 8 && Hounds.Refuge.Of(game) is { Fear: > .3f, Bolted: false }) return Look(at, low); // It sees the ears go up.
        // Against the wind it stands with its face to it, and it raises the guard as soon as the wind takes its breath.
        if (goal.Do.Contains("face to the wind") && (far < 1.2f || Blade.Saddle.Comes(game) < 70)) return Look(h.Eyes + Blade.Saddle.Ahead(Blade.Saddle.Stands + 2.6f) * 5, new(Held: Aim));
        // Told to stay, it stays. Told to turn its back, it does.
        if (!goal.Do.Contains(" go ") && new[] { "Stay", "Keep still", "Stand still", "Listen", "Wait" }.Any(x => goal.Do.StartsWith(x)) && far < 30 && (h.Seated || far < (goal.Do.StartsWith("Wait") ? 5 : 10))) return Look(at, press == Crouch ? new(Held: Crouch) : default); if (goal.Do.StartsWith("Turn your back")) return Look(at, default);
        // Whoever sits and is told to go somewhere stands up.
        if (h.Seated && far > (key == "look" ? 4.5f : 3)) return beat == 0 ? new(MoveY: 1, Held: Jump, Pressed: Jump) : new(MoveY: 1);
        // Whoever sits and is shown something in reach stays where they sit, looks at it, and only then presses the key.
        if (h.Seated && far <= 3 && (key == "" || offers || game.Tick - _still < 60 * 6)) { var c0 = Look(at, default); return key != "" && Math.Abs(c0.LookX) + Math.Abs(c0.LookY) > .0012 ? c0 : Look(at, Press(default)); }
        if (key == "look" && offers && (far < 4.5f || far < 6.5f && game.Offer != null && Length(game.Offer.At - at) < .06f) && (game.Near != null || Length(game.Offer!.At - at) < .06f || far < 1.2f && !game.Everything().Any(x => Length(x.At - at) < Math.Min(.5f, Length(game.Offer.At - at) - .02f)))) return Look(at, Press(low));
        // What lies lower than the edge one stands on, as a boat beside a pier, is looked at from there for a moment.
        if (key == "look" && !offers && (far < 2.4f && _out.Count == 0 || far < 6 && goal.Do.Contains("into your boat")) && at.Y < h.Eyes.Y - (far < 2.4f ? 2 : .5f) && (game.Tick - _still) % 480 is > 60 and < 240) return Look(at, default);
        if (far < (goal.Corner ? .25f : key == "look" ? .9f : goal.Person != "" ? 2 : press != None ? new[] { "go in", "Go in", "Go under" }.Any(x => press == Crouch && goal.Do.Contains(x)) ? .8f : goal.Do.Contains("nearer") || goal.Do.Contains("close in front") ? 1.2f : 3.5f : .8f) && _out.Count == 0) return Look(at, key == "look" && game.Tick % 240 < 60 ? new(MoveX: game.Tick % 480 < 240 ? 1 : -1, MoveY: .4) : key == "look" ? default : Press(default));
        // It goes round walls as a person does who sees them.
        if (_out.Count > 0) { while (_out.Count > 0 && Far(_out[0], h.Feet) < .45f) _out.RemoveAt(0); if (++_outs > 60 * 20) _out = []; if (_out.Count > 0) return Walk(_out[0], false); }
        var to = Tale.Goals.Turn(game) ?? (far < 5 ? at : Tale.Goals.Ahead(game, 5) ?? at); float left = Tale.Goals.Left(game); if (goal.Id != _to || left < _best - .7f) (_to, _best, _bestAt) = (goal.Id, left, game.Tick); if (game.Tick - _bestAt > 60 * 6 && game.Tick % 60 == 0) { _out = Wanderer.Out(game, far < 14 ? at : Tale.Goals.Ahead(game, 14) ?? at); _outs = 0; _bestAt = game.Tick - 60 * 2; }
        var c = Walk(to, far > 5); if (goal.Do.Contains("slowly")) c = c with { MoveX = c.MoveX * .5, MoveY = c.MoveY * .45, Held = None }; return low.Held != None || press == Crouch ? c with { Held = Crouch } : c;
    }

    /// <summary>In one's own boat the feet hold still and the oar does the way: it turns the bow to the mark, holds the water where it comes too fast to turn, and takes what the hands are shown.</summary>
    private PlayerCommand Sculls(Tale.Goal goal, Coast.Mine boat, Func<PlayerCommand, PlayerCommand> press)
    {
        if (Coast.Caught.Of(game) is { Held: true } net) return Look(goal.At ?? game.Hunter.Eyes, net.Ripe ? press(default) : net.Tug < .1f ? new(Held: Interact) : default);
        if (goal.Do.StartsWith("[move]")) return new(MoveY: 1); if (goal.At is not { } at || game.Hunter.Seated && !Coast.Cave.Of(game).Asks) return default;
        var bow = Unit(Flat(boat.To(new(0, 0, 1)) - boat.To(default))); var to = Flat(at - boat.To(goal.Id.StartsWith("net") ? new(0, 0, -2) : default)); float far = Length(to), side = far < .01f ? 0 : Dot(Unit(to), Right(bow)), front = far < .01f ? 1 : Dot(Unit(to), bow);
        if (game.Offer is { } hand && Length(hand.At - at) < .1f && goal.Do.Contains("sail")) return Look(at, press(default)); if (goal.Do.Contains("Take the sail")) return Look(at, default);
        if (game.Offer != null && game.Offer.Id is not ("boat.sail" or "line.out") && (far < 7 || Far(game.Offer.At, at) < 1.5f) && MathF.Abs(boat.Speed) < 1.1f && (game.Tick - _still) % 2400 < 1500) return Look(at, press(default));
        if (_outs > 0) { _outs--; return new(MoveX: _aside > 0 ? 1 : -1, MoveY: -1); } if (far > 6 && MathF.Abs(boat.Speed) < .08f) { if (++_stuck > 60 * 6) (_stuck, _outs, _aside) = (0, 60 * 5, _random.Value() < .5f ? 1 : -1); } else _stuck = 0;
        if (goal.Do.Contains("stern first")) return Look(at, new(MoveY: -1));
        if (front < -.6f && far is > 6 and < 30) return Look(at, new(MoveX: Math.Clamp(side * 1.5f, -1, 1), MoveY: -1)); // What lies close behind it is reached backwards.
        return Look(at, new(MoveX: front < 0 ? MathF.Sign(side) : Math.Clamp(side * 2.5f, -1, 1), MoveY: far < 3 ? 0 : boat.Speed > (far > 28 ? 9 : front < .7f ? .5f : far < 9 ? .9f : 2) ? -1 : 1));
    }

    private PlayerCommand Look(Vector3 at, PlayerCommand c)
    {
        var to = at - game.Hunter.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z));
        return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - game.Hunter.Yaw, Math.Tau) * .12, -.09, .09), LookY = Math.Clamp((pitch - game.Hunter.Pitch) * .12, -.08, .08) };
    }
    private PlayerCommand Walk(Vector3 to, bool runs)
    {
        var h = game.Hunter; bool hangs = Far(_was, h.Feet) < .012f; _stuck = hangs ? _stuck + 1 : Math.Max(0, _stuck - 1); _was = h.Feet; if (_stuck % 90 == 40 && hangs) _aside = (int)((_random.Value() - .5f) * 200);
        double side = Math.Sign(_aside); _aside -= Math.Sign(_aside); return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0, Held: runs ? Sprint : None));
    }
}
