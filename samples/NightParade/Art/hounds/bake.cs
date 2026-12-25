#!/usr/bin/env dotnet
// Cast the dog, the hind and the otter ahead, once for each distance and once for their shadows. It takes seconds, which nobody should wait for in the game.
// Usage: dotnet run -c Release --file samples/NightParade/Art/hounds/bake.cs     Writes dog-touch.glb, dog-near.glb, dog-middle.glb, dog-far.glb, dog-shade.glb and the same for the hind and the otter, and find-NAME.glb for each thing on the trail, next to this file.
// The game puts its own bones and materials on it and lets the fur grow, see Hounds/DogCoat.cs. So the nodes here only count the bones.
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../../Hounds/Clay.cs
#:include ../../Hounds/DogBody.cs
#:include ../../Hounds/DogCoat.cs
#:include ../../Hounds/HindBody.cs
#:include ../../Hounds/OtterBody.cs
#:include ../../Hounds/Craft.cs
#:include ../../Hounds/FindShapes.cs
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Rendering;
using MantisProject.Hounds;

Parallel.ForEach(DogBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"dog-{l.Name}.glb"), DogBody.Cast(l.Detail), DogBody.Bones));
Parallel.ForEach(HindBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"hind-{l.Name}.glb"), HindBody.Cast(l.Detail), HindBody.Bones));
Parallel.ForEach(OtterBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"otter-{l.Name}.glb"), OtterBody.Cast(l.Detail), OtterBody.Bones));
// The things on the trail, once for each distance. Each is made as finely as its number of triangles allows.
(string Name, int Most, float Least)[] distances = [("touch", 36000, 0), ("near", 9000, .012f), ("far", 3600, .05f), ("shade", 1500, .09f)];
Parallel.ForEach(Finds.All, look =>
{
    var parts = distances.Select(d =>
    {
        float detail = 1, least = d.Least; var mesh = Finds.Make(look, detail, least)!;
        // It gets coarser first. When that is not enough, small things are left out.
        while (mesh.Indices.Length / 3 > d.Most && (detail > .12f || least < d.Least + .13f)) { if (detail > .12f) detail *= .86f; else least = MathF.Max(.02f, least * 1.25f); mesh = Finds.Make(look, detail, least)!; }
        return new SkinPart(d.Name, mesh, [0], [Matrix4x4.Identity], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), mesh.Vertices.Length)]);
    });
    Write(Path.Combine(Path.GetDirectoryName(Here())!, $"find-{look}.glb"), [.. parts], 1);
});
static string Here([CallerFilePath] string path = "") => path;

