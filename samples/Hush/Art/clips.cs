#!/usr/bin/env dotnet
// Give the figure of the men their movements: clips of two CC0 libraries, retargeted to its skeleton and stored at 30 poses a second.
// Usage, from the repository root.
//   dotnet run -c Release samples/Hush/Art/clips.cs -- samples/Courtyard/Assets/traveller.glb AnimationLibrary_Godot_Standard.glb UAL2_Standard.glb samples/Hush/Art/men/man.glb
// ASSETS.md says where the libraries come from.
#:project ../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;

if (args.Length != 4) throw new ArgumentException("Usage: clips.cs FIGURE LIBRARY1 LIBRARY2 OUTPUT");
(string Name, string Clip)[] first =
[
    ("idle", "Idle_Loop"), ("walk", "Walk_Loop"), ("run", "Sprint_Loop"), ("jog", "Jog_Fwd_Loop"), ("creep", "Crouch_Fwd_Loop"), ("crouch", "Crouch_Idle_Loop"), ("torch", "Idle_Torch_Loop"), ("talk", "Idle_Talking_Loop"),
    ("aim", "Pistol_Aim_Neutral"), ("shoot", "Pistol_Shoot"), ("hit", "Hit_Chest"), ("flinch", "Hit_Head"), ("kneel", "Fixing_Kneeling"), ("reach", "Interact"), ("thrash", "Swim_Idle_Loop"), ("push", "Push_Loop"), ("swing", "Sword_Attack"),
], second = [("lantern", "Idle_Lantern_Loop"), ("carry", "Walk_Carry_Loop"), ("open", "Chest_Open"), ("knock", "Hit_Knockback")];

var figure = Read(args[0]);
var clips = new List<MotionClip>();
foreach (var (path, wanted) in ((string, (string Name, string Clip)[])[])[(args[1], first), (args[2], second)])
{
    var library = Read(path);
    var names = library.Bones.Select(b => b.Name).ToHashSet();
    string Bone(string name) => names.Contains(name) ? name : Old(name);
    var pairs = figure.Bones.Where(b => names.Contains(Bone(b.Name))).Select(b => new BonePair(Bone(b.Name), b.Name)).ToArray();
    Console.WriteLine($"{Path.GetFileName(path)}: {pairs.Length} of {figure.Bones.Count} bones");
    RetargetLimb Limb(string a, string b, string c, bool plant = false) => new(Bone(a), Bone(b), Bone(c)) { Plant = plant };
    var map = new RetargetMap(Bone("pelvis"), Limb("thigh_l", "calf_l", "foot_l", true), Limb("thigh_r", "calf_r", "foot_r", true), Limb("upperarm_l", "lowerarm_l", "hand_l"), Limb("upperarm_r", "lowerarm_r", "hand_r")) { Bones = pairs };
    var retargeter = new Retargeter(library, figure, map);
    foreach (var (name, clip) in wanted)
    {
        var made = retargeter.Retarget(library.Clips.First(c => c.Name == clip), out var report, 30);
        clips.Add(new(name, [.. made.Tracks]));
        Console.WriteLine($"  {name,-8} {made.Duration,5:0.00} s  scale {retargeter.Scale:0.000}  hips down {report.HipDrop:0.000}  feet off by {report.FootError:0.000}");
    }
}

// The file stays as it is, except that these clips take the place of its own.
var bytes = File.ReadAllBytes(args[0]);
int size = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(12));
var json = JsonNode.Parse(bytes.AsSpan(20, size))!.AsObject();
var body = new MemoryStream();
var views = json["bufferViews"]!.AsArray();
var accessors = json["accessors"]!.AsArray();
int start = 20 + size + 8;
var used = new HashSet<int>();
foreach (var animation in json["animations"]!.AsArray())
    foreach (var sampler in animation!["samplers"]!.AsArray()) { used.Add((int)sampler!["input"]!); used.Add((int)sampler["output"]!); }
var dead = used.Select(a => (int)accessors[a]!["bufferView"]!).ToHashSet();
for (int i = 0; i < accessors.Count; i++) if (!used.Contains(i) && accessors[i]!["bufferView"] is { } v) dead.Remove((int)v);
int kept = 0;
var renumbered = new Dictionary<int, int>();
var newViews = new JsonArray();
for (int i = 0; i < views.Count; i++)
{
    if (dead.Contains(i)) continue;
    var view = views[i]!.DeepClone().AsObject();
    int from = (int?)view["byteOffset"] ?? 0, length = (int)view["byteLength"]!;
    while (body.Length % 4 != 0) body.WriteByte(0);
    view["byteOffset"] = body.Length;
    body.Write(bytes, start + from, length);
    renumbered[i] = kept++;
    newViews.Add(view);
}
var newAccessors = new JsonArray();
var places = new Dictionary<int, int>();
for (int i = 0; i < accessors.Count; i++)
{
    if (used.Contains(i)) continue;
    var a = accessors[i]!.DeepClone().AsObject();
    if (a["bufferView"] is { } v) a["bufferView"] = renumbered[(int)v];
    places[i] = newAccessors.Count;
    newAccessors.Add(a);
}
foreach (var mesh in json["meshes"]!.AsArray())
    foreach (var part in mesh!["primitives"]!.AsArray())
    {
        if (part!["indices"] is { } n) part["indices"] = places[(int)n];
        foreach (var (key, value) in part["attributes"]!.AsObject().ToArray()) part["attributes"]![key] = places[(int)value!];
    }
