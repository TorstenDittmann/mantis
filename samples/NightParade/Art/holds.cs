#!/usr/bin/env dotnet
// Goes along roads of the island as journey.cs does, collects what nobody holds, and tells who holds the rest: every static field of the game and the engine, with the bytes that hang on it and on none before it.
// Usage: dotnet run -c Release --file samples/NightParade/Art/holds.cs -- [first road] [last road] [hour] [Type.Field ...]: with names, or "game", also what hangs below each of these
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Reflection;
using System.Runtime.CompilerServices;
using MantisProject;
using MantisProject.Island;

int from = args.Length > 0 ? int.Parse(args[0]) : 4, to = args.Length > 1 ? int.Parse(args[1]) : from; string hour = args.Length > 2 ? args[2] : "10"; var c = System.Globalization.CultureInfo.InvariantCulture; ProjectGame? game = null;
Console.WriteLine($"before anything {Alive()} MB"); { var first = new ProjectGame(); first.Reset(); foreach (float _ in first.Loading()) { } foreach (var _ in first.Looks(true, 16 / 9f)) { } } Console.WriteLine($"behind the loading bar {Alive()} MB");
for (int r = from; r <= to; r++)
{
    var bed = Isle.Beds.ElementAt(r).ToArray(); game = new ProjectGame { Staged = string.Create(c, $"at:{bed[0].X:F1},{bed[0].Z:F1},0@{hour}") }; game.Reset(); game.StepCommand(new(Held: Mantis.Game.PlayerButtons.Jump, Pressed: Mantis.Game.PlayerButtons.Jump)); var p = Ground.On(bed[0]);
    for (int k = 1, n = 0; k < bed.Length; k++) while (Exact.Far(Exact.Flat(p), Exact.Flat(bed[k])) > .3f)
    {
        var on = Exact.Unit(Exact.Flat(bed[k] - p)); p = Ground.On(p + Exact.Scale(on, MathF.Min(.25f, Exact.Far(Exact.Flat(p), Exact.Flat(bed[k]))))); game.Hunter.FeetBefore = game.Hunter.Feet = p; game.Hunter.Yaw = MathF.Atan2(-on.X, -on.Z); game.StepCommand(default); if (++n % 6 == 0) { game.DrawFrame(true, 16 / 9f, 0, .5f); Thread.Sleep(6); }
    }
    // What is let go after a while needs that while.
    for (var rests = System.Diagnostics.Stopwatch.StartNew(); rests.Elapsed.TotalSeconds < 55;) { game.StepCommand(default); game.DrawFrame(true, 16 / 9f, 0, .5f); Thread.Sleep(12); } Console.WriteLine($"after road {r}: {Alive()} MB");
}
var seen = new HashSet<object>(ReferenceEqualityComparer.Instance); var sums = new List<(long Bytes, string Who)>(); var fields = new Dictionary<Type, FieldInfo[]>(); var plain = new Dictionary<Type, bool>();
foreach (var asm in AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name is { } n && (n.StartsWith("Mantis") || n == "rounds" || n == "Game" || a == typeof(ProjectGame).Assembly)).OrderBy(a => a == typeof(ProjectGame).Assembly ? 0 : 1))
    foreach (var type in Types(asm)) if (!type.ContainsGenericParameters) foreach (var f in type.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly)) if (!f.IsLiteral && !Plain(f.FieldType)) { object? held; try { held = f.GetValue(null); } catch { continue; } if (held != null) sums.Add((Weigh(held), type.FullName + "." + f.Name)); }
sums.Add((Weigh(game!), "the game that runs")); Console.WriteLine($"found {sums.Sum(s => s.Bytes) >> 20} MB of {Alive()} MB"); foreach (var (bytes, who) in sums.OrderByDescending(s => s.Bytes).Take(45)) Console.WriteLine($"{bytes / 1048576.0,8:F1} MB  {who}");
foreach (var g in sums.GroupBy(s => string.Join('.', s.Who.Split('.').Take(2))).OrderByDescending(g => g.Sum(s => s.Bytes)).Take(14)) Console.WriteLine($"{g.Sum(s => s.Bytes) >> 20,6} MB  {g.Key}");

