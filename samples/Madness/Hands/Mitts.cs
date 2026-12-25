using System.Numerics;
using Mantis;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// An arm in its sleeve and mitten for whoever is not the walking player: a pilot at his wheel, a friend, a picture. It has no springs and no rules.
/// Keep one for each arm that is in the picture, because each has its own bones.
/// </summary>
/// <param name="dye">Multiplies the color of leather, cloth and wool. White is the player.</param>
/// <param name="old">The bare hand of Dyer as an old man at home: thin skin with spots and veins, and two fingers that the frost made shorter.</param>
internal sealed class Mitts(bool left, Vector3? dye = null, bool old = false)
{
    private readonly Limbs.Side _side = new(left) { Mitt = old ? 0 : 1, Lost = old };

    /// <summary>Close a hand around a bar.</summary>
    /// <param name="bar">A point on the axis of the bar, in the world: X along it, +Y to the back of the hand, +Z to the wrist.</param>
    /// <param name="elbow">Where the elbow is, in the world. The sleeve points at it, and the arm keeps its length.</param>
    /// <param name="from">A pose of <see cref="Fist"/>: "bar" for 15 mm, "knob" for 20 mm, "push" for an open palm, "loose" for a hand on its way.</param>
    /// <param name="to">The pose at <paramref name="blend"/> 1.</param>
    /// <param name="near">True for hands before the eyes of the player.</param>
    public void Draw(Scene scene, Matrix4x4 bar, Vector3 elbow, string from = "bar", string? to = null, float blend = 0, float frost = 0, bool near = true)
    {
        var place = left ? Matrix4x4.CreateScale(-1, 1, 1) * bar : bar; if (!Matrix4x4.Invert(place, out var back)) return; _side.Frost = frost;
        Fist.Of(from).CopyTo(_side.WasCurl, 0); Fist.Of(to ?? from).CopyTo(_side.Curl, 0);
        // A flat palm lies on what it pushes, a closed one has the bar in its middle.
        float deep = float.Lerp(Deep(from), Deep(to ?? from), blend); Limbs.Bend(_side, new(0, deep, 0), Quaternion.Identity, blend, Vector3.Transform(elbow, back)); Limbs.Add(scene, _side, place, near, null, ArmLook.In(dye ?? Vector3.One, old));
        static float Deep(string pose) => pose switch { "knob" => .024f, "push" => .006f, _ => .020f };
    }
}
