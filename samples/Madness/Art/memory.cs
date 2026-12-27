#!/usr/bin/env dotnet
// How much memory each chapter holds after its beats were shown, and how much of that belongs to chapters before it. A page has 2 GB for everything.
// MAD_WHO=1 names after each chapter who still holds the largest arrays: the shortest way to each from the game or a static field, without the pictures of materials, of which a page only keeps small ones.
// Usage: MAD_LIGHT=1 dotnet run samples/Madness/Art/memory.cs -c Release [-- south print ...]     Give one name alone to see a chapter in a fresh game.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../Game.csproj
using System.Reflection; using Mantis.Game; using MantisProject;
const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
var game = new ProjectGame { Alone = true }; var session = new GameSession(game, 0); game.Output = new(320, 180); var held = typeof(ProjectGame).GetField("_journey", All)!.GetValue(game)!; var kind = held.GetType();
var open = kind.GetMethods(All).First(m => m.Name == "Reset" && m.GetParameters().FirstOrDefault()?.ParameterType == typeof(string)); var guide = kind.GetMethod("Guide", All)!;
foreach (string name in args.Length > 0 ? args : [.. Book.All.Select(c => c.Name)])
{
    open.Invoke(held, [name]); long left = Held(); foreach (float _ in game.Loading()) { } long loaded = Held(), most = loaded;
    foreach (var beat in (System.Collections.IEnumerable)kind.GetMethod("Rehearse", All, [typeof(bool)])!.Invoke(held, [true])!) { for (int look = 0; look < 3; look++) { if (look == 1) game.World.Chapter.Rehearse(game.World); for (int t = 0; t < 45; t++) game.StepCommand((PlayerCommand)guide.Invoke(held, null)!); game.Draw(true, 16f / 9, 0, 1); } most = Math.Max(most, Held()); }
    Console.WriteLine($"{name,-9} {left,5} MB when it begins, {loaded,5} MB loaded, {most,5} MB at most in its beats"); if (Environment.GetEnvironmentVariable("MAD_WHO") == "1") Who(game);
}
// To look at it from outside, with a heap viewer.
if (int.TryParse(Environment.GetEnvironmentVariable("MAD_HOLD"), out int seconds)) { Console.WriteLine($"holding {Environment.ProcessId}"); Thread.Sleep(seconds * 1000); GC.KeepAlive(session); }
static long Held() { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); return GC.GetTotalMemory(true) >> 20; }

static void Who(object root)
{
    var seen = new Dictionary<object, (object? From, string By)>(ReferenceEqualityComparer.Instance); var open = new Queue<object>(); var held = new List<(long Bytes, object Array)>(); GC.Collect();
    void See(object? it, object? from, string by) { if (it == null || it is Type or Assembly or MemberInfo or string or System.Reflection.Pointer || it.GetType().IsPrimitive || !it.GetType().IsValueType && !seen.TryAdd(it, (from, by))) return; if (it.GetType().IsValueType) { Inside(it, from, by); return; } open.Enqueue(it); }
    void Inside(object it, object? from, string by) { for (var t = it.GetType(); t != null && t != typeof(object); t = t.BaseType) foreach (var f in t.GetFields(All | BindingFlags.DeclaredOnly)) if (!f.IsStatic && !f.FieldType.IsPrimitive && !f.FieldType.IsPointer && !f.FieldType.IsEnum && !f.FieldType.IsByRefLike) { object? value; try { value = f.GetValue(it); } catch { continue; } See(value, it.GetType().IsValueType ? from : it, (it.GetType().IsValueType ? by + "." : t.Name + ".") + f.Name); } }
    See(root, null, "game"); foreach (var type in AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name is "Game" || a.GetName().Name!.StartsWith("Mantis")).SelectMany(a => a.GetTypes()).Where(t => !t.ContainsGenericParameters)) foreach (var f in type.GetFields(All | BindingFlags.DeclaredOnly)) if (f.IsStatic && !f.IsLiteral && !f.FieldType.IsPrimitive && !f.FieldType.IsByRefLike && !f.FieldType.IsPointer) try { See(f.GetValue(null), null, type.Name + "." + f.Name); } catch { }
    while (open.TryDequeue(out var it))
    {
        if (it is Array array) { var of = it.GetType().GetElementType()!; if (array.Length > 0 && of.IsValueType) { long bytes = (long)array.Length * System.Runtime.InteropServices.Marshal.ReadInt16(of.TypeHandle.Value == 0 ? 0 : it.GetType().TypeHandle.Value); held.Add((bytes, it)); if (of.IsPrimitive || of.Namespace == "System.Numerics" || !of.GetFields(All).Any(f => !f.IsStatic && !f.FieldType.IsPrimitive && !f.FieldType.IsEnum)) continue; } if (array.Length < 200000) foreach (object? one in array) See(one, it, "[]"); }
        else Inside(it, null, "");
    }
    var sum = held.Sum(h => h.Bytes); held.RemoveAll(h => Path(h.Array).Contains("PreparedTexture")); foreach (var group in held.Select(h => (h.Bytes, Way: Path(h.Array), Kind: h.Array.GetType().Name)).GroupBy(h => h.Way + " " + h.Kind).Select(g => (Bytes: g.Sum(x => x.Bytes), Count: g.Count(), g.Key)).OrderByDescending(g => g.Bytes).Take(45)) Console.WriteLine($"{group.Bytes / 1048576f,7:0.0} MB in {group.Count,5}  {group.Key}");
    Console.WriteLine($"{held.Sum(h => h.Bytes) >> 20} MB found, and {sum - held.Sum(h => h.Bytes) >> 20} MB of pictures, {GC.GetTotalMemory(true) >> 20} MB held");
    string Path(object it) { var steps = new List<string>(); for (object? at = it; at != null && steps.Count < 14; (at, _) = (seen[at].From, 0)) steps.Add(seen[at].By); steps.Reverse(); return string.Join(" > ", steps.Where(x => x != "[]")); }
}
