using System.Runtime.InteropServices;

namespace Mantis.Core;

/// <summary>Something a dialogue asked the game to do, such as handing over a key.</summary>
public readonly record struct DialogueEvent(string Name, string? Target);

/// <summary>A line being said, as keys and numbers. <see cref="In"/> gives the words.</summary>
public sealed class DialogueLine
{
    private readonly (string Name, TextValue Value)[] _values;
    internal readonly int Node, Step;

    internal DialogueLine(Dialogue.Say say, int node, int step, (string, TextValue)[] values)
    {
        (Text, Speaker, SpeakerText, Voice, Ticks) = (say.Text, say.Speaker, say.SpeakerText, say.Voice, say.Ticks);
        (Node, Step, _values) = (node, step, values);
    }

    /// <summary>The key of the text.</summary>
    public string Text { get; }
    /// <summary>The speaker's ID in the dialogue, to turn a camera or move a mouth, or null.</summary>
    public string? Speaker { get; }
    /// <summary>The key of the speaker's name, or null.</summary>
    public string? SpeakerText { get; }
    /// <summary>The ID of the recording, or null.</summary>
    public string? Voice { get; }
    /// <summary>Ticks until the talk goes on by itself, or 0 when it waits for the player.</summary>
    public int Ticks { get; }
    /// <summary>What the numbers were when the line began.</summary>
    public ReadOnlySpan<(string Name, TextValue Value)> Values => _values;

    public string In(TextTable texts) => texts.Get(Text, _values);
    public string? SpeakerIn(TextTable texts) => SpeakerText == null ? null : texts.Get(SpeakerText);
}

/// <summary>One of the player's choices.</summary>
public sealed class DialogueOption
{
    private readonly (string Name, TextValue Value)[] _values;
    internal readonly int Index;

    internal DialogueOption(string text, int index, bool enabled, (string, TextValue)[] values) => (Text, Index, Enabled, _values) = (text, index, enabled, values);

    /// <summary>The key of the text.</summary>
    public string Text { get; }
    /// <summary>False for a choice that shows but cannot be taken: its condition fails and the file marks it "locked".</summary>
    public bool Enabled { get; }
    public ReadOnlySpan<(string Name, TextValue Value)> Values => _values;

    public string In(TextTable texts) => texts.Get(Text, _values);
}

/// <summary>
/// Plays a <see cref="Dialogue"/> on the fixed tick. Keep one in game state beside its <see cref="StoryState"/>:
/// <code>
/// // OnCommand
/// if (use) { if (talk.Talking) talk.Confirm(); else if (near) talk.Start(Innkeeper); }
/// if (down) talk.Move(1);
/// talk.Advance();
/// foreach (var e in talk.Events) if (e.Name == "key") hasKey = true;
/// </code>
/// Start, Next, Choose and Confirm are requests that take effect in the next Advance. Everything derives from ticks,
/// those requests and the story, so a replay makes the same choices and ends in the same state, in any language.
/// </summary>
public sealed class DialogueRunner(StoryState story)
{
    private enum Request { None, Start, Next, Choose }
    private const int MaxStepsPerTick = 10000;

    private readonly List<DialogueEvent> _events = [];
    private DialogueOption[] _options = [];
    private Request _request;
    private int _node, _step, _chosen;

    public StoryState Story { get; } = story ?? throw new ArgumentNullException(nameof(story));
    /// <summary>The dialogue that plays or played last, or null.</summary>
    public Dialogue? Dialogue { get; private set; }
    /// <summary>True from <see cref="Start"/> until the talk ends. On the tick that ends it, it is already false.</summary>
    public bool Talking { get; private set; }
    /// <summary>True on the one tick that ended the talk.</summary>
    public bool Ended { get; private set; }
    /// <summary>The line on screen. It stays while the player chooses. Null before the first one and after the end.</summary>
    public DialogueLine? Line { get; private set; }
    /// <summary>True on the one tick that began <see cref="Line"/>. Start its voice then.</summary>
    public bool LineBegan { get; private set; }
    /// <summary>Ticks since the line began.</summary>
    public int Age { get; private set; }
    /// <summary>The choices the player has now. Empty while a line only waits to go on.</summary>
    public IReadOnlyList<DialogueOption> Options => _options;
    /// <summary>The highlighted choice, or -1 without any.</summary>
    public int Selected { get; private set; } = -1;
    /// <summary>What the last <see cref="Advance"/> asked the game to do, in order.</summary>
    public ReadOnlySpan<DialogueEvent> Events => CollectionsMarshal.AsSpan(_events);
    /// <summary>The node and step it waits at, such as <c>greeting:2</c>, for a state field. Empty when nobody talks.</summary>
    public string Place => !Talking || _request == Request.Start ? "" : $"{Dialogue!.Names[_node]}:{_step + 1}";

