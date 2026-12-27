namespace MantisProject.Tale;

/// <summary>
/// The words that stand on the picture. The game says how long a text is meant, and here it stays until somebody who reads slowly has finished it. A new one does not cover it, it only pushes it up.
/// It follows the ticks and changes nothing in the game.
/// </summary>
internal sealed class Shelf
{
    internal sealed class Row { public string Text = ""; public bool Voice; public long At, Until, Meant; public float Y = float.NaN; }
    /// <summary>The newest one first.</summary>
    public readonly List<Row> Rows = [];
    private (Chapter Chapter, float Hour, System.Numerics.Vector3 Feet, bool Down) _scene; private long _hushed = -1;
    private (string Text, int Left) _line = ("", 0), _voice = ("", 0); private long _tick = -1;

    /// <summary>Half a second to notice a text, and one second for eleven letters.</summary>
    public static int Need(string text) => 30 + (int)(text.Count(c => c is not ('[' or ']')) * 60 / 11f);

    public void Follow(ProjectGame game)
    {
        long now = game.Tick; if (now < _tick) { Rows.Clear(); (_line, _voice) = (("", 0), ("", 0)); } int went = (int)Math.Clamp(now - _tick, 0, 600); _tick = now;
        // When the scene is cut, only what the game itself still says goes on: at the scroll, after a fall, when the chapter changes, when one wakes up elsewhere or later, and when somebody asks for silence.
        var scene = (game.Chapter, (float)game.Hour, game.Hunter.Feet, game.Hunter.Act == Act.Down); bool cut = game.Reading || scene.Chapter != _scene.Chapter || scene.Item4 && !_scene.Down || MathF.Abs(scene.Item2 - _scene.Hour) > .2f || went < 30 && !_scene.Down && Exact.Far(scene.Feet, _scene.Feet) > 6; _scene = scene;
        // While a blow is on its way nobody reads two lines. The older one leaves.
        if (game.Rival is { Hostile: true, Soon: >= 0 }) for (int i = 1; i < Rows.Count; i++) Rows[i].Until = Math.Min(Rows[i].Until, now + 20);
        if (game.Silent > _hushed) { _hushed = game.Silent; Rows.Clear(); } if (cut) foreach (var r in Rows) r.Until = Math.Min(r.Until, r.Meant);
        See(false, game.Line, game.LineTicks, ref _line, went, now); See(true, game.Voice, game.VoiceTicks, ref _voice, went, now); Rows.RemoveAll(r => r.Until <= now); if (Rows.Count > 2) Rows.RemoveRange(2, Rows.Count - 2);
    }

    private void See(bool voice, string text, int left, ref (string Text, int Left) was, int went, long now)
    {
        // Who asks something waits very long for the answer. Once something else is said the question goes as soon as one has read it, and at once when somebody goes on without a word: it does not stand there to the end of the night.
        if (left > 0 && was.Left > 0 && was.Text != "" && was.Text != text) { string asked = was.Text; foreach (var r in Rows) if (r.Text == asked) r.Until = Math.Min(r.Until, text == "" ? now : now + Need(asked)); }
        // It began anew if it is another text, or if it has more time than before.
        if (left > 0 && text != "" && (text != was.Text || left > was.Left))
        {
            // What a key does is only true until the next word about keys. The same text does not stand there twice.
            Rows.RemoveAll(r => r.Text == text || !voice && !r.Voice && r.Text.StartsWith('[')); Rows.Insert(0, new() { Text = text, Voice = voice, At = now, Meant = now + left, Until = now + Math.Max(left, Need(text)) });
        }
        // It was taken away before its time: then it is not true any more.
        else if (left <= 0 && was.Left > went + 2) { string gone = was.Text; Rows.RemoveAll(r => r.Text == gone); }
        was = (left > 0 ? text : "", left);
    }
}
