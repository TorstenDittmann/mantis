using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Draws the weapon that the player holds, and what a shot leaves in the air. It reads the rules and never changes them.</summary>
internal sealed class Weaponry
{
    public void Draw(Scene scene, World world, in Sight sight)
    {
        var arms = world.Arms; if (arms.Hold is not { } hold || arms.Now is not { } weapon || world.Role is not Walk { Rail: null } || world.Hero.Carries != null || arms.Act == Act.Bind && arms.Since > 14) return;
        var eye = world.Hero.Sway(sight);
        var parts = hold.Parts(sight.Blend); var at = hold.Weapon(sight.Blend) * eye; float cold = Math.Clamp((-world.Air.Cold - 8) / 40, 0, .55f);
        if (weapon.Id == "lamp" && arms.Act != Act.Throw && arms.Rounds.In > 0) { var ring = Vector3.Transform(new(0, -.02f, 0), at); float beat = 1 + .06f * MathF.Sin(sight.Seconds * 11) + .05f * MathF.Sin(sight.Seconds * 27); Lantern.Draw(scene, ring, .45f * beat); sight.Lights.Add(LocalLight.Point(Lantern.Mantle(ring) + sight.Forward * .16f, new Vector3(1, .62f, .30f) * (1.7f * beat), 8, shadows: true)); }
        if (weapon.Id == "axe") IceAxe.Draw(scene, at, cold);
        if (weapon.Id == "dynamite" && arms.Act != Act.Throw && arms.Rounds.In > 0)
        {
            float left = arms.Act == Act.Lit ? 1 - (arms.Burnt - 1 + sight.Blend) / Arms.Fuse : 1; at = Matrix4x4.CreateTranslation(Charge.InHand) * at; Charge.Draw(scene, at, left, arms.Act == Act.Lit, cold, true);
            if (arms.Act == Act.Light) { var (match, _) = hold.At(sight.Blend); Charge.Match(scene, sight, Matrix4x4.CreateFromQuaternion(match.Turn) * Matrix4x4.CreateTranslation(match.At) * eye, Hold.Smooth(4, 9, arms.Since) * (1 - Hold.Smooth(34, 40, arms.Since))); }
            if (arms.Act == Act.Lit) Charge.Glow(sight, Vector3.Transform(Charge.Tip(left), at) + sight.Forward * .04f, .60f);
        }
        if (weapon.Id == "bottle" && arms.Act != Act.Throw && arms.Rounds.In > 0)
        {
            at = Matrix4x4.CreateTranslation(Flask.InHand) * at; Flask.Draw(scene, at, arms.Act == Act.Lit ? Hold.Smooth(0, 50, arms.Since) : 0, cold, true);
            if (arms.Act == Act.Light) { var (match, _) = hold.At(sight.Blend); Charge.Match(scene, sight, Matrix4x4.CreateFromQuaternion(match.Turn) * Matrix4x4.CreateTranslation(match.At) * eye, Hold.Smooth(4, 9, arms.Since) * (1 - Hold.Smooth(36, 40, arms.Since)), .13f); }
            if (arms.Act == Act.Lit)
            {
                // The flame lights the knuckles, and what shines down through the petrol lights the palm and the fingers from below.
                float burns = Hold.Smooth(0, 20, arms.Since); Flask.Glow(sight, Vector3.Transform(Flask.Tip + new Vector3(0, .05f, 0), at) + sight.Forward * .04f, .55f * burns);
                Flask.Glow(sight, Vector3.Transform(new Vector3(-.03f, -.15f, 0), at) - sight.Forward * .06f, .16f * burns, 1.2f);
            }
        }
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
