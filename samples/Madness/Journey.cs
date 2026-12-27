using System.Text.Json.Nodes;
using Mantis.Game;

namespace MantisProject;

internal enum Phase { Title, Page, Play, Fallen, Book, Over }

/// <summary>The way through the whole book: title, the page before each chapter, play, falling and coming back, and the save.</summary>
internal sealed class Journey
{
    private readonly World world;
    public Journey(World world) { this.world = world; _menus = new(world, this, Notes, Pages); }
    /// <summary>The notebook, and what is written in it. Outside of play everything happens there.</summary>
    public Notebook Notes { get; } = new();
    /// <summary>What lies over the picture in play, and since when.</summary>
    public Hints Hints { get; } = new();
    public Pages Pages { get; } = new();
    /// <summary>The map of the way.</summary>
    public Survey Survey { get; } = new();
    private readonly Menus _menus;
    /// <summary>How long a page stays at least, and how long the picture is dark after a fall.</summary>
    private const int Least = 40, Dark = 110;
    public GameProfile Profile { get; } = new("madness", 1);
    public Phase Phase { get; private set; }
    /// <summary>Ticks in this phase.</summary>
    public int Age { get; private set; }
    public Chapter Chapter => world.Chapter;
    public int Falls { get; private set; }
    /// <summary>The first tick of play after a jump to another place.</summary>
    public bool Arrived { get; private set; }
    /// <summary>The facts as they were when the beat began.</summary>
    private string[] _facts = []; private string? _stage; private string _beat = "";
    /// <summary>How long the book takes to come up and to go down again, in ticks.</summary>
    public const int Lift = 24; private int _shut = -1;
    /// <summary>How far the notebook is before the eyes in the middle of play, from 0 to 1.</summary>
    public float Held(float blend) => Phase == Phase.Book ? Math.Clamp((Age - 1 + blend) / Lift, 0, 1) : Phase == Phase.Play && _shut >= 0 ? Math.Clamp(1 - (Age - 1 + blend) / Lift, 0, 1) : 0;
    /// <summary>The loose paper that is read instead of the notebook, see <see cref="Papers"/>.</summary>
    public string? Reading { get; private set; }
    private const PlayerButtons Yes = PlayerButtons.Interact | PlayerButtons.Jump | PlayerButtons.Fire;

    /// <param name="stage">A chapter and maybe a beat to begin in, as for MAD_STAGE.</param>
    public void Reset(string? stage = null)
    {
        (Phase, Age, Falls, Arrived, Closed, _reached) = (Phase.Title, 0, 0, false, false, 1); _starts.Clear(); world.Facts.Clear(); world.Talk.Forget(); Notes.Reset(); Hints.Reset(); world.Settings.Detail = 1;
        _stage = stage ??= Studio.Stage; if (stage == "end") { var last = Book.Open(Book.Count); Begin(last, last.Beats[^1], Studio.Facts, true); Next(); }
        else if (stage != null)
        {
            var parts = stage.Split(':'); var chapter = int.TryParse(parts[0], out int number) ? Book.Open(number) : parts[0] == "yard" ? Book.Open(Book.Yard) : parts[0] == "gym" ? Book.Open(Book.Gym) : Book.All.FirstOrDefault(c => c.Name == parts[0]) ?? throw new ArgumentException($"MAD_STAGE: no chapter '{parts[0]}'. There are: {string.Join(", ", Book.All.Select(c => c.Name))}.");
            Begin(chapter, parts.Length > 1 ? chapter.Find(parts[1]) : chapter.Beats[0], Known(chapter, parts.Length > 1 ? parts[1] : null).Concat(Studio.Facts), true); Go(Phase.Play);
        }
        else
        {
            // The chapter that comes next waits behind the title.
            Recall(); var next = Fresh(_kept?.Chapter ?? 1); world.Enter(next, next.Beats[0], true, same: next == Looked); _untouched = _kept == null; _menus.Title(false);
        }
    }

