#!/usr/bin/env dotnet
// How heavy the things are: every House that stands in a field of a class, with its triangles close by and in the plain copy. A minute.
// dotnet run -c Release --file samples/NightParade/Art/tale/measure.cs -- MantisProject.Tale [least triangles]
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Reflection;
using MantisProject.Homes;

const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic; string space = args.Length > 0 ? args[0] : "MantisProject.Tale"; int least = args.Length > 1 ? int.Parse(args[1]) : 1500;
var made = typeof(House).GetProperty("Made", Any)!; var simple = typeof(House).GetProperty("Simple", Any)!; var rows = new List<(int Near, int Plain, string Where)>();
int Count(object? of) { var (a, b, c) = ((Mantis.Rendering.Mesh[], Mantis.Rendering.Mesh[], Mantis.Rendering.Mesh[]))of!; return a.Concat(b).Concat(c).Sum(m => m.Indices.Length / 3); }
foreach (var type in typeof(House).Assembly.GetTypes().Where(t => t.Namespace == space && !t.ContainsGenericParameters)) foreach (var field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
{
    if (field.FieldType != typeof(House) && field.FieldType != typeof(House[])) continue;
    try { var value = field.GetValue(null); int i = 0; foreach (var house in value as House[] ?? [(House)value!]) rows.Add((Count(made.GetValue(house)), house.Plain < float.PositiveInfinity ? Count(simple.GetValue(house)) : 0, $"{type.Name}.{field.Name}{(value is House[]? $"[{i++}]" : "")}")); }
    catch (Exception e) { Console.WriteLine($"{type.Name}.{field.Name}: {(e.InnerException ?? e).Message}"); }
}
foreach (var (near, plain, where) in rows.Where(r => r.Near >= least).OrderByDescending(r => r.Near)) Console.WriteLine($"{near,8:N0} {(plain > 0 ? plain.ToString("N0") : "-"),8}  {where}");