static void Write(string path, SkinPart[] parts, int count)
{
    using var binary = new MemoryStream(); var views = new JsonArray(); var accessors = new JsonArray(); var meshes = new JsonArray(); var nodes = new JsonArray();
    int Store<T>(T[] data, int component, string type, int many, bool normalized = false) where T : unmanaged
    {
        int start = (int)binary.Position; binary.Write(MemoryMarshal.AsBytes(data.AsSpan())); views.Add(new JsonObject { ["buffer"] = 0, ["byteOffset"] = start, ["byteLength"] = (int)binary.Position - start }); while (binary.Position % 4 != 0) binary.WriteByte(0);
        var a = new JsonObject { ["bufferView"] = views.Count - 1, ["componentType"] = component, ["count"] = many, ["type"] = type }; if (normalized) a["normalized"] = true; accessors.Add(a); return accessors.Count - 1;
    }
    // The loader reads vertex colors as linear light and encodes them, so undo that here. It leaves the fourth number alone.
    static ushort Short(float x) => (ushort)MathF.Round(65535 * Math.Clamp(x, 0, 1));
    static ushort Linear(float x) { x = Math.Clamp(x, 0, 1); return Short(x <= .04045f ? x / 12.92f : MathF.Pow((x + .055f) / 1.055f, 2.4f)); }
    foreach (int i in Enumerable.Range(0, count)) nodes.Add(i == 0 && count > 1 ? new JsonObject { ["name"] = "b0", ["children"] = new JsonArray([.. Enumerable.Range(1, count - 1).Select(k => (JsonNode)k)]) } : new JsonObject { ["name"] = "b" + i });
    foreach (var part in parts)
    {
        var v = part.Mesh.Vertices.ToArray(); int n = v.Length; int[] palette = [.. part.Palette]; float kinds = part.Name == "body" ? 8 : 1;
        var color = v.SelectMany(p => (ushort[])[Linear(p.Color.X), Linear(p.Color.Y), Linear(p.Color.Z / kinds), Short(p.Color.W)]).ToArray();
        var joint = part.Influences.SelectMany(w => (byte[])[(byte)palette[w.A], (byte)palette[w.B], (byte)palette[w.C], (byte)palette[w.D]]).ToArray();
        var weight = part.Influences.SelectMany(w => { ushort b = Short(w.Weights.Y), c = Short(w.Weights.Z), d = Short(w.Weights.W); return (ushort[])[(ushort)Math.Max(0, 65535 - b - c - d), b, c, d]; }).ToArray();
        int at = Store(v.Select(p => p.Position).ToArray(), 5126, "VEC3", n); var low = v.Select(p => p.Position).Aggregate(Vector3.Min); var high = v.Select(p => p.Position).Aggregate(Vector3.Max);
        accessors[at]!["min"] = new JsonArray(low.X, low.Y, low.Z); accessors[at]!["max"] = new JsonArray(high.X, high.Y, high.Z);
        var attributes = new JsonObject
        {
            ["POSITION"] = at, ["NORMAL"] = Store(v.Select(p => p.Normal).ToArray(), 5126, "VEC3", n), ["COLOR_0"] = Store(color, 5123, "VEC4", n, true), ["TEXCOORD_0"] = Store(v.Select(p => p.UV).ToArray(), 5126, "VEC2", n),
            ["JOINTS_0"] = Store(joint, 5121, "VEC4", n), ["WEIGHTS_0"] = Store(weight, 5123, "VEC4", n, true),
        };
        meshes.Add(new JsonObject { ["name"] = part.Name, ["primitives"] = new JsonArray(new JsonObject { ["attributes"] = attributes, ["indices"] = Store(part.Mesh.Indices.ToArray(), 5125, "SCALAR", part.Mesh.Indices.Length) }) });
        nodes.Add(new JsonObject { ["name"] = part.Name, ["mesh"] = meshes.Count - 1, ["skin"] = 0 });
    }
    int back = Store(Enumerable.Repeat(Matrix4x4.Identity, count).ToArray(), 5126, "MAT4", count);
    var document = new JsonObject
    {
        ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Night Parade hounds" }, ["scene"] = 0, ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray([0, .. Enumerable.Range(count, parts.Length).Select(i => (JsonNode)i)]) }), ["nodes"] = nodes, ["meshes"] = meshes,
        ["skins"] = new JsonArray(new JsonObject { ["joints"] = new JsonArray([.. Enumerable.Range(0, count).Select(i => (JsonNode)i)]), ["inverseBindMatrices"] = back }), ["accessors"] = accessors, ["bufferViews"] = views, ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = (int)binary.Length }),
    };
    byte[] json = Encoding.UTF8.GetBytes(document.ToJsonString()); int padded = (json.Length + 3) & ~3; using var file = new BinaryWriter(File.Create(path));
    file.Write(0x46546C67u); file.Write(2u); file.Write((uint)(28 + padded + binary.Length)); file.Write((uint)padded); file.Write(0x4E4F534Au); file.Write(json); for (int i = json.Length; i < padded; i++) file.Write((byte)' ');
    file.Write((uint)binary.Length); file.Write(0x004E4942u); file.Write(binary.ToArray()); Console.WriteLine($"{Path.GetFileName(path)}: {string.Join(", ", parts.Select(p => $"{p.Name} {p.Mesh.Indices.Length / 3:N0}"))} triangles, {file.BaseStream.Length / 1024:N0} KB");
}
