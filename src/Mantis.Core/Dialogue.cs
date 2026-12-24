using System.Text.Json;

namespace Mantis.Core;

/// <summary>
/// A written conversation: nodes of steps that say lines, offer choices, change variables and raise events. It holds keys
/// of texts and no words, so it is the same in every language. It never changes, so keep it in a static field and play it
/// with a <see cref="DialogueRunner"/>. See docs/dialogue.md for the file format.
/// </summary>
public sealed class Dialogue
{
    private const int MaxSteps = 65536;
    internal const int MaxOptions = 32;

    internal sealed record Fill(string Name, StoryExpression? Number, string? Key);
    internal abstract record Step(StoryExpression? If);
    internal sealed record Say(StoryExpression? If, string Text, string? Speaker, string? SpeakerText, Fill[] With, string? Voice, int Ticks) : Step(If);
    internal sealed record Option(StoryExpression? If, string Text, Fill[] With, bool Locked, (string Name, StoryExpression Value)[] Set, int Goto);
    internal sealed record Choose(StoryExpression? If, Option[] Options) : Step(If);
    internal sealed record Set(StoryExpression? If, (string Name, StoryExpression Value)[] Values) : Step(If);
    internal sealed record Raise(StoryExpression? If, string Name, string? Target) : Step(If);
    internal sealed record Goto(StoryExpression? If, int Node) : Step(If);
    internal sealed record End(StoryExpression? If) : Step(If);

    internal readonly string[] Names;
    internal readonly Step[][] Steps;
    internal readonly int Start;

    private Dialogue(string[] names, Step[][] steps, int start, string[] variables)
    {
        (Names, Steps, Start) = (names, steps, start);
        Nodes = Array.AsReadOnly(names);
        Variables = Array.AsReadOnly(variables);
    }

    /// <summary>The names of the nodes in the order of the file. A talk can start at any of them.</summary>
    public IReadOnlyList<string> Nodes { get; }
    /// <summary>The variables of a <see cref="StoryState"/> that this dialogue may read and set.</summary>
    public IReadOnlyList<string> Variables { get; }

    /// <summary>Every text it uses, the placeholders it fills and the place, for <see cref="TextCatalog.Check(Dialogue)"/>.</summary>
    internal IEnumerable<(string Key, string[] Filled, string Where)> Texts
    {
        get
        {
            for (int n = 0; n < Steps.Length; n++)
                for (int i = 0; i < Steps[n].Length; i++)
                {
                    string where = Where(Names[n], i);
                    if (Steps[n][i] is Say say)
                    {
                        if (say.SpeakerText != null) yield return (say.SpeakerText, [], where);
                        foreach (var text in Used(say.Text, say.With)) yield return text;
                    }
                    else if (Steps[n][i] is Choose choose)
                        foreach (var option in choose.Options)
                            foreach (var text in Used(option.Text, option.With)) yield return text;

                    IEnumerable<(string, string[], string)> Used(string key, Fill[] with)
                    {
                        yield return (key, [.. with.Select(static w => w.Name)], where);
                        foreach (var fill in with)
                            if (fill.Key != null) yield return (fill.Key, [], where);
                    }
                }
        }
    }

    private static string Where(string node, int step) => $"step {step + 1} of '{node}'";

    /// <summary>Read and check a dialogue. Throws InvalidDataException naming the node and the step.</summary>
    public static Dialogue Load(Stream input) => StoryJson.Read(input, Read);

    private static Dialogue Read(JsonElement root)
    {
        string? start = null;
        var variables = new List<string>();
        var known = new HashSet<string>(StringComparer.Ordinal);
        var speakers = new Dictionary<string, string>(StringComparer.Ordinal);
        JsonElement nodes = default;
        foreach (var setting in StoryJson.Object(root, "the dialogue"))
            switch (setting.Name)
            {
                case "start": start = StoryJson.Name(setting.Value, "'start'"); break;
                case "variables":
                    foreach (var item in StoryJson.List(setting.Value, "'variables'"))
                    {
                        string name = StoryJson.Text(item, "'variables'");
                        if (!StoryExpression.ValidName(name)) throw new InvalidDataException($"Invalid variable '{name}'. Start with a letter and use letters, digits, _ and dots.");
                        if (!known.Add(name)) throw new InvalidDataException($"The variable '{name}' appears twice.");
                        variables.Add(name);
                    }
                    break;
                case "speakers":
                    foreach (var speaker in StoryJson.Object(setting.Value, "'speakers'"))
                        speakers.Add(speaker.Name, StoryJson.Name(speaker.Value, $"speaker '{speaker.Name}'"));
                    break;
                case "nodes": nodes = setting.Value; break;
                default: throw new InvalidDataException($"Unknown setting '{setting.Name}'. Expected start, variables, speakers or nodes.");
            }
        string[] names = [.. StoryJson.Object(nodes, "'nodes'").Select(static n => n.Name)];
        if (names.Length == 0) throw new InvalidDataException("A dialogue needs at least one node.");
        var index = names.Select(static (name, i) => (name, i)).ToDictionary(static n => n.name, static n => n.i, StringComparer.Ordinal);
        var steps = new Step[names.Length][];
        int count = 0;
        foreach (var node in nodes.EnumerateObject())
        {
            var list = new List<Step>();
            foreach (var step in StoryJson.List(node.Value, $"node '{node.Name}'"))
            {
                if (++count > MaxSteps) throw new InvalidDataException($"A dialogue is limited to {MaxSteps} steps.");
                list.Add(ReadStep(step, Where(node.Name, list.Count)));
            }
            steps[index[node.Name]] = [.. list];
        }
        return new(names, steps, start == null ? 0 : Node(start, "'start'"), [.. variables]);

        int Node(string name, string where) =>
            index.TryGetValue(name, out int i) ? i : throw new InvalidDataException($"There is no node '{name}', which {where} goes to.");

        StoryExpression Expression(JsonElement value, string where) =>
            value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out long number) ? StoryExpression.Of(number)
            : value.ValueKind == JsonValueKind.String ? StoryExpression.Parse(value.GetString()!, known, where)
            : throw new InvalidDataException($"Expected a whole number or an expression in {where}.");

