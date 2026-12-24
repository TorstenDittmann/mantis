using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Draws the weapon that the player holds, and what a shot leaves in the air. It reads the rules and never changes them.</summary>
internal sealed class Weaponry
{
    public void Draw(Scene scene, World world, in Sight sight)
    {
        var arms = world.Arms; if (arms.Hold is not { } hold || arms.Now is not { } weapon || world.Role is not Walk || arms.Act == Act.Bind && arms.Since > 14) return;
        // From the space of the eyes into the world. The arms breathe a little, and they lag behind a quick turn.
        float s = sight.Seconds, calm = 1 - .8f * arms.Aimed, tired = 1 - world.Needs.Breath; var breath = new Vector3(.0016f * MathF.Sin(s * 1.1f), .0030f * MathF.Sin(s * 1.7f), 0) * calm * (1 + 2.5f * tired);
        float walk = MathF.Min(1, world.Hero.Speed / 4) * calm; var step = new Vector3(MathF.Sin(s * 5.2f) * .011f, -MathF.Abs(MathF.Cos(s * 5.2f)) * .012f, 0) * walk; var eye = Matrix4x4.CreateTranslation(breath + step) * Matrix4x4.CreateWorld(sight.Eye, sight.Forward, Vector3.UnitY);
        var parts = hold.Parts(sight.Blend); var at = hold.Weapon(sight.Blend) * eye; float cold = Math.Clamp((-world.Air.Cold - 8) / 40, 0, .55f);
        if (weapon.Id is "rifle" or "revolver" or "flare")
        {
            Armory.Add(scene, weapon.Id, at, parts, arms.Rounds.In, weapon.Id == "rifle" ? 0 : arms.Spent, new(cold, 0), true);
            if (parts.Round >= 0 && parts.Round < 1 && arms.Rounds.Spare > 0)
            {
                // Between two fingers, base first, and then down along the way it goes in.
                var (left, right) = hold.At(sight.Blend); var hand = weapon.Id == "rifle" ? right : left; Armory.Round(scene, weapon.Id, Matrix4x4.CreateTranslation(0, -.004f, weapon.Id == "rifle" ? -.012f : -.05f) * Matrix4x4.CreateFromQuaternion(hand.Turn) * Matrix4x4.CreateTranslation(hand.At) * eye, false, true);
            }
        }
    }
}
