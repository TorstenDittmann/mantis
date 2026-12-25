using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>On foot: walking, running, sliding, crawling, squeezing, wading, and whatever the hands do meanwhile.</summary>
/// <param name="eyes">How high the eyes are.</param>
internal partial class Walk(float eyes = Hero.EyeHeight) : Role
{
    public override bool Stands => true;
    /// <summary>How steep polished rock must be before the feet slip on it.</summary>
    public float Slips { get; init; } = .24f;
    public const float Pace = 2.0f, Run = 4.6f, Low = 1.25f;
    private readonly float _tall = eyes; private float _eye = eyes, _height, _peek, _back, _stoop, _low; private int _dash, _side; private bool _ran;

    /// <summary>For a body that is not a man's: how many times faster it is, whether it treads with two feet, and what carries it along besides them, in metres per second.</summary>
    protected virtual float Quick => 1;
    /// <summary>How much of its height it keeps when it stands. Less under a low roof.</summary>
    public float Bows { get; set; } = 1;
    protected virtual bool Treads => true;
    protected Vector2 Thrust { get; set; }

    /// <summary>The rope that a hand slides along now, or null.</summary>
    public Handrail? Rail { get; private set; }
    /// <summary>From 0 to 1, how far the head is turned back over the shoulder while the body runs on.</summary>
    public float Back => _back;
    /// <summary>What it looks back at. Without it, it looks almost straight behind.</summary>
    public Vector3? Behind { get; set; }

    public override void Begin(World world)
    {
        // Whoever climbs out of a plane or a boat stands on the ground next to it.
        var hero = world.Hero; hero.Roll = 0; if (hero.Capsule == null || Length(hero.Capsule.Feet - hero.Feet) > .1f) hero.Place(world, hero.Feet, hero.Yaw); _height = hero.Feet.Y;
    }
    public override void End(World world) { Free(world); world.Hero.Slides = false; world.Hero.Roll = 0; world.Hero.Stoop = 0; }

