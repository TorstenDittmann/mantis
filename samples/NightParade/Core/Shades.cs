using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The sun draws four maps of shadows, each for a stretch of the way in front of the eyes. A thing casts only into those that its shadow can reach,
/// so that a sword in the hand is not drawn into the map of the far hills. A batch that already names its maps keeps its choice, and so does what stands for ever, whose shadows are kept anyway.
/// </summary>
internal static class Shades
{
    private const int Most = 256;
    private static readonly ConditionalWeakTable<Mesh, StrongBox<float>> Wide = [];

    /// <summary>Plants up to the shoulder. A mirror inside a room leaves them out: it would draw the whole wood six times.</summary>
    public const int Plants = 1 << 12;
    /// <summary>Straw, carving and other fine work of many triangles. It casts into the near maps of the sun, but no lamp throws its shadow.</summary>
    public const int Fine = 1 << 13;
    /// <summary>The ground. A lamp that stands on it would draw many squares of it into its maps, and none of them throws a shadow that one sees.</summary>
    public const int Soil = 1 << 14;
    /// <summary>Walls and roof of a house that one sees from some way off. Mirrors show them, and no lamp draws them into its maps.</summary>
    public const int Walls = 1 << 15;
    /// <summary>What stands in a room. The sea before its door does not show it, and neither does the mirror in the room.</summary>
    public const int Rooms = 1 << 11;
    /// <summary>The walls of a house with such a room, while the eye is in it. The sea does not show them, and the mirror in the room shows little else.</summary>
    public const int Around = 1 << 8;
    /// <summary>What the mirror inside a room shows.</summary>
    public const int Mirrored = LiveReflection.AllLayers & ~(Plants | Fine | Rooms | Blade.Limbs.Layer);

    // Whoever draws a house makes a new array for it in every picture. The renderer keeps the shadow of a thing only while it gets the same array again, so it gets the one from before.
    // And what was not drawn for some seconds is let go, or a house far behind would stay in memory for its shadow.
    private static readonly Dictionary<(Mesh, Matrix4x4), (Instance[] At, int Seen)> Kept = []; private static int _picture;
    private static Instance[] Same(in Batch b, out bool stands)
    {
        stands = true; var key = (b.Mesh, b.Instances[0].Model); if (Kept.TryGetValue(key, out var old) && (old.At == b.Instances || old.At.AsSpan().SequenceEqual(b.Instances))) { if (old.Seen != _picture) Kept[key] = (old.At, _picture); return old.At; }
        // What moves leaves a new entry behind in every picture.
        stands = false; if (Kept.Count > 6000) Kept.Clear(); Kept[key] = (b.Instances, _picture); return b.Instances;
    }

    /// <summary>The eye is in a room. Lamps in other houses throw no shadows then, since one sees at most their light.</summary>
    public static bool Indoors;