foreach (var skin in json["skins"]!.AsArray()) if (skin!["inverseBindMatrices"] is { } m) skin["inverseBindMatrices"] = places[(int)m];

int Store(ReadOnlySpan<float> values, string type, int count, bool small)
{
    while (body.Length % 4 != 0) body.WriteByte(0);
    long at = body.Length;
    Span<byte> four = stackalloc byte[4];
    foreach (float v in values)
        if (small) { BinaryPrimitives.WriteInt16LittleEndian(four, (short)MathF.Round(Math.Clamp(v, -1, 1) * 32767)); body.Write(four[..2]); }
        else { BinaryPrimitives.WriteSingleLittleEndian(four, v); body.Write(four); }
    newViews.Add(new JsonObject { ["buffer"] = 0, ["byteOffset"] = at, ["byteLength"] = body.Length - at });
    var accessor = new JsonObject { ["bufferView"] = newViews.Count - 1, ["componentType"] = small ? 5122 : 5126, ["count"] = count, ["type"] = type };
    if (small) accessor["normalized"] = true;
    if (type == "SCALAR") (accessor["min"], accessor["max"]) = (new JsonArray(values[0]), new JsonArray(values[^1]));
    newAccessors.Add(accessor);
    return newAccessors.Count - 1;
}
var nodes = json["nodes"]!.AsArray();
int Node(string name) => Enumerable.Range(0, nodes.Count).First(i => (string?)nodes[i]!["name"] == name);
var animations = new JsonArray();
foreach (var clip in clips)
{
    int count = Math.Max(2, (int)MathF.Round(clip.Duration * 30) + 1);
    var times = Enumerable.Range(0, count).Select(i => i * clip.Duration / (count - 1)).ToArray();
    int input = Store(times, "SCALAR", count, false);
    var poses = times.Select(t => { Bone[] pose = [.. figure.Bones]; clip.Sample(pose, MathF.Min(t, clip.Duration * .99999f), loop: false); return pose; }).ToArray();
    JsonArray samplers = [], channels = [];
    void Channel(int bone, string path, float[] values, string type, bool small)
    {
        samplers.Add(new JsonObject { ["input"] = input, ["output"] = Store(values, type, count, small), ["interpolation"] = "LINEAR" });
        channels.Add(new JsonObject { ["sampler"] = samplers.Count - 1, ["target"] = new JsonObject { ["node"] = Node(figure.Bones[bone].Name), ["path"] = path } });
    }
    foreach (var group in clip.Tracks.GroupBy(t => t.Bone))
    {
        int b = group.Key;
        if (group.Any(t => t.Path == TrackPath.Rotation) && poses.Any(p => MathF.Abs(Quaternion.Dot(p[b].Rotation, figure.Bones[b].Rotation)) < .999999f))
        {
            // Neighbors on the same side of the sphere.
            for (int i = 1; i < count; i++) if (Quaternion.Dot(poses[i][b].Rotation, poses[i - 1][b].Rotation) < 0) poses[i][b] = poses[i][b] with { Rotation = Quaternion.Negate(poses[i][b].Rotation) };
            Channel(b, "rotation", [.. poses.SelectMany(p => (float[])[p[b].Rotation.X, p[b].Rotation.Y, p[b].Rotation.Z, p[b].Rotation.W])], "VEC4", true);
        }
        if (figure.Bones[b].Name == "pelvis") Channel(b, "translation", [.. poses.SelectMany(p => (float[])[p[b].Translation.X, p[b].Translation.Y, p[b].Translation.Z])], "VEC3", false);
    }
    animations.Add(new JsonObject { ["name"] = clip.Name, ["samplers"] = samplers, ["channels"] = channels });
}
while (body.Length % 4 != 0) body.WriteByte(0);
(json["animations"], json["bufferViews"], json["accessors"]) = (animations, newViews, newAccessors);
json["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = body.Length });
var text = Encoding.UTF8.GetBytes(json.ToJsonString());
Array.Resize(ref text, (text.Length + 3) / 4 * 4);
for (int i = text.Length - 1; i >= 0 && text[i] == 0; i--) text[i] = (byte)' ';
using var file = new BinaryWriter(File.Create(args[3]));
file.Write("glTF"u8); file.Write(2); file.Write((int)(12 + 8 + text.Length + 8 + body.Length));
file.Write(text.Length); file.Write("JSON"u8); file.Write(text);
file.Write((int)body.Length); file.Write("BIN\0"u8); file.Write(body.ToArray());
Console.WriteLine($"{args[3]}: {clips.Count} clips, {file.BaseStream.Length / 1024} KiB");

static SkinnedModel Read(string path) { using var stream = File.OpenRead(path); return Assets.ReadRig(stream); }
// The names that the older library gives the same bones.
static string Old(string name)
{
    if (name == "Root") return "root";
    string side = name.EndsWith("_l", StringComparison.Ordinal) ? ".L" : name.EndsWith("_r", StringComparison.Ordinal) ? ".R" : "", bare = side == "" ? name : name[..^2];
    return "DEF-" + bare switch
    {
        "pelvis" => "hips", "spine_01" => "spine.001", "spine_02" => "spine.002", "spine_03" => "spine.003", "neck_01" => "neck", "clavicle" => "shoulder", "upperarm" => "upper_arm", "lowerarm" => "forearm", "calf" => "shin", "ball" => "toe",
        var b when b.Contains("_0") => (b.StartsWith("thumb", StringComparison.Ordinal) ? "" : "f_") + b.Replace("_0", ".0"), var b => b
    } + side;
}