    public override void Tick(World world, in PlayerCommand given)
    {
        var command = world.Arms.Filter(world, given); var hero = world.Hero; var toys = world.Level.Toys; Turn(world, command); var body = hero.Capsule!;
        // Whoever has a man by the arm stands with both feet until he is up.
        if (_friend is { } fallen && hero.Flat(fallen.Feet) < 1.5f) command = command with { MoveX = 0, MoveY = 0, Held = command.Held & ~(PlayerButtons.Sprint | PlayerButtons.Jump), Pressed = command.Pressed & ~PlayerButtons.Jump };
        bool Held(PlayerButtons b, in PlayerCommand k) => (k.Held & b) != 0; bool Pressed(PlayerButtons b, in PlayerCommand k) => (k.Pressed & b) != 0;
        var stuff = world.Level.Of(body.Ground, hero.Feet); float deep = toys.Deep(hero.Feet, stuff), wet = toys.Wet(hero.Feet); bool heavy = hero.Carries is { Sort.Heavy: true };

        // ---- What the legs want
        bool runs = Held(PlayerButtons.Sprint, command) && command.MoveY > .3 && world.Needs.Breath > (_ran ? .02f : .2f) && !heavy && !Pulls && Rail == null && deep < .6f && wet < .7f && hero.Footing > .6f; float speed0 = MathF.Sqrt(hero.Pace.X * hero.Pace.X + hero.Pace.Y * hero.Pace.Y);
        if (Pressed(PlayerButtons.Crouch, command))
        {
            // Whoever runs throws himself down and slides under what comes.
            if (body.Grounded && !hero.Crouched && speed0 > 3 && !heavy) { _dash = 48; hero.Crouched = true; world.Say("slide", hero.Feet, new(hero.Pace.X, 0, hero.Pace.Y), 1, "hero", stuff.ToString().ToLowerInvariant()); }
            else hero.Crouched = !hero.Crouched;
        }
        if (runs && _dash == 0 && hero.Crouched && !hero.Slides) hero.Crouched = false; _ran = runs;
        var (s, c) = SinCos(hero.Yaw); float x = (float)command.MoveX, y = (float)command.MoveY, length = MathF.Sqrt(x * x + y * y); var wish = length < .01f ? default : new Vector2(s * y + c * x, -c * y + s * x) / MathF.Max(1, length);
        Bend(world, wish);
        float top = hero.Posture switch { Posture.Crawl => .95f, Posture.Squeeze => .6f, Posture.Crouch => Low, _ => runs ? Run : heavy ? 1.35f : Pace }; if (y < 0) top *= .75f; if (runs) top *= .8f + .2f * MathF.Min(1, world.Needs.Breath * 2.5f);
        top *= Quick * hero.Footing * (1 - .62f * Math.Clamp((deep - .06f) / .55f, 0, 1)) * (1 - .65f * Math.Clamp(wet / 1.1f, 0, 1)) * (.8f + .2f * MathF.Min(1, world.Needs.Warmth * 3));
        top = Tugs(world, command, top);
        // Uphill costs.
        var normal = body.Grounded ? body.GroundNormal : Vector3.UnitY; var fall = new Vector2(normal.X, normal.Z) / MathF.Max(.3f, normal.Y); float steep = MathF.Sqrt(fall.X * fall.X + fall.Y * fall.Y), rise = -(fall.X * wish.X + fall.Y * wish.Y); if (rise > .2f) top *= 1 - .5f * Math.Clamp((rise - .2f) / .9f, 0, 1);
        var goal = wish * top;

        // ---- Sliding
        bool slick = stuff is Stuff.Ice or Stuff.Polished or Stuff.Slime; float hold = stuff == Stuff.Polished ? Slips : slick ? .16f : stuff is Stuff.Snow or Stuff.Packed ? hero.Crouched && speed0 > 2 ? .22f : .85f : .95f; if (_dash > 0) _dash--;
        if (!hero.Slides && body.Grounded && (_dash > 0 || !Edge(world)) && (_dash > 0 || steep > hold && (fall.X * hero.Pace.X + fall.Y * hero.Pace.Y > .2f || steep > hold * (speed0 > 1.5f ? 2.2f : 1.4f)))) hero.Slides = true;
        else if (hero.Slides && body.Grounded && _dash == 0 && (speed0 < 1.3f && steep < hold || speed0 < 2.6f && steep < .1f || runs && Slips > .5f && steep < hold)) { hero.Slides = false; if (!Held(PlayerButtons.Crouch, command)) hero.Crouched = false; }

        // ---- Weight
        var pace = hero.Pace;
        if (!body.Grounded) pace += Limit(goal - pace, 3.2f * World.Dt);
        else if (hero.Slides)
        {
            // Down the slope, with the boots as a rudder. Pulling back digs the heels in.
            float rub = _dash > 0 ? .02f : (slick ? .035f : .13f) + (y < -.2f ? .42f : 0), g = 9.81f / (1 + steep * steep); pace += fall * (g * World.Dt); float now = MathF.Sqrt(pace.X * pace.X + pace.Y * pace.Y);
            if (now > .01f) { var way = pace / now; var side = new Vector2(-way.Y, way.X); float steer = side.X * wish.X + side.Y * wish.Y; now = MathF.Max(0, now - (rub * 9.81f + .012f * now * now) * World.Dt); way += side * (steer * (slick ? 1.5f : 2.4f) * World.Dt); float n = MathF.Sqrt(way.X * way.X + way.Y * way.Y); pace = way * (MathF.Min(17, now) / n); }
            if (world.Tick % 8 == 0 && speed0 > 1) world.Say("slide", hero.Feet, new(pace.X, 0, pace.Y), MathF.Min(1, speed0 / 9), "hero", stuff.ToString().ToLowerInvariant()); hero.Noise = MathF.Max(hero.Noise, 9);
        }
        else { bool stops = goal.X * pace.X + goal.Y * pace.Y < .1f * speed0; float grip = slick ? stops ? 2.6f : 4.5f : deep > .3f ? 7 : runs ? 8 : stops ? 13 : 11; pace += Limit(goal - pace, grip * World.Dt); }

        // ---- What pushes from outside
        var push = Gale(world, wish); Follow(world, command, ref pace, ref push); Leash(world, ref pace);

        var before = body.Feet; bool air = !body.Grounded; float drop = body.Velocity.Y; bool jumps = Pressed(PlayerButtons.Jump, command) && body.Grounded && !heavy && !Pulls && hero.Posture is (Posture.Stand or Posture.Crouch) && hero.Footing > .6f && wet < .6f;
        if (jumps && hero.Slides) { hero.Slides = false; _dash = 0; hero.Crouched = false; }
        var step = body.Move(new(pace + push + Thrust + world.Arms.Shove, jumps, Held(PlayerButtons.Jump, command) && !heavy)); hero.Yaw += body.Turned; hero.Feet = body.Feet; hero.Grounded = body.Grounded;
        float dx = hero.Feet.X - before.X, dz = hero.Feet.Z - before.Z; hero.Speed = MathF.Sqrt(dx * dx + dz * dz) / World.Dt; hero.Noise *= .95f;
        // What stops the body stops its weight too, and a wall at full speed hurts.
        var real = new Vector2(dx, dz) / World.Dt - push - Thrust - world.Arms.Shove; float was = MathF.Sqrt(pace.X * pace.X + pace.Y * pace.Y), left = MathF.Sqrt(real.X * real.X + real.Y * real.Y); if (left < was * .9f && step.Contact.Blocked) { if (was - left > 7) { world.Wound(MathF.Min(.4f, (was - left - 6) * .05f), hero.Feet + new Vector3(pace.X, 1, pace.Y)); hero.Stumble(.7f); } pace = real; } hero.Pace = pace;
        if (step.Event == TraversalEvent.MantleStarted) world.Say("mantle", hero.Eye, default, 1, "hero"); if (step.Mode != TraversalMode.Walking) hero.Pace = default;

        stuff = world.Level.Of(body.Ground, hero.Feet); string made = wet > .05f ? "water" : stuff.ToString().ToLowerInvariant();
        if (air && body.Grounded && drop < -2)
        {
            float soft = MathF.Min(1, deep); world.Say("land", hero.Feet, Vector3.UnitY, -drop / 6, "hero", made); hero.Noise = MathF.Max(hero.Noise, -drop * 3 * (1 - soft)); float hurt = (-drop - 8 - 5 * soft) / 8; if (hurt > 0) { world.Wound(hurt, hero.Feet); hero.Stumble(.8f, MathF.Min(1, .5f + hurt)); }
        }
        if (Treads) Step(world, runs, made);
        if (Pressed(PlayerButtons.Use, command)) { hero.Lit = !hero.Lit; world.Say("click", hero.Eye, who: "hero"); }

        // ---- The eyes
        float high = hero.Slides ? .5f : hero.Posture switch { Posture.Crouch => .56f, Posture.Crawl => .27f, _ => Bows }; if (heavy) high *= .96f; _eye += (_tall * high - _eye) * (hero.Slides ? .22f : .13f); _height += (hero.Feet.Y - _height) * (body.Grounded ? .3f : 1); hero.Eye = new(hero.Feet.X, _height + _eye, hero.Feet.Z);
        // Lean out beside a corner. Whoever runs looks back over that shoulder instead.
        double lean = command.Lean; bool turns = Math.Abs(lean) > .3 && hero.Speed > 2.4f && y > .3; if (turns) _side = Math.Sign(lean); _back += ((turns ? 1 : 0) - _back) * .16f; if (_back < .002f) _back = 0;
        _peek += ((turns || hero.Speed > 2.4f || hero.Posture is Posture.Crawl or Posture.Squeeze ? 0 : (float)lean) - _peek) * .14f; if (MathF.Abs(_peek) < .002f) _peek = 0;
        if (_peek != 0) { var to = new Vector3(c, 0, s) * (_peek * .42f); var from = hero.Eye; if (world.Level.Rigid.CastRay(from, from + to + Scale(to, .4f), out var wall, Still)) to = Scale(to, MathF.Max(0, wall.Fraction * 1.4f - .4f)); hero.Eye = from + to - new Vector3(0, MathF.Abs(_peek) * .07f, 0); } hero.Roll = _peek * .16f;

        // Whoever pulls a man up bends down to him.
        _stoop += ((_friend != null ? 1 : 0) - _stoop) * .12f; if (_stoop < .002f) _stoop = 0; else if (_friend is { } man) { _bent = man.Feet; float lies = man.Doing switch { "fall" or "hurt" => .55f, "kneel" => .85f, _ => 1.2f }; _low += (Math.Clamp(_eye - lies - .50f, .10f, .85f) - _low) * (_stoop < .1f ? 1 : .1f); } hero.Stoop = _stoop;
        if (_stoop > 0) { var to = _bent - hero.Feet; float far = MathF.Sqrt(to.X * to.X + to.Z * to.Z), near = Math.Clamp(far - 1.5f, -.25f, .45f) * _stoop; var ahead = far < .01f ? default : new Vector3(to.X / far * near, 0, to.Z / far * near); if (ahead != default && world.Level.Rigid.CastRay(hero.Eye, hero.Eye + Scale(ahead, 1.8f), out _, Still)) ahead = default; hero.Eye += ahead - new Vector3(0, _low * _stoop, 0); hero.Roll += .05f * _stoop; }
        if (hero.Feet.Y < -400) world.Lose("fell"); if (hero.Carries == null) world.Arms.Tick(world, given); Reach(world, command); Hands(world, command);
    }
    // The capsule tips over an edge. That is a step into the air and not a slope.
    private static bool Edge(World world) { var feet = world.Hero.Feet; return !world.Level.Rigid.CastRay(feet + new Vector3(0, .4f, 0), feet - new Vector3(0, .7f, 0), out var hit, Still) || hit.Normal.Y > .93f; }
    private static readonly RigidFilter Still = new() { Dynamic = false };
    private static Vector2 Limit(Vector2 v, float most) { float l = MathF.Sqrt(v.X * v.X + v.Y * v.Y); return l > most ? v * (most / l) : v; }