    public static void Choose(Scene scene, Vector3 eye)
    {
        if (++_picture % 300 == 0) foreach (var (key, kept) in Kept) if (_picture - kept.Seen > 600) Kept.Remove(key);
        if (scene.SunShadows is not { } maps || scene.Lighting is not { } light) return;
        Span<ShadowCascade> all = stackalloc ShadowCascade[SunShadows.MaxCascades]; var sun = Vector3.Normalize(light.SunExposure.AsVector3());
        int count = SunCascades.Fit(scene.ViewProjection, eye, sun, maps, all); float flat = MathF.Sqrt(sun.X * sun.X + sun.Z * sun.Z) / MathF.Max(sun.Y, .05f);
        // The arms stand so close to your own lantern that they would fill its maps. A light that names a far start is the moon, which shines into this room from outside.
        scene.LocalLights = [.. scene.LocalLights.Select(l => l.Shadows && Indoors && l.Near < 10 && Vector3.Distance(l.Position, eye) > 12 ? l with { Shadows = false, Range = l.Range * .7f } : l.Shadows ? l with { ShadowLayers = l.ShadowLayers & ~(Fine | Soil | Walls | Blade.Limbs.Layer) } : l)];
        for (int i = 0, end = scene.Batches.Count; i < end; i++)
        {
            var b = scene.Batches[i]; if (b.Instances.Length == 0) continue;
            bool house = b.StaticTransforms && (b.Id?.StartsWith("home-") == true || b.Id?.StartsWith("yunomori-") == true); bool stands = b.StaticTransforms; if (house && b.InstanceRevision == 0) scene.Batches[i] = b = b with { Instances = Same(b, out stands) };
            if (b.Layers == 1 && house && (b.ShadowCascades is > 0 and < 4 || !stands) && b.Mesh.IndexCount > 36_000) scene.Batches[i] = b = b with { Layers = Fine };
            // Paths, straw, leaves and ditches lie on the ground, and their shadow would lie under them.
            if (b.StaticTransforms && b.Id != null && (b.Passes & RenderPass.Shadow) != 0 && b.Instances.Length == 1 && b.Mesh.IndexCount > 1800 && b.Mesh.Skin == null && Lies(b.Mesh, b.Instances[0].Model)) { scene.Batches[i] = b with { Passes = b.Passes & ~RenderPass.Shadow }; continue; }
            // On what is carried, worn lacquer and gold lie on posts and boards that throw the same shadow.
            if (house && !stands && b.Mesh.IndexCount > 36_000) scene.Batches[i] = b = b with { ShadowCascades = b.ShadowCascades & 1 };
            if ((b.Passes & RenderPass.Shadow) == 0 || b.Bounds != null || stands || !house && b.ShadowCascades != Batch.AllCascades || b.Instances.Length is 0 or > Most) continue;
            // Cords and fittings lie on cloth and wood that throw the same shadow.
            if (b.FirstPerson && b.Layers != Blade.Limbs.Layer && b.Id is not ("arm-cord" or "arm-iron") && (b.Id?.StartsWith("arm-") == true || b.Id?.StartsWith("sleeve-") == true || b.Id is "katana-wrap" or "katana-iron"))
            {
                // Your arms and the hilt in them throw a shadow by the moon, and none by lamps, whose light they catch from close by. So their shadow is a batch of its own.
                scene.Batches.Add(b with { ShadowCascades = 1, Passes = RenderPass.Shadow, Layers = Blade.Limbs.Layer }); scene.Batches[i] = b with { Passes = b.Passes & ~RenderPass.Shadow }; continue;
            }
            if (b.FirstPerson) { scene.Batches[i] = b with { ShadowCascades = 1, Passes = b.Id is "arm-cord" or "arm-iron" or "katana-brass" ? b.Passes & ~RenderPass.Shadow : b.Passes }; continue; }
            // Bones carry a body away from the place that its batch names.
            var skin = b.Mesh.Skin; var heart = skin == null ? default : (skin.Min + skin.Max) / 2; float size = skin == null ? Wide.GetValue(b.Mesh, Measure).Value : Vector3.Distance(skin.Min, skin.Max) / 2, last = 0; if (size > 6) continue;
            foreach (ref readonly var at in b.Instances.AsSpan())
            {
                var m = at.Model; float grown = MathF.Sqrt(MathF.Max(m.M11 * m.M11 + m.M12 * m.M12 + m.M13 * m.M13, MathF.Max(m.M21 * m.M21 + m.M22 * m.M22 + m.M23 * m.M23, m.M31 * m.M31 + m.M32 * m.M32 + m.M33 * m.M33))), r = size * grown;
                // It may stand a little above the ground, and a moving body reaches further than one at rest.
                last = MathF.Max(last, Vector3.Distance(Vector3.Transform(heart, m), eye) + 1.4f * r + (2.8f * r + 1) * flat);
            }
            int reach = 1; while (reach < count && all[reach].Near < last) reach++;
            if (reach < count) scene.Batches[i] = b with { ShadowCascades = b.ShadowCascades & (1 << reach) - 1 };
        }
    }

    private static readonly ConditionalWeakTable<Mesh, StrongBox<bool>> Low = [];
    /// <summary>Whether nearly all of it lies on the ground, no higher than a hand is wide. It is found out once, beside the game. What lies deeper stands in a cellar, where lamps throw shadows.</summary>
    private static bool Lies(Mesh mesh, Matrix4x4 at)
    {
        if (Low.TryGetValue(mesh, out var known)) return known.Value; var answer = new StrongBox<bool>(false); Low.Add(mesh, answer);
        Backstage.Run(() =>
        {
            var points = mesh.Vertices; var corners = mesh.Indices; int all = corners.Length / 3, step = Math.Max(1, all / 700), tried = 0, low = 0; if (points.Length == 0) return;
            for (int t = 0; t < all; t += step) { tried++; bool lies = true; for (int c = 0; c < 3 && lies; c++) { var p = Vector3.Transform(points[(int)corners[t * 3 + c]].Position, at); lies = p.Y - Ground.On(p).Y is > -.6f and < .09f; } if (lies) low++; }
            answer.Value = low > .8f * tried;
        });
        return false;
    }

    private static StrongBox<float> Measure(Mesh mesh) { float far = 0; foreach (ref readonly var v in mesh.Vertices.AsSpan()) far = MathF.Max(far, v.Position.LengthSquared()); return new(MathF.Sqrt(far)); }
}
