using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Both hands on a rope that hangs: slide down, climb up, swing, walk along a wall, kick off and let go.</summary>
/// <param name="anchor">Where it is made fast.</param>
/// <param name="goal">Where a player who knows the way lands. It steers only the one who plays by itself.</param>
/// <param name="velocity">How the body comes into it, or nothing for the way that it was going.</param>
internal sealed class Rope(Vector3 anchor, float length, Vector3? goal, Vector3 velocity = default) : Role
{
    private const float Grip = 1.91f, Wide = .34f;
    public Vector3 Anchor { get; } = anchor;
    /// <summary>Metres of rope above the hands.</summary>
    public float Out { get; private set; }
    /// <summary>The hands on the rope, and how fast they swing.</summary>
    public Vector3 Hands { get; private set; }
    public Vector3 Velocity => _v;
    /// <summary>The way out of the wall under the boots, or null in free air.</summary>
    public Vector3? Wall { get; private set; }
    /// <summary>Metres a second that it runs through the hands. Downward is positive.</summary>
    public float Runs { get; private set; }
    private Vector3 _v = velocity, _was; private int _age, _kick, _dry; private float _step, _grip;
    private static readonly RigidFilter Still = new() { Dynamic = false };

    public override void Begin(World world)
    {
        var hero = world.Hero; if (_v == default) _v = new(hero.Pace.X * 1.1f, MathF.Min(0, hero.Capsule?.Velocity.Y ?? 0), hero.Pace.Y * 1.1f); Hands = _was = hero.Feet + new Vector3(0, Grip, 0); Out = MathF.Max(.8f, Length(Hands - Anchor));
        if (hero.Grounded && Length(_v) < 2.4f) { var to = new Vector3(Anchor.X - Hands.X, 0, Anchor.Z - Hands.Z); float flat = Length(to); if (flat > .5f) { _v += Scale(to, 2 / flat); _v.Y = 1; } }
        (hero.Grounded, hero.Slides, hero.Crouched, hero.Pace, hero.Speed) = (false, false, false, default, 0); world.Say("grip", Hands, _v, 1, "hero", "rope");
    }