    /// <summary>Choose the posture: what the player asks for, lower where the way ahead is lower, and up again only where there is room.</summary>
    private void Bend(World world, Vector2 wish)
    {
        var hero = world.Hero; var feet = hero.Feet; if (!hero.Grounded && hero.Posture != Posture.Stand) return; var ahead = new Vector3(wish.X, 0, wish.Y) * .42f; var toys = world.Level.Toys; bool low = hero.Crouched || hero.Slides;
        if (toys.Narrow(feet) && low && !hero.Slides && !Hero.Fits(world, Posture.Crouch, feet + ahead, .3f) && !Hero.Fits(world, Posture.Crawl, feet + ahead, .2f)) hero.Crouched = low = false;
        if (toys.Narrow(feet) && !low) { if (hero.Posture != Posture.Squeeze) { hero.Bend(world, Posture.Squeeze); world.Say("squeeze", feet, default, 1, "hero"); } return; }
        bool Room(Posture p) => Hero.Fits(world, p, feet) && (wish == default || Hero.Fits(world, p, feet + ahead, .3f) || !Hero.Fits(world, Posture.Crawl, feet + ahead, .12f));
        var to = !low && Hero.Fits(world, Posture.Stand, feet) ? Posture.Stand : hero.Slides ? Hero.Fits(world, Posture.Crouch, feet) && Hero.Fits(world, Posture.Crouch, feet + ahead, .12f) ? Posture.Crouch : Posture.Crawl : Room(Posture.Crouch) ? Posture.Crouch : Posture.Crawl;
        if (to != hero.Posture) { if (to == Posture.Crawl) world.Say("crawl", feet, default, 1, "hero"); hero.Bend(world, to); if (to != Posture.Stand) hero.Crouched = true; }
    }

