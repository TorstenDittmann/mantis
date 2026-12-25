namespace MantisProject;

/// <summary>Something somebody says. All lines are constants in Story/Lines, one file a chapter, so that the subtitles, the voices and the translation find them.</summary>
/// <param name="Id">The chapter and a word, such as "c06.tent". The recording has the same name. The answers that follow it are "c06.tent.2" and so on.</param>
/// <param name="Who">Who speaks, as for <see cref="Person"/>, "radio-lake" for a voice on the wireless, "book" for what Dyer writes later, "elder" for a thought of an Old One, or "whistle" for the four notes.</param>
internal sealed record Line(string Id, string Who, string Text)
{
    /// <summary>How long it takes: as long as its recording, which ends in a second of silence, or a guess where there is none.</summary>
    public float Seconds => Lengths.Of(Id) is { } spoken ? MathF.Max(.6f, spoken - 1) : MathF.Max(1.3f, .6f + Text.Length / 15f);
    /// <summary>How it is said, for the one who records it.</summary>
    public string How { get; init; } = "";
    /// <summary>What is answered. Whoever says the first line of an exchange gets all of it.</summary>
    public Line[] Then { get; init; } = [];
    /// <summary>It cannot wait: whatever is being said is cut off.</summary>
    public bool Loud { get; init; }
    /// <summary>If this has happened, the other exchange is said instead.</summary>
    public (string Fact, Line Line)? Or { get; init; }

    /// <summary>An exchange. Each part is who speaks and what. How it is said may stand before it in square brackets.</summary>
    public static Line Of(string id, params (string Who, string Text)[] parts)
    {
        Line One(int i)
        {
            var (who, text) = parts[i]; string how = ""; if (text.StartsWith('[')) { int end = text.IndexOf(']'); (how, text) = (text[1..end], text[(end + 1)..].TrimStart()); }
            return new(i == 0 ? id : $"{id}.{i + 1}", who, text) { How = how };
        }
        return One(0) with { Then = [.. Enumerable.Range(1, parts.Length - 1).Select(One)] };
    }
    /// <summary>The line with all its answers.</summary>
    public IEnumerable<Line> All => [this, .. Then];
    /// <summary>Only the first parts of an exchange, when something has to happen before the others are said.</summary>
    public Line First(int parts) => this with { Then = Then[..(parts - 1)] };
    /// <summary>The exchange from this part on. The first is number 1, as in the names of the recordings.</summary>
    public Line From(int part) => Then[part - 2] with { Then = Then[(part - 1)..] };
}

/// <summary>
/// Who says what now, and who waits. What the chapters say comes first. When it is quiet, the men say what is on their minds, see <see cref="Asides"/>.
/// After a fall, what was already said in this beat is not said again.
/// </summary>
internal sealed class Talk
{
    private const int Pause = 16;
    private readonly Queue<Line> _next = new(), _aside = new(); private readonly HashSet<string> _told = new(StringComparer.Ordinal); private readonly Asides _asides = new(); private bool _again, _back; private int _quiet;
    public Line? Now { get; private set; }
    /// <summary>Ticks since the line began.</summary>
    public int Since { get; private set; }
    /// <summary>What is said now is only said in passing. Nobody waits for it.</summary>
    public bool Passing { get; private set; }
    /// <summary>Nothing that belongs to the story is being said or still to be said.</summary>
    public bool Hushed => _next.Count == 0 && (Now == null || Passing);
    /// <summary>Ticks since anybody spoke.</summary>
    public int Silence => _quiet;
    /// <summary>What was said last, for the notebook.</summary>
    public Queue<Line> Last { get; } = new();

    public void Add(World world, Line line)
    {
        if (line.Or is { } or && world.Facts.Contains(or.Fact)) line = or.Line; if (_again && !line.Loud && _told.Contains(line.Id)) return;
        if (line.Loud) { _next.Clear(); _aside.Clear(); (Now, Passing) = (null, false); }
        foreach (var part in line.All) _next.Enqueue(part);
    }
    /// <summary>Say it only if nobody else is speaking.</summary>
    public bool Murmur(Line line) { if (Now != null || _next.Count > 0) return false; foreach (var part in line.All) _aside.Enqueue(part); return true; }
    public void Quiet() { _next.Clear(); _aside.Clear(); (Now, Since, Passing, _quiet) = (null, 0, false, 0); _asides.Reset(); }
    /// <summary>Forget what was said, for a new game.</summary>
    public void Forget() { Quiet(); _told.Clear(); Last.Clear(); _again = false; }
    /// <summary>The player comes back to this beat after a fall.</summary>
    public void Return() => (_again, _back) = (true, true);
    /// <summary>A beat begins. What was said in it before a fall counts only until the next one.</summary>
    public void Enter() { if (!_back) _again = false; _back = false; }
    public bool Told(string id) => _told.Contains(id);

    public void Tick(World world)
    {
        Since++; _quiet = Now == null ? _quiet + 1 : 0; _asides.Tick(world, this);
        if (Now != null && Since < Now.Seconds * 60 + (_next.Count > 0 || _aside.Count > 0 ? Pause : 0)) return;
        if (Now != null) _told.Add(Now.Id); bool main = _next.TryDequeue(out var line); if (main) _aside.Clear(); else _aside.TryDequeue(out line);
        (Now, Passing) = (line, !main); if (line == null) return; Since = 0; Last.Enqueue(line); if (Last.Count > 6) Last.Dequeue();
        Being? by = null; foreach (var being in world.Beings) if (being.Id == line.Who) by = being; world.Say("line", by?.Head ?? world.Hero.Eye, who: line.Who, what: line.Id);
    }
}
