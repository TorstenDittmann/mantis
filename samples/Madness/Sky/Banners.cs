using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Snow that the wind tears off the peaks of the range, in flags of a few kilometres. The sun shines through them.</summary>
internal sealed class Banners
{
    private const int Long = 24, High = 6;
    private static readonly Vector4[] Peaks = Find();
    private ShaderMaterial Look => field ??= Stock.Core.Surface("sky_banner").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, Cull = MaterialCull.None, DepthWrite = false, Order = -8 });
    private readonly Vertex[] _vertices = new Vertex[(Long + 1) * (High + 1)]; private uint[]? _indices;

    // The highest points of the range that have no higher one near them: where, and a number of its own.
    private static Vector4[] Find()
    {
        const int step = 300; var found = new List<Vector4>();
        for (int z = -26400; z <= -9000; z += step) for (int x = -18000; x <= 18000; x += step)
        {
            float y = Range.Height(x, z); if (y < Range.Peaks * .52f) continue; bool top = true;
            for (int j = -3; j <= 3 && top; j++) for (int i = -3; i <= 3 && top; i++) top = (i == 0 && j == 0) || Range.Height(x + i * step, z + j * step) < y; if (!top) continue;
            // Walk up the last metres.
            var at = new Vector2(x, z); for (float s = 150; s > 8; s *= .6f) for (int k = 0; k < 8; k++) { var to = at + new Vector2(MathF.Cos(k * MathF.PI / 4), MathF.Sin(k * MathF.PI / 4)) * s; float h = Range.Height(to.X, to.Y); if (h > y) (at, y) = (to, h); }
            found.Add(new(at.X, y, at.Y, (found.Count * .618f) % 1));
        }
        return [.. found.OrderByDescending(p => p.Y).Take(36)];
    }

    /// <summary>One flag, because some places see the range only through a gap.</summary>
    public void Every(Scene scene, World world) { if (world.Level.Places.OfType<Mountains>().Any()) scene.Batches.Add(new(new Mesh([new(), new(), new()], [0, 1, 2]) { Shading = Look }, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Transparent }); }
    public void Draw(Scene scene, World world, in Sight sight, Vector2 wind)
    {
        // Only where the range itself stands, and not in a storm that hides it.
        if (world.Level.Places.OfType<Mountains>().FirstOrDefault() is not { } range || world.Air.Deep > .1f || world.Air.Snow > .4f) return; float speed = wind.Length(); if (speed < 1) return; wind /= speed;
        if (_indices == null)
        {
            var all = new List<uint>(); for (int j = 0; j <= High; j++) for (int i = 0; i <= Long; i++) { var uv = new Vector2(i / (float)Long, j / (float)High); _vertices[j * (Long + 1) + i] = new(new(uv.X, uv.Y * 2 - 1, 0), Vector3.UnitZ, Vector4.One, uv); if (i == Long || j == High) continue; uint a = (uint)(j * (Long + 1) + i), b = a + 1, c = a + Long + 2, d = a + Long + 1; all.AddRange([a, b, c, a, c, d]); }
            _indices = [.. all];
        }
        // One that blows toward the eye or away from it would be a white ball in the sky, so it gets short.
        var flags = new List<(float Far, Instance I)>(Peaks.Length * 2);
        foreach (var p in Peaks) for (int k = 0; k < 2; k++)
        {
            var at = range.Seen(p.X, p.Z) - new Vector3(0, 60, 0); var to = sight.Eye - at; float far = to.Length(); if (far < 2500) continue; to /= far; var along = Vector3.Normalize(new Vector3(wind.X, .10f + .08f * k, wind.Y)); var up = Vector3.Cross(along, to); float aside = up.Length(); if (aside < .3f) continue; up = Vector3.Normalize(up); if (up.Y < 0) up = -up;
            float length = (1500 + 2100 * p.W) * (k == 0 ? 1 : .55f) * Math.Clamp(speed / 12, .5f, 1.6f) * Range.Smooth(.3f, .75f, aside) * Range.Smooth(2500, 5500, far), wide = length * (k == 0 ? .15f : .22f); var a = along * length; var b = up * wide; var n = to * 1f;
            flags.Add((far, new(new(a.X, a.Y, a.Z, 0, b.X, b.Y, b.Z, 0, n.X, n.Y, n.Z, 0, at.X, at.Y, at.Z, 1), new(p.W + k * .37f, length, speed, k))));
        }
        if (flags.Count == 0) return; flags.Sort((x, y) => y.Far.CompareTo(x.Far));
        scene.Batches.Add(new(new Mesh(_vertices, _indices) { Shading = Look }, [.. flags.Select(f => f.I)]) { Passes = RenderPass.Transparent, Id = "banners" });
    }
}
