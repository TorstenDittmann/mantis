using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>The flask from the belt, in the left hand for as long as the knight drinks.</summary>
internal static class Flask
{
    // Along +Z with the neck in front and the fist around the belly.
    private static readonly Mesh Glass = Lathe(new(new Vector4(.060f, .012f, .010f, 1), 0, .12f), (0, -.074f), (.026f, -.074f), (.034f, -.066f), (.036f, -.02f), (.035f, .018f), (.026f, .040f), (.014f, .054f), (.0125f, .078f), (0, .078f));
    private static readonly Mesh Silver = Lathe(new(new Vector4(.86f, .82f, .74f, 1), 1, .26f), (.0135f, .068f), (.0175f, .070f), (.0180f, .084f), (.0145f, .088f), (.0115f, .086f), (.0110f, .070f));
    private static readonly Mesh Foot = Lathe(new(new Vector4(.86f, .82f, .74f, 1), 1, .30f), (0, -.078f), (.0285f, -.078f), (.0365f, -.070f), (.0370f, -.052f), (.0355f, -.050f));

    /// <summary>Only while the hand is off the belt.</summary>
    public static void Draw(Scene scene, Fighter fighter, float blend)
    {
        if (fighter.Motion is not { Sip.At: > 0 } move || fighter.At < 10 || fighter.At > move.Next - 2) return;
        JointPose Between(int bone) => new(Vector3.Lerp(fighter.JointBefore(bone).Position, fighter.Joint(bone).Position, blend), Quaternion.Slerp(fighter.JointBefore(bone).Rotation, fighter.Joint(bone).Rotation, blend));
        float s = fighter.Kind.Scale; JointPose hand = Between(Rig.HandL), head = Between(Rig.Head); var palm = hand.Position + Vector3.Transform(new(-.008f, -.078f, .004f), hand.Rotation) * s; var mouth = head.Position + Vector3.Transform(new(0, .030f, .105f), head.Rotation) * s;
        float lips = Turn.Smooth(18, 30, fighter.At) * (1 - Turn.Smooth(move.Sip.At + 8, move.Sip.At + 15, fighter.At)); var way = Vector3.Normalize(Vector3.Lerp(Vector3.Transform(Vector3.UnitZ, hand.Rotation), Vector3.Normalize(mouth - palm), lips));
        var place = Matrix4x4.CreateScale(s) * Matrix4x4.CreateFromQuaternion(Turn.FrameZY(way, Vector3.UnitY)) * Matrix4x4.CreateTranslation(palm);
        scene.Add(Glass, place, Vector4.One); scene.Add(Silver, place, Vector4.One); scene.Add(Foot, place, Vector4.One);
    }

    private static Mesh Lathe(PbrMaterial material, params (float Radius, float At)[] line)
    {
        const int Around = 24; var vertices = new List<Vertex>(); var indices = new List<uint>();
        for (int i = 0; i + 1 < line.Length; i++)
        {
            var (a, b) = (line[i], line[i + 1]); var slope = Vector2.Normalize(new(b.At - a.At, a.Radius - b.Radius)); uint first = (uint)vertices.Count;
            for (int k = 0; k <= Around; k++)
            {
                var (sin, cos) = SinCos(k * Tau / Around); var normal = new Vector3(cos * slope.X, sin * slope.X, slope.Y);
                vertices.Add(new(new(cos * a.Radius, sin * a.Radius, a.At), normal, Vector4.One, default)); vertices.Add(new(new(cos * b.Radius, sin * b.Radius, b.At), normal, Vector4.One, default));
            }
            for (uint k = 0; k < Around; k++) { uint p = first + k * 2; indices.AddRange([p, p + 2, p + 1, p + 1, p + 2, p + 3]); }
        }
        return new([.. vertices], [.. indices]) { Material = material };
    }
}
