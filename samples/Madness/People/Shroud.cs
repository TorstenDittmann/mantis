using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A tarpaulin over a man who lies in the snow. It falls on him once, before anybody looks, and then stays as it fell: snow holds its edges, and only one
/// corner is loose and beats in the wind. His boots stick out below it. It is only for the picture.
/// </summary>
internal sealed class Shroud
{
    private const int Columns = 34, Rows = 50; private const float Wide = 1.38f, Long = 1.86f;
    private static readonly (string From, string To, float Thick)[] Limbs =
    [
        ("pelvis", "spine_03", .155f), ("spine_03", "neck_01", .13f), ("head", "head", .155f), ("upperarm_l", "lowerarm_l", .075f), ("upperarm_r", "lowerarm_r", .075f), ("lowerarm_l", "hand_l", .065f), ("lowerarm_r", "hand_r", .065f),
        ("thigh_l", "calf_l", .095f), ("thigh_r", "calf_r", .095f), ("calf_l", "foot_l", .075f), ("calf_r", "foot_r", .075f), ("foot_l", "ball_l", .06f), ("foot_r", "ball_r", .06f),
    ];
    private readonly ClothMesh _mesh; private readonly Vector3[] _rest; private readonly Cloth _held;

    /// <param name="limbs">The bones of the man as he lies, in the world.</param>
    public Shroud(string id, ReadOnlySpan<Matrix4x4> limbs, Vector3 feet, Vector3 colour)
    {
        // The sheet lies along him, from beyond his head to his shins.
        Vector3 At(ReadOnlySpan<Matrix4x4> all, string bone) => all[Wardrobe.Bone(bone)].Translation; int seed = 0; foreach (char c in id) seed = seed * 31 + c; _seed = seed & 1023; float turn = ((seed & 255) / 255f - .5f) * .16f;
        Vector3 crown = At(limbs, Wardrobe.Rest.Any(b => b.Name == "Head") ? "Head" : "head"), hips = At(limbs, "pelvis"); var along = hips - crown; along.Y = 0; along = Vector3.Normalize(Vector3.TransformNormal(along, Matrix4x4.CreateRotationY(turn))); var aside = new Vector3(along.Z, 0, -along.X); var top = new Vector3(crown.X, 0, crown.Z) - along * .34f;
        var points = new Vertex[(Columns + 1) * (Rows + 1)]; var order = new List<uint>();
        for (int j = 0; j <= Rows; j++) for (int i = 0; i <= Columns; i++)
        {
            float u = i / (float)Columns, v = j / (float)Rows; var at = top + aside * ((u - .5f) * Wide) + along * (v * Long); at.Y = feet.Y + .62f + .012f * Sin(u * 31 + seed) * Sin(v * 23); bool edge = i == 0 || j == 0 || i == Columns || j == Rows;
            points[j * (Columns + 1) + i] = new(at, Vector3.UnitY, new(.92f, .30f, edge ? .6f : 0, .02f / 8), new(u * Wide, v * Long)); if (i < Columns && j < Rows) { uint a = (uint)(j * (Columns + 1) + i), b = a + 1, c = a + Columns + 1, d = c + 1; order.AddRange([a, c, b, b, c, d]); }
        }
        _mesh = new(new Mesh(points, [.. order]) { Shading = Wardrobe.Canvas(colour) }, .006f); int count = _mesh.Design.Points.Length; var start = new Vector3[count]; for (int i = 0; i < count; i++) start[i] = _mesh.Design.Points[i];
        var fall = new Cloth(_mesh.Design, _ => float.PositiveInfinity, new() { Weight = .9f, Stiffness = .2f, Friction = .75f, Damping = .3f, Drag = .1f, Room = .018f, Steps = 8, JumpDistance = 50 }); fall.Reset(start); var under = new List<ClothCollider> { ClothCollider.Plane(new(0, feet.Y, 0), Vector3.UnitY) };
        foreach (var (from, to, thick) in Limbs) { string f = from == "head" ? Wardrobe.Rest.Any(b => b.Name == "Head") ? "Head" : "head" : from; Vector3 a = At(limbs, f), b = from == "head" ? a + Vector3.Normalize(a - At(limbs, "neck_01")) * .11f : At(limbs, to); under.Add(ClothCollider.Capsule(a, b, thick)); }
        // His coat stands up in folds over his hips and his chest.
        under.Add(ClothCollider.Capsule(At(limbs, "pelvis") + new Vector3(0, .10f, 0), At(limbs, "spine_02") + new Vector3(0, .06f, 0), .20f)); foreach (string side in (string[])["_l", "_r"]) under.Add(ClothCollider.Capsule(At(limbs, "thigh" + side) + new Vector3(0, .08f, 0), (At(limbs, "calf" + side) + At(limbs, "thigh" + side)) / 2 + new Vector3(0, .05f, 0), .17f, .12f));
        for (int tick = 0; tick < 120; tick++) fall.Step(start, null, [.. under]); _rest = new Vector3[count]; for (int i = 0; i < count; i++) _rest[i] = fall.At(i);
        // One corner at his feet is not weighed down.
        var loose = _mesh.Design.Points[(seed & 1) == 0 ? count - 1 : count - 1 - Columns]; _held = new(_mesh.Design, p => Max(0, .42f - Vector3.Distance(new(p.X, 0, p.Z), new(loose.X, 0, loose.Z))) * .55f, new() { Weight = .35f, Stiffness = .25f, Damping = .5f, JumpDistance = 50 }); _held.Reset(_rest); _floor = [ClothCollider.Plane(new(0, feet.Y, 0), Vector3.UnitY)];
    }
    private readonly ClothCollider[] _floor; private readonly int _seed;

    public void Tick(Vector3 wind, int tick)
    {
        _held.Step(_rest, WindField.Steady(new Vector2(wind.X, wind.Z) * 1.1f, .6f, tick / 60.0, _seed, 3), _floor);
    }
    public void Draw(Scene scene, float blend, float frost, string name) => scene.Batches.Add(_mesh.Draw(_held, blend) with { Instances = [new(Matrix4x4.Identity, new(0, 0, 0, Min(frost, 1) * .55f))], Id = name });
}
