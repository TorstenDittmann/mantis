using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// What lies on the third sledge in the round tower: Gedney and the dog Juno below a tarpaulin, packed with care by somebody who collects. The cloth is a real one.
/// It has settled over both of them before anybody comes, and the hands of the player pull its edge back. It is only for the picture.
/// </summary>
internal sealed class Wrapped(Matrix4x4 pose)
{
    private const int Columns = 30, Rows = 44; private const float Wide = 1.46f, Long = 2.16f, Deck = .362f;
    private static readonly (string From, string To, float Thick)[] Limbs =
    [
        ("pelvis", "spine_03", .15f), ("spine_03", "neck_01", .125f), ("neck_01", "head", .10f), ("upperarm_l", "lowerarm_l", .07f), ("upperarm_r", "lowerarm_r", .07f), ("lowerarm_l", "hand_l", .06f), ("lowerarm_r", "hand_r", .06f),
        ("thigh_l", "calf_l", .09f), ("thigh_r", "calf_r", .09f), ("calf_l", "foot_l", .075f), ("calf_r", "foot_r", .075f), ("foot_l", "ball_l", .06f), ("foot_r", "ball_r", .06f),
    ];
    private Body? _man; private HoundMotion? _dog; private SkinPose? _coat; private Matrix4x4 _lies, _half; private Mesh? _plaster, _scarf;
    private ClothMesh? _mesh; private Cloth? _cloth; private Vector3[] _goal = [], _edge = []; private ClothCollider[] _under = []; private int _fell, _still; private float _share, _shown;

    /// <summary>Whether the cloth has settled.</summary>
    public bool Ready => _fell >= Settles; private const int Settles = 150;

