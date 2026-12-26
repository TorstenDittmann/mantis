using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What the arms do on foot: they reach for what they use, carry, throw, and hold on to a rope. Only for the eye.</summary>
internal partial class Walk
{
    /// <summary>Where a hand holds the <see cref="Rail"/>.</summary>
    public Vector3 Lifts { get; private set; }
    private int _touch, _cast; private Handle? _last; private Vector3 _spot, _bent; private Person? _friend;

    private void Hands(World world, in PlayerCommand command)
    {
        var hero = world.Hero; var limbs = hero.Limbs; foreach (var cue in world.Cues) if (cue.Name == "use" || cue.Name == "take") { _last = cue.Name == "use" ? _held ?? Aimed ?? _last : null; _touch = _last?.Grip == "pull" && _friend != null ? 24 : 20; _spot = cue.At; } else if (cue.Name == "throw") _cast = 22;
        if (_touch > 0) _touch--; if (_cast > 0) _cast--; if (Aimed != null) _last = Aimed;
        if (Rail is { } rail)
        {
            // The hand on the side of the rope runs along it.
            var (at, way) = rail.Near(hero.Feet + new Vector3(0, 1, 0)); var ahead = hero.Forward with { Y = 0 }; if (Vector3.Dot(way, ahead) < 0) way = -way; var side = Limbs.Local(world, at - hero.Eye).X < 0; float pull = .52f + .10f * MathF.Sin(hero.Feel.Stride * MathF.PI); Lifts = at + way * pull + new Vector3(0, .32f, 0); limbs.GripWorld(world, side, Lifts, way, new(0, 1, 0), quick: 2);
        }
        if (_pull is { Held: true } him) Drags(world, him.Man, him.Digs);
        if (hero.Carries is { } load)
        {
            if (load.Sort.Heavy)
            {
                // It lies on the left arm, whose hand comes up around the far corner, and the right hand presses from the side.
                var half = load.Sort.Half; var middle = Load(load.Sort); limbs.Reach(true, middle + Vector3.Transform(new(-half.X - .050f, half.Y * .05f, half.Z * .60f), Tilt), new(.16f, .05f, -1), new(-1, -.10f, 0), "flat", 1.4f);
                limbs.Reach(false, middle + Vector3.Transform(new(half.X + .004f, half.Y * .55f, half.Z * .55f), Tilt), new(-.12f, -.30f, -1), new(1, .30f, .05f), "flat", 1.4f);
            }
            else if (load.Sort.Half.Y > load.Sort.Half.X * 1.4f || load.Sort.Half.Z > load.Sort.Half.X * 2) limbs.Reach(false, new(.20f, -.20f, -.43f), new(-.50f, .15f, -.85f), new(.85f, .05f, -.5f), "bottle");
            else limbs.Reach(false, new(.19f, -.21f, -.43f), new(-.40f, .30f, -.85f), new(.45f, -.80f, -.35f), "cup"); return;
        }
        if (_cast > 0) { limbs.Reach(false, _cast > 17 ? new(.20f, .03f, -.30f) : new(.07f, -.09f, -.60f), _cast > 17 ? new(-.1f, .9f, .1f) : new(-.15f, -.25f, -1), _cast > 17 ? new(.2f, .1f, 1) : new(.1f, 1, -.2f), "open", 3.5f); return; }
        // While the right hand holds a gun the left one does what is easy, if it has no torch. For the rest the gun goes down beside the leg.
        bool gun = world.Arms.Hold != null, spare = gun && !hero.Lit; bool works = Aimed != null && _hold > 0; var held = works ? Aimed : _touch > 0 ? _last : null; if (_friend == null || held == null) _friend = held is { Grip: "pull" } ? Friend(world, held.At) : null; if (works || _touch > 0)
        {
            var at = works ? Aimed!.At : _spot; if (gun && world.Arms.Act is not (Act.Ready or Act.Draw)) return; Grasps(world, spare && _last is not { Fine: true } and not { Grip: "pull" or "write" or "saw" or "strike" }, at, _last, works ? _hold / 60f : 0); return;
        }
        // A hand comes up a little toward what it could take.
        if (_strip == 0 && (Aimed != null || Loose != null) && (!gun || spare && world.Arms.Act == Act.Ready)) { float m = spare ? -1 : 1; limbs.Reach(spare, new(.20f * m, -.255f, -.36f), new(-.25f * m, .10f, -1), new(.45f * m, .85f, 0), "palm", .8f); }
    }