    /// <summary>The facts that somebody has who played up to here.</summary>
    public static IEnumerable<string> Known(Chapter chapter, string? beat) =>
        Book.All.Take(chapter.Number - 1).SelectMany(c => c.Beats).Concat(chapter.Beats.TakeWhile(b => b.Name != (beat ?? chapter.Beats[0].Name))).SelectMany(b => b.Leaves);

    private void Go(Phase phase) => (Ended, Phase, Age, _shut) = (Phase == Phase.Play && phase == Phase.Page, phase, 0, -1);
    /// <summary>Whether the page lies there because a chapter is over. Then it comes out of the dark, and after the title it just turns.</summary>
    public bool Ended { get; private set; }
    private void Begin(Chapter chapter, Beat beat, IEnumerable<string> facts, bool now) { var known = facts.ToArray(); world.Facts.Clear(); world.Facts.UnionWith(known); world.Enter(chapter, beat, now, same: chapter == Looked); Looked = null; Mark(beat, known); }
    /// <summary>A chapter whose places are there and that nobody has played, because only its looks went through it. Whoever begins it gets those places, laid once more, and nothing of them is made again.</summary>
    public Chapter? Looked { private get; set; }
    private Chapter Fresh(int number) => Looked is { } there && there.Number == number ? there : Book.Open(number);
    private void Mark(Beat beat, string[] known) { _untouched = false; if (beat == Chapter.Beats[0]) _starts[Chapter.Number] = known; _reached = Math.Max(_reached, Chapter.Number); _facts = known; _beat = beat.Name; Keep(); }
    // The first chapter stands behind the title as a new game begins it. So whoever has no save goes into that one and does not wait for another.
    private bool _untouched;
    /// <summary>Open the page before the chapter.</summary>
    private void Turn() { if (Chapter.Number == 5) { Leaflet.Of("torn"); Notes.Open("words:5", "torn:5", 1, write: true); world.Say("drawing", world.Hero.Eye, who: "page"); } else Notes.Open($"draw:{Chapter.Number}", $"text:{Chapter.Number}", 1, write: true); Notes.Leave = null; Go(Phase.Page); }

    /// <summary>Start from the first chapter, or from the save.</summary>
    public void Start(bool saved)
    {
        world.Talk.Forget(); if (saved && _kept is var (number, name, facts)) { var chapter = Fresh(number); Begin(chapter, chapter.Find(name), facts, false); }
        else { _starts.Clear(); if (_untouched) { Looked = null; Mark(world.Beat, []); } else { var first = Fresh(1); Begin(first, first.Beats[0], [], false); } } Turn();
    }
    /// <summary>Begin a chapter again that was reached before, with what had happened until then.</summary>
    public void Return(int number) { var chapter = Fresh(number); world.Talk.Forget(); Begin(chapter, chapter.Beats[0], _starts.TryGetValue(number, out var facts) ? facts : [.. Known(chapter, null)], false); Turn(); }

    /// <summary>Begin every beat of this chapter in turn, so that the hosts can see what it needs. Reset the game afterwards.</summary>
    /// <param name="all">Also those on another ground. Without that they are looked at when somebody gets there.</param>
    public IEnumerable<Beat> Rehearse(bool all)
    {
        var chapter = Chapter; _stage = "rehearsal"; string here = chapter.Here;
        foreach (var beat in chapter.Beats.Where(b => all || chapter.Ground(b.Name) == here)) { world.Facts.Clear(); world.Facts.UnionWith(Known(chapter, beat.Name)); world.Talk.Forget(); world.Enter(chapter, beat, true, same: true); Go(Phase.Play); yield return beat; }
    }

    /// <summary>Go through the beats that are still to come on this ground of another world, in the same places. It says false while the ground is still laid.</summary>
    public IEnumerable<bool> Rehearse(World first)
    {
        var chapter = first.Chapter; _stage = "rehearsal"; world.Share(first);
        foreach (var beat in chapter.Beats.SkipWhile(b => b.Name != first.Beat.Name).TakeWhile(b => chapter.Ground(b.Name) == first.Chapter.Here))
        {
            world.Facts.Clear(); world.Facts.UnionWith(first.Facts); world.Facts.UnionWith(Known(chapter, beat.Name)); world.Talk.Forget(); world.Enter(chapter, beat, false, same: true);
            while (world.Level.Later.Count > 0) { yield return false; world.Level.Later.Dequeue()(); } Go(Phase.Play); yield return true;
        }
    }

