#!/usr/bin/env dotnet
// What the things of this folder cost the processor for one frame, without a graphics card: milliseconds and kilobytes of each place, each being and the role.
// "keeps" says what the places of this folder hold in memory after they are built.
// CHAPTER[:BEAT] heap  says who holds the memory after the curtain: each place, then what is kept in static fields, with the largest of its arrays.
// Usage: dotnet run samples/Madness/Art/flight/cost.cs -c Release -- CHAPTER[:BEAT] [SECONDS=10]
#:property PublishAot=false
#:property AssemblyName=flights
#:project ../../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../../Game.csproj
using System.Diagnostics; using System.Reflection; using Mantis.Game; using Mantis.Rendering; using MantisProject;
const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; int seconds = args.Length > 1 && int.TryParse(args[1], out int given) ? given : 10;
if (args[0] == "keeps")
{
    long Now() { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); return GC.GetTotalMemory(true); }
    var held = new List<Place>(); long was = Now(); void Say(string name) { long now = Now(); Console.WriteLine($"{(now - was) / 1048576.0,8:0.0} MB  {name}"); was = now; }
    foreach (float _ in RangeLight.Steps()) { } Say("the light of the range"); foreach (var place in (Place[])[new Cliffs(), new Tempest(), new Hut(), new Shelf(Flights.Middle), new Parked(default)]) { foreach (float _ in place.Load(null!)) { } held.Add(place); Say(place.GetType().Name); }
    GC.KeepAlive(held); return;
}
var game = new ProjectGame { Alone = true }; var session = new GameSession(game, 0); game.Output = new(1280, 720); var journey = (Journey)typeof(ProjectGame).GetField("_journey", All)!.GetValue(game)!; var world = (World)typeof(ProjectGame).GetField("_world", All)!.GetValue(game)!;
journey.Reset(args[0]); foreach (float _ in game.Loading()) { }
GC.Collect(); Console.WriteLine($"{GC.GetTotalMemory(true) / 1048576.0,8:0} MB after the curtain"); if (args.Length > 1 && args[1] == "heap") { Heap.Walk(world.Level.Places.Select(p => (p.GetType().Name, (object)p)).Append(("the level", world.Level)).Append(("the world", world)).Append(("the game", game))); return; }
Scene scene = null!; for (int t = 0; t < seconds * 60; t++) { game.StepCommand(journey.Guide()); if (t > seconds * 60 - 40) scene = game.Draw(true, 16f / 9, .5f, 1); }
void Cost(string name, Action<Sight> draw)
{
    var sight = new Sight(world.Hero.Eye, world.Hero.Forward, world.Tick + .5f, .5f, []); for (int i = 0; i < 30; i++) draw(sight);
    long bytes = GC.GetAllocatedBytesForCurrentThread(); var watch = Stopwatch.StartNew(); for (int i = 0; i < 60; i++) draw(sight); Console.WriteLine($"{watch.Elapsed.TotalMilliseconds / 60,8:0.00} ms {(GC.GetAllocatedBytesForCurrentThread() - bytes) / 60 / 1024,7} kB  {name}");
}
foreach (var place in world.Level.Places) Cost(place.GetType().Name, s => place.Draw(scene, world, s)); foreach (var being in world.Beings.ToArray()) Cost(being.GetType().Name + " " + being.Id, s => being.Draw(scene, world, s)); Cost("the role, " + world.Role.GetType().Name, s => world.Role.Draw(scene, world, s));
{ var watch = Stopwatch.StartNew(); long bytes = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 60; i++) game.Draw(true, 16f / 9, .5f, 1); Console.WriteLine($"{watch.Elapsed.TotalMilliseconds / 60,8:0.00} ms {(GC.GetAllocatedBytesForCurrentThread() - bytes) / 60 / 1024,7} kB  the whole picture"); }
{ var watch = Stopwatch.StartNew(); long bytes = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 60; i++) game.StepCommand(journey.Guide()); Console.WriteLine($"{watch.Elapsed.TotalMilliseconds / 60,8:0.00} ms {(GC.GetAllocatedBytesForCurrentThread() - bytes) / 60 / 1024,7} kB  one tick"); }