    // A strong wind leans on the body, and more on one who stands upright.
    private Vector2 Gale(World world, Vector2 wish)
    {
        var hero = world.Hero; float shelter = world.Level.Room(hero.Feet)?.Shelter ?? 0; var wind = world.Air.Wind * (MantisProject.Gale.Gust(world, hero.Eye) * (1 - shelter)); float hard = MathF.Sqrt(wind.X * wind.X + wind.Y * wind.Y); if (hard < 13 || !hero.Grounded) return default;
        float push = MathF.Min(1.15f, (hard - 13) * .055f) * (hero.Posture == Posture.Stand ? 1 : .35f); if (wish == default) push *= .35f; return wind * (push / hard);
    }

    // One hand on a rope: the wind cannot take the body away from it, and the rope leads.
    private void Follow(World world, in PlayerCommand command, ref Vector2 pace, ref Vector2 push)
    {
        var hero = world.Hero; bool grips = (command.Held & PlayerButtons.Interact) != 0 && Aimed == null && hero.Carries is not { Sort.Heavy: true }; var hand = hero.Feet + new Vector3(0, 1, 0); var line = grips ? world.Level.Toys.Rail(hand, Rail != null ? 1.6f : 1.1f) : null;
        if (line != Rail) { world.Say(line != null ? "grip" : "release", hand, default, 1, "hero", "rope"); Rail = line; } if (line == null) return;
        var (at, way) = line.Near(hand); var along = new Vector2(way.X, way.Z); float n = MathF.Sqrt(along.X * along.X + along.Y * along.Y); if (n < .1f) return; along /= n; float with = pace.X * along.X + pace.Y * along.Y; with = Math.Clamp(with, -1.7f, 1.7f);
        var side = new Vector2(-along.Y, along.X); float off = (hand.X - at.X) * side.X + (hand.Z - at.Z) * side.Y, want = off < 0 ? -.38f : .38f; pace = along * with + side * Math.Clamp((want - off) * 4, -1.2f, 1.2f); push *= .15f;
    }

