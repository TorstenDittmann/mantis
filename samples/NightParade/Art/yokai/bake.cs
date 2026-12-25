#!/usr/bin/env dotnet
// Cast the body of the kappa three times, for a face at arm's length, for a fight and for the other bank. It takes a few seconds, which nobody should wait for in the game.
// Usage: dotnet run -c Release --file samples/NightParade/Art/yokai/bake.cs     Writes kappa-near.glb, kappa-middle.glb and kappa-far.glb next to this file.
// The game puts its own bones and material on it, see KappaLook.Baked. So the nodes here only count the bones.
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../../Yokai/Clay.cs
#:include ../../Yokai/Noise.cs
#:include ../../Yokai/KappaBody.cs
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using MantisProject.Yokai;

foreach (var (name, fine) in ((string, float)[])[("near", 1.4f), ("middle", 2.1f), ("far", 3.4f)]) Write(Path.Combine(Path.GetDirectoryName(Here())!, $"kappa-{name}.glb"), KappaBody.Build(null, fine).Parts[0]);
static string Here([CallerFilePath] string path = "") => path;

void Write(string path, Mantis.Rendering.SkinPart part)
{
    using var binary = new MemoryStream(); var views = new JsonArray(); var accessors = new JsonArray(); var v = part.Mesh.Vertices.ToArray(); int n = v.Length; int[] palette = [.. part.Palette];
    int Store<T>(T[] data, int component, string type, int count, bool normalized = false) where T : unmanaged
    {
        int start = (int)binary.Position; binary.Write(MemoryMarshal.AsBytes(data.AsSpan())); views.Add(new JsonObject { ["buffer"] = 0, ["byteOffset"] = start, ["byteLength"] = (int)binary.Position - start }); while (binary.Position % 4 != 0) binary.WriteByte(0);
        var a = new JsonObject { ["bufferView"] = views.Count - 1, ["componentType"] = component, ["count"] = count, ["type"] = type }; if (normalized) a["normalized"] = true; accessors.Add(a); return accessors.Count - 1;
    }
    // The loader reads vertex colors as linear light and encodes them, so undo that here. What a point is made of goes into alpha, which it leaves alone.
    static ushort Short(float x) => (ushort)MathF.Round(65535 * Math.Clamp(x, 0, 1));
    static ushort Linear(float x) { x = Math.Clamp(x, 0, 1); return Short(x <= .04045f ? x / 12.92f : MathF.Pow((x + .055f) / 1.055f, 2.4f)); }
    var color = v.SelectMany(p => p.Color.W == KappaBody.Ball ? (ushort[])[Linear(p.Color.X * .5f + .5f), Linear(p.Color.Y * .5f + .5f), Linear(p.Color.Z * .5f + .5f), Short(KappaBody.Ball / 8)] : [0, 0, 0, Short(p.Color.W / 8)]).ToArray();
    var joint = part.Influences.SelectMany(w => (byte[])[(byte)palette[w.A], (byte)palette[w.B], (byte)palette[w.C], (byte)palette[w.D]]).ToArray();
    var weight = part.Influences.SelectMany(w => { ushort b = Short(w.Weights.Y), c = Short(w.Weights.Z), d = Short(w.Weights.W); return (ushort[])[(ushort)Math.Max(0, 65535 - b - c - d), b, c, d]; }).ToArray();
    int at = Store(v.Select(p => p.Position).ToArray(), 5126, "VEC3", n); var low = v.Select(p => p.Position).Aggregate(Vector3.Min); var high = v.Select(p => p.Position).Aggregate(Vector3.Max);
    accessors[at]!["min"] = new JsonArray(low.X, low.Y, low.Z); accessors[at]!["max"] = new JsonArray(high.X, high.Y, high.Z);
    var attributes = new JsonObject
    {
        ["POSITION"] = at, ["NORMAL"] = Store(v.Select(p => p.Normal).ToArray(), 5126, "VEC3", n), ["COLOR_0"] = Store(color, 5123, "VEC4", n, true), ["TEXCOORD_0"] = Store(v.SelectMany(p => (ushort[])[Short(p.UV.X), Short(p.UV.Y)]).ToArray(), 5123, "VEC2", n, true),
        ["JOINTS_0"] = Store(joint, 5121, "VEC4", n), ["WEIGHTS_0"] = Store(weight, 5123, "VEC4", n, true),
    };
    int index = Store(part.Mesh.Indices.ToArray(), 5125, "SCALAR", part.Mesh.Indices.Length), back = Store(Enumerable.Repeat(Matrix4x4.Identity, KappaBody.Bones).ToArray(), 5126, "MAT4", KappaBody.Bones);
    var bones = Enumerable.Range(0, KappaBody.Bones); var nodes = new JsonArray([new JsonObject { ["name"] = "b0", ["children"] = new JsonArray([.. bones.Skip(1).Select(i => (JsonNode)i)]) }, .. bones.Skip(1).Select(i => (JsonNode)new JsonObject { ["name"] = "b" + i })]);
    nodes.Add(new JsonObject { ["name"] = "body", ["mesh"] = 0, ["skin"] = 0 });
    var document = new JsonObject
    {
        ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Night Parade yokai" }, ["scene"] = 0, ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray(0, KappaBody.Bones) }), ["nodes"] = nodes,
        ["meshes"] = new JsonArray(new JsonObject { ["name"] = "body", ["primitives"] = new JsonArray(new JsonObject { ["attributes"] = attributes, ["indices"] = index }) }),
        ["skins"] = new JsonArray(new JsonObject { ["joints"] = new JsonArray([.. bones.Select(i => (JsonNode)i)]), ["inverseBindMatrices"] = back }), ["accessors"] = accessors, ["bufferViews"] = views, ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = (int)binary.Length }),
    };
    byte[] json = Encoding.UTF8.GetBytes(document.ToJsonString()); int padded = (json.Length + 3) & ~3; using var file = new BinaryWriter(File.Create(path));
    file.Write(0x46546C67u); file.Write(2u); file.Write((uint)(28 + padded + binary.Length)); file.Write((uint)padded); file.Write(0x4E4F534Au); file.Write(json); for (int i = json.Length; i < padded; i++) file.Write((byte)' ');
    file.Write((uint)binary.Length); file.Write(0x004E4942u); file.Write(binary.ToArray()); Console.WriteLine($"{Path.GetFileName(path)}: {part.Mesh.Indices.Length / 3:N0} triangles, {file.BaseStream.Length / 1024:N0} KB");
}
