#:property PublishAot=false
#:property AssemblyName=play
#:property CreateHardLinksForCopyAdditionalFilesIfPossible=true
#:project ../Game.csproj
// While the page before a chapter is read, another game goes ahead through its beats, see ProjectGame.Ahead. This plays a chapter with and without that and compares every tick,
// because nobody may notice that somebody was there. And it says how long the page takes for it and which steps are so long that the page stands still.
//   dotnet run samples/Madness/Art/ahead.cs -c Release -- [CHAPTER[:BEAT]] [TICKS]
// With 0 ticks it lists everything in the world and its places that is not as it was, which finds more than a played chapter does. What is only built later may be there already.
using System.Collections; using System.Diagnostics; using System.Reflection; using Mantis.Game; using MantisProject;
string stage = args.Length > 0 ? args[0] : "south"; int ticks = args.Length > 1 ? int.Parse(args[1]) : 4000; const float Wide = 16f / 9;
if (ticks == 0) { var one = Begin(false); var two = Begin(true); int found = Differs(one.World, two.World); Console.WriteLine($"{stage}: {found} things are different"); return found > 0 ? 1 : 0; }

var plain = Play(false); var after = Play(true); int same = 0; while (same < plain.Count && same < after.Count && plain[same].Print == after[same].Print) same++;
if (same < Math.Max(plain.Count, after.Count)) { Console.WriteLine($"{stage}: DIFFERENT from tick {same + 1} on\n  without {(same < plain.Count ? plain[same].Text : "over")}\n  with    {(same < after.Count ? after[same].Text : "over")}"); return 1; }
Console.WriteLine($"{stage}: the same for {same} ticks"); return 0;

// Goes through all that hangs on two objects and prints the fields that are not the same.
static int Differs(object first, object second)
{
    int found = 0; var seen = new HashSet<object>(ReferenceEqualityComparer.Instance); var next = new Queue<(object?, object?, string)>(); next.Enqueue((first, second, "world")); var told = new HashSet<string>();
    void Tell(string path, object? a, object? b) { string what = System.Text.RegularExpressions.Regex.Replace(path, @"\[\d+\]", "[]"); if (told.Add(what)) { found++; if (found <= 150) Console.WriteLine($"  {path}: {Short(a)} -> {Short(b)}"); } }
    static string Short(object? x) { string s = x?.ToString() ?? "null"; return s.Length > 60 ? s[..60] : s; }
    while (next.TryDequeue(out var pair))
    {
        var (a, b, path) = pair; if (a == null && b == null) continue; if (a == null || b == null) { if (a != null || b is not (Mantis.Rendering.Mesh or Array) && !b!.GetType().Namespace!.StartsWith("Mantis.Rendering")) Tell(path, a, b); continue; }
        var type = a.GetType(); if (type != b.GetType()) { Tell(path, type.Name, b.GetType().Name); continue; }
        if (type.IsPrimitive || type.IsEnum || a is string or decimal) { if (!a.Equals(b)) Tell(path, a, b); continue; }
        if (a is Delegate or Type or Task or System.Threading.Thread or Stopwatch || type.Namespace is { } space && (space.StartsWith("Mantis.Rendering") || space.StartsWith("Mantis.Game") || space.StartsWith("System.Threading") || space.StartsWith("System.Reflection"))) continue;
        if (!type.IsValueType && !seen.Add(a)) continue;
        if (a is Array xs) { var ys = (Array)b; if (xs.Length != ys.Length) { Tell(path + ".Length", xs.Length, ys.Length); continue; } if (type.GetElementType()!.IsPrimitive) { for (int i = 0; i < xs.Length; i++) if (!Equals(xs.GetValue(xs.Rank == 1 ? [i] : Where(xs, i)), ys.GetValue(xs.Rank == 1 ? [i] : Where(xs, i)))) { Tell($"{path}[{i}]", xs.GetValue(xs.Rank == 1 ? [i] : Where(xs, i)), ys.GetValue(xs.Rank == 1 ? [i] : Where(xs, i))); break; } continue; } int n = 0; var those = ys.GetEnumerator(); foreach (object? x in xs) { those.MoveNext(); if (n++ > 3000) break; next.Enqueue((x, those.Current, $"{path}[{n - 1}]")); } continue; }
        if (a is ICollection these && (a is IDictionary || a is IList)) { var others = (ICollection)b; if (these.Count != others.Count) { Tell(path + ".Count", $"{these.Count} {these.Cast<object>().LastOrDefault()}", $"{others.Count} {others.Cast<object>().LastOrDefault()}"); continue; } if (a is IDictionary) { foreach (DictionaryEntry e in (IDictionary)a) { var d = (IDictionary)b; if (d.Contains(e.Key)) next.Enqueue((e.Value, d[e.Key], $"{path}[{Short(e.Key)}]")); } continue; } int n = 0; var those = others.GetEnumerator(); foreach (object? x in these) { those.MoveNext(); if (n++ > 3000) break; next.Enqueue((x, those.Current, $"{path}[{n - 1}]")); } continue; }
        for (var t = type; t != null && t != typeof(object); t = t.BaseType) foreach (var field in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)) if (field.Name is not ("_version" or "_fastModMultiplier" or "_freeList" or "_freeCount" or "_head" or "_tail" or "_buckets" or "_patch" or "_asked" or "Changed" or "_from" or "_shade" or "_shaded" or "_near" or "Looks" or "Cues") && !(type.IsGenericType && type.Namespace == "System.Collections.Generic" && field.Name == "_entries" || type.Namespace == "System.Collections.Concurrent")) next.Enqueue((field.GetValue(a), field.GetValue(b), $"{path}.{(field.Name.StartsWith('<') ? field.Name[1..field.Name.IndexOf('>')] : field.Name)}"));
    }
    return found;
    static int[] Where(Array all, int i) { var at = new int[all.Rank]; for (int d = all.Rank - 1; d >= 0; d--) { at[d] = i % all.GetLength(d); i /= all.GetLength(d); } return at; }
}

