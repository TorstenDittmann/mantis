#!/usr/bin/env dotnet
// Start every type of the game first, each time in a fresh copy of the game, and name the ones whose fields then fail.
// A browser starts types in another order than a PC, so two types that use each other's fields work here and stop the game there.
// Usage: dotnet run samples/Oathbreaker/Art/starts.cs
#:project ../Game.csproj
#:property PublishAot=false
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

string file = Path.Combine(AppContext.BaseDirectory, "Game.dll"); byte[] code = File.ReadAllBytes(file);
var names = Assembly.LoadFrom(file).GetTypes().Where(t => t.TypeInitializer != null && !t.ContainsGenericParameters).Select(t => t.FullName!).ToArray(); int failed = 0;
Parallel.ForEach(names, new ParallelOptions { MaxDegreeOfParallelism = 2 }, name =>
{
    // The game alone is copied. The engine under it stays the same.
    var copy = new AssemblyLoadContext(name, isCollectible: true); var type = copy.LoadFromStream(new MemoryStream(code)).GetType(name, true)!;
    try { RuntimeHelpers.RunClassConstructor(type.TypeHandle); }
    catch (TypeInitializationException e)
    {
        Interlocked.Increment(ref failed); var inner = (Exception)e; while (inner is TypeInitializationException { InnerException: { } next }) inner = next;
        Console.WriteLine($"{name}: {inner.GetType().Name} {inner.Message} {inner.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}");
    }
    // Some types lay a whole hall.
    copy.Unload(); GC.Collect();
});
Console.WriteLine($"{names.Length} types, {failed} fail when they start first"); return failed == 0 ? 0 : 1;