    public override void Tick(World world, in PlayerCommand command)
    {
        Turn(world, command); _age++; _was = Hands; var hero = world.Hero; var held = command.Held; float y = (float)command.MoveY, x = (float)command.MoveX; var (s, c) = SinCos(hero.Yaw); var wish = new Vector3(s * y + c * x, 0, -c * y + s * x);
        bool drops = (held & PlayerButtons.Crouch) != 0, up = (held & PlayerButtons.Sprint) != 0 && !drops && world.Needs.Breath > .04f; float runs = 0;
        // ---- Up and down
        if (Wall != null && _kick == 0) runs = y > .1f ? -.85f : y < -.1f ? 1.4f : 0; if (up) runs = Wall != null ? -1.2f : -.75f; if (drops) runs = 5.2f; if (Out >= length && runs > 0 || Out <= .7f && runs < 0) runs = 0;
        if (Out > length) runs = -MathF.Min(1.5f, (Out - length) * 8); Runs += Math.Clamp(runs - Runs, -.14f, runs > 2 ? .035f : .10f); Out = MathF.Max(.7f, Out + Runs * World.Dt); if (Runs < -.2f) world.Needs.Breath = MathF.Max(0, world.Needs.Breath - World.Dt / (up ? 11 : 26));
        // A rope that runs fast burns the palms, and bare ones badly.
        if (Runs > 3.4f && _age % 12 == 0) { world.Say("burn", Hands, default, (Runs - 3.4f) / 3, "hero", "rope"); if (hero.Bare) world.Wound(.05f, Hands); }
        if (MathF.Abs(Runs) > .2f && _age % 24 == 0) world.Say("rope", Hands, default, MathF.Min(1, MathF.Abs(Runs) / 4), "hero", Runs > 0 ? "slide" : "climb");

        // ---- Swing
        _v.Y -= 9.81f * World.Dt; if (Wall == null || _kick > 0) _v += Scale(wish, 2.9f * World.Dt); _v = Scale(_v, 1 - .06f * World.Dt); var at = Hands + Scale(_v, World.Dt); var off = at - Anchor; float far = Length(off);
        if (far > Out || Wall != null) { at = Anchor + Scale(off, Out / MathF.Max(.01f, far)); }
        // ---- Walls
        if (_kick > 0) _kick--; var belly = new Vector3(0, -1, 0); var from = Hands + belly; var move = at - Hands; float go = Length(new(move.X, 0, move.Z)); var into = go > .0005f ? Scale(new Vector3(move.X, 0, move.Z), 1 / go) : Wall is { } w ? Scale(w, -1) : default; var had = Wall; Wall = null;
        if (into != default && world.Level.Rigid.CastRay(from, from + Scale(into, Wide + .25f + go), out var hit, Still) && MathF.Abs(hit.Normal.Y) < .7f)
        {
            float gap = hit.Fraction * (Wide + .25f + go); var normal = new Vector3(hit.Normal.X, 0, hit.Normal.Z); normal = Scale(normal, 1 / MathF.Max(.01f, Length(normal)));
            if (gap < Wide + .02f + go && Dot(_v, normal) < .5f) { float hard = -Dot(_v, normal); at += Scale(normal, MathF.Max(0, Wide - (gap - go))); if (_kick < 20) { Wall = normal; if (had == null && hard > .8f) { world.Say("land", from, normal, hard / 5, "hero", world.Level.Of(hit.Body, hit.Point).ToString().ToLowerInvariant()); if (hard > 6.5f) { world.Wound((hard - 6) * .06f, from + into); hero.Stumble(.5f); } } } }
        }
        else if (had != null && _kick == 0 && world.Level.Rigid.CastRay(from, from - Scale(had.Value, Wide + .3f), out hit, Still)) Wall = had;
        _v = Scale(at - Hands, 60); if (Wall is { } wall)
        {
            // Boots on the wall: it carries a part of the weight and stops the swing, and sideways one can still run along it.
            var side = new Vector3(-wall.Z, 0, wall.X); float along = Dot(wish, side); _v = Scale(side, (Dot(_v, side) + along * 5 * World.Dt) * .985f); at = Hands + Scale(_v, World.Dt); off = at - Anchor; at = Anchor + Scale(off, Out / MathF.Max(.01f, Length(off))); float rate = MathF.Abs(Runs) + MathF.Abs(Dot(_v, side)); _step += rate * World.Dt; if (_step > .42f) { _step = 0; world.Say("step", from - Scale(wall, Wide), wall, .5f, "hero", "wall"); }
            if ((command.Pressed & PlayerButtons.Jump) != 0) { _kick = 50; _v += Scale(wall, 4.6f) + new Vector3(0, 1, 0); Wall = null; world.Say("jump", from, wall, 1, "hero", "wall"); hero.Feel.Push(new(0, -.05f, .02f), new(-.08f, 0, 0)); }
        }
        else if (_age > 12 && (command.Pressed & (PlayerButtons.Jump | PlayerButtons.Interact)) != 0 && _kick < 40) { Hands = at; Leave(world, (command.Pressed & PlayerButtons.Jump) != 0 ? _v + new Vector3(0, 1.8f, 0) : _v); return; }
        Hands = at; hero.Feet = Hands - new Vector3(0, Grip, 0); hero.Eye = Hands - new Vector3(0, Grip - Hero.EyeHeight, 0) - Scale(new Vector3(s, 0, -c), .50f * MathF.Min(1, _age / 24f)); hero.Speed = 0; hero.Roll = Math.Clamp(Dot(_v, new(c, 0, s)) * -.012f, -.1f, .1f);
        // ---- Ground under the boots. Whoever swings pulls the knees up.
        if (_age > 20 && world.Level.Rigid.CastRay(Hands + belly, hero.Feet + new Vector3(0, _v.X * _v.X + _v.Z * _v.Z > 1.4f && !drops ? .66f : -.06f, 0), out var floor, Still) && floor.Normal.Y > .5f && Runs > -.1f) { hero.Feet = floor.Point + new Vector3(0, .02f, 0); if (Runs > 3) world.Say("land", hero.Feet, Vector3.UnitY, Runs / 6, "hero"); Leave(world, new(_v.X * .6f, 0, _v.Z * .6f)); return; }
        // Hand over hand, or both locked while it runs.
        _grip += MathF.Abs(Runs) * World.Dt / .45f; if (_grip >= 2) _grip -= 2; var rope = Scale(Anchor - Hands, 1 / MathF.Max(.01f, Length(Anchor - Hands))); foreach (bool left in (bool[])[true, false]) { float m = left ? -1 : 1, on = MathF.Abs(Runs) > 2 ? .5f : MathF.Abs((_grip + (left ? 1 : 0)) % 2 - 1); if (Runs > 0) on = 1 - on; var spot = Hands - rope * (.42f - (left ? .06f : -.06f) - .22f * on); hero.Limbs.GripWorld(world, left, spot, rope, new Vector3(c, 0, s) * m - new Vector3(s, 0, -c) * .5f, quick: 3); }
        // The hands give up when the breath is gone.
        _dry = world.Needs.Breath <= .001f && up ? _dry + 1 : 0; if (_dry > 60) Runs = MathF.Max(Runs, 2);
    }
    private void Leave(World world, Vector3 velocity) { var hero = world.Hero; hero.Feet = Hands - new Vector3(0, Grip, 0); world.Say("release", Hands, velocity, 1, "hero", "rope"); hero.Launch(world, hero.Feet, velocity); world.Be(new Walk()); }
    public override void End(World world) => world.Hero.Roll = 0;

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var hands = Vector3.Lerp(_was, Hands, sight.Blend); Toys.Rope(scene, Anchor, hands); if (length > Out) Toys.Rope(scene, hands, hands - new Vector3(0, length - Out, 0)); world.Hero.Limbs.Draw(scene, world, sight);
    }
    /// <summary>What the hands can do is said for eight seconds, and then the place is there to be looked at.</summary>
    public override IEnumerable<(string, string)> Prompts(World world) => _age > 480 ? [] : Wall != null ? [("move", "Walk on the wall"), ("jump", "Kick off")] : [("move", "Swing"), ("sprint", "Climb"), ("crouch", "Slide down"), ("jump", "Let go")];

    public override PlayerCommand Guide(World world)
    {
        var hero = world.Hero; var end = goal ?? world.Goal?.At ?? hero.Feet - new Vector3(0, 100, 0); var way = new Vector3(end.X - Hands.X, 0, end.Z - Hands.Z); float flat = Length(way); if (goal == null || flat < 1.3f || _age > 2400) return new(Held: _age % 40 < 26 ? PlayerButtons.Crouch : 0);
        way = Scale(way, 1 / flat); var command = Walk.Look(world, Math.Atan2(way.X, -way.Z), 0); if (Wall != null) return command with { Pressed = _age % 20 == 0 ? PlayerButtons.Jump : 0 };
        // Let go when a leap from here would land there.
        float along = Dot(_v, way), rise = _v.Y + 1.8f, drop = Hands.Y - Grip - end.Y, root = rise * rise + 2 * 9.81f * drop; if (along > 0 && root > 0) { float time = (rise + MathF.Sqrt(root)) / 9.81f; if (MathF.Abs(along * time - flat) < .7f) return command with { Pressed = PlayerButtons.Jump }; }
        // Too high above the goal to swing far, so give rope first.
        bool low = Out < length - .5f && Hands.Y - Grip > end.Y + 1; return command with { MoveY = low ? 0 : along >= 0 ? 1 : -1, Held = low ? PlayerButtons.Crouch : 0 };
    }
}
