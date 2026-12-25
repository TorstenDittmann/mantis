using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// An Old One, eight feet tall. It has five sides and no front, so it goes any way without turning. <see cref="ElderActs"/> lists its acts, such as
/// "frozen" (a specimen that stands), "lying" (one that lies), "cut" (on a table a metre high), "thaw", "listen", "examine", "fly" and "headless".
/// </summary>
internal sealed class OldOne(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw)
{
    public override float Tall => 2.45f;
    public override float Girth => .52f;
    public override Style Style => Style.Elder;
    /// <summary>It comes for the player, with the life of six men.</summary>
    public OldOne Attack(float life = 6) { (Life, Foe, Fierce) = (life, true, (3.1f, .3f)); Act(null); return this; }
    protected override (float, Vector3) Grey => (1.05f, new(.24f, .27f, .25f));

    /// <summary>What its arms are after, such as the slit in a tent or a tin in its hands.</summary>
    public Vector3? Target { get; set; }
    /// <summary>What its nearest eyes follow. Without it they watch the player who comes near.</summary>
    public Vector3? Watch { get; set; }
    /// <summary>For the act "cut": 0 lies as Lake left it, and 1 to 5 are a little different, each worse than the one before. Change it only while it is dark, because it jumps. See <see cref="ElderActs.Stray"/>.</summary>
    public int Stray { get => _motion.Stray; set => _motion.Stray = value; }
    /// <summary>How high the table is that it lies on with "cut" and gets up from with "rise", in metres above its feet.</summary>
    public float Bench { get => _motion.Bench; set => _motion.Bench = value; }
    /// <summary>How much frost lies on it, from 0 to 1. A specimen in the ice begins with it.</summary>
    public float Frost { get; set; } = -1;
    /// <summary>From 0 to 1, how far it has folded itself together from east to west, to get through something narrow.</summary>
    public float Thin { get; set; }
    private float _thin, _thinWas;
    /// <summary>The way of side 0, in radians clockwise from north. Its eyes and arms are numbered from there, clockwise from above.</summary>
    public double Turned { get; private set; } = yaw;

    /// <summary>It is awake and moves by itself.</summary>
    public bool Awake => !Dead && Doing is not ("frozen" or "lying" or "cut" or "headless" or "dead");

    public override void Tick(World world)
    {
        _thinWas = _thin; _thin += (Thin - _thin) * .12f; base.Tick(world); Room(world); if (!Awake) { if (Since < 2) Turned = Yaw; }
        else { double part = Math.Tau / 5, off = Yaw - Turned; off -= Math.Round(off / part) * part; Turned += Math.Round(Math.Clamp(off * .03, -.02, .02), 5); }
        Move(world);
        if (Dead && Doing == "dead" && !_motion.Laid && Since == (int)(ElderActs.Falls * 60)) world.Say("slam", Feet, Vector3.UnitY, 1, Id, "body");
        // It got up behind the table. From now on it is there for the rules too.
        if (Doing == "rise" && Since >= (int)(ElderActs.Rising * 60) && !Dead) { var (s, c) = SinCos(Turned); var at = Feet - Scale(new((float)s, 0, -(float)c), ElderActs.Behind); Put(new(at.X, Feet.Y, at.Z), Yaw); Act("listen"); _motion.Rebase(Feet); }
    }
    // Several that follow the same one would all end in the same place. Whoever has another one too near goes round the one they follow, away from it, as far as the walls allow.
    private void Room(World world)
    {
        if (Whom == null || Foe || Dead || Thin > 0 || Way.Count > 0) return; var from = (Feet - Whom()) with { Y = 0 }; float far = Length(from), push = 0; if (far < .5f) return; var round = Scale(new Vector3(-from.Z, 0, from.X), 1 / far);
        foreach (var being in world.Beings) if (being is OldOne { Dead: false } other && other != this) { var off = (Feet - other.Feet) with { Y = 0 }; float near = Length(off), side = Dot(off, round); if (near < 1.7f) push += (MathF.Abs(side) > .02f ? MathF.Sign(side) : string.CompareOrdinal(Id, other.Id) < 0 ? -1 : 1) * (1.7f - near); }
        push = Math.Clamp(push * .06f, -.028f, .028f); if (MathF.Abs(push) < .002f) return; var hips = Feet + new Vector3(0, .9f, 0); if (world.Level.Sees(hips, hips + Scale(round, MathF.Sign(push) * .75f))) Feet = Settle(world, Feet + Scale(round, push));
    }
    // What it does in a fight, in the words of its acts.
    private string? Now => Dead || !Foe ? Doing : Fight.Move switch { "stagger" => "recoil", "flee" => "retreat", "hold" => "grab", "watch" => "listen", "stalk" => null, "lurk" => "prowl", var move => move };

