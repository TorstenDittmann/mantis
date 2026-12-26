using System.Numerics;
using System.Text.Json;
using Mantis.Rendering;

namespace Mantis.Game;

public sealed partial class Assets
{
    private sealed partial class Glb
    {
        // Build parent-first poses. glTF's node indices and joint palette order are independent.
        // Every mesh node becomes a part: a skinned node deforms with its skin, any other mesh follows its node.
        // The primitives of one node that share a mapped material become a part of their own. With keep, every material counts.
        public SkinnedModel Skin(SceneBudget budget, bool keep)
        {
            var scene = Scene(skinned: true, textured: true);
            var diagnostics = new List<string>();
            Slot[] slots = [];
            if (keep || Table(root, "textures").Length > 0)
            {
                _skipTextures = true;
                diagnostics.AddRange(ExtensionDiagnostics());
                slots = SceneMaterials(budget, diagnostics);
            }
            var skins = Table(root, "skins");
            if (skins.Length > 64 || _nodes.Length is 0 or > 1024)
                throw new InvalidDataException("Expected up to 64 GLB skins and up to 1024 nodes.");
            var bones = new List<Bone>(_nodes.Length);
            var nodeMap = new Dictionary<int, int>();
            var meshNodes = new List<(int Node, int Mesh, int Skin)>();
            foreach (var child in scene.GetProperty("nodes").EnumerateArray())
                VisitBone(child.GetInt32(), -1, 0);
            if (meshNodes.Count == 0)
                throw new InvalidDataException("No mesh in the default GLB scene.");
            if (meshNodes.Count > 64)
                throw new InvalidDataException("Expected up to 64 mesh nodes in a GLB rig.");

            int BoneIndex(JsonElement value) => nodeMap.TryGetValue(value.GetInt32(), out int index)
                ? index : throw new InvalidDataException("Skin or animation references a node outside the active scene.");

            var palettes = new Dictionary<int, (int[] Joints, Matrix4x4[] Inverse)>();
            (int[] Joints, Matrix4x4[] Inverse) Palette(int index)
            {
                if (palettes.TryGetValue(index, out var found)) return found;
                var skin = skins[index];
                var entries = skin.GetProperty("joints");
                int count = entries.GetArrayLength();
                if (count is 0 or > 256)
                    throw new InvalidDataException("Expected a GLB palette of 1–256 joints.");
                var joints = entries.EnumerateArray().Select(BoneIndex).ToArray();
                int ancestor = skin.TryGetProperty("skeleton", out var skeleton) ? BoneIndex(skeleton) : -1;
                int commonRoot = -1;
                foreach (int joint in joints)
                {
                    int current = joint;
                    while (current != ancestor && bones[current].Parent >= 0) current = bones[current].Parent;
                    if (ancestor >= 0 && current != ancestor || commonRoot >= 0 && current != commonRoot)
                        throw new InvalidDataException("GLB skin joints must share their skeleton root.");
                    commonRoot = current;
                }

                var inverse = new Matrix4x4[count];
                if (skin.TryGetProperty("inverseBindMatrices", out var ibm))
                {
                    var matrices = Accessor(ibm, "inverseBindMatrices");
                    if (matrices.Count < count)
                        throw new InvalidDataException("Missing GLB inverse bind matrices for one or more joints.");
                    for (int i = 0; i < count; i++)
                    {
                        float M(int j) => matrices.Float(i, j);
                        // glTF columns become System.Numerics rows.
                        inverse[i] = new(M(0), M(1), M(2), M(3), M(4), M(5), M(6), M(7),
                            M(8), M(9), M(10), M(11), M(12), M(13), M(14), M(15));
                        if (!Matrix4x4.Invert(inverse[i], out _))
                            throw new InvalidDataException("Singular GLB inverse bind matrix.");
                    }
                }
                else Array.Fill(inverse, Matrix4x4.Identity);
                return palettes[index] = (joints, inverse);
            }

            var parts = new List<SkinPart>(meshNodes.Count);
            var names = new HashSet<string>(StringComparer.Ordinal);
            int vertices = 0, indices = 0;
            // Meshes that name the same shape share it, so an index belongs to the rig. The first default counts.
            var shapeNames = new Dictionary<string, (int Index, float Default)>(StringComparer.Ordinal);
            var nodeShapes = new Dictionary<int, int[]>();
            foreach (var (node, mesh, skinIndex) in meshNodes)
            foreach (var group in _meshes[mesh].GetProperty("primitives").EnumerateArray().GroupBy(Mapped))
            {
                int p = parts.Count;
                if (p == 1024) throw new InvalidDataException("Expected up to 1024 parts in a GLB rig.");
                var slot = group.Key >= 0 ? slots[group.Key] : keep ? Slot.Default : null;
                _vertices.Clear();
                _indices.Clear();
                List<Vector2>? secondary = slot == null ? null : [];
                var shapes = Shapes(node, mesh);
                string name = Name(_nodes[node], Name(_meshes[mesh], $"part-{p}"));
                if (!names.Add(name) && !names.Add(name = $"{name}-{slot?.Name ?? $"{p}"}")) names.Add(name = $"{name}-{p}");
                if (skinIndex >= 0)
                {
                    if (skinIndex >= skins.Length) throw new InvalidDataException("GLB mesh node names a missing skin.");
                    var (joints, inverse) = Palette(skinIndex);
                    // glTF skinned positions transform through the joints. Applying the mesh node's
                    // world transform here as well would move vertices twice under a common parent.
                    List<SkinWeights> weights = [];
                    foreach (var primitive in group)
                        Append(primitive, Matrix4x4.Identity, Matrix4x4.Identity, weights, joints.Length, slot, secondary, shapes);
                    if (_indices.Count == 0) throw new InvalidDataException($"The GLB mesh '{name}' has no triangles.");
                    parts.Add(new SkinPart(name, Build(slot, secondary), joints, inverse, weights.ToArray(), shapes?.Build() ?? []));
                }
                else
                {
                    // A rigid mesh stays in its node's space and follows the node.
                    foreach (var primitive in group)
                        Append(primitive, Matrix4x4.Identity, Matrix4x4.Identity, mapped: slot, secondary: secondary, shapes: shapes);
                    if (_indices.Count == 0) throw new InvalidDataException($"The GLB mesh '{name}' has no triangles.");
                    parts.Add(SkinPart.Rigid(name, Build(slot, secondary), nodeMap[node], shapes?.Build() ?? []));
                }
                if (shapes != null && !nodeShapes.ContainsKey(node)) nodeShapes.Add(node, Share(name, shapes));
                vertices += _vertices.Count;
                indices += _indices.Count;
                if (vertices > 1_000_000 || indices > 3_000_000)
                    throw new InvalidDataException("Invalid or excessive GLB triangle count.");
            }
            _vertices.Clear();
            _indices.Clear();
            return new SkinnedModel(parts.ToArray(), bones.ToArray(), Animations(nodeMap, nodeShapes, [.. shapeNames.Keys], diagnostics)) { Diagnostics = diagnostics.AsReadOnly() };

            int[] Share(string part, ShapeReader own)
            {
                var map = new int[own.Names.Length];
                for (int i = 0; i < map.Length; i++)
                {
                    var (shape, weight) = (own.Names[i], own.Defaults[i]);
                    if (!shapeNames.TryGetValue(shape, out var known)) shapeNames.Add(shape, known = (shapeNames.Count, weight));
                    else if (known.Default != weight)
                        diagnostics.Add($"The mesh '{part}' starts shape '{shape}' at another weight than an earlier mesh. The first one counts.");
                    map[i] = known.Index;
                }
                return map;
            }

            // The primitive's material when there is something to keep, or -1.
            int Mapped(JsonElement primitive)
            {
                int material = OptionalIndex(primitive, "material", _materials.Length);
                return material >= 0 && slots.Length > 0 && (keep || Textured(slots[material])) ? material : -1;
            }

            static bool Textured(Slot slot) => Enumerable.Range(0, 5).Any(i => slot.Maps[i] != null);

            Mesh Build(Slot? slot, List<Vector2>? secondary) => slot == null
                ? new(_vertices.ToArray(), _indices.ToArray())
                : new(_vertices.ToArray(), _indices.ToArray()) { Material = slot.Factors, Maps = Textured(slot) ? slot.Maps : null, Uv1 = secondary!.ToArray() };

            void VisitBone(int id, int parent, int depth)
            {
                int index = bones.Count;
                if (depth >= 64 || !nodeMap.TryAdd(id, index))
                    throw new InvalidDataException("GLB nodes form a cycle, repeat, or exceed 64 levels.");
                var node = _nodes[id];
                if (node.TryGetProperty("extensions", out _))
                    throw new InvalidDataException("Extended rig nodes are unsupported.");
                if (node.TryGetProperty("mesh", out var mesh))
                {
                    int skin = Number(node, "skin", -1);
                    if (mesh.GetInt32() < 0 || mesh.GetInt32() >= _meshes.Length || skin < -1)
                        throw new InvalidDataException("A GLB rig node names a missing mesh or skin.");
                    meshNodes.Add((id, mesh.GetInt32(), skin));
                }
                else if (node.TryGetProperty("skin", out _))
                    throw new InvalidDataException("A GLB skin requires a mesh node.");
                bones.Add(RestBone(node, id, parent));
                if (node.TryGetProperty("children", out var children))
                    foreach (var child in children.EnumerateArray()) VisitBone(child.GetInt32(), index, depth + 1);
            }
        }