        (string, StoryExpression)[] Sets(JsonElement value, string where) => [.. StoryJson.Object(value, where).Select(p =>
            known.Contains(p.Name) ? (p.Name, Expression(p.Value, where)) : throw new InvalidDataException($"'{p.Name}' is not in 'variables' in {where}."))];

        // A number, or { "text": key } for another text.
        Fill[] Fills(JsonElement value, string where) => [.. StoryJson.Object(value, where).Select(p =>
            p.Value.ValueKind != JsonValueKind.Object ? new Fill(p.Name, Expression(p.Value, where), null)
            : p.Value.EnumerateObject().ToArray() is [{ Name: "text" } text] ? new Fill(p.Name, null, StoryJson.Name(text.Value, where))
            : throw new InvalidDataException($"Expected {{ \"text\": key }} for '{p.Name}' in {where}."))];

        Step ReadStep(JsonElement value, string where)
        {
            var has = StoryJson.Object(value, where).ToDictionary(static p => p.Name, static p => p.Value, StringComparer.Ordinal);
            StoryExpression? when = has.Remove("if", out var test) ? Expression(test, where) : null;
            string[] kinds = [.. has.Keys.Where(static k => k is "say" or "choose" or "set" or "event" or "goto" or "end")];
            if (kinds.Length != 1) throw new InvalidDataException($"Expected one of say, choose, set, event, goto or end in {where}.");
            has.Remove(kinds[0], out var main);
            Step step;
            switch (kinds[0])
            {
                case "say":
                    string? by = has.Remove("by", out var speaker) ? StoryJson.Name(speaker, where) : null, name = null;
                    if (by != null && !speakers.TryGetValue(by, out name)) throw new InvalidDataException($"'{by}' is not in 'speakers' in {where}.");
                    int ticks = 0;
                    if (has.Remove("ticks", out var hold) && !(hold.ValueKind == JsonValueKind.Number && hold.TryGetInt32(out ticks) && ticks > 0))
                        throw new InvalidDataException($"Expected 'ticks' of 1 or more in {where}.");
                    step = new Say(when, StoryJson.Name(main, where), by, name, has.Remove("with", out var with) ? Fills(with, where) : [],
                        has.Remove("voice", out var voice) ? StoryJson.Name(voice, where) : null, ticks);
                    break;
                case "choose":
                    var options = StoryJson.List(main, where).Select(o => ReadOption(o, where)).ToArray();
                    if (options.Length is 0 or > MaxOptions) throw new InvalidDataException($"Expected 1 to {MaxOptions} choices in {where}.");
                    step = new Choose(when, options);
                    break;
                case "set": step = new Set(when, Sets(main, where)); break;
                case "event":
                    step = new Raise(when, StoryJson.Name(main, where), has.Remove("target", out var target) ? StoryJson.Name(target, where) : null);
                    break;
                case "goto": step = new Goto(when, Node(StoryJson.Name(main, where), where)); break;
                default:
                    if (main.ValueKind != JsonValueKind.True) throw new InvalidDataException($"Expected \"end\": true in {where}.");
                    step = new End(when);
                    break;
            }
            return has.Count == 0 ? step : throw new InvalidDataException($"Unknown setting '{has.Keys.First()}' in {where}.");
        }

        Option ReadOption(JsonElement value, string where)
        {
            string? text = null;
            StoryExpression? when = null;
            Fill[] with = [];
            (string, StoryExpression)[] set = [];
            bool locked = false;
            int go = -1;
            foreach (var p in StoryJson.Object(value, $"a choice of {where}"))
                switch (p.Name)
                {
                    case "text": text = StoryJson.Name(p.Value, where); break;
                    case "if": when = Expression(p.Value, where); break;
                    case "with": with = Fills(p.Value, where); break;
                    case "set": set = Sets(p.Value, where); break;
                    case "goto": go = Node(StoryJson.Name(p.Value, where), where); break;
                    case "locked" when p.Value.ValueKind is JsonValueKind.True or JsonValueKind.False: locked = p.Value.GetBoolean(); break;
                    default: throw new InvalidDataException($"Invalid setting '{p.Name}' for a choice in {where}. Expected text, if, locked, with, set or goto.");
                }
            return new(when, text ?? throw new InvalidDataException($"A choice in {where} needs a 'text'."), with, locked, set, go);
        }
    }
}
