using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// A Weddell seal on the shore. It has never met anything on land that would hurt it, so it only lifts its head for whoever comes, and heaves itself away
/// when one stands before its nose. Act "flee" sends it up the beach, away from the water.
/// </summary>
internal sealed class Seal(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw)
{
    public override float Tall => .62f; public override float Girth => .42f;
    private static float Own(string id) { int h = 7; foreach (char c in id) h = (h * 31 + c) % 9973; return h * .37f % 1; }
    private readonly SealMotion _motion = new(Own(id)); private readonly SkinPose?[] _poses = new SkinPose?[2]; private float _blood, _pitch, _pitchBefore; private int _shy;

    public override void Tick(World world)
    {
        base.Tick(world); var hero = world.Hero.Feet; float far = Length(hero - Feet); _pitchBefore = _pitch;
        if (!Dead && Arrived && Whom == null)
        {
            if (Doing == "flee") { if (Since < 60 * 9) Heave(world, new(.25f * (Id.Length % 2 == 0 ? 1 : -1), 0, -1), 1.5f); else Act(null); }
            else { if (far < 2.4f && _shy == 0) { _shy = 200; world.Say("snort", Head, Vector3.UnitY, .6f, Id, "seal"); } if (_shy > 0) { _shy--; if (_shy > 40 && far < 7) Heave(world, Feet - hero, .8f); } }
        }
        // It looks at whoever is near, and lies along the slope of the beach.
        float? look = null; if (far < 11 && !Dead) { double turn = System.Math.Atan2(hero.X - Feet.X, -(hero.Z - Feet.Z)) - Yaw; turn -= System.Math.Round(turn / System.Math.Tau) * System.Math.Tau; look = (float)turn; }
        var ahead = Direction(Yaw, 0) * .8f; float slope = MathF.Atan2(world.Level.Floor(Feet + ahead).Y - world.Level.Floor(Feet - ahead).Y, 1.6f); _pitch += (System.Math.Clamp(slope, -.5f, .5f) - _pitch) * (world.Tick < 5 ? 1 : .08f); _motion.Tick(Speed, look, Dead);
    }
    private void Heave(World world, Vector3 way, float pace)
    {
        way.Y = 0; float far = Length(way); if (far < .01f) return; Turn(way); var ahead = Direction(Yaw, 0); var (wave, _) = SinCos(Since * .1f); pace *= .75f + .5f * wave; var next = Settle(world, Feet + ahead * (pace * World.Dt)); if (next.Y < .15f && next.Y < Feet.Y) return; Feet = next; Speed = pace;
    }
    public override float Hurt(World world, in Hit hit) { float felt = base.Hurt(world, hit); _blood = MathF.Min(1, _blood + .5f); if (!Dead) Act("flee"); return felt; }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var at = At(sight.Blend); float far = Vector3.Distance(at, sight.Eye); if (far > 400) return; int kind = far < 14 ? 0 : 1; var pose = _poses[kind] ??= (kind == 0 ? SealBody.Near : SealBody.Far).CreatePose(SkinningMode.Gpu); pose.Blend(_motion.Before, _motion.Bones, sight.Blend); float own = Own(Id), size = .92f + .18f * own; int first = scene.Batches.Count;
        pose.AddTo(scene, Matrix4x4.CreateScale(size) * SealMotion.Lay(float.Lerp(_motion.RollBefore, _motion.Roll, sight.Blend)) * Matrix4x4.CreateRotationX(float.Lerp(_pitchBefore, _pitch, sight.Blend)) * Matrix4x4.CreateRotationY(-Heading(sight.Blend)) * Matrix4x4.CreateTranslation(at - new Vector3(0, .02f, 0)), new(_blood, _motion.Shut, .15f, own)); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = Id };
    }
}