    /// <summary>Lay both of them down and throw the cloth over them, in short steps.</summary>
    public IEnumerable<float> Load()
    {
        static Bearing Stiff() => new(default, 0, 0, "stiff-lie", 0, null, default, 1, 0, null, 0, 0, null, 0, .16f, false);
        _man = new("gedney"); yield return .1f; _man.Tick(Stiff()); _man.Tick(Stiff());
        // However the clip leaves him, he lies on his back with his head to the front of the sledge.
        var limbs = _man.Limbs(_man.Place(default, 0)); Vector3 At(string bone) => limbs[Wardrobe.Bone(bone)].Translation; string head = Wardrobe.Rest.Any(b => b.Name == "Head") ? "Head" : "head"; var hips = At("pelvis"); var way = At(head) - hips; float turn = Atan2(-way.X, -way.Z);
        var place = Matrix4x4.CreateTranslation(-hips) * Matrix4x4.CreateRotationY(-turn) * Matrix4x4.CreateTranslation(0, Deck + .135f, .02f) * pose; _lies = _man.Place(default, 0) * place; limbs = _man.Limbs(_lies); yield return .2f;
        // The dog is made piece by piece, or a page would stand still for two seconds.
        foreach (bool _ in HoundLook.Load()) yield return .25f;
        _dog = new(3); var spot = Vector3.Transform(new Vector3(.02f, Deck + .20f, .34f), pose); for (int i = 0; i < 2; i++) _dog.Tick(new(spot, Atan2(-pose.M31, pose.M33) + PI / 2, "sleep", 400, null, false, 0), at => at with { Y = spot.Y }); _coat = HoundLook.Near.CreatePose(SkinningMode.Gpu); yield return .3f;

        var points = new Vertex[(Columns + 1) * (Rows + 1)]; var order = new List<uint>();
        for (int j = 0; j <= Rows; j++) for (int i = 0; i <= Columns; i++)
        {
            float u = i / (float)Columns, v = j / (float)Rows; bool edge = i == 0 || j == 0 || i == Columns || j == Rows; var at = Vector3.Transform(new Vector3((u - .5f) * Wide, 1.0f + .014f * Sin(u * 29) * Sin(v * 21), -1.02f + v * Long), pose);
            points[j * (Columns + 1) + i] = new(at, Vector3.UnitY, new(.92f, .30f, edge ? .6f : 0, .02f / 8), new(u * Wide, v * Long)); if (i < Columns && j < Rows) { uint a = (uint)(j * (Columns + 1) + i), b = a + 1, c = a + Columns + 1, d = c + 1; order.AddRange([a, c, b, b, c, d]); }
        }
        _mesh = new(new Mesh(points, [.. order]) { Shading = Wardrobe.Canvas(new(.135f, .125f, .08f)) }, .007f); yield return .4f;
        var under = new List<ClothCollider> { ClothCollider.Plane(new(0, pose.M42, 0), Vector3.UnitY), ClothCollider.Box(Vector3.Transform(new Vector3(0, Deck - .04f, .05f), pose), new(.31f, .04f, 1.16f), Quaternion.CreateFromRotationMatrix(pose)) };
        foreach (var (from, to, thick) in Limbs) under.Add(ClothCollider.Capsule(At(from), At(to == "head" ? head : to), thick)); var face = Vector3.Normalize(At(head) - At("neck_01")); under.Add(ClothCollider.Capsule(At(head), At(head) + face * .10f, .125f));
        // The dog lies across his knees.
        var along = Vector3.TransformNormal(Vector3.UnitX, pose); under.Add(ClothCollider.Capsule(spot - along * .28f + new Vector3(0, .10f, 0), spot + along * .28f + new Vector3(0, .10f, 0), .25f)); under.Add(ClothCollider.Capsule(Vector3.Transform(new Vector3(-.34f, 1.17f, 1.48f), pose), Vector3.Transform(new Vector3(.34f, 1.17f, 1.48f), pose), .03f)); foreach (float s in (float[])[-.28f, .28f]) under.Add(ClothCollider.Capsule(Vector3.Transform(new Vector3(s, .3f, 1.10f), pose), Vector3.Transform(new Vector3(s, 1.16f, 1.47f), pose), .025f)); // The scarf keeps the cloth off as well: a ball for every nine centimetres of it.
        _scarf = Knitted.Of(Casts.Of("scarf", Nothing, "c10/laid")); _plaster = Tape(Casts.Of("plaster", Nothing, "c10/laid")); static Mesh Nothing() => new(new Vertex[3], [0, 1, 2]);
        var balls = new List<Vector3>(); foreach (var v in _scarf.Vertices) if (balls.All(b => Vector3.DistanceSquared(b, v.Position) > .09f * .09f)) balls.Add(v.Position); foreach (var ball in balls) under.Add(ClothCollider.Sphere(Vector3.Transform(ball - new Vector3(0, .02f, 0), pose), .055f));
        _under = [.. under];
        var start = Points(); _cloth = new(_mesh.Design, _ => float.PositiveInfinity, new() { Weight = 1.1f, Stiffness = .10f, Friction = .8f, Damping = .35f, Drag = .1f, Room = .018f, Steps = 7, JumpDistance = 50 }); _cloth.Reset(start); _goal = start;
        while (_fell < Settles) { for (int k = 0; k < 3; k++, _fell++) _cloth.Step(_goal, null, _under); yield return .4f + .55f * _fell / Settles; }
        // From now on the hands have its edge at the head.
        _goal = new Vector3[start.Length]; for (int i = 0; i < start.Length; i++) _goal[i] = _cloth.At(i); _edge = (Vector3[])_goal.Clone(); var held = _mesh.Design; float front = Vector3.Dot(Vector3.Transform(new Vector3(0, 0, -1.02f), pose), Back);
        _cloth = new(held, p => Vector3.Dot(p, Back) - front < .02f ? 0 : float.PositiveInfinity, new() { Weight = 1.1f, Stiffness = .22f, Friction = .7f, Damping = .4f, Drag = .1f, Room = .018f, Steps = 7, JumpDistance = 50 }); _cloth.Reset(_goal); _still = 0;
        // Before her nose lies the half of a biscuit that was in his pocket.
        var nose = _dog.Bones[HoundBody.Skull].Translation; var dog = Matrix4x4.CreateRotationY(-_dog.Place.Turn) * Matrix4x4.CreateTranslation(_dog.Place.At); _half = Matrix4x4.CreateRotationY(.5f) * Matrix4x4.CreateTranslation(Vector3.Transform(nose + Vector3.Transform(new Vector3(0, .30f, 0), _dog.Bones[HoundBody.Skull].Rotation), dog));
        // Whoever comes back later finds it as it was left.
        for (int i = 0; i < 240 && _share == 1; i++) { Tick(1); if (i % 3 == 2) yield return .99f; }
        yield return 1;
    }
    /// <summary>How he lies, and where his bones are then, as soon as <see cref="Load"/> has come that far.</summary>
    internal (Matrix4x4 Place, Matrix4x4[] Limbs)? Lies => _lies.M44 == 0 || _man == null ? null : (_lies, _man.Limbs(_lies));
    // Woven tape over a piece of gauze. V is 0 to 1 across a tape, and 2 to 3 on the gauze, where U says how far a place is from the middle.
    private static Mesh Tape(Mesh mesh)
    {
        return new Mesh([.. mesh.Vertices.Select(v =>
        {
            float worn = SeededNoise.Fractal(v.Position * 90, 3, 41); if (v.UV.Y >= 2) { float seeps = Exp(-Pow(v.UV.X / (.016f + .010f * worn), 2)); return v with { Color = new(Vector3.Lerp(new(1.15f, 1.08f, .94f), new(.20f, .055f, .030f), .85f * seeps), 1), UV = new(v.Position.X, v.Position.Z) }; }
            float rim = Pow(Abs(v.UV.Y * 2 - 1), 5), dirt = Math.Clamp(rim * (.65f + 1.4f * worn) + .22f * Max(0, worn), 0, 1); return v with { Color = new(Vector3.Lerp(new(1.05f, .95f, .85f), new(.34f, .27f, .20f), dirt), 1), UV = new(v.UV.X, v.UV.Y * .011f) };
        })], mesh.Indices) { Shading = Matter.Of("canvas", new Wear(Dirt: .15f, Edges: 0) { Relief = .9f, Uneven = .2f }, .30f) }.Drawn();
    }
    private Vector3 Back => Vector3.TransformNormal(Vector3.UnitZ, pose);
    private Vector3[] Points() { var list = new Vector3[_mesh!.Design.Points.Length]; for (int i = 0; i < list.Length; i++) list[i] = _mesh.Design.Points[i]; return list; }

