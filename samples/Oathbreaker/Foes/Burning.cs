using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What burns on the vampires themselves: the candles on Toma's helmet and shoulders, and the torch of a thrall.</summary>
internal static class Burning
{
    // The middle of the burning rags, seen from the hand.
    private static readonly Vector3 Pitch = new(0, 0, .50f);

    public static void Light(World world, in Sight sight)
    {
        uint number = 1;
        foreach (var foe in world.Foes)
        {
            number += 64; if (Vector3.DistanceSquared(foe.Feet, sight.Eye) > 70 * 70) continue; int gone = foe.Alive ? 0 : foe.Since;
            if (foe.Kind.Name == "thrall-torch")
            {
                // It falls into the snow with him and dies slowly.
                float lit = 1 - Turn.Smooth(240, 700, gone); var (at, way) = Place(foe, Rig.Sword, Rig.At(Rig.Sword) + Pitch, sight.Blend); if (lit > 0) sight.Fires.Add(new(Flame.Torch, at - Vector3.UnitY * .03f, .78f, lit, .85f, number, way * -.020f));
            }
            else if (foe.Kind.Name == "toma")
            {
                uint k = 0; float bright = 0; int all = 0;
                foreach (var (bone, tip) in Relics.Wicks("toma"))
                {
                    // One after the other they go out when he falls, the last one long after him. A swift blow bends them flat.
                    k++; float end = 50 + k * 53 % 17 * 24, lit = 1 - Turn.Smooth(end, end + 16, gone); all++; bright += lit; if (lit <= 0) continue; var (at, way) = Place(foe, bone, tip, sight.Blend);
                    sight.Fires.Add(new(Flame.Candle, at, .95f, lit * (1 - .45f * Turn.Smooth(2, 9, way.Length())), 0, number + k, way * -.010f));
                }
                // Lamps between the flames would only light the inside of his helmet, so they hang above him and before his chest.
                if (bright <= 0) continue; bright /= all; float breath = 1 + .07f * Sin(sight.Tick * .21f) + .05f * Sin(sight.Tick * .53f + 1);
                var (crown, _) = Place(foe, Rig.Head, new(0, 2.16f, .10f), sight.Blend); var (chest, _) = Place(foe, Rig.Chest, new(0, 1.62f, .62f), sight.Blend);
                sight.Lights.Add(LocalLight.Point(crown, new Vector3(1.35f, .60f, .20f) * (bright * breath), 9, false) with { Scatter = .04f, Specular = .7f }); sight.Lights.Add(LocalLight.Point(chest, new Vector3(.50f, .23f, .08f) * (bright * breath), 4, false) with { Scatter = 0, Specular = .5f });
            }
        }
    }

    /// <summary>Where a point of the unposed body is in this frame, and how fast it moves in metres a second.</summary>
    private static (Vector3 At, Vector3 Way) Place(Fighter foe, int bone, Vector3 point, float blend)
    {
        var own = (point - Rig.At(bone)) * foe.Kind.Scale; Vector3 On(JointPose joint) => joint.Position + Vector3.Transform(own, joint.Rotation);
        var now = On(foe.Joint(bone)); var before = On(foe.JointBefore(bone)); return (Vector3.Lerp(before, now, blend), (now - before) * 60);
    }
}