    // ---- What is kept

    private (int Chapter, string Beat, string[] Facts)? _kept; private readonly Dictionary<int, string[]> _starts = []; private int _reached = 1;
    public bool Saved => _kept != null;
    /// <summary>The last chapter that was ever begun.</summary>
    public int Reached => _reached;

    private static JsonArray Words(IEnumerable<string> facts) => new([.. facts.Order(StringComparer.Ordinal).Select(f => JsonValue.Create(f))]);
    private static string[] Words(JsonNode? node) => node is JsonArray list ? [.. list.Select(f => (string)f!)] : [];
    /// <summary>Write the save: where the player is, how every chapter began, and the settings.</summary>
    public void Keep()
    {
        if (Phase != Phase.Title && _stage == null) _kept = (Chapter.Number, _beat, _facts); if (!Profile.Enabled || _stage != null) return;
        var data = new JsonObject { ["reached"] = _reached, ["falls"] = Falls, ["settings"] = world.Settings.Write(), ["starts"] = new JsonObject(_starts.OrderBy(s => s.Key).Select(s => KeyValuePair.Create(s.Key.ToString(), (JsonNode?)Words(s.Value)))) };
        if (_kept is var (chapter, beat, facts)) { data["chapter"] = chapter; data["beat"] = beat; data["facts"] = Words(facts); } Profile.SaveInBackground(data);
    }
    // Read the save. A beat that no longer exists begins its chapter again.
    private void Recall()
    {
        _kept = null; if (Profile.Current?.Data is not { } data) return; world.Settings.Read(data["settings"] as JsonObject); _reached = Math.Clamp((int?)data["reached"] ?? 1, 1, Book.Count); Falls = (int?)data["falls"] ?? 0;
        if (data["starts"] is JsonObject starts) foreach (var (key, list) in starts) if (int.TryParse(key, out int n)) _starts[n] = Words(list);
        if ((int?)data["chapter"] is { } number && number >= 1 && number <= Book.Count) { var chapter = Book.Open(number); string beat = (string?)data["beat"] ?? ""; bool there = chapter.Beats.Any(b => b.Name == beat); _kept = (number, there ? beat : chapter.Beats[0].Name, there || !_starts.TryGetValue(number, out var first) ? Words(data["facts"]) : first); _reached = Math.Max(_reached, number); }
    }

    // ---- The way through

    /// <summary>The player closed the book for good.</summary>
    public bool Closed { get; private set; }
    public void Close() => Closed = true;
    public void GoOn() { Go(Phase.Play); _shut = 0; Hints.Remind(); world.Say("page", world.Hero.Eye, who: "book"); }
    public void ToTitle() { Keep(); Go(Phase.Title); _menus.Title(true); }
    /// <summary>Back to where the beat began.</summary>
    public void Again() => Go(Phase.Fallen);

