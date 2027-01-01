#!/usr/bin/env dotnet
// Cast the dog, the hind, the otter, the cat and the fox ahead, once for each distance and once for their shadows. It takes seconds, which nobody should wait for in the game.
// Usage: dotnet run -c Release --file samples/NightParade/Art/hounds/bake.cs     Writes dog-touch.cast, dog-near.cast, dog-middle.cast, dog-far.cast, dog-shade.cast and the same for the hind, the otter, the cat, the fox and the whale, and find-NAME.cast for each thing on the trail, in Assets/Hounds.
// With a name behind -- it casts only that one: -- fox
// The game puts its own bones and materials on it and lets the fur grow, see Hounds/DogCoat.cs.
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../../Great/Cast.cs
#:include ../../Hounds/Kept.cs
#:include ../../Hounds/Clay.cs
#:include ../../Hounds/DogBody.cs
#:include ../../Hounds/DogCoat.cs
#:include ../../Hounds/HindBody.cs
#:include ../../Hounds/BoarBody.cs
#:include ../../Hounds/OtterBody.cs
#:include ../../Hounds/CatBody.cs
#:include ../../Hounds/FoxBody.cs
#:include ../../Hounds/TanukiBody.cs
#:include ../../Hounds/WhaleShape.cs
#:include ../../Hounds/Craft.cs
#:include ../../Hounds/FindShapes.cs
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Hounds;

if (Wanted("dog")) Parallel.ForEach(DogBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"dog-{l.Name}.cast"), DogBody.Cast(l.Detail), DogBody.Bones));
if (Wanted("wolf")) Parallel.ForEach(DogBody.Levels.Skip(1), l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"wolf-{l.Name}.cast"), DogBody.Cast(l.Detail, wolf: true), DogBody.Bones));
if (Wanted("hind")) Parallel.ForEach(HindBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"hind-{l.Name}.cast"), HindBody.Cast(l.Detail), HindBody.Bones));
if (Wanted("serow")) Parallel.ForEach(HindBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"serow-{l.Name}.cast"), HindBody.Cast(l.Detail, serow: true), HindBody.Bones));
if (Wanted("goat")) Parallel.ForEach(HindBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"goat-{l.Name}.cast"), HindBody.Cast(l.Detail, goat: true), HindBody.Bones));
if (Wanted("boar")) Parallel.ForEach(BoarBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"boar-{l.Name}.cast"), BoarBody.Cast(l.Detail), HindBody.Bones));
if (Wanted("otter")) Parallel.ForEach(OtterBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"otter-{l.Name}.cast"), OtterBody.Cast(l.Detail), OtterBody.Bones));
if (Wanted("cat")) Parallel.ForEach(CatBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"cat-{l.Name}.cast"), CatBody.Cast(l.Detail), CatBody.Bones));
if (Wanted("fox")) Parallel.ForEach(FoxBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"fox-{l.Name}.cast"), FoxBody.Cast(l.Detail), FoxBody.Bones));
if (Wanted("tanuki")) Parallel.ForEach(TanukiBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"tanuki-{l.Name}.cast"), TanukiBody.Cast(l.Detail), FoxBody.Bones));
if (Wanted("whale")) Parallel.ForEach(((string Name, float Cell, float Detail)[])[("near", .060f, 1), ("far", .20f, .4f)], l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"whale-{l.Name}.cast"), [.. WhaleBody.Make(l.Cell, l.Detail).Select(m => Stiff(m.Name, m.Mesh))], 1));
// The things on the trail, once for each distance. Each is made as finely as its number of triangles allows.
(string Name, int Most, float Least)[] distances = [("touch", 36000, 0), ("near", 9000, .012f), ("far", 3600, .05f), ("shade", 1500, .09f)];
if (Wanted("find")) Parallel.ForEach(Finds.All, look =>
{
    var parts = distances.Select(d =>
    {
        float detail = 1, least = d.Least; var mesh = Finds.Make(look, detail, least)!;
        // It gets coarser first. When that is not enough, small things are left out.
        while (mesh.Indices.Length / 3 > d.Most && (detail > .12f || least < d.Least + .13f)) { if (detail > .12f) detail *= .86f; else least = MathF.Max(.02f, least * 1.25f); mesh = Finds.Make(look, detail, least)!; }
        return Stiff(d.Name, mesh);
    });
    Write(Path.Combine(Path.GetDirectoryName(Here())!, $"find-{look}.cast"), [.. parts], 1);
});
static SkinPart Stiff(string name, Mesh mesh) => new(name, mesh, [0], [Matrix4x4.Identity], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), mesh.Vertices.Length)]);
bool Wanted(string name) => args.Length == 0 || args.Contains(name);
static string Here([CallerFilePath] string path = "") => path;

static void Write(string path, SkinPart[] parts, int _)
{
    string to = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "..", "..", "Assets", "Hounds")); Directory.CreateDirectory(to); path = Path.Combine(to, Path.GetFileNameWithoutExtension(path) + ".cast");
    Kept.Save(path, parts); Console.WriteLine($"{Path.GetFileName(path)}: {string.Join(", ", parts.Select(p => $"{p.Name} {p.Mesh.Indices.Length / 3:N0}"))} triangles, {new FileInfo(path).Length / 1024:N0} KB");
}