        private static Bone RestBone(JsonElement node, int id, int parent)
        {
            var name = Name(node, $"node-{id}");
            if (node.TryGetProperty("matrix", out _))
            {
                if (node.TryGetProperty("translation", out _) || node.TryGetProperty("rotation", out _) ||
                    node.TryGetProperty("scale", out _))
                    throw new InvalidDataException("A GLB node cannot combine a matrix and TRS components.");
                var matrix = Local(node);
                if (!Matrix4x4.Decompose(matrix, out var scale, out var orientation, out var translation))
                    throw new InvalidDataException("Could not decompose the GLB joint transform.");
                return new(name, parent, translation, orientation, scale);
            }
            // Preserve the author's signed scale axes when a rotation or scale channel is present.
            Vector3 Vector(string key, Vector3 fallback) => node.TryGetProperty(key, out var values)
                ? new Vector3(Values(values, 3)) : fallback;
            var rotation = Quaternion.Identity;
            if (node.TryGetProperty("rotation", out var q))
            {
                rotation = new Vector4(Values(q, 4)).AsQuaternion();
                if (MathF.Abs(rotation.LengthSquared() - 1) > .001f)
                    throw new InvalidDataException("Expected a unit quaternion in GLB bone.");
                rotation = Quaternion.Normalize(rotation);
            }
            return new(name, parent, Vector("translation", Vector3.Zero), rotation, Vector("scale", Vector3.One));
        }

