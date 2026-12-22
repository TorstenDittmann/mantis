using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The traveller of the Courtyard: a human figure with its clips, and the animator that plays them. ASSETS.md names the
/// rig. Walking feet move back at exactly the clip's speed.
/// Rig space is Y up and faces +Z, with the traveller's left at +X.
/// </summary>
internal static class Traveller
{
    public const float WalkSpeed = 1.5f, RunSpeed = 3.4f;

    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    public static readonly SkinnedModel Model = Files.Rig("traveller");
    public static readonly AnimatorGraph Graph = Behavior();

    /// <summary>
    /// The pose's meshes with the textures of the wardrobe. A rig carries no images, so each part finds its
    /// material by name. The skin is deformed on the GPU, and the parts share the pose's buffers.
    /// </summary>
    public static (Mesh Mesh, RenderPass Passes)[] Dress(SkinPose pose)
    {
        var looks = Scenes.Load("wardrobe");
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
        var body = new AnimatorLayer("body", [new("move", move)], []);
        var hand = new AnimatorLayer("hand", [new("rest", null), new("reach", new ClipMotion("reach")) { Loop = false }],
            [new("rest", "reach", .12f, Condition.IsTrue("reach")), new("reach", "rest", .2f) { ExitTime = .85f }])
        { Mask = new BoneMask(Model, ("clavicle_r", 1), ("head", .5f)) };
        return new(Model, [new("vx", ParameterKind.Float), new("vz", ParameterKind.Float), new("reach", ParameterKind.Trigger)], [body, hand]);
    }
}
