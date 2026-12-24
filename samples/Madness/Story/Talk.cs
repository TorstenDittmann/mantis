namespace MantisProject;

/// <summary>Something somebody says. All lines are constants in Story/Lines, one file a chapter, so that the subtitles, the voices and the translation find them.</summary>
/// <param name="Id">The chapter and a word, such as "c06.tent". The recording has the same name.</param>
/// <param name="Who">Who speaks, as for <see cref="Person"/>, or "radio-lake" for a voice on the radio, or "book" for what Dyer writes later.</param>
internal sealed record Line(string Id, string Who, string Text)
{
    /// <summary>How long it takes. Sound puts the length of the recording here.</summary>
    public float Seconds { get; set; } = MathF.Max(1.6f, .7f + Text.Length / 15f);
}

/// <summary>Who says what now, and who waits.</summary>
internal sealed class Talk
{
    private const int Pause = 18;
    private readonly Queue<Line> _next = new();
    public Line? Now { get; private set; }
    /// <summary>Ticks since the line began.</summary>
    public int Since { get; private set; }
    public void Add(Line line) => _next.Enqueue(line);
    public void Quiet() { _next.Clear(); (Now, Since) = (null, 0); }

    public void Tick(World world)
    {
        Since++; if (Now != null && Since < Now.Seconds * 60 + (_next.Count > 0 ? Pause : 0)) return;
        if (_next.TryDequeue(out var line)) { (Now, Since) = (line, 0); world.Say("line", world.Hero.Eye, who: line.Who, what: line.Id); } else Now = null;
    }
}
