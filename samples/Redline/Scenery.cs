using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    void AppendRoad(Scene scene, float s, bool reverseView)
    {
        float ahead = _detail switch { Detail.Low => 116, Detail.Medium => 142, Detail.Ultra => 214, _ => 165 };
        float behind = reverseView ? 150 : 65;
        float detail = _detail switch { Detail.Low => .58f, Detail.Medium => .8f, Detail.Ultra => 1.32f, _ => 1 };
        // Stable world strips. Keep the rear light casters and extra camera coverage
        // for the mirror and orbit. Only the active sections are traversed.
        int first = Math.Max(-1, (int)Floor((s - behind) / 100));
        int last = Math.Min(Length / 100 + 1, (int)Floor((s + ahead) / 100));
        for (int i = first; i <= last; i++)
        {
            var section = sections[i + 1] ??= prepareSection(i * 100);
            foreach (var strip in section.roadside)
            {
                float distance = strip.At - s;
                if (distance < -behind || distance > ahead) continue;
                float range = Abs(distance) / detail;
                if (range < strip.Radius)
                {
                    var part = range > 29 && strip.Middle is { } mid ? mid : strip.Near;
                    // Ground-level details behind the driver have no reflection
                    // layer. Keep nearby casters even when they are off camera.
                    if (!reverseView && distance < -21 && part.Layers == 4) continue;
                    scene.Batches.Add(part);
                }
                else if (strip.Far is { } far) scene.Batches.Add(far);
            }
            if (car.Camera == 5) scene.Batches.AddRange(section.fixedParts); // Mirror uses a second frustum.
            else section.visible.AppendVisible(scene);
            foreach (var (at, batches) in section.closeScenery)
                if (at >= s - (reverseView ? 28 : 16) && at < s + 52 * detail) scene.Batches.AddRange(batches);
        }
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