/// <summary>Follows every reference and counts bytes. What two things share belongs to the first of them.</summary>
static class Heap
{
    private static readonly HashSet<object> Seen = new(ReferenceEqualityComparer.Instance); private static readonly Dictionary<Type, FieldInfo[]> Kinds = [];
    private static FieldInfo[] Fields(Type t) { if (Kinds.TryGetValue(t, out var known)) return known; var all = new List<FieldInfo>(); for (var b = t; b != null; b = b.BaseType) all.AddRange(b.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Where(f => Holds(f.FieldType))); return Kinds[t] = [.. all]; }
    private static readonly Dictionary<Type, bool> Refs = [];
    private static bool Holds(Type t) { if (t.IsPointer || t.IsByRef || t.IsPrimitive || t.IsEnum) return false; if (!t.IsValueType) return true; if (Refs.TryGetValue(t, out bool r)) return r; if (t.IsByRefLike) return Refs[t] = false; Refs[t] = false; return Refs[t] = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Any(f => Holds(f.FieldType)); }
    private static long Count(object root, string path, Dictionary<string, long> large)
    {
        long sum = 0; var todo = new Stack<(object, string)>(); todo.Push((root, path)); while (todo.Count > 0)
        {
            var (o, way) = todo.Pop(); var t = o.GetType(); if (o is Type or MemberInfo or Assembly or Thread or Pointer) continue; if (!t.IsValueType && !Seen.Add(o)) continue;
            if (o is string text) { sum += 22 + 2 * text.Length; continue; }
            if (o is Array a)
            {
                var e = t.GetElementType()!; long size = e.IsValueType ? System.Runtime.InteropServices.Marshal.SizeOf(Array.CreateInstance(e, 1).GetValue(0)! is var one && !e.IsGenericType && !e.IsEnum && !Holds(e) ? one : 0) : 8; if (e.IsValueType && Holds(e)) size = 32; long bytes = size * a.LongLength; sum += bytes; string key = way + " " + e.Name + "[]"; large[key] = large.GetValueOrDefault(key) + bytes;
                if (Holds(e)) foreach (var x in a) if (x != null) todo.Push((x, way)); continue;
            }
            if (!t.IsValueType) sum += 24; foreach (var f in Fields(t)) { object? x; try { x = f.GetValue(o); } catch { continue; } if (x != null) todo.Push((x, way.Count(c => c == '.') < 3 && !t.IsValueType && !f.Name.StartsWith("<Shading") ? way + "." + f.Name.Trim('_') : way)); }
        }
        return sum;
    }
    private static void Say(string name, long bytes, Dictionary<string, long> large) { if (bytes < 2 << 20) return; Console.WriteLine($"{bytes / 1048576.0,8:0} MB  {name}"); foreach (var (key, b) in large.OrderByDescending(x => x.Value).Take(4)) if (b > 3 << 20) Console.WriteLine($"            {b / 1048576.0,6:0} MB  {key[..Math.Min(key.Length, 110)]}"); }
    public static void Walk(IEnumerable<(string, object)> things)
    {
        foreach (var (name, thing) in things) { var large = new Dictionary<string, long>(); Say(name, Count(thing, name, large), large); }
        var rest = new List<(string, long, Dictionary<string, long>)>(); foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name is { } n && (n.StartsWith("Mantis") || n == typeof(World).Assembly.GetName().Name)))
            foreach (var type in assembly.GetTypes()) if (!type.ContainsGenericParameters) foreach (var f in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)) { if (f.IsLiteral || !Holds(f.FieldType)) continue; object? x; try { System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(type.TypeHandle); x = f.GetValue(null); } catch { continue; } if (x == null) continue; var large = new Dictionary<string, long>(); string name = type.Name + "." + f.Name; rest.Add((name, Count(x, name, large), large)); }
        foreach (var (name, bytes, large) in rest.OrderByDescending(r => r.Item2)) Say("static " + name, bytes, large);
    }
}