    public void Tick(PlayerCommand command)
    {
        Age++; Arrived = false; bool yes = (command.Pressed & Yes) != 0;
        switch (Phase)
        {
            case Phase.Title: Notes.Tick(command, world); break;
            case Phase.Page:
                Notes.Tick(command, world); if (world.Level.Later.Count > 0) { world.Level.Later.Dequeue()(); if (!yes) break; }
                if (!Notes.Whole && Notes.Written > Pages.Long(Chapter.Number)) Notes.Finish(); if (!yes || Age < Least) break;
                // The first press lets the hand finish, the next one goes on.
                if (!Notes.Whole) Notes.Finish(); else if (world.Level.Ready) { Go(Phase.Play); Arrived = true; Hints.Reset(); }
                break;
            case Phase.Play:
                if ((command.Pressed & (PlayerButtons.Pause | PlayerButtons.Inventory)) != 0) { Reading = null; Go(Phase.Book); _menus.Pause(); world.Say("page", world.Hero.Eye, who: "book"); break; }
                Notes.Watch(command); world.Advance(command); Survey.Tick(world); Hints.Tick(world, command);
                if (Studio.Paper is { } look && Age == look.At) world.Say("read", world.Hero.Eye, who: look.Paper);
                foreach (var cue in world.Cues) if (cue is { Name: "read", Who: { } paper }) { Reading = paper; Go(Phase.Book); world.Say("page", world.Hero.Eye, who: "book"); return; }
                if (world.Cues.Any(c => c.Name == "names")) { Reading = null; Go(Phase.Book); _menus.Call(world.Cues.Any(c => c is { Name: "names", What: "gedney" })); return; }
                if (world.Lost != null) { Falls++; Go(Phase.Fallen); }
                else if (world.Over) Next();
                else if (Age == Studio.Hop) { world.Facts.UnionWith(Known(Book.Open(Math.Min(Chapter.Number + 1, Book.Count)), null)); Next(); }
                else if (world.Beat.Name != _beat) { _facts = [.. world.Facts]; _beat = world.Beat.Name; Keep(); }
                break;
            case Phase.Book when Reading is { } read:
                world.Idle++; if (Age <= Lift || (command.Pressed & (Yes | PlayerButtons.Pause | PlayerButtons.Inventory | PlayerButtons.Crouch)) == 0) break;
                bool first = !world.Facts.Contains("read." + read); world.Facts.Add("read." + read); GoOn(); if (first && Paper.Of(read).After is { } after) world.Speak(after); break;
            case Phase.Book: world.Idle++; if (Age > Lift / 2) Notes.Tick(command, world); break;
            case Phase.Over: Notes.Tick(default, world); End(yes); break;
            case Phase.Fallen: if (Age == Dark / 2) { var again = Book.Open(Chapter.Number); world.Talk.Return(); Begin(again, again.Find(_beat), _facts, true); Arrived = true; Hints.Reset(); } else if (Age >= Dark) Go(Phase.Play); break;
        }
    }

    private void Next()
    {
        if (Chapter.Number >= Book.Count) { bool honest = world.Facts.Contains("graves.honest"); _writes = Pages.Last(honest); Notes.Open(Album.Page(world), honest ? "last:1" : "last:0", 0, write: true); Notes.Leave = null; Go(Phase.Over); return; }
        var chapter = Book.Open(Chapter.Number + 1); Begin(chapter, chapter.Beats[0], world.Facts, false); Turn();
    }

    // ---- The end

    private int _writes;
    /// <summary>Seconds since the last page was written to its end.</summary>
    public float Gone(float blend) => Phase == Phase.Over ? Math.Max(0, (Age - 1 + blend - _writes) / 60) : 0;
    /// <summary>When a hand closes the book, in seconds after that, and when the game is over.</summary>
    public const float Shuts = 9, Ends = Shuts + Desk.LampOut + 6;
    private void End(bool yes)
    {
        // A press lets the hand finish. Nothing can be pressed after that. A clap comes a moment after its cue, and so does the breath that puts out the lamp.
        if (Age < _writes) { if (yes && Age > Least) { Notes.Finish(); _writes = Age; } else if (Age > 60 && Age % 84 == 0) Say("write"); return; } int gone = Age - _writes, shut = gone - (int)(Shuts * 60);
        if (shut == 72) Say("shut"); if (shut == (int)(Desk.LampOut * 60)) Say("lamp-out"); if (shut == (int)(Desk.LampOut * 60) + 130) Say("drill-far"); void Say(string cue) => world.Say(cue, world.Hero.Eye, who: "page");
    }

    /// <summary>What presses the buttons when the game plays by itself.</summary>
    public PlayerCommand Guide() => Phase switch
    {
        Phase.Play => world.Role.Guide(world),
        Phase.Title or Phase.Page when Age % 20 == 0 => new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact),
        Phase.Book when _menus.Calls => Age % 20 == 0 ? new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact) : default,
        Phase.Book when Age % 20 == 0 => new(Held: PlayerButtons.Pause, Pressed: PlayerButtons.Pause),
        _ => default,
    };
}
