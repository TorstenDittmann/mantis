using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What Danforth throws out of the window on his side: a box of food, a roll of blankets that comes open, a can of petrol. One sees each of them go. Only a picture.</summary>
internal sealed class Freight
{
    private struct Thing { public int Kind, Age; public Vector3 At, Was, Way; public Quaternion Turn, Before; public Vector3 Spin; }
    private readonly List<Thing> _all = [];
    private static readonly string[] Names = ["the food", "the blankets", "the spare petrol"];

    public void Throw(string name, Plane plane)
    {
        int kind = Math.Max(0, Array.IndexOf(Names, name)); Vector3 On(Vector3 v) => Exact.Rotate(v, plane.Turn);
        for (int i = 0; i < (kind == 0 ? 2 : 3); i++) { var at = plane.At + On(new(1.75f + .25f * i, .55f - .1f * i, -6.6f - 1.1f * i)); _all.Add(new() { Kind = kind, At = at, Was = at, Way = plane.Velocity + On(new(2.2f + .5f * i, 1.4f - .4f * i, -5 - i)), Turn = plane.Turn, Before = plane.Turn, Spin = new(3 + i, 2 - i * 1.5f, 4 - 2 * i) }); }
    }
    public void Tick()
    {
        for (int i = _all.Count - 1; i >= 0; i--)
        {
            var t = _all[i]; if (++t.Age > 900) { _all.RemoveAt(i); continue; } t.Was = t.At; t.Before = t.Turn; float speed = t.Way.Length(), holds = t.Kind == 1 && t.Age > 14 ? .0075f : .0026f; t.Way -= t.Way * MathF.Min(.2f, holds * speed * World.Dt); t.Way.Y -= 9.8f * World.Dt; t.At += t.Way * World.Dt;
            t.Turn = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.Normalize(t.Spin), t.Spin.Length() * World.Dt) * t.Turn); _all[i] = t;
        }
    }
    public void Draw(Scene scene, in Sight sight)
    {
        if (_all.Count == 0) return; for (int kind = 0; kind < 3; kind++)
        {
            var some = new List<Instance>(); var open = new List<Instance>(); foreach (var t in _all) if (t.Kind == kind) (kind == 1 && t.Age > 14 ? open : some).Add(new(Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(t.Before, t.Turn, sight.Blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(t.Was, t.At, sight.Blend)), Vector4.One));
            if (some.Count > 0) scene.Batches.Add(new(Made(kind), [.. some]) { Id = "freight" }); if (open.Count > 0) scene.Batches.Add(new(Made(3), [.. open]) { Id = "freight" });
        }
    }
    /// <summary>Make everything ready before it is needed.</summary>
    public static void Ready() { for (int i = 0; i < 4; i++) Made(i); }
    private static Mesh Made(int kind) => Planes.Part("freight-" + kind, s =>
    {
        var no = Quaternion.Identity; if (kind == 0) { s.Slab(Metal.Wood, default, new(.62f, .40f, .44f), no, .006f, .5f, .15f); foreach (float x in (float[])[-.26f, .26f]) foreach (float z in (float[])[-.225f, .225f]) s.Slab(Metal.Wood, new(x, 0, z), new(.07f, .40f, .018f), no, .004f, .7f, .3f); foreach (float x in (float[])[-.18f, .18f]) s.Slab(Metal.Iron, new(x, 0, 0), new(.03f, .412f, .452f), no, .002f, .6f); }
        else if (kind == 1) { s.Lathe(Metal.Wool, new(-.36f, 0, 0), Vector3.UnitX, [new(0, 0), new(.13f, .01f), new(.175f, .05f), new(.18f, .18f), new(.155f, .22f), new(.18f, .27f), new(.18f, .47f), new(.155f, .51f), new(.175f, .67f), new(.13f, .71f), new(0, .72f)], 18, .4f, .5f); }
        else if (kind == 2) { s.Slab(Metal.Enamel, default, new(.30f, .46f, .18f), no, .03f, .5f, .6f); s.Lathe(Metal.Brass, new(.08f, .23f, 0), Vector3.UnitY, [new(.03f, 0), new(.03f, .03f), new(0, .032f)], 12, .5f); s.Pipe(Metal.Iron, [new(-.10f, .22f, 0), new(-.08f, .28f, 0), new(.0f, .28f, 0), new(.02f, .22f, 0)], .008f, 6, .4f); }
        // A blanket that has come open, with waves in it, seen from both sides.
        else for (int side = -1; side <= 1; side += 2) { int k = side; s.Sheet(Metal.Wool, Smith.Steps(-1, 1, 12), Smith.Steps(-1, 1, 12), (u, v) => new(u * .8f, .16f * MathF.Sin(u * 3.1f + v * 1.7f) + .10f * MathF.Sin(v * 5 - u) + .003f * k, v * 1.05f), (u, v) => new(u * .8f, v * 1.05f), _ => new(0, k, 0), .4f, .5f); }
    }, Planes.Skin(new(.1f, 0, .2f, 0), new(.3f, .954f, .2f, 0)));
}
