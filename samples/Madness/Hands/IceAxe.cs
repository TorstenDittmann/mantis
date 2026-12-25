using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>An ice axe with a shaft of ash. The hand holds it at the origin, the head is 43 cm above along Y, and the pick looks along -Z.</summary>
internal static class IceAxe
{
    private static Mesh? _steel, _wood;
    /// <summary>The point of the pick, from the hand.</summary>
    public static readonly Vector3 Point = new(0, .392f, -.190f);
    /// <summary>A pose from the hand, the way to the head, and the way that the pick looks.</summary>
    public static Matrix4x4 Pose(Vector3 hand, Vector3 shaft, Vector3 pick) { shaft = Vector3.Normalize(shaft); pick = Vector3.Normalize(pick - shaft * Vector3.Dot(pick, shaft)); var side = Vector3.Cross(shaft, -pick); return new(side.X, side.Y, side.Z, 0, shaft.X, shaft.Y, shaft.Z, 0, -pick.X, -pick.Y, -pick.Z, 0, hand.X, hand.Y, hand.Z, 1); }

    /// <param name="at">Where it is in the world.</param>
    public static void Draw(Scene scene, Matrix4x4 at, float frost = 0, bool near = true)
    {
        if (_steel == null)
        {
            var model = Stock.Of("tools").Rig("hands_axe"); Mesh Part(string name, string surface) { var part = model.Parts.First(p => p.Name.StartsWith(name)).Mesh; return new(part.Vertices, part.Indices) { Shading = Stock.Core.Surface(surface).CreateMaterial(new PbrMaterial(Vector4.One, name == "wood" ? 0 : 1, .5f), new MaterialState { Blend = MaterialBlend.Opaque }) }; }
            _wood = Part("wood", "hands_wood"); _steel = Part("metal", "hands_metal");
        }
        Instance[] one = [new(at, new(frost, 0, 1, 0))]; scene.Batches.Add(new(_steel, one) { FirstPerson = near, Id = "ice-axe" }); scene.Batches.Add(new(_wood!, one) { FirstPerson = near, Id = "ice-axe" });
    }

    [ModuleInitializer]
    internal static void Turntable() => Show.Add("axe", (scene, tick) => Draw(scene, Matrix4x4.CreateRotationZ(.5f) * Matrix4x4.CreateTranslation(.08f, .22f, 0), near: false), .40f);
}
