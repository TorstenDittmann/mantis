using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ReimportBindingTests
{
    private static string Folder(string sample, [CallerFilePath] string source = "") =>
        Path.Combine(Path.GetDirectoryName(source)!, "..", "..", "samples", sample, "Assets");

    private static ModelScene Courtyard(bool duplicateName = false)
    {
        var bytes = File.ReadAllBytes(Path.Combine(Folder("Threshold"), "courtyard.glb"));
        if (duplicateName)
        {
            // Two different material slots on a single hinge now have the same name.
            // Keep the JSON chunk size unchanged by adding one space.
            int offset = bytes.AsSpan().IndexOf("\"Forged iron\""u8);
            "\"Aged brass\" "u8.CopyTo(bytes.AsSpan(offset));
        }
        using var stream = new MemoryStream(bytes, writable: false);
        return Assets.ReadScene(stream);
    }

    [Fact]
    public void OverrideOnlyOneOfThreeSharedHingesAndPreserveTheAnimatedPose()
    {
        var source = Courtyard();
        var before = source.Instantiate();
        var bronze = new PbrMaterial(new(.7f, .4f, .2f, 1), .8f, .3f);
        var changed = source.WithMaterial("HingeMiddle", "Aged brass", bronze);
        var after = changed.Instantiate();
        int target = Assert.Single(Enumerable.Range(0, after.Length), i => after[i] != before[i]);
        var slot = changed.Primitives[target];
        Assert.Equal("HingeMiddle", changed.Nodes[slot.NodeIndex].Name);
        Assert.Equal("Aged brass", slot.MaterialName);
        Assert.Same(slot.Mesh, after[target].Mesh);
        Assert.Equal(bronze, slot.Mesh.Material!.Value);
        Assert.Same(before[target].Mesh.Vertices, slot.Mesh.Vertices);
        Assert.Same(before[target].Mesh.Indices, slot.Mesh.Indices);
        Assert.Same(before[target].Mesh.Uv1, slot.Mesh.Uv1);
        Assert.Same(before[target].Mesh.Maps, slot.Mesh.Maps);
        Assert.Same(before[target].Instances, after[target].Instances);
        Assert.Equal(2, after.Count(b => b.Mesh == before[target].Mesh));

        var pose = changed.CreatePose();
        int pivot = changed.FindNode("LeafPivot");
        pose.SetLocal(pivot, Matrix4x4.CreateRotationY(-1) * pose.GetLocal(pivot));
        var scene = new Scene { Lighting = new Lighting() };
        pose.AppendTo(scene);
        var moving = scene.Batches[target];
        Assert.NotEqual(after[target].Instances[0].Model, moving.Instances[0].Model);
        Assert.Equal(pose.GetWorld(slot.NodeIndex), moving.Instances[0].Model);
        Assert.Same(slot.Mesh, moving.Mesh);
        Assert.Equal(before, source.Instantiate());
        Assert.Equal(after, changed.Instantiate());
    }

    [Fact]
    public void MaterialEditsComposeWithoutChangingMappedTransparency()
    {
        var blue = new PbrMaterial(new(.1f, .5f, 1, .2f), 0, .1f);
        var model = Courtyard().WithMaterial("Fanlight", "Sea glass", blue)
            .WithMaterial("Door", "Peacock blue oak", blue with { Roughness = .8f });
        var scene = new Scene { Lighting = new Lighting() };
        model.AppendTo(scene);
        var glass = Assert.Single(scene.Batches, batch => batch.Passes == RenderPass.Transparent);
        Assert.Equal(blue, glass.Mesh.Material!.Value);
        Assert.Equal(AlphaMode.Blend, glass.Mesh.Maps!.Alpha);
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.Transparent));
    }

    [Fact]
    public void InvalidMaterialBindingsFailBeforeDrawing()
    {
        var model = Courtyard();
        var paint = new PbrMaterial(Vector4.One, 0, .5f);
        Assert.Throws<KeyNotFoundException>(() => model.WithMaterial("Missing", "Sea glass", paint));
        Assert.Throws<KeyNotFoundException>(() => model.WithMaterial("Door", "Sea glass", paint));
        Assert.Throws<ArgumentException>(() => Courtyard(true).WithMaterial("HingeMiddle", "Aged brass", paint));
        Assert.Throws<ArgumentException>(() =>
            model.WithMaterial("Fanlight", "Sea glass", paint with { Region = Vector4.One }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            model.WithMaterial("Fanlight", "Sea glass", paint with { Metallic = float.NaN }));
    }

    [Fact]
    public void NamedBonesResolvePoseIndicesAndRejectAmbiguousSockets()
    {
        string folder = Folder("Pelagic");
        using var manifest = File.OpenRead(Path.Combine(folder, "manifest.json"));
        var rig = Assets.Load(manifest, path => File.OpenRead(Path.Combine(folder, path))).Rig("manta");
        int tip = rig.FindBone("Port tip");
        Assert.Equal("Port tip", rig.Bones[tip].Name);
        Assert.Equal(rig.FindBone("Port fin"), rig.Bones[tip].Parent);
        Assert.Throws<KeyNotFoundException>(() => rig.FindBone("port tip"));

        Bone root = new("Root", -1, default, Quaternion.Identity, Vector3.One);
        Bone socket = root with { Name = "Hook", Parent = 0 };
        var duplicate = new SkinnedModel(new Mesh([default], []), [root, socket, socket],
            [0], [Matrix4x4.Identity], [new(0, 0, 0, 0, Vector4.UnitX)], []);
        Assert.Throws<ArgumentException>(() => duplicate.FindBone("Hook"));
    }
}