    // ---- How it looks

    private readonly ElderMotion _motion = new(Seed(id)); private SkinPose? _near, _far; private float _frost = -1, _snow;
    private static int Seed(string id) { int h = 17; foreach (char c in id) h = (h * 31 + c) % 9973; return h; }

    private void Move(World world)
    {
        if (Frost < 0) Frost = Doing is "frozen" or "lying" ? .75f : 0; _frost = _frost < 0 ? Frost : _frost + (Frost - _frost) * .01f; var eye = world.Hero.Eye; Vector3? watch = Watch ?? (Length(eye - Head) < 30 ? eye : null);
        // A storm covers it in a minute or two, sooner on a body that lies still. Under a roof the snow melts slowly.
        float falls = MathF.Max(world.Air.Snow, world.Air.Drift * .4f) * (1 - MathF.Max(world.Air.Deep, world.Level.Room(Head)?.Shelter ?? 0)), full = MathF.Min(.85f, falls * (Dead ? 1.3f : .75f)); _snow = Since < 2 && _snow == 0 ? full * .7f : _snow + (full - _snow) * (full > _snow ? .0012f : .0004f);
        for (int s = 0; s < 5; s++)
        {
            float arm = Harms.GetValueOrDefault($"arm{s}") >= ArmLife ? .16f : 1, sees = Harms.GetValueOrDefault($"eye{s}") > 0 ? 0 : 1; if (arm < _motion.ArmLeft[s]) _wounds[_wound++ % 4] = Mark(new(1 - s / 5f - MathF.Floor(1 - s / 5f), Elderly.Belt - Elderly.Low - .05f)); _motion.ArmLeft[s] = arm; _motion.EyeLeft[s] += (sees - _motion.EyeLeft[s]) * .3f;
        }
        _motion.Tick(new(Feet, (float)Turned, Now, Foe && !Dead ? world.Tick - Fight.Clock : Since, Foe && !Dead ? Fight.Phase : "none", Foe && !Dead ? Fight.Share : 0, Foe && (Fight.Phase != "none" || Fight.Works) ? Fight.Reach : Target, watch, Foe, Dead), at => world.Level.Floor(at, 1.0f, 1.6f));
    }
    public override float Hurt(World world, in Hit hit) { float felt = base.Hurt(world, hit); _snow *= .75f; _motion.Shove(hit.Way, Math.Min(1.2f, .25f + hit.Harm * .5f)); if (felt > 0 && hit.Kind is not ("burn" or "blast" or "disturb") && hit.Part is "body" or "head" or "wing") _wounds[_wound++ % 4] = Mark(_motion.Rest(hit.At)); return felt; }
    // The last four holes in its hide, each packed into one number: 1 to 255 around it, and the height behind the point.
    private readonly float[] _wounds = new float[4]; private int _wound;
    private static float Mark(Vector2 at) => 1 + MathF.Floor(at.X * 254) + Math.Clamp(at.Y / 2, .01f, .98f);

    // What it loses in width it gains ahead and above, in waves that run through it.
    private static Matrix4x4 Pressed(float thin, float seconds) => thin < .001f ? Matrix4x4.Identity : Matrix4x4.CreateScale(1 - .76f * thin, 1 + thin * (.10f + .05f * MathF.Sin(seconds * 5.1f)), 1 + thin * (.45f - .12f * MathF.Sin(seconds * 5.1f)));

    /// <summary>Metres within which it is drawn with all its folds. Where nine lie in a heap, only the nearest need them.</summary>
    public float Fine { get; init; } = 11;
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var (from, to) = (_motion.PlaceBefore, _motion.Place); var at = Vector3.Lerp(from.At, to.At, sight.Blend); if (_motion.Bones[0].Name == null) return; float far = Vector3.Distance(at, sight.Eye); if (far > 900) return;
        bool near = far < Fine; var pose = near ? _near ??= ElderLook.Near.CreatePose(SkinningMode.Gpu) : _far ??= ElderLook.Far.CreatePose(SkinningMode.Gpu); pose.Blend(_motion.Before, _motion.Bones, sight.Blend); int first = scene.Batches.Count; Vector4[] data = [new(_wounds[0], _wounds[1], _wounds[2], _wounds[3])];
        pose.AddTo(scene, Matrix4x4.CreateRotationY(-float.Lerp(from.Turn, to.Turn, sight.Blend)) * Pressed(float.Lerp(_thinWas, _thin, sight.Blend), sight.Seconds) * Matrix4x4.CreateTranslation(at), new(Math.Max(0, _frost), Math.Clamp(.65f - _frost, 0, 1), _motion.Glow, 1 + _snow)); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = Id, Data = data };
    }
}
