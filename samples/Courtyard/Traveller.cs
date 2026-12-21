using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The traveller: a human figure with its clips, and the animator that plays them. Art/traveller.py builds the
/// rig. Walking feet move back at exactly the clip's speed, and climbing hands and feet stay on the battens.
/// Rig space is Y up and faces +Z, with the traveller's left at +X.
/// </summary>
internal static class Traveller
{
    public const float WalkSpeed = 1.5f, RunSpeed = 3.4f;
    /// <summary>One climbing cycle covers two battens.</summary>
    public const float ClimbCycle = .52f;
    private const int ClimbPoses = 12;

    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    public static readonly SkinnedModel Model = Files.Rig("traveller");
    public static readonly AnimatorGraph Graph = Behavior();
    /// <summary>The first knuckle of each middle finger, which rests on a batten.</summary>
    public static readonly int GripL = Model.FindBone("middle_01_l"), GripR = Model.FindBone("middle_01_r");

    /// <summary>
    /// The pose's meshes with the textures of the wardrobe. A rig carries no images, so each part finds its
    /// material by name. The skin is deformed on the GPU, and the parts share the pose's buffers.
    /// </summary>
    public static (Mesh Mesh, RenderPass Passes)[] Dress(SkinPose pose)
    {
        var looks = Files.Scene("wardrobe");
        var parts = new (Mesh, RenderPass)[pose.Meshes.Count];
        for (int i = 0; i < parts.Length; i++)
        {
            var name = Model.Parts[i].Name;
            var look = looks.Primitives.Single(p => p.MaterialName == name).Mesh;
            var bare = pose.Meshes[i];
            bool blended = look.Maps!.Alpha == AlphaMode.Blend;
            parts[i] = (new Mesh(bare.Vertices, bare.Indices)
            {
                Surface = look.Surface, Material = look.Material, Maps = look.Maps, Skin = bare.Skin,
                Uv1 = Array.ConvertAll(bare.Vertices, v => v.UV)
            }, blended ? RenderPass.Transparent : RenderPass.Both);
        }
        return parts;
    }

    private static AnimatorGraph Behavior()
    {
        var move = new BlendSpace("vx", "vz", [new("idle", default), new("walk", new(0, WalkSpeed)), new("run", new(0, RunSpeed))]) { MatchSpeed = true };
        // The climb is driven by height instead of time, so hands and feet stay where the rungs are.
        var climb = new BlendSpace("climb", "vx", [.. Enumerable.Range(0, ClimbPoses + 1).Select(i => new BlendPoint($"climb{i}", new(i / (float)ClimbPoses, 0)))])
            { Mode = BlendSpaceMode.Cartesian };
        Condition climbing = Condition.IsTrue("climbing"), mantling = Condition.IsTrue("mantling"), free = Condition.IsFalse("climbing"),
            grounded = Condition.IsTrue("grounded"), airborne = Condition.IsFalse("grounded"), done = Condition.IsFalse("mantling");
        var body = new AnimatorLayer("body",
        [
            new("move", move), new("air", new ClipMotion("air")), new("climb", climb), new("mantle", new ClipMotion("mantle")) { Loop = false }
        ],
        [
            new("move", "climb", .22f, climbing), new("air", "climb", .15f, climbing),
            new("move", "mantle", .15f, mantling), new("air", "mantle", .15f, mantling), new("climb", "mantle", .16f, mantling),
            new("move", "air", .14f, airborne, free, done),
            new("climb", "move", .2f, free, done, grounded), new("climb", "air", .15f, free, done, airborne),
            new("mantle", "climb", .2f, climbing), new("mantle", "move", .25f, done, free, grounded), new("mantle", "air", .15f, done, free, airborne),
            new("air", "move", .16f, grounded)
        ]);
        var hand = new AnimatorLayer("hand", [new("rest", null), new("reach", new ClipMotion("reach")) { Loop = false }],
            [new("rest", "reach", .12f, Condition.IsTrue("reach")), new("reach", "rest", .2f) { ExitTime = .85f }])
        { Mask = new BoneMask(Model, ("clavicle_r", 1), ("head", .5f)) };
        return new(Model,
        [
            new("vx", ParameterKind.Float), new("vz", ParameterKind.Float), new("climb", ParameterKind.Float),
            new("climbing", ParameterKind.Bool), new("mantling", ParameterKind.Bool), new("grounded", ParameterKind.Bool, 1), new("reach", ParameterKind.Trigger)
        ], [body, hand]);
    }
}