    /// <summary>Put a hand on something that it uses, as far as the arm goes.</summary>
    private static void Grasps(World world, bool left, Vector3 at, Handle? handle, float time)
    {
        var hero = world.Hero; float m = left ? -1 : 1; var way = Limbs.Local(world, at - hero.Eye); var from = new Vector3(.19f * m, -.22f, .06f); var arm = way - from; float far = arm.Length(); if (far > .60f) way = from + arm * (.60f / far); way += new Vector3(.02f * m, 0, .03f); float t = time * 5;
        // A man is taken by the arm, and pulled.
        if (handle?.Grip == "pull" && Friend(world, handle.At) is { } friend)
        {
            if (Clasps(world, left, friend, t)) return;
        }
        switch (handle?.Grip)
        {
            case "pull" or "open": way.Z += .06f * MathF.Max(0, MathF.Sin(t)); hero.Limbs.Reach(left, way, new(-.75f * m, .1f, -.65f), new(.35f * m, .55f, -.75f), "shaft", 1.5f); break;
            case "strike": hero.Limbs.Reach(left, way + new Vector3(0, .10f * MathF.Cos(t * 1.6f), 0), new(-.5f * m, .2f, -.8f), new(.8f * m, .5f, 0), "fist", 2); break;
            case "saw": hero.Limbs.Reach(left, way + new Vector3(.06f * m, .16f, .10f) - new Vector3(.40f * m, .30f, .85f) * (.075f * MathF.Sin(t * 1.1f)), new(-.25f * m, -.68f, -.70f), new(.90f * m, .20f, -.46f), "fist", 2.5f); break;
            case "wipe":
                // On the line from the eye to the place, as far out as the arm goes, so that one sees it wipe there and not beside it.
                var look = Limbs.Local(world, at - hero.Eye); float aa = look.LengthSquared(), ab = Vector3.Dot(look, from), root = ab * ab - aa * (from.LengthSquared() - .36f); if (root > 0) way = look * MathF.Min(1, (ab + MathF.Sqrt(root)) / aa) + new Vector3(.03f * m, -.02f, .03f);
                way += new Vector3(MathF.Cos(t) * .07f, MathF.Sin(t) * .05f, 0); hero.Limbs.Reach(left, way, new(-.45f * m, .85f, -.25f), new(.1f * m, .25f, 1), "flat", 2); break;
            case "write": hero.Limbs.Reach(left, way + new Vector3(MathF.Sin(t * 2.2f) * .015f, MathF.Sin(t * 3.7f) * .006f, 0), new(-.55f * m, -.35f, -.75f), new(.55f * m, .75f, -.2f), "pinch", 2); break;
            case "take": hero.Limbs.Reach(left, way, new(-.35f * m, -.15f, -.9f), new(.75f * m, .6f, 0), "cup", 1.5f); break;
            default: way += new Vector3(MathF.Sin(t) * .008f, MathF.Cos(t * .7f) * .008f, 0); hero.Limbs.Reach(left, way, new(-.25f * m, .15f, -1), new(.45f * m, .85f, .1f), handle?.Fine == true ? "pinch" : "palm", 1.5f); break;
        }
    }

    /// <summary>Take a man by the arm.</summary>
    private static bool Clasps(World world, bool left, Person friend, float t)
    {
        var hero = world.Hero; float m = left ? -1 : 1;
        // By the arm on the side of this hand, a little below the shoulder. Beyond an arm's length the hand waits for the legs.
        var side = Vector3.Cross(hero.Forward, Vector3.UnitY) * m; (Vector3 Shoulder, Vector3 Elbow)? near = null; foreach (bool right in (ReadOnlySpan<bool>)[true, false]) if (friend.Arm(1, right) is { } arm_ && (near is not { } was || Vector3.Dot(arm_.Shoulder - was.Shoulder, side) > 0)) near = arm_;
        if (near is { } his) { var down = Vector3.Normalize(his.Elbow - his.Shoulder); var on = Vector3.Lerp(his.Shoulder, his.Elbow, .42f); var out_ = Vector3.Normalize(hero.Eye - on + side * .5f); var hold = on + out_ * .055f + (Vector3.UnitY - hero.Forward) * (.035f * MathF.Max(0, MathF.Sin(t))); var to = hold - hero.Eye; float off = to.Length(); if (off > .80f) hold = hero.Eye + to * (.80f / off); hero.Limbs.GripWorld(world, left, hold, -down, out_, "wrap", 2.2f); return true; }
        return false;
    }

    /// <summary>The left fist in the cloth of his shoulder. It pulls harder while he digs his heels in.</summary>
    private static void Drags(World world, Person friend, int digs)
    {
        var hero = world.Hero; var right = Vector3.Cross(hero.Forward, Vector3.UnitY); if (friend.Arm(1, true) is not { } a || friend.Arm(1, false) is not { } b) return; var (near, other) = Vector3.Dot(a.Shoulder - b.Shoulder, right) > 0 ? (a.Shoulder, b.Shoulder) : (b.Shoulder, a.Shoulder);
        // On the round of the shoulder, on the side of the player, where the eyes see it.
        var toMe = Vector3.Normalize((hero.Eye - near) with { Y = 0 }); var at = near + Vector3.Normalize(near - other) * .015f + toMe * .075f + new Vector3(0, .055f, 0); if (digs > 0) at += toMe * (.03f * MathF.Sin(digs / 40f * MathF.PI));
        hero.Limbs.Hold(world, true, at, -toMe + right * .25f + new Vector3(0, .25f, 0), new Vector3(0, .9f, 0) + toMe * .45f, "wrap", 2.2f);
    }

    private static Person? Friend(World world, Vector3 at) { foreach (var being in world.Beings) if (being is Person { Dead: false } man && Vector3.Distance(man.Feet with { Y = at.Y }, at) < .9f && MathF.Abs(man.Feet.Y - at.Y) < 2.2f) return man; return null; }

    private static readonly Quaternion Tilt = Quaternion.CreateFromYawPitchRoll(.07f, .05f, .065f);
    private static Vector3 Load(Sort sort) => new(0, -.24f - sort.Half.Y * .6f, -.47f - sort.Half.Z);
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var hero = world.Hero; hero.Limbs.Draw(scene, world, sight); _arc.Draw(scene, world, sight); if (hero.Carries is not { } load) return; var sort = load.Sort;
        if (sort.Heavy) { Toys.Show(scene, load, Matrix4x4.CreateFromQuaternion(Tilt) * Matrix4x4.CreateTranslation(Load(sort)) * hero.Sway(sight), true); return; }
        // The long side lies along the thumb.
        bool deep = sort.Half.Z > sort.Half.Y; float half = sort.Half.X; var m = (deep ? Matrix4x4.CreateRotationY(MathF.PI / 2) : Matrix4x4.CreateRotationZ(MathF.PI / 2)) * Matrix4x4.CreateTranslation(-.005f, -half - .006f, .005f) * hero.Limbs.Hand(world, false, sight); Toys.Show(scene, load, m, true);
    }
}
