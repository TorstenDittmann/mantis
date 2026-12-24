using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// How the courier looks: the figure of the Courtyard with its cap and boots, and a leather bag that swings on its strap.
/// The pose follows from how far it has walked, so a seek shows the same step.
/// </summary>
internal sealed class Postman
{
    // Larger than life, so that it can be seen from the camera, and in steps as long as its legs allow at that size.
    private const float Size = 1.2f, Stride = 4.6f;
    private readonly SkinnedModel _model = Scans.Rig("traveller");
    private readonly SkinPose _pose;
    private readonly (Mesh Mesh, RenderPass Passes)[] _parts;
    private readonly Bone[] _stand, _run, _walk;
    private readonly MotionClip _idle, _sprint, _jog;
    private readonly Mesh _bag, _strap;

    public Postman()
    {
        _pose = _model.CreatePose(SkinningMode.Gpu);
        (_stand, _run, _walk) = ([.. _model.Bones], [.. _model.Bones], [.. _model.Bones]);
        MotionClip Clip(string name) => _model.Clips.Single(c => c.Name == name);
        (_idle, _sprint, _jog) = (Clip("idle"), Clip("sprint"), Clip("run"));
        // A rig carries no pictures, so each part finds its material in the wardrobe by name.
        var looks = Scans.Scene("wardrobe");
        _parts = [.. _pose.Meshes.Select((bare, i) =>
        {
            var look = looks.Primitives.Single(p => p.MaterialName == _model.Parts[i].Name).Mesh;
            return (new Mesh(bare.Vertices, bare.Indices)
            {
                Surface = look.Surface, Material = look.Material, Maps = look.Maps, Skin = bare.Skin, Uv1 = Array.ConvertAll(bare.Vertices, v => v.UV),
            }, look.Maps!.Alpha == AlphaMode.Blend ? RenderPass.Transparent : RenderPass.Both);
        })];
        (_bag, _strap) = (Bag(), Strap());
    }

    /// <param name="pace">From 0 for standing to 1 for the speed of the errand.</param>
    /// <param name="full">Whether the bag still holds the mail.</param>
    public void Append(Scene scene, Vector3 feet, float facing, float walked, float pace, float seconds, bool full)
    {
        float step = walked / Stride;
        Array.Copy(_stand, _run, _run.Length);
        _idle.Sample(_stand, seconds);
        _jog.Sample(_walk, step * _jog.Duration);
        _sprint.Sample(_run, step * _sprint.Duration);
        // Between the two gaits, which suits the length of the step.
        for (int i = 0; i < _run.Length; i++) _run[i] = Bone.Lerp(_walk[i], _run[i], .55f);
        _pose.Blend(_stand, _run, pace);
        var place = Matrix4x4.CreateScale(Size) * Matrix4x4.CreateRotationY(facing) * Matrix4x4.CreateTranslation(feet);
        Instance[] here = [new(place, Vector4.One)];
        // A rust-red uniform, which stands out in every season.
        Instance[] dressed = [new(place, new(2.5f, 1.1f, .8f, 1))];
        for (int i = 0; i < _parts.Length; i++)
            scene.Batches.Add(new(_parts[i].Mesh, _model.Parts[i].Name == "clothes" ? dressed : here) { Passes = _parts[i].Passes, Id = "courier" });

        // The bag hangs from the chest and lags behind each step.
        float swing = pace * .16f * Sin(step * 2 * Tau + .8f), bob = pace * .025f * Cos(step * 2 * Tau), lean = pace * .3f;
        var body = Matrix4x4.CreateTranslation(0, -.95f, 0) * Matrix4x4.CreateRotationX(lean) * Matrix4x4.CreateTranslation(0, .95f + bob - .03f * pace, 0) * place;
        scene.Batches.Add(new(_strap, [new(body, Vector4.One)]) { Id = "strap" });
        scene.Batches.Add(new(_bag, [new(Matrix4x4.CreateScale(full ? new Vector3(1, 1, 1) : new(1, .92f, .6f)) * Matrix4x4.CreateRotationX(swing) * Matrix4x4.CreateRotationZ(-.08f)
            * Matrix4x4.CreateTranslation(.27f, 1.02f, -.1f) * body, Vector4.One)]) { Id = "bag" });
    }

    // Hangs from the origin with its flap towards +X: a soft box that is wider at the bottom, and a flap with a strap.
    private static Mesh Bag()
    {
        var part = new Cottage.Part();
        var random = new Random(3);
        part.Box(new(0, -.16f, 0), new(.065f, .155f, .2f), Quaternion.Identity, .45f, .04f, random, p => .8f + .2f * Math.Clamp((p.Y + .3f) * 4, 0, 1), .008f, 5);
        part.Box(new(.035f, -.1f, 0), new(.045f, .11f, .207f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .1f), .45f, .025f, random, p => 1.2f, .006f, 5);
        part.Box(new(.085f, -.19f, 0), new(.008f, .055f, .02f), Quaternion.Identity, .2f, .006f, random, _ => .5f);
        return part.Mesh("leather", new(.8f, .72f, .65f, 1), .75f);
    }

    // A band from the left shoulder to the right hip, a little outside the jacket.
    private static Mesh Strap()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        const int Joints = 40;
        for (int i = 0; i <= Joints; i++)
        {
            var (sin, cos) = SinCos(Tau * i / Joints);
            // The hip end is wider than the shoulder.
            var at = new Vector3(.03f + .215f * cos, 1.22f - .25f * cos - .02f * sin * sin, -.01f + .15f * sin);
            var outward = Vector3.Normalize(new(cos * .7f, .25f * -cos, sin));
            var along = Vector3.Normalize(new Vector3(-.215f * sin, .25f * sin, .15f * cos));
            var across = Vector3.Normalize(Vector3.Cross(along, outward)) * .022f;
            float v = i * .06f;
            vertices.Add(new(at - across, outward, Vector4.One, new(0, v)));
            vertices.Add(new(at + across, outward, Vector4.One, new(.1f, v)));
            if (i == Joints) continue;
            uint n = (uint)(2 * i);
            indices.AddRange([n, n + 1, n + 3, n, n + 3, n + 2]);
        }
        return new([.. vertices], [.. indices]) { Material = new PbrMaterial(new(.7f, .62f, .55f, 1), 0, .7f), Maps = Scans.Solid("leather") with { DoubleSided = true }, Uv1 = new Vector2[vertices.Count] };
    }
}
