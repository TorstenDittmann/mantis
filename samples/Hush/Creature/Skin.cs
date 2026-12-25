using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>The hunter as it comes from its file, dressed in dead skin and a shroud.</summary>
internal sealed class Skin
{
    // Skin has no holes, and torn threads are cut out of cards, so they go into the pass after the room.
    private static readonly MaterialState Solid = new() { DepthWrite = true }, Loose = new() { DepthWrite = true, Order = -9 };
    private readonly Dictionary<string, ShaderMaterial> _looks = [];
    private readonly SkinPose _near, _far;
    /// <summary>Lights with only this layer reach the creature and nothing else.</summary>
    public const int Layer = 1 << 10;

    public Skin(Assets assets)
    {
        var hide = new TextureMap(Tiles.Skin(512, 3), Anisotropy: 8);
        var weave = new TextureMap(Tiles.Weave(512, 5), Anisotropy: 8);
        var flesh = assets.Surface("flesh").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f), Solid).With("hide", hide);
        _looks["foes_flesh"] = flesh;
        _looks["foes_bone"] = flesh.With("pale", new Vector4(.42f, .34f, .20f, .28f)).With("dead", new Vector4(.028f, .020f, .014f, .9f)).With("look", new Vector4(.35f, 0, .5f, 1));
        _looks["foes_fang"] = flesh.With("pale", new Vector4(.52f, .43f, .27f, .24f)).With("dead", new Vector4(.120f, .058f, .024f, .40f)).With("look", new Vector4(.3f, 0, .6f, 1));
        _looks["foes_eye"] = flesh.With("pale", new Vector4(.05f, .012f, .006f, .12f)).With("look", new Vector4(1.4f, 0, 0, 9));
        ShaderMaterial Linen(MaterialState state, Vector4 look) => assets.Surface("cloth").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f), state).With("weave", weave)
            .With("thread", new Vector4(.300f, .262f, .205f, .94f)).With("span", new Vector4(30, .9f, .5f, .4f)).With("dirt", new Vector4(.030f, .022f, .016f, .85f)).With("look", look);
        _looks["foes_linen"] = Linen(Solid, new(0, 0, .22f, 1));
        _looks["foes_rope"] = Linen(Solid, new(1, 0, .3f, 0)).With("thread", new Vector4(.115f, .088f, .052f, .97f)).With("span", new Vector4(9, 1.4f, .5f, .6f));
        _looks["foes_linen_hair"] = Linen(Loose, new(2, 0, 0, 0));
        (_near, _far) = (Body(assets, "hunter").CreatePose(SkinningMode.Gpu), Body(assets, "hunter-far").CreatePose(SkinningMode.Gpu));
    }

    /// <summary>Every mesh of the file wears the surface it is named after.</summary>
    private SkinnedModel Body(Assets assets, string name)
    {
        var frame = Frame.Strigoi;
        var rig = assets.Rig(name);
        var source = rig.CreatePose(SkinningMode.Gpu);
        var parts = new SkinPart[rig.Parts.Count];
        for (int k = 0; k < parts.Length; k++)
        {
            var part = rig.Parts[k];
            bool woven = part.Name.StartsWith("foes_linen", StringComparison.Ordinal);
            int[] joints = [.. part.Palette.Select(b => Array.FindIndex(frame.Joints, j => j.Name == rig.Bones[b].Name))];
            var weights = source.Meshes[k].Skin!.Weights;
            var used = new int[joints.Length];
            var palette = new List<int>();
            // Keep only the bones that carry something, so that far away hands do not widen the bounds.
            void Use(int j, float share)
            {
                if (share <= 0 || used[j] != 0) return;
                palette.Add(joints[j]);
                used[j] = palette.Count;
            }
            foreach (var w in weights) { Use(w.A, 1); Use(w.B, w.Weights.Y); Use(w.C, w.Weights.Z); Use(w.D, w.Weights.W); }
            int At(int j) => Math.Max(0, used[j] - 1);
            var mesh = new Mesh([.. part.Mesh.Vertices.Select(v =>
            {
                float seat = Round(v.Color.W * 255) * 4 + v.Color.Y;
                return v with { Color = woven ? new(v.UV, v.Position.Y, seat) : new(v.Position, seat), UV = new(v.Color.X, v.Color.Z) };
            })], part.Mesh.Indices) { Shading = _looks[part.Name] };
            parts[k] = new(part.Name, mesh, [.. palette], [.. palette.Select(b => Matrix4x4.CreateTranslation(-frame.Joints[b].At))], [.. weights.Select(w => new SkinWeights(At(w.A), At(w.B), At(w.C), At(w.D), w.Weights))]);
        }
        assets.ReleaseRig(name);
        return new(parts, frame.Bind, []);
    }

    /// <summary>The full body close by, the coarse one across a room, and always the coarse one for the shadow.</summary>
    public void Draw(Scene scene, Creature creature, float blend, Vector3 eye)
    {
        var place = creature.At(blend);
        // With the eyes inside of it there is nothing to see but the inside.
        float far = Vector3.Distance(eye, Vector3.Lerp(place.Translation, creature.Mouth, .3f));
        bool near = far < 7;
        var pose = near ? _near : _far;
        pose.Blend(creature.Before, creature.Bones, blend);
        if (far > .75f) Add(scene, pose, place, near ? RenderPass.Color : RenderPass.Both);
        if (!near) return;
        _far.Blend(creature.Before, creature.Bones, blend);
        Add(scene, _far, place, RenderPass.Shadow);
    }

    private static void Add(Scene scene, SkinPose pose, Matrix4x4 place, RenderPass passes)
    {
        int from = scene.Batches.Count;
        pose.AddTo(scene, place, Vector4.One, passes, 1 | Layer);
        if (passes == RenderPass.Shadow) return;
        for (int i = from; i < scene.Batches.Count; i++)
            if (scene.Batches[i].Mesh.Shading?.State.Order == Loose.Order) scene.Batches[i] = scene.Batches[i] with { Passes = RenderPass.Transparent };
    }
}
