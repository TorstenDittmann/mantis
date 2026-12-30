using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    // Adjacent strips of the same species can share a draw. Keep the packed
    // array immutable for the GPU and shadow cache until membership changes.
    sealed class SceneryGroup(Batch batch)
    {
        readonly List<Instance[]> strips = [];
        int used;
        bool changed;

        public bool Matches(Mesh mesh, int layers) => batch.Mesh == mesh && batch.Layers == layers;

        public bool Include(Instance[] instances)
        {
            if (used == strips.Count)
            {
                strips.Add(instances);
                changed = true;
            }
            else if (strips[used] != instances)
            {
                strips[used] = instances;
                changed = true;
            }
            return used++ == 0;
        }

        public Batch Finish()
        {
            if (used < strips.Count)
            {
                strips.RemoveRange(used, strips.Count - used);
                changed = true;
            }
            if (changed)
            {
                var packed = strips[0];
                if (used > 1)
                {
                    int count = 0;
                    foreach (var strip in strips) count += strip.Length;
                    packed = new Instance[count];
                    int first = 0;
                    foreach (var strip in strips)
                    {
                        strip.CopyTo(packed, first);
                        first += strip.Length;
                    }
                }
                batch = batch with { Instances = packed };
                changed = false;
            }
            used = 0;
            return batch;
        }
    }

    readonly Dictionary<(Mesh, int, RenderPass, int), SceneryGroup> sceneryGroups = [];
    readonly List<SceneryGroup> activeGroups = [];

    SceneryGroup GroupFor(in Batch batch)
    {
        var key = (batch.Mesh, batch.Layers, batch.Passes, batch.ShadowCascades);
        if (!sceneryGroups.TryGetValue(key, out var group)) sceneryGroups.Add(key, group = new(batch));
        return group;
    }

    void IncludeScenery(SceneryGroup group, Instance[] instances)
    {
        if (group.Include(instances)) activeGroups.Add(group);
    }

    void IncludeScenery(in Batch batch) => IncludeScenery(GroupFor(batch), batch.Instances);

    static BatchBounds DetailBounds(in Batch batch)
    {
        // Tiny ground details are absent from the probes. Include room for
        // their shadows when rejecting whole strips before combining them.
        var blocks = InstanceBlocks.Of(batch);
        var min = blocks.Min(0);
        var max = blocks.Max(0);
        for (int i = 1; i < blocks.Count; i++)
        {
            min = Vector3.Min(min, blocks.Min(i));
            max = Vector3.Max(max, blocks.Max(i));
        }
        var margin = new Vector3(3.5f);
        return new(min - margin, max + margin);
    }

    int retainedFrom = 1, retainedTo;
    void AppendRoad(Scene scene, float s, bool reverseView)
    {
        if (car.Stage == 1) AltaHorizon(scene, s);
        float ahead = _detail switch { Detail.Low => 184, Detail.Medium => 218, Detail.Ultra => 335, _ => 266 };
        float behind = reverseView ? 150 : 65;
        float detail = _detail switch { Detail.Low => .72f, Detail.Medium => .85f, Detail.Ultra => 1.32f, _ => 1 };
        // Stable world strips. Keep the rear light casters and extra camera coverage
        // for the mirror and orbit. Only the active sections are traversed.
        int first = Math.Max(-1, (int)Floor((s - behind) / 100));
        int last = Math.Min(Length / 100 + 1, (int)Floor((s + ahead) / 100));
        int distanceLimit = _detail switch { Detail.Low => 430, Detail.Medium => 575, Detail.Ultra => 920, _ => 745 };
        int skylineEnd = Math.Min(Length / 100 + 1, (int)Floor((s + distanceLimit) / 100));
        DistantPass(scene, Math.Max(-1, first - 1), skylineEnd, first, last, s, distanceLimit, behind, detail);

        // Bound the working set even on a 26 km run or after a replay seek.
        // Keep the first four slots hot for immediate retry and stage select.
        for (int i = retainedFrom; i <= retainedTo; i++)
            if (i >= 3 && i < sections.Length - 1 && (i < first - 1 || i > last + 1))
                sections[i + 1] = null;
        retainedFrom = Math.Max(-1, first - 1);
        retainedTo = Math.Min(last + 1, sections.Length - 2);
        // Use the fixed cell centre for probe coverage so a moving car doesn't
        // invalidate its reflection faces between cells. The showroom retains
        // its larger, full-range probe.
        var probe = scene.LiveReflections.Count != 0 && scene.LiveReflections[0].Size == 64 ? scene.LiveReflections[0] : null;
        // Use spare frames on approach. Only the next section can be in
        // progress, and no partial geometry enters a camera or reflection.
        if (s > 0 && last < Length / 100 + 1 && (last + 1) * 100 - s - ahead < 98)
        {
            var next = sections[last + 2] ??= prepareSection((last + 1) * 100);
            next.Advance(finish: false);
        }
        for (int i = first; i <= last; i++)
        {
            var section = sections[i + 1] ??= prepareSection(i * 100);
            section.Advance(finish: true);
            foreach (var strip in section.roadside)
            {
                float distance = strip.At - s;
                if (distance < -behind - strip.Margin || distance > ahead + strip.Margin) continue;
                float range = Abs(distance) / detail;
                var mesh = range >= strip.Radius ? strip.Far :
                    range > strip.MiddleAt && strip.Middle != null ? strip.Middle : strip.Near.Mesh;
                if (mesh == null) continue;
                if (!reverseView && strip.DetailBounds is { } box &&
                    !Geometry.Visible(box.Min, box.Max, scene.ViewProjection)) continue;
                float probeStation = car.Stage >= 3 ? Round(s / LightSpacing) * LightSpacing : -(probe?.Center.Z ?? 0);
                int layers = probe != null && Abs(strip.At - probeStation) > 76 + strip.Margin ? 4 : strip.Near.Layers;
                // Passes and caster masks are fixed for each strip. Only
                // changing LOD or entering a probe requires another lookup.
                var group = strip.LastGroup;
                if (group == null || !group.Matches(mesh, layers))
                    strip.LastGroup = group = GroupFor(strip.Near with { Mesh = mesh, Layers = layers });
                IncludeScenery(group, strip.Near.Instances);
            }
            if (car.Camera == 5) scene.Batches.AddRange(section.fixedParts); // Mirror uses a second frustum.
            else section.visible.AppendVisible(scene);
            for (int j = 0; j < section.closeScenery.Length * 2; j++)
            {
                float distance = 100 * i + j * 10 + 5 - s;
                if (distance < -(reverseView ? 28 : 16) || distance >= 80 * detail) continue;
                var pair = section.closeScenery[j / 2] ??= prepareVerge(100 * i + j / 2 * 20);
                var batches = pair[j % 2];
                if (Abs(distance) < Max(31, 39 * detail))
                {
                    foreach (ref readonly var batch in batches.AsSpan()) IncludeScenery(batch);
                }
                else
                {
                    // Beyond the individual stones, retain the silhouettes of
                    // tufts with fewer blades and no sub-pixel shadow casters.
                    for (int b = 1; b < batches.Length; b++)
                        IncludeScenery(batches[b] with { Mesh = DistantGrass(batches[b].Mesh), Passes = RenderPass.Color });
                }
            }
        }
        foreach (var group in activeGroups) scene.Batches.Add(group.Finish());
        activeGroups.Clear();
    }

    // The fern scan is a set of disconnected fronds. Retain whole fronds
    // instead of dropping individual faces, which tears the alpha mask.
    Mesh? distantFern;
    static Mesh FarFern(Mesh mesh)
    {
        var links = Enumerable.Range(0, mesh.VertexCount).ToArray();
        int Root(int i)
        {
            while (links[i] != i) i = links[i] = links[links[i]];
            return i;
        }
        var source = mesh.Indices;
        for (int i = 0; i < source.Length; i += 3)
        {
            int root = Root((int)source[i]);
            links[Root((int)source[i + 1])] = root;
            links[Root((int)source[i + 2])] = root;
        }
        var counts = new int[links.Length];
        for (int i = 0; i < source.Length; i += 3) counts[Root((int)source[i])]++;
        var keep = new bool[links.Length];
        int faces = 0;
        foreach (int id in Enumerable.Range(0, counts.Length).OrderByDescending(i => counts[i]))
        {
            keep[id] = true;
            faces += counts[id];
            if (faces >= source.Length / 8) break;
        }
        if (faces * 3 >= source.Length) return mesh;
        var indices = new uint[faces * 3];
        for (int i = 0, at = 0; i < source.Length; i += 3)
            if (keep[Root((int)source[i])])
            {
                indices[at++] = source[i];
                indices[at++] = source[i + 1];
                indices[at++] = source[i + 2];
            }
        return mesh.WithTriangles(new(mesh.Vertices, indices));
    }

    readonly Dictionary<Mesh, Mesh> distantCrowns = [];
    readonly Dictionary<Mesh, Mesh> distantGrass = [];
    Mesh DistantGrass(Mesh mesh)
    {
        if (distantGrass.TryGetValue(mesh, out var distant)) return distant;
        // The scans store disconnected ribbons in vertex order. Keep one in
        // three whole ribbons so all retained blades still meet the ground.
        var source = mesh.Indices;
        var indices = new List<uint>(source.Length / 2);
        uint first = 0, last = 0;
        int ribbon = 0;
        for (int i = 0; i < source.Length; i += 3)
        {
            uint a = source[i], b = source[i + 1], c = source[i + 2];
            uint lo = Math.Min(a, Math.Min(b, c));
            if (lo < first) return distantGrass[mesh] = mesh;
            if (lo > last)
            {
                first = lo;
                ribbon++;
            }
            last = Math.Max(last, Math.Max(a, Math.Max(b, c)));
            if (ribbon % 3 != 0) continue;
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }
        return distantGrass[mesh] = mesh.WithTriangles(new(mesh.Vertices, [.. indices]));
    }

    Mesh DistantCrown(Mesh mesh)
    {
        if (distantCrowns.TryGetValue(mesh, out var distant)) return distant;
        // Maple and plane use crossed pairs of leaf cards. At distance keep
        // the UV corners of the bent card and its perpendicular partner.
        ReadOnlySpan<uint> original = [0,1,2,0,2,3,2,1,4,4,1,5,2,4,6,2,6,7,2,7,3,3,7,8,9,10,11,9,11,12];
        ReadOnlySpan<uint> corners = [0,5,6,0,6,8,9,10,11,9,11,12];
        int pairs = mesh.VertexCount / 13;
        if (pairs * 13 != mesh.VertexCount || pairs * original.Length != mesh.IndexCount) return mesh;
        var indices = new uint[pairs * corners.Length];
        for (int i = 0; i < pairs; i++)
        {
            uint first = (uint)i * 13;
            for (int j = 0; j < original.Length; j++)
                if (mesh.Indices[i * original.Length + j] != first + original[j]) return mesh;
            for (int j = 0; j < corners.Length; j++) indices[i * corners.Length + j] = first + corners[j];
        }
        return distantCrowns[mesh] = mesh.WithTriangles(new(mesh.Vertices, indices));
    }

    static Mesh Gravel()
    {
        static Vertex Point(float x, float y, float z) => new(new(x, y, z), Vector3.Normalize(new(x, y, z)), Vector4.One, default);
        return new([Point(1, 0, 0), Point(0, 0, 1), Point(-.89f, 0, .14f), Point(.13f, 0, -.92f),
            Point(.22f, .84f, .15f), Point(0, -1, 0)],
            [0,4,1, 1,4,2, 2,4,3, 3,4,0, 0,1,5, 1,2,5, 2,3,5, 3,0,5])
        {
            Material = new PbrMaterial(Vector4.One, 0, .89f)
        };
    }

    // Broad roots and bent tips catch the light above the edge of the cut.
    static Mesh Sedge()
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (int i = 0; i < 7; i++)
        {
            float azimuth = i * 2.4f;
            var along = new Vector3(Sin(azimuth), 0, Cos(azimuth));
            var across = new Vector3(along.Z, 0, -along.X);
            var foot = along * (.022f * i);
            var normal = Vector3.Normalize(along + Vector3.UnitY * .64f);
            var bend = foot + along * .047f + Vector3.UnitY * (.115f + .049f * Sin(i * 5));
            var tip = bend + along * (.092f + .036f * Cos(i)) + Vector3.UnitY * .069f;
            uint k = (uint)vertices.Count;
            void V(Vector3 p, float light) => vertices.Add(new(p, normal, new(light, light, light, 1), default));
            V(foot - across * .012f, .38f); V(foot + across * .012f, .38f);
            V(bend - across * .008f, .86f); V(bend + across * .008f, .86f); V(tip, 1.22f);
            indices.AddRange([k, k + 1, k + 2, k + 2, k + 1, k + 3, k + 2, k + 3, k + 4]);
        }
        return new([.. vertices], [.. indices])
        {
            Material = new PbrMaterial(Vector4.One, 0, .86f) { Translucency = new(.32f, .34f, .11f) }
        };
    }
}
