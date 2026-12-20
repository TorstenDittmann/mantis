// dotnet run samples/BridgeWakes/Art/Extract.cs from the repository root.
// Preserve the quad, UVs and original JPEG bytes. Only ship the used Poly Haven sets.
using System.Text.Json.Nodes;
using System.Text;
var source = File.ReadAllBytes("samples/FirstLight/Art/maps.glb");
int length = BitConverter.ToInt32(source, 12);
var doc = JsonNode.Parse(source.AsSpan(20, length))!.AsObject();
JsonArray Map(string field, IEnumerable<int> order) =>
    new(order.Select(i => doc[field]![i]!.DeepClone()).ToArray());
var names = new[] { "plate", "leather", "cliff" };
int[] indices = names.Select(name => doc["meshes"]!.AsArray().Select(m => m!["name"]!.ToString()).ToList().IndexOf(name)).ToArray();
var textures = indices.SelectMany(i => Enumerable.Range(i * 3, 3)).ToArray();
doc["bufferViews"] = Map("bufferViews", Enumerable.Range(0, 4).Concat(textures.Select(i => i + 4)));
doc["images"] = Map("images", textures);
doc["textures"] = Map("textures", textures);
foreach (var field in new[] { "materials", "meshes", "nodes" }) doc[field] = Map(field, indices);
doc["scenes"]![0]!["nodes"] = new JsonArray(0, 1, 2);
for (int i = 0; i < indices.Length; i++)
{
    doc["nodes"]![i]!["mesh"] = i;
    doc["meshes"]![i]!["primitives"]![0]!["material"] = i;
    var mat = doc["materials"]![i]!;
    mat["pbrMetallicRoughness"]!["baseColorTexture"]!["index"] = 3 * i;
    mat["normalTexture"]!["index"] = 3 * i + 1;
    mat["pbrMetallicRoughness"]!["metallicRoughnessTexture"]!["index"] = 3 * i + 2;
    if (mat["occlusionTexture"] is JsonNode ao) ao["index"] = 3 * i + 2;
}
for (int i = 0; i < textures.Length; i++)
{
    doc["textures"]![i]!["source"] = i;
    doc["images"]![i]!["bufferView"] = i + 4;
}
using var bin = new MemoryStream();
foreach (var v in doc["bufferViews"]!.AsArray())
{
    int pos = (int)v!["byteOffset"]!;
    v["byteOffset"] = (int)bin.Position;
    bin.Write(source, 28 + length + pos, (int)v["byteLength"]!);
    while (bin.Length % 4 != 0) bin.WriteByte(0);
}
doc["buffers"]![0]!["byteLength"] = (int)bin.Length;
var json = Encoding.UTF8.GetBytes(doc.ToJsonString()).ToList();
while (json.Count % 4 != 0) json.Add(32);
using var file = new BinaryWriter(File.Create("samples/BridgeWakes/Art/finishes.glb"));
file.Write(0x46546c67); file.Write(2); file.Write((int)bin.Length + 28 + json.Count);
file.Write(json.Count); file.Write(0x4e4f534a); file.Write(json.ToArray());
file.Write((int)bin.Length); file.Write(0x004e4942); file.Write(bin.ToArray());