    /// <summary>Begin a dialogue at its start or at a node. A talk that is going on is dropped.</summary>
    public void Start(Dialogue dialogue, string? node = null)
    {
        ArgumentNullException.ThrowIfNull(dialogue);
        int at = node == null ? dialogue.Start : Array.IndexOf(dialogue.Names, node);
        if (at < 0) throw new ArgumentException($"The dialogue has no node '{node}'.", nameof(node));
        Stop();
        Dialogue = dialogue;
        (_node, _step, Talking, _request) = (at, 0, true, Request.Start);
    }

    /// <summary>Drop the talk without running the rest, for example on a reset or when the player walks away.</summary>
    public void Stop()
    {
        Dialogue = null;
        Leave();
        (_node, _step, _request, Ended, LineBegan) = (0, 0, Request.None, false, false);
        _events.Clear();
    }

    private void Leave()
    {
        (Talking, Line, _options, Selected, Age) = (false, null, [], -1, 0);
    }

    /// <summary>Go on after a line. False while the player has to choose or nobody talks.</summary>
    public bool Next()
    {
        if (!Talking || _request == Request.Start || _options.Length > 0) return false;
        _request = Request.Next;
        return true;
    }

    /// <summary>Take a choice by its place in <see cref="Options"/>. False when it is not there or cannot be taken.</summary>
    public bool Choose(int option)
    {
        if (!Select(option)) return false;
        (_request, _chosen) = (Request.Choose, option);
        return true;
    }

    /// <summary>Highlight a choice, for example the one under the pointer. False when it cannot be taken.</summary>
    public bool Select(int option)
    {
        if ((uint)option >= (uint)_options.Length || !_options[option].Enabled) return false;
        Selected = option;
        return true;
    }

    /// <summary>Move the highlight down by 1 or up by -1. It skips choices that cannot be taken and wraps around.</summary>
    public void Move(int step)
    {
        if (_options.Length == 0 || step == 0) return;
        int at = Selected;
        do at = (at + Math.Sign(step) + _options.Length) % _options.Length;
        while (!_options[at].Enabled);
        Selected = at;
    }

    /// <summary>One button for everything: take the highlighted choice, or go on after a line.</summary>
    public bool Confirm() => _options.Length > 0 ? Choose(Selected) : Next();

    /// <summary>Move on by one tick, or do what was requested. Call it once in every tick of the game.</summary>
    public void Advance()
    {
        _events.Clear();
        Ended = LineBegan = false;
        if (!Talking) return;
        var request = _request;
        _request = Request.None;
        switch (request)
        {
            case Request.Start: Run(_node, 0); return;
            case Request.Next: Run(_node, _step + 1); return;
            case Request.Choose:
                var option = ((Dialogue.Choose)Dialogue!.Steps[_node][_step]).Options[_options[_chosen].Index];
                (_options, Selected) = ([], -1);
                Apply(option.Set);
                if (option.Goto >= 0) Run(option.Goto, 0);
                else Run(_node, _step + 1);
                return;
        }
        Age++;
        if (_options.Length == 0 && Line is { Ticks: > 0 } line && Age >= line.Ticks) Run(_node, _step + 1);
    }

    private void Apply((string Name, StoryExpression Value)[] values)
    {
        foreach (var (name, value) in values) Story[name] = value.Value(Story);
    }

    private void Run(int node, int step)
    {
        int age = Age;
        // The line stays while the talk moves to its choices, so it keeps its age.
        if (Line != null) age++;
        for (int count = 0; ; count++)
        {
            if (count == MaxStepsPerTick) throw new InvalidOperationException($"The dialogue runs in a circle at '{Dialogue!.Names[node]}' without a line or a choice.");
            var steps = Dialogue!.Steps[node];
            (_node, _step) = (node, step);
            if (step >= steps.Length) break;
            var at = steps[step++];
            if (at.If != null && !at.If.Holds(Story)) continue;
            switch (at)
            {
                case Dialogue.Say say:
                    Line = new(say, _node, _step, Values(say.With));
                    (LineBegan, Age) = (true, 0);
                    // Choices right behind a line show with it, unless the line has a time of its own.
                    if (say.Ticks == 0 && step < steps.Length && steps[step] is Dialogue.Choose { } next
                        && (next.If == null || next.If.Holds(Story)) && Open(next)) _step = step;
                    return;
                case Dialogue.Choose choose:
                    if (!Open(choose)) break;
                    Age = age;
                    return;
                case Dialogue.Set set: Apply(set.Values); break;
                case Dialogue.Raise raise: _events.Add(new(raise.Name, raise.Target)); break;
                case Dialogue.Goto go: (node, step) = (go.Node, 0); break;
                case Dialogue.End: goto Over;
            }
        }
        Over:
        Leave();
        Ended = true;
    }

