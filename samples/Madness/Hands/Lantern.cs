using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A paraffin lamp in somebody's hand. It hangs down from the hand that carries it and swings a little.</summary>
internal static class Lantern
{
    private static Mesh? _metal, _glass, _mantle;
    /// <summary>The middle of what glows, from where the hand holds it.</summary>
    public static Vector3 Mantle(Vector3 ring) => ring - new Vector3(0, .195f, 0);
    /// <param name="ring">The top of the handle, in the world.</param>
    /// <param name="power">How bright it burns, from 0 to about 1.</param>
    /// <param name="turn">How far it is turned around its handle, in radians.</param>
    /// <param name="swing">How far it swings, in radians.</param>
    public static void Draw(Scene scene, Vector3 ring, float power, float turn = 0, Vector2 swing = default, float frost = 0, bool near = true)
    {
        if (_metal == null)
        {
            var model = Stock.Core.Rig("hands_lantern"); Mesh Part(string name) => model.Parts.First(p => p.Name.StartsWith(name)).Mesh; Mesh Plain(string name, PbrMaterial m) { var p = Part(name); return new([.. p.Vertices.Select(v => v with { Color = Vector4.One })], p.Indices) { Material = m }; }
            var metal = Part("metal"); _metal = new(metal.Vertices, metal.Indices) { Shading = Stock.Core.Surface("hands_metal").CreateMaterial(new PbrMaterial(Vector4.One, 1, .3f), new MaterialState { Blend = MaterialBlend.Opaque }) }; _glass = Plain("glass", new(new(.95f, .85f, .70f, .10f), 0, .06f)); _mantle = Plain("bulb", new(new(1, .8f, .5f, 1), 0, .8f, new Vector3(3.2f, 1.9f, .8f)));
        }
        var at = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateFromYawPitchRoll(0, swing.Y, swing.X) * Matrix4x4.CreateTranslation(ring); float red = MathF.Max(.05f, power);
        scene.Batches.Add(new(_metal, [new(at, new(frost, 1, 0, 0))]) { FirstPerson = near, Id = "lantern" }); scene.Batches.Add(new(_mantle!, [new(at, new(red, red * (.55f + .45f * red), red * (.3f + .7f * red), 1))]) { FirstPerson = near, Id = "lantern" }); scene.Batches.Add(new(_glass!, [new(at, Vector4.One)]) { FirstPerson = near, Passes = RenderPass.Transparent, Id = "lantern-glass" });
    }
}