        private static string Name(JsonElement obj, string fallback)
        {
            if (!obj.TryGetProperty("name", out var property)) return fallback;
            string? name = property.GetString();
            return string.IsNullOrWhiteSpace(name) ? fallback : name;
        }

        private static SkinWeights Weights(Channel joints, Channel weights, int count, int i)
        {
            int Joint(int n)
            {
                int joint = (int)joints.UInt(i, n);
                return joint < count ? joint : throw new InvalidDataException($"Joint index out of range at vertex {i}.");
            }
            var w = new Vector4(weights.Vector(i), weights.Float(i, 3));
            if (w.X < 0 || w.Y < 0 || w.Z < 0 || w.W < 0 || MathF.Abs(w.X + w.Y + w.Z + w.W - 1) > .01f)
                throw new InvalidDataException($"Invalid GLB skin weights at vertex {i}.");
            return new(Joint(0), Joint(1), Joint(2), Joint(3), w);
        }

        private MotionClip[] Animations(Dictionary<int, int> nodeMap, Dictionary<int, int[]> nodeShapes, string[] shapeNames,
            List<string> diagnostics)
        {
            var animations = Table(root, "animations");
            if (animations.Length > 256) throw new InvalidDataException("More than 256 GLB clips.");
            var clips = new MotionClip[animations.Length];
            // Accessors can be reused by many samplers. Bound the total expanded data as well as the input file.
            int remainingTracks = 16384, remainingValues = 1_000_000;
            for (int i = 0; i < animations.Length; i++)
            {
                var animation = animations[i];
                string name = Name(animation, $"clip-{i}");
                var samplers = Table(animation, "samplers");
                var channels = Table(animation, "channels");
                remainingTracks -= channels.Length;
                if (channels.Length == 0 || remainingTracks < 0)
                    throw new InvalidDataException($"Empty or excessive GLB animation channels in '{name}'.");
                var tracks = new List<BoneTrack>(channels.Length);
                var morphs = new Dictionary<int, (Interpolation Method, float[] Times, float[] Weights)>();
                for (int j = 0; j < channels.Length; j++)
                {
                    var channel = channels[j];
                    var target = channel.GetProperty("target");
                    int node = target.GetProperty("node").GetInt32();
                    if (!nodeMap.TryGetValue(node, out var bone))
                        throw new InvalidDataException($"Clip '{name}' must target nodes in the active scene.");
                    string path = target.GetProperty("path").GetString() ?? "";
                    if (path != "weights" && _nodes[node].TryGetProperty("matrix", out _))
                        throw new InvalidDataException($"Clip '{name}' must target TRS nodes in the active scene.");
                    int[]? shapes = null;
                    if (path == "weights" && !nodeShapes.TryGetValue(node, out shapes))
                        throw new InvalidDataException($"Clip '{name}' animates the shapes of a node without any.");
                    var property = path switch
                    {
                        "translation" => TrackPath.Translation, "rotation" => TrackPath.Rotation, "scale" => TrackPath.Scale,
                        "weights" => default,
                        _ => throw new InvalidDataException($"Unsupported GLB channel '{path}' in clip '{name}'.")
                    };
                    var sampler = samplers[channel.GetProperty("sampler").GetInt32()];
                    var method = sampler.TryGetProperty("interpolation", out var kind) ? kind.GetString() : "LINEAR";
                    var interpolation = method switch
                    {
                        "STEP" => Interpolation.Step, "LINEAR" => Interpolation.Linear, "CUBICSPLINE" => Interpolation.CubicSpline,
                        _ => throw new InvalidDataException($"Unsupported GLB interpolation '{method}' in clip '{name}'.")
                    };
                    var input = Accessor(sampler.GetProperty("input"), "time");
                    int stride = interpolation == Interpolation.CubicSpline ? 3 : 1;
                    int total = checked(input.Count * stride * (shapes?.Length ?? 1));
                    if (total > remainingValues)
                        throw new InvalidDataException("More than one million expanded GLB animation values.");
                    remainingValues -= total;
                    var output = Accessor(sampler.GetProperty("output"), path, total);
                    // Rounding four normalized bytes can shift the quaternion length by
                    // one quantization step. BoneTrack normalizes the decoded keys.
                    float tolerance = output.Size == 1 ? (output.Signed ? .016f : .008f) : .001f;
                    float[] times = new float[input.Count];
                    for (int k = 0; k < times.Length; k++) times[k] = input.Float(k, 0);
                    if (shapes != null)
                    {
                        // Each key holds one weight per shape. A cubic key holds all incoming tangents, values and outgoing tangents.
                        for (int s = 0; s < shapes.Length; s++)
                        {
                            var weights = new float[times.Length * stride];
                            for (int k = 0; k < weights.Length; k++) weights[k] = output.Float(k * shapes.Length + s, 0);
                            if (!morphs.TryAdd(shapes[s], (interpolation, times, weights)) && !(morphs[shapes[s]] is var first
                                && first.Method == interpolation && first.Times.AsSpan().SequenceEqual(times) && first.Weights.AsSpan().SequenceEqual(weights)))
                                diagnostics.Add($"Clip '{name}' moves shape '{shapeNames[shapes[s]]}' differently on several meshes. The first one counts.");
                        }
                        continue;
                    }
                    Vector4[] values = new Vector4[total];
                    for (int k = 0; k < total; k++)
                    {
                        values[k] = new(output.Vector(k), property == TrackPath.Rotation ? output.Float(k, 3) : 0);
                        if (property == TrackPath.Rotation && (stride == 1 || k % 3 == 1)
                            && MathF.Abs(values[k].LengthSquared() - 1) > tolerance)
                            throw new InvalidDataException($"Invalid quaternion in clip '{name}', key {k / stride}.");
                    }
                    tracks.Add(new(bone, property, interpolation, times, values));
                }
                clips[i] = new(name, [.. tracks], [.. morphs.Select(m => new MorphTrack(m.Key, m.Value.Method, m.Value.Times, m.Value.Weights))]);
            }
            return clips;
        }
    }
}
