using System.Numerics;
using Mantis.Game;
using MantisProject.Tale;

namespace MantisProject;

/// <summary>
/// Looks at what a player would see while somebody plays the game through, without drawing it, and says when something lasts longer than it should: a covered picture, words that do not go away, a hunter who does not obey, and a story that stands still.
/// It belongs to the test players (hours.cs, rounds.cs) and changes nothing in the game. Ask it once after every tick.
/// </summary>
internal sealed class Onlooker(ProjectGame game)
{
    /// <summary>In seconds: the picture covered (nine of them it takes to drift under the dam), the same words, and nothing that obeys. In minutes: nothing new. The longest way across the island by night, with a wait at the end of it, takes thirteen.</summary>
    public const int Covers = 10, Listens = 150, Speaks = 30, Binds = 20, Stands = 15;
    /// <summary>What it has found, one line for each.</summary>
    public readonly List<string> Found = [];
    /// <summary>The longest of each kind that has been seen so far, in seconds, and where.</summary>
    public readonly Dictionary<string, (float Seconds, string Where)> Longest = [];

    private readonly Shelf _shelf = new(); private readonly Dictionary<Shelf.Row, int> _read = []; private readonly HashSet<string> _known = [];
    private int _covered, _listens, _bound, _old; private Vector3 _stood; private double _looked, _nods;

    private string Where => $"{game.Tick / 3600.0:0.0} min, {game.Hour:0.0} h, {game.Here?.Id ?? "road"} {game.Hunter.Feet:0}{(game.Running == null ? "" : $", {game.Running.Id} {game.Fact("hunt." + game.Running.Id)}")}";

    private void Lasts(string what, int ticks, int most)
    {
        if (ticks == most) Found.Add($"{what}, longer than {(most >= 36000 ? most / 3600 + " min" : most / 60 + " s")}: {Where}");
        if (ticks / 60f > Longest.GetValueOrDefault(what.Split(':')[0]).Seconds) Longest[what.Split(':')[0]] = (ticks / 60f, Where);
    }

    /// <summary>What somebody does after a few seconds in which nothing has moved: they look to one side and try to go on. The test players themselves would sit there for ever.</summary>
    public PlayerCommand Tries(PlayerCommand input) => _bound < Binds * 45 ? input : input with { LookX = _bound % 60 < 30 ? .02 : -.02 };

    public void Look()
    {
        if (game.Stage != Stage.Play) return;
        var h = game.Hunter; bool covered = Words.Covered(game) > .5f, own = covered && Pass.Nobody.Listens(game); _covered = covered && !own ? _covered + 1 : 0; Lasts("THE PICTURE IS COVERED", _covered, Covers * 60);
        // Who has closed their eyes themselves, to listen, can open them again whenever they like. Even so the guests of the bath come to an end.
        _listens = own ? _listens + 1 : 0; Lasts("THE EYES STAY CLOSED", _listens, Listens * 60);

        // Words that wait for an answer may stand there as long as somebody thinks about it.
        _shelf.Follow(game); foreach (var row in _shelf.Rows) { int n = _read.GetValueOrDefault(row) + (game.Choosing ? 0 : 1); _read[row] = n; Lasts("WORDS STAY: " + row.Text.Replace("\n", " / "), n, Speaks * 60); }
        if (game.Tick % 600 == 0) foreach (var row in _read.Keys.Where(r => !_shelf.Rows.Contains(r)).ToArray()) _read.Remove(row);

        // Whoever is asked, is told something or fights has something to do or to hear. Whoever sits may at least look about, and Tries does so.
        bool moves = Exact.Far(h.Feet, _stood) > .003f || Math.Abs(h.Yaw - _looked) + Math.Abs(h.Pitch - _nods) > .0005; (_stood, _looked, _nods) = (h.Feet, h.Yaw, h.Pitch);
        bool still = !moves && !game.Choosing && game.Offer == null && game.VoiceTicks <= 0 && game.LineTicks <= 0 && game.Rival == null;
        _bound = still ? _bound + 1 : 0; Lasts("NOTHING OBEYS", _bound, Binds * 60);

        // A place where one has not been, something that has happened for the first time, or another part of a contract.
        if (game.Tick % 30 != 0) return; bool fresh = game.Here != null && _known.Add("at " + game.Here.Id); foreach (var (fact, value) in game.Facts) if (_known.Add(fact.StartsWith("hunt.") || fact == "stones.n" ? fact + "=" + value : fact)) fresh = true;
        _old = fresh ? 0 : _old + 30; Lasts("NOTHING NEW", _old, Stands * 3600);
    }
}