List<(int Print, string Text)> Play(bool looks) => Seen(Begin(looks));

ProjectGame Begin(bool looks)
{
    var game = new ProjectGame { Alone = true }; var session = new GameSession(game, 0); game.Journey.Reset(stage); foreach (float _ in game.Loading()) { }
    game.Draw(true, Wide, 0, .5f);
    if (looks)
    {
        var clock = Stopwatch.StartNew(); var steps = new List<(double Ms, string What)>(); int pictures = 0; double all = 0;
        // A page of its own is drawn between the steps. Here that is a frame of sixty in a second at most.
        do
        {
            var one = Stopwatch.StartNew(); game.Draw(true, Wide, 0, .5f); double drew = one.Elapsed.TotalMilliseconds; one.Restart(); game.Ahead(true, Wide, out var look); double ms = one.Elapsed.TotalMilliseconds; all += ms + drew; steps.Add((ms, look == null ? "ticks" : $"picture {++pictures}"));
        } while (game.Waiting && clock.Elapsed.TotalSeconds < 120);
        Console.WriteLine($"{stage}: {pictures} pictures in {steps.Count} steps, {all / 1000:0.0} s; longest {string.Join(", ", steps.OrderByDescending(s => s.Ms).Take(8).Select(s => $"{s.Ms:0} ({s.What})"))}");
        clock.Restart(); game.Draw(true, Wide, 0, .5f); Console.WriteLine($"{stage}: the first picture after it takes {clock.Elapsed.TotalMilliseconds:0} ms");
    }
    return game;
}

List<(int Print, string Text)> Seen(ProjectGame game)
{
    var seen = new List<(int, string)>(); var world = game.World;
    for (int i = 0; i < ticks && game.World.Chapter.Name == stage.Split(':')[0]; i++)
    {
        game.StepCommand(game.Journey.Guide()); var h = world.Hero.Feet; string text = $"{world.Beat.Name} {world.Tick} {game.Journey.Phase} hero {h.X:R} {h.Y:R} {h.Z:R} {world.Hero.Yaw:R} {world.Role.GetType().Name} {world.Goal?.Text} {world.Talk.Now?.Id} cues {string.Join(',', world.Cues.Select(c => c.Name))} beings {string.Join(' ', world.Beings.Select(b => $"{b.GetType().Name}{b.Feet.X:R}/{b.Feet.Z:R}"))}";
        seen.Add((string.GetHashCode(text, StringComparison.Ordinal), text));
    }
    return seen;
}
