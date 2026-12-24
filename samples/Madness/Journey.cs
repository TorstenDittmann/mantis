using System.Text.Json.Nodes;
using Mantis.Game;

namespace MantisProject;

internal enum Phase { Title, Page, Play, Fallen, Over }

/// <summary>The way through the whole book: title, the page before each chapter, play, falling and coming back, and the save.</summary>
internal sealed class Journey(World world)
{
    /// <summary>How long a page stays at least, and how long the picture is dark after a fall.</summary>
    private const int Least = 90, Dark = 110;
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
    private const PlayerButtons Yes = PlayerButtons.Interact | PlayerButtons.Jump | PlayerButtons.Fire;

    /// <param name="stage">A chapter and maybe a beat to begin in, as for MAD_STAGE.</param>
    public void Reset(string? stage = null)
    {
        (Phase, Age, Falls, Arrived) = (Phase.Title, 0, 0, false); world.Facts.Clear(); world.Talk.Forget(); world.Settings.Detail = 1;
        _stage = stage ??= Studio.Stage; if (stage != null)
        {
            var parts = stage.Split(':'); var chapter = int.TryParse(parts[0], out int number) ? Book.Open(number) : parts[0] == "yard" ? Book.Open(Book.Yard) : Book.All.FirstOrDefault(c => c.Name == parts[0]) ?? throw new ArgumentException($"MAD_STAGE: no chapter '{parts[0]}'. There are: {string.Join(", ", Book.All.Select(c => c.Name))}.");
            Begin(chapter, parts.Length > 1 ? chapter.Find(parts[1]) : chapter.Beats[0], Known(chapter, parts.Length > 1 ? parts[1] : null).Concat(Studio.Facts), true); Go(Phase.Play);
        }
        else world.Enter(Book.Open(1), Book.Open(1).Beats[0], true);
    }

    /// <summary>The facts that somebody has who played up to here.</summary>
    public static IEnumerable<string> Known(Chapter chapter, string? beat) =>
        Book.All.Take(chapter.Number - 1).SelectMany(c => c.Beats).Concat(chapter.Beats.TakeWhile(b => b.Name != (beat ?? chapter.Beats[0].Name))).SelectMany(b => b.Leaves);

    private void Go(Phase phase) => (Phase, Age) = (phase, 0);
    private void Begin(Chapter chapter, Beat beat, IEnumerable<string> facts, bool now) { var known = facts.ToArray(); world.Facts.Clear(); world.Facts.UnionWith(known); world.Enter(chapter, beat, now); Keep(); }

    /// <summary>Start from the first chapter, or from the save.</summary>
    public void Start(bool saved)
    {
        world.Talk.Forget();
        if (saved && Profile.Current?.Data is { } data) { var chapter = Book.Open((int)data["chapter"]!); Begin(chapter, chapter.Find((string)data["beat"]!), data["facts"]!.AsArray().Select(f => (string)f!), false); }
        else Begin(Book.Open(1), Book.Open(1).Beats[0], [], false);
        Go(Phase.Page);
    }
    public bool Saved => Profile.Current?.Data["chapter"] is JsonValue;

    private void Keep()
    {
        _facts = [.. world.Facts]; _beat = world.Beat.Name; if (!Profile.Enabled || _stage != null) return;
        Profile.SaveInBackground(new() { ["chapter"] = Chapter.Number, ["beat"] = _beat, ["facts"] = new JsonArray([.. _facts.Order(StringComparer.Ordinal).Select(f => JsonValue.Create(f))]) });
    }

    public void Tick(PlayerCommand command)
    {
        Age++; Arrived = false; bool yes = (command.Pressed & Yes) != 0;
        switch (Phase)
        {
            case Phase.Title: if (yes && Age > 30) Start(Saved); break;
            case Phase.Page:
                if (world.Level.Later.Count > 0) { world.Level.Later.Dequeue()(); if (world.Level.Ready) world.Hero.Place(world, world.Beat.Feet, world.Beat.Yaw); }
                else if (yes && Age > Least) { Go(Phase.Play); Arrived = true; }
                break;
            case Phase.Play:
                world.Advance(command);
                if (world.Lost != null) { Falls++; Go(Phase.Fallen); }
                else if (world.Over) Next();
                else if (world.Beat.Name != _beat) Keep();
                break;
            case Phase.Fallen: if (Age == Dark / 2) { var again = Book.Open(Chapter.Number); world.Talk.Return(); Begin(again, again.Find(_beat), _facts, true); Arrived = true; } else if (Age >= Dark) Go(Phase.Play); break;
        }
    }

    private void Next()
    {
        if (Chapter.Number >= Book.Count) { Go(Phase.Over); return; }
        var chapter = Book.Open(Chapter.Number + 1); Begin(chapter, chapter.Beats[0], world.Facts, false); Go(Phase.Page);
    }

    /// <summary>What presses the buttons when the game plays by itself.</summary>
    public PlayerCommand Guide() => Phase switch
    {
        Phase.Play => world.Role.Guide(world),
        Phase.Title or Phase.Page when Age % 20 == 0 => new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact),
        _ => default,
    };
}