    /// <summary>Lay the cloth over both of them again, as it fell.</summary>
    public void Cover()
    {
        (_share, _shown, _still) = (0, 0, 0); if (_cloth == null || !Ready || _edge.Length == 0) return; _goal = (Vector3[])_edge.Clone(); _cloth.Reset(_goal);
    }
    /// <param name="share">How far the cloth is pulled back, from 0 to 1.</param>
    public void Tick(float share)
    {
        _share = share; if (_cloth == null || !Ready) return; float before = _shown; _shown += Math.Clamp(share - _shown, -.02f, .009f); if (Abs(_shown - before) > 1e-5f) _still = 0; else if (++_still > 100) return; if (_still > 100 || _shown == 0 && _still > 0) return;
        // The edge comes up, goes back over both of them, and falls behind the bar that one pushes the sledge with. There the cloth stays.
        float s = _shown, back = 2.74f * s * s * (3 - 2 * s), up = .92f * Sin(Min(1, s * 1.25f) * PI / 2) - .62f * Max(0, s - .8f) / .2f; var move = Back * back + new Vector3(0, up, 0); for (int i = 0; i < _goal.Length; i++) _goal[i] = _edge[i] + move; _cloth.Step(_goal, null, _under);
    }

    public void Draw(Scene scene, in Sight sight)
    {
        if (_man == null || _dog == null || _coat == null || _cloth == null || _mesh == null) return; float far = Vector3.Distance(sight.Eye, pose.Translation); if (far > 60) return; bool moves = _still <= 100;
        if (_shown > .01f)
        {
            _man.Draw(scene, _lies, 1, far, "gedney"); _coat.Blend(_dog.Before, _dog.Bones, 1); _coat.AddTo(scene, Matrix4x4.CreateRotationY(-_dog.Place.Turn) * Matrix4x4.CreateTranslation(_dog.Place.At), new(0, .10f, .16f, .3f)); if (_plaster != null) scene.Batches.Add(new(_plaster, [new(pose, Vector4.One)]) { Id = "plaster" }); if (_scarf != null) { scene.Batches.Add(new(_scarf, [new(pose, Vector4.One)]) { Id = "scarf" }); scene.Batches.Add(Biscuit.Half(true, _half)); }
        }
        scene.Batches.Add(_mesh.Draw(_cloth, moves ? sight.Blend : 1) with { Instances = [new(Matrix4x4.Identity, new(0, 0, 0, .16f))], Id = "gedney-cloth" });
    }
}
