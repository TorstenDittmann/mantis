using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Hounds;

/// <summary>
/// The things that lie on the trail of a beast. Each says something about it to whoever looks closely,
/// and the prints around it, see <see cref="Marks"/>, say the rest.
/// </summary>
internal static partial class Finds
{
    /// <summary>In reach of a hand, across a clearing, between the trees, and what casts the shadow. Triangles at most, how small a thing may be, and up to which distance.</summary>
    public static readonly (string Name, int Most, float Least, float Far)[] Levels = [("touch", 36000, 0, 5), ("near", 9000, .012f, 13), ("far", 3600, .05f, 1000), ("shade", 1500, .09f, 0)];
    private static readonly Assets Store = Assets.Load(typeof(Finds).Assembly);
    private static readonly ConditionalWeakTable<Sign, Batch[]> Known = [];

    /// <summary>All levels of a thing at its place. Its foot follows the land there.</summary>
    private static Batch[] Lay(string look, Vector3? at)
    {
        if (!All.Contains(look)) return []; var parts = Store.Rig("hounds_find_" + look).Parts;
        return [.. Levels.Select(l =>
        {
            var from = parts.First(p => p.Name == l.Name).Mesh; var points = from.Vertices.ToArray(); bool shade = l.Name == "shade";
            if (at is { } p) for (int i = 0; i < points.Length; i++) { var q = points[i].Position; points[i] = points[i] with { Position = q with { Y = q.Y + Ground.Height(p.X + q.X, p.Z + q.Z) - p.Y } }; }
            return new Batch(new Mesh(points, from.Indices) { Shading = Craft.Look }, [new(Matrix4x4.CreateTranslation(at ?? default), Vector4.One)]) { Id = "find", StaticTransforms = true, Passes = shade ? RenderPass.Shadow : RenderPass.Color, ShadowCascades = 1 };
        })];
    }
    private static void Put(Scene scene, Batch[] all, float far)
    {
        if (all.Length == 0) return; int level = Array.FindIndex(Levels, l => far < l.Far); scene.Batches.Add(all[level]); if (far < 30) scene.Batches.Add(all[^1]);
    }

    public static void Draw(Canvas canvas, Sign sign)
    {
        if (!canvas.Sees(sign.At + new Vector3(0, 1, 0), 6, 60)) return;
        Put(canvas.Scene, Known.GetValue(sign, s => Lay(s.Look, s.At)), Vector3.Distance(sign.At + new Vector3(0, 1, 0), canvas.Eye));
        // A little light of the moon comes down on it between the crowns, or nobody would ever see it.
        float far = Vector3.Distance(sign.At, canvas.Eye); if (far > 38) return; float near = Grain.Smooth(38, 26, far); bool wide = sign.Look == "camp";
        var from = sign.At + new Vector3(wide ? .2f : -1.1f, wide ? 6.5f : 5.2f, wide ? 1.6f : 1.4f); var on = sign.At + new Vector3(wide ? 1.2f : 0, sign.Look is "Hihi0" or "Hihi3" ? 1.4f : sign.Look is "Hihi1" or "branch" ? 2 : .3f, wide ? -1 : 0);
        canvas.Lights.Add(LocalLight.Spot(from, new Vector3(.50f, .68f, 1) * ((wide ? 11 : 6.5f) * near), 11, Vector3.Normalize(on - from), wide ? .34f : .13f, wide ? .62f : .30f));
    }

    public static void Shows() { foreach (string look in All) for (int i = 0; i < 3; i++) { int level = i; Batch[]? all = null; Show.Add($"find-{look}{(i == 0 ? "" : "-" + Levels[i].Name)}", c => { all ??= Lay(look, null); c.Scene.Batches.Add(all[level]); c.Scene.Batches.Add(all[^1]); }); } }

    private static readonly Sign Mother = new(Ground.On(new(6.9f, 0, -52.4f)), "cords", "", false);
    public static void Along(Canvas canvas) => Draw(canvas, Mother);
}
