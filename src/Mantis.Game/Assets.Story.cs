using Mantis.Core;
using Mantis.Rendering;

namespace Mantis.Game;

public sealed partial class Assets
{
    private readonly Dictionary<string, Dialogue> _dialogues = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Captions> _captions = new(StringComparer.Ordinal);
    private TextCatalog? _texts;
    private IReadOnlyList<TextProblem> _textProblems = [];

    /// <summary>
    /// The languages in the manifest's texts section, by tag. Pick the player's with <see cref="TextCatalog.In"/> when
    /// drawing. A group without texts uses those of the core assets. See docs/dialogue.md.
    /// </summary>
    public TextCatalog Texts => _texts ?? Parent?.Texts ?? throw new InvalidDataException("Assets/manifest.json has no 'texts' section.");

    /// <summary>A conversation from the manifest's dialogues section. Play it with a <see cref="DialogueRunner"/>.</summary>
    public Dialogue Dialogue(string id) => Lookup(static a => a._dialogues, "dialogue", id);

    /// <summary>What a recording says and when, from a WebVTT or SubRip file in the manifest's captions section.</summary>
    public Captions Captions(string id) => Lookup(static a => a._captions, "captions", id);

    /// <summary>
    /// Missing translations and other things in this set's texts that a translator should look at. The game runs with
    /// them. <c>mantis prepare</c>, <c>check</c> and <c>export</c> report them.
    /// </summary>
    public IReadOnlyList<TextProblem> TextProblems => _textProblems;

    internal TextCatalog? OwnTexts => _texts;

    private void ReadTexts(List<TextTable> tables)
    {
        try { _texts = new(tables); }
        catch (InvalidDataException e) { throw new InvalidDataException($"Invalid 'texts'. {e.Message}"); }
        _textProblems = _texts.Check();
    }

    // A game may keep its words elsewhere, so dialogues need no texts section.
    private void CheckDialogues()
    {
        if (_dialogues.Count == 0 || (_texts ?? Parent?._texts) is not { } texts) return;
        var found = new List<TextProblem>(_textProblems);
        foreach (var (id, dialogue) in _dialogues)
            try { found.AddRange(texts.Check(dialogue)); }
            catch (InvalidDataException e) { throw new InvalidDataException($"Dialogue '{id}': {e.Message}"); }
        _textProblems = found;
    }
}