    private bool Open(Dialogue.Choose choose)
    {
        var options = new List<DialogueOption>();
        int first = -1;
        for (int i = 0; i < choose.Options.Length; i++)
        {
            var option = choose.Options[i];
            bool enabled = option.If == null || option.If.Holds(Story);
            if (enabled && first < 0) first = options.Count;
            if (enabled || option.Locked) options.Add(new(option.Text, i, enabled, Values(option.With)));
        }
        // Nothing to take would leave the player stuck, so the talk goes on instead.
        if (first < 0) return false;
        (_options, Selected) = ([.. options], first);
        return true;
    }

    private (string, TextValue)[] Values(Dialogue.Fill[] with) =>
        [.. with.Select(w => (w.Name, w.Number is { } number ? number.Value(Story) : TextValue.Text(w.Key!)))];

    /// <summary>Everything but the story and the dialogue, for a checkpoint after a tick. Save <see cref="StoryState.Values"/> too.</summary>
    public byte[] Capture()
    {
        using var stream = new MemoryStream();
        using var save = new BinaryWriter(stream);
        save.Write((byte)1);
        save.Write(Talking);
        if (!Talking) return stream.ToArray();
        foreach (int value in new[] { _node, _step, (int)_request, _chosen, Age, Selected, Line?.Node ?? -1, Line?.Step ?? -1 }) save.Write(value);
        if (Line != null) Numbers(Line.Values);
        save.Write(_options.Length);
        foreach (var option in _options)
        {
            save.Write(option.Index);
            save.Write(option.Enabled);
            Numbers(option.Values);
        }
        return stream.ToArray();

        void Numbers(ReadOnlySpan<(string, TextValue Value)> values)
        {
            foreach (var (_, value) in values)
                if (value.IsNumber) save.Write(value.Number);
        }
    }

    /// <summary>
    /// Continue a talk from a capture. Events of that tick were handled before the checkpoint and do not return. Pass the
    /// same dialogue, or null when nobody talked.
    /// </summary>
    public void Restore(Dialogue? dialogue, ReadOnlySpan<byte> save)
    {
        Stop();
        using var read = new BinaryReader(new MemoryStream(save.ToArray()));
        try
        {
            if (read.ReadByte() != 1) throw Broken();
            if (!read.ReadBoolean()) { Dialogue = dialogue; return; }
            var steps = (dialogue ?? throw Broken()).Steps;
            var at = new int[8];
            for (int i = 0; i < at.Length; i++) at[i] = read.ReadInt32();
            DialogueLine? line = null;
            if (at[6] >= 0)
            {
                if (steps[at[6]][at[7]] is not Dialogue.Say say) throw Broken();
                line = new(say, at[6], at[7], Numbers(say.With));
            }
            int count = read.ReadInt32();
            if (count is < 0 or > Dialogue.MaxOptions) throw Broken();
            var options = new DialogueOption[count];
            if (options.Length > 0)
            {
                if (steps[at[0]][at[1]] is not Dialogue.Choose choose) throw Broken();
                for (int i = 0; i < options.Length; i++)
                {
                    int index = read.ReadInt32();
                    bool enabled = read.ReadBoolean();
                    options[i] = new(choose.Options[index].Text, index, enabled, Numbers(choose.Options[index].With));
                }
                if (!options[at[5]].Enabled) throw Broken();
            }
            if (read.BaseStream.Position != save.Length || (uint)at[2] > (uint)Request.Choose || at[2] == (int)Request.Choose && !options[at[3]].Enabled) throw Broken();
            Dialogue = dialogue;
            (_node, _step, _request, _chosen, Age, Selected) = (at[0], at[1], (Request)at[2], at[3], at[4], at[5]);
            (Talking, Line, _options) = (true, line, options);
        }
        catch (Exception e) when (e is EndOfStreamException or IndexOutOfRangeException or OverflowException) { throw Broken(); }

        (string, TextValue)[] Numbers(Dialogue.Fill[] with)
        {
            var values = new (string, TextValue)[with.Length];
            for (int i = 0; i < values.Length; i++) values[i] = (with[i].Name, with[i].Number != null ? read.ReadInt64() : TextValue.Text(with[i].Key!));
            return values;
        }

        static InvalidDataException Broken() => new("The saved talk does not fit this dialogue.");
    }
}