// What hangs below one of them, two steps down, each thing at the first that leads to it.
foreach (string name in args.Skip(3))
{
    int dot = name.LastIndexOf('.'); object? top = name == "game" ? game : AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name[..dot])).FirstOrDefault(t => t != null)?.GetField(name[(dot + 1)..], BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(null); if (top == null) { Console.WriteLine($"no {name}"); continue; }
    seen.Clear(); var parts = new List<(long Bytes, string Who)>(); seen.Add(top); foreach (var (way, below) in Below(top)) { if (below is string or Array || !seen.Add(below)) { seen.Remove(below); parts.Add((Weigh(below), way)); continue; } foreach (var (next, last) in Below(below)) parts.Add((Weigh(last), way + "." + next)); }
    Console.WriteLine($"below {name}: {parts.Sum(q => q.Bytes) >> 20} MB"); foreach (var (bytes, who) in parts.GroupBy(q => q.Who).Select(g => (g.Sum(q => q.Bytes), g.Key)).OrderByDescending(q => q.Item1).Take(16)) Console.WriteLine($"{bytes / 1048576.0,8:F1} MB  {who}");
}
IEnumerable<(string, object)> Below(object o) { for (var b = o.GetType(); b != null && b != typeof(object); b = b.BaseType) foreach (var f in b.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly)) if (!Plain(f.FieldType) && !f.FieldType.IsByRefLike && f.GetValue(o) is { } v) yield return (f.Name, v); }

static long Alive() { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); return GC.GetTotalMemory(true) >> 20; }
static Type[] Types(Assembly a) { try { return a.GetTypes(); } catch (ReflectionTypeLoadException e) { return [.. e.Types.OfType<Type>()]; } }
bool Plain(Type t) { if (t.IsPrimitive || t.IsEnum || t.IsPointer) return true; if (!t.IsValueType) return false; if (plain.TryGetValue(t, out bool is_)) return is_; plain[t] = true; bool all = t.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).All(f => Plain(f.FieldType)); return plain[t] = all; }
static int Size(Type t) => (int)typeof(Unsafe).GetMethod("SizeOf")!.MakeGenericMethod(t).Invoke(null, null)!;
long Weigh(object root)
{
    long bytes = 0; var todo = new Stack<object>(); todo.Push(root);
    while (todo.TryPop(out var o))
    {
        var t = o.GetType(); if (t.IsPointer || o is Pointer or Type or Assembly or MemberInfo or Thread || !t.IsValueType && !seen.Add(o)) continue;
        if (o is string s) { bytes += 22 + s.Length * 2; continue; }
        if (o is Array a) { var e = t.GetElementType()!; if (Plain(e)) { bytes += 24 + a.LongLength * Size(e); continue; } bytes += 24 + a.LongLength * (e.IsValueType ? Size(e) : 8); if (e.IsValueType && a.Length > 4_000_000) continue; foreach (var x in a) if (x != null) todo.Push(x); continue; }
        if (!t.IsValueType) bytes += 24;
        // A weak table is asked like a list.
        if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(ConditionalWeakTable<,>)) { foreach (var pair in (System.Collections.IEnumerable)o) { var v = pair.GetType().GetProperty("Value")!.GetValue(pair); if (v != null) todo.Push(v); } continue; }
        if (!fields.TryGetValue(t, out var all)) { var list = new List<FieldInfo>(); for (var b = t; b != null && b != typeof(object); b = b.BaseType) list.AddRange(b.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly)); fields[t] = all = [.. list]; }
        foreach (var f in all) { if (Plain(f.FieldType)) { if (!t.IsValueType) bytes += 8; continue; } if (f.FieldType.IsByRefLike) continue; var v = f.GetValue(o); if (v != null) todo.Push(v); }
    }
    return bytes;
}