    // The rope around the waist: nobody walks farther than it reaches, and a fall ends in it.
    private void Leash(World world, ref Vector2 pace)
    {
        var hero = world.Hero; if (hero.Tie is not { } tie) return; var anchor = tie.Anchor(); var waist = hero.Feet + new Vector3(0, 1, 0); var way = waist - anchor; float far = Length(way); if (far < tie.Length) return;
        if (!hero.Grounded && hero.Feet.Y < anchor.Y - 1) { world.Say("caught", waist, way, MathF.Min(2, -hero.Capsule!.Velocity.Y / 6), "hero", "rope"); hero.Stumble(.5f); world.Be(new Rope(anchor, MathF.Max(far, tie.Length), null, hero.Capsule.Velocity)); return; }
        var out_ = new Vector2(way.X, way.Z); float n = MathF.Sqrt(out_.X * out_.X + out_.Y * out_.Y); if (n < .01f) return; out_ /= n; float leaves = pace.X * out_.X + pace.Y * out_.Y; if (leaves > 0) pace -= out_ * leaves; pace -= out_ * MathF.Min(1, (far - tie.Length) * 3);
    }

    private void Step(World world, bool runs, string made)
    {
        var hero = world.Hero; var feel = hero.Feel; if (!hero.Grounded || hero.Slides) return; float reach = hero.Posture switch { Posture.Crawl => .5f, Posture.Squeeze => .3f, Posture.Crouch => .6f, _ => runs ? 1.12f : .74f }; if (hero.Speed < .15f) { feel.Stride += (MathF.Round(feel.Stride) - feel.Stride) * .1f; return; }
        float next = feel.Stride + hero.Speed * World.Dt / reach; if (MathF.Floor(next) == MathF.Floor(feel.Stride)) { feel.Stride = next; return; } if (next >= 1024) next -= 1024; feel.Stride = next;
        // The right foot falls on even numbers. The cue says where, so that tracks and splashes lie under it.
        int side = (int)MathF.Floor(next) % 2 == 0 ? 1 : -1; var (s, c) = SinCos(hero.Yaw); var foot = hero.Feet + new Vector3(c, 0, s) * (.11f * side); hero.Noise = MathF.Max(hero.Noise, hero.Posture != Posture.Stand ? 2 : runs ? 16 : 7); world.Say("step", foot, Vector3.UnitY, runs ? 1 : hero.Posture != Posture.Stand ? .3f : .6f, "hero", made);
    }

    public override CameraPose Eyes(World world)
    {
        var hero = world.Hero; var arms = world.Arms; var (s, c) = SinCos(hero.Yaw); float to = 2.75f, drop = 0; int side = _side < 0 ? -1 : 1;
        // A neck turns that way round which the player asked for, but not all the way.
        if (Behind is { } it && _back > 0) { var way = it - hero.Eye; float flat = MathF.Sqrt(way.X * way.X + way.Z * way.Z), off = (float)(Math.Atan2(way.X, -way.Z) - hero.Yaw) * side; off -= MathF.Floor(off / MathF.Tau) * MathF.Tau; if (off < 3.6f) to = MathF.Max(1.8f, off); else to = 3.6f; drop = MathF.Atan2(way.Y, MathF.Max(1, flat)) * .7f; }
        float turn = _back * _back * (3 - 2 * _back) * to * side; var ahead = Direction(hero.Yaw + turn + arms.Kick.Y, hero.Pitch * (1 - _back) + drop * _back + arms.Kick.X); float sway = MathF.Sin(hero.Feel.Stride * MathF.PI) * .012f * world.Settings.Shake * MathF.Min(1, hero.Speed / 2); var eye = hero.Eye + new Vector3(c * sway, hero.Feel.Bob, s * sway);
        return new(eye, eye + ahead, world.Settings.Field * (1 + .05f * Math.Clamp((hero.Speed - 3) / 6, 0, 1) * world.Settings.Shake) * arms.Zoom, hero.Roll + hero.Feel.Tilt + arms.Kick.Z);
    }
}
