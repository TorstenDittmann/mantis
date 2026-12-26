using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>A kind of loose thing that fits in the hands.</summary>
/// <param name="Name">For the prompt: "Pick up the tin".</param>
/// <param name="Half">Half its size in metres. It is a box in physics, or a ball when <paramref name="Round"/> is set.</param>
/// <param name="Weight">In kilograms. Up to 4 fits one hand and flies far. More takes both arms: no weapon, no running, and a short throw.</param>
/// <param name="Loud">How many metres its fall carries on stone. Snow swallows most of it.</param>
/// <param name="Breaks">It bursts when it lands hard, and says "smash".</param>
internal sealed record Sort(string Name, Vector3 Half, float Weight, float Loud, Stuff Stuff, Vector3 Colour, bool Round = false, bool Breaks = false)
{
    public static readonly Sort
        Tin = new("tin", new(.045f, .06f, .045f), .5f, 30, Stuff.Metal, new(.5f, .48f, .44f)), Stone = new("stone", new(.055f), 1.2f, 22, Stuff.Rock, new(.2f, .19f, .19f), true), Bone = new("bone", new(.03f, .03f, .16f), .6f, 18, Stuff.Rock, new(.62f, .56f, .44f)),
        Ice = new("lump of ice", new(.07f, .06f, .07f), 1, 20, Stuff.Ice, new(.55f, .74f, .84f), Breaks: true), Snowball = new("snowball", new(.045f), .3f, 5, Stuff.Snow, new(.9f, .92f, .95f), true, true), Bottle = new("bottle", new(.04f, .12f, .04f), .8f, 34, Stuff.Metal, new(.10f, .16f, .10f), Breaks: true),
        Block = new("block of snow", new(.30f, .20f, .20f), 14, 6, Stuff.Packed, new(.86f, .89f, .93f)), Crate = new("crate", new(.32f, .22f, .24f), 18, 26, Stuff.Wood, new(.40f, .29f, .19f)), Can = new("petrol can", new(.12f, .20f, .08f), 9, 34, Stuff.Metal, new(.30f, .10f, .07f)), Bird = new("dead penguin", new(.20f, .45f, .20f), 16, 6, Stuff.Cloth, new(.82f, .80f, .76f));
    public bool Heavy => Weight > 4;
}

/// <summary>A loose thing in the world. The player picks it up, carries it, throws it or puts it down. See <see cref="Toys.Put"/>.</summary>
internal sealed class Thing(string id, Sort sort, int body)
{
    public string Id { get; } = id;
    public Sort Sort { get; } = sort;
    public int Body { get; } = body;
    public Vector3 At { get; internal set; }
    public Quaternion Turn { get; internal set; } = Quaternion.Identity;
    internal Vector3 WasAt; internal Quaternion WasTurn = Quaternion.Identity;
    /// <summary>It is in the hands.</summary>
    public bool Held { get; internal set; }
    public bool Gone { get; internal set; }
    /// <summary>It flies because the player threw it, and has not hit anything yet.</summary>
    public bool Flies { get; internal set; }
    /// <summary>It cannot be picked up as long as this is false.</summary>
    public bool Loose { get; set; } = true;
    /// <summary>What happens where it first lands after a throw, for example a fire from a bottle.</summary>
    public Action<World, Thing, Vector3>? Lands { get; set; }
    /// <summary>Draws it instead of the grey stand-in. The matrix places it, with its middle at the origin.</summary>
    public Action<Scene, Matrix4x4>? Shows { get; set; }
    internal int Quiet;
    public Matrix4x4 Placed(float blend) => Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(WasTurn, Turn, blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(WasAt, At, blend));
}

/// <summary>Something to throw at. It is done, like a <see cref="Handle"/> of the same name, when a thrown thing hits it.</summary>
internal sealed record Mark(string Id, Func<Vector3> At, float Radius, Action<World, Thing>? Use);

/// <summary>A heavy body that slides along a straight way when the player leans on it. See <see cref="Toys.Slab"/>.</summary>
internal sealed class Slab(string id, int body, Vector3 from, Vector3 to, Vector3 half, float weight)
{
    public string Id { get; } = id;
    public int Body { get; } = body;
    public Vector3 From { get; } = from; public Vector3 To { get; } = to; public Vector3 Half { get; } = half;
    /// <summary>1 is a sledge on snow, 3 a block of stone.</summary>
    public float Weight { get; } = weight;
    /// <summary>From 0 to 1 along its way.</summary>
    public float Share { get; internal set; }
    public Vector3 At => Lerp(From, To, Share);
    public Vector3 Way { get; } = Scale(to - from, 1 / Length(to - from));
    public float Far { get; } = Length(to - from);
    internal Vector3 Was = from;
    public Action<Scene, Matrix4x4>? Shows { get; set; }
}

/// <summary>A rope at the height of a hand, to follow through storm or dark. Hold the use button next to it. See <see cref="Toys.Line"/>.</summary>
internal sealed record Handrail(string Id, Vector3[] Points)
{
    /// <summary>The nearest point of the rope and the way it runs there.</summary>
    public (Vector3 At, Vector3 Way) Near(Vector3 to)
    {
        float best = float.MaxValue; (Vector3, Vector3) found = default;
        for (int i = 1; i < Points.Length; i++) { var a = Points[i - 1]; var way = Points[i] - a; float t = Math.Clamp(Dot(to - a, way) / MathF.Max(1e-6f, Dot(way, way)), 0, 1); var at = a + Scale(way, t); float far = Length(to - at); if (far < best) (best, found) = (far, (at, Scale(way, 1 / MathF.Max(1e-3f, Length(way))))); }
        return found;
    }
}

/// <summary>A wall of ice that can be climbed with two axes. See <see cref="Toys.Wall"/>.</summary>
/// <param name="Foot">The middle of its lower edge.</param>
/// <param name="Top">The middle of its upper edge.</param>
/// <param name="Out">The way it faces, level.</param>
/// <param name="Over">Where the climber stands at the end.</param>
/// <param name="Rot">How bad the ice is, from 0 to 1, by metres to the right of the middle and metres above the foot. Above .5 it breaks out.</param>
internal sealed record IceWall(string Id, Vector3 Foot, Vector3 Top, Vector3 Out, float Wide, Vector3 Over, Func<float, float, float> Rot)
{
    /// <summary>Metres from the top in which most of the daylight is lost, for a wall deep in a crack. 0 for one in the open.</summary>
    public float Dark { get; init; }
    /// <summary>Metres above the foot from which on one plate of ice, that looked good, comes out under the axe. It happens once. Infinite for a wall that does not.</summary>
    public float Plate { get; set; } = float.PositiveInfinity;
    /// <summary>Where a plate of ice came out, so that nothing holds there any more.</summary>
    public List<(Vector2 At, float Wide)> Gone { get; } = [];
    /// <summary>How bad the ice is now, with what has come out.</summary>
    public float Bad(float u, float v) { foreach (var (at, wide) in Gone) if ((new Vector2(u, v) - at).Length() < wide) return 1; return Rot(u, v); }
    /// <summary>Where axes have struck it.</summary>
    public List<Bite> Bites { get; } = [];
    public float Tall { get; } = Length(Top - Foot);
    public Vector3 Up { get; } = Scale(Top - Foot, 1 / Length(Top - Foot));
    /// <summary>To the right of somebody who looks at the wall.</summary>
    public Vector3 Side => new(Out.Z, 0, -Out.X);
    public Vector3 Point(float u, float v) => Foot + Scale(Side, u) + Scale(Up, v);
}

/// <summary>
/// What a level holds to play with. Chapters add things here, from <see cref="Place.Lay"/> or from a beat, and <see cref="Walk"/> does the rest.
/// Everything has a grey stand-in and plays by itself when a goal names it. `MAD_STAGE=gym` shows all of it.
/// </summary>
internal sealed class Toys(Level level)
{
    public List<Thing> Things { get; } = [];
    public List<Mark> Marks { get; } = [];
    public List<Slab> Slabs { get; } = [];
    public List<Handrail> Lines { get; } = [];
    public List<IceWall> Walls { get; } = [];
    public List<(Vector3 Anchor, float Length)> Ropes { get; } = [];
    private readonly List<(Vector3 Low, Vector3 High)> _cracks = [], _pools = [];
    /// <summary>Metres of loose snow at a place, or null for a hand's breadth wherever the ground is <see cref="Stuff.Snow"/>. It slows the legs from .1 on, and at .6 nobody runs.</summary>
    public Func<Vector3, float>? Snow { get; set; }

    // ---- What chapters call

    /// <summary>Lay down a loose thing. The use button picks it up, fire throws it, and use with nothing in reach puts it down.</summary>
    public Thing Put(string id, Sort sort, Vector3 at, float turn = 0)
    {
        var shape = sort.Round ? RigidShape.Sphere(sort.Half.X) : RigidShape.Box(sort.Half); float volume = sort.Round ? 4.19f * sort.Half.X * sort.Half.X * sort.Half.X : 8 * sort.Half.X * sort.Half.Y * sort.Half.Z;
        shape = sort.Round ? RigidShape.Sphere(sort.Half.X, density: sort.Weight / volume / 160) : RigidShape.Box(sort.Half, density: sort.Weight / volume / 160); var way = Exact.Turn(Vector3.UnitY, -turn);
        int body = level.Rigid.Add(RigidMotion.Dynamic, [shape], at, way, friction: sort.Stuff == Stuff.Ice ? .15f : .6f); level.Made(body, sort.Stuff); var thing = new Thing(id, sort, body) { At = at, Turn = way, WasAt = at, WasTurn = way }; Things.RemoveAll(t => t.Id == id); Things.Add(thing); return thing;
    }
    public Thing? Thing(string id) { foreach (var thing in Things) if (thing.Id == id && !thing.Gone) return thing; return null; }

    /// <summary>Something that a thrown thing must hit. Wait for it with <c>w.Done(id)</c> and aim at it with <c>w.Aim(text, handle: id)</c>.</summary>
    [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)] public Mark Mark(string id, Func<Vector3> at, float radius, Action<World, Thing>? use = null) { Marks.RemoveAll(m => m.Id == id); var mark = new Mark(id, at, radius, use); Marks.Add(mark); level.Add(new(id, at(), "") { When = _ => false }); return mark; }
    public Mark Mark(string id, Vector3 at, float radius, Action<World, Thing>? use = null) => Mark(id, (Func<Vector3>)(() => at), radius, use);

    /// <summary>A block that the player pushes from one place to another. It is done when it arrives. The points are its middle.</summary>
    public Slab Slab(string id, Vector3 from, Vector3 to, Vector3 half, Stuff stuff = Stuff.Stone, float weight = 2, string text = "Push")
    {
        var way = to - from; var turn = Exact.Turn(Vector3.UnitY, MathF.Atan2(-way.X, -way.Z)); int body = level.Rigid.Add(RigidMotion.Kinematic, [RigidShape.Box(half)], from, turn); level.Made(body, stuff); var slab = new Slab(id, body, from, to, half, weight); Slabs.Add(slab);
        level.Add(new(id, from - Scale(slab.Way, half.Z) + new Vector3(0, MathF.Min(half.Y, 1.1f - half.Y), 0), text, w => w.Be(new Push(slab))) { Again = true, When = _ => slab.Share < 1, Reach = 2.2f, Grip = "pull" }); return slab;
    }

    /// <summary>A rope that hangs from a point, to climb down, to swing on and to let go of. The hands take it at <paramref name="take"/>.</summary>
    /// <param name="goal">Where a player who knows the way lands. It steers only the one who plays by itself.</param>
    public Handle Rope(string id, Vector3 anchor, float length, Vector3 take, string text = "Take the rope", Vector3? goal = null)
    {
        Ropes.Add((anchor, length)); return level.Add(new(id, take, text, w => w.Be(new Rope(anchor, length, goal))) { Grip = "take", Reach = 2.6f, Again = true, Stays = true });
    }
    /// <summary>A rope to follow with one hand, for example between tents in a storm.</summary>
    public Handrail Line(string id, params Vector3[] points) { var line = new Handrail(id, points); Lines.RemoveAll(l => l.Id == id); Lines.Add(line); return line; }

    /// <summary>A wall of ice to climb with two axes. Fire strikes with the right one, aim with the left one.</summary>
    public IceWall Wall(string id, Vector3 foot, Vector3 top, Vector3 facing, float wide, Vector3 over, Func<float, float, float>? rot = null, string text = "Climb the ice", float dark = 0)
    {
        facing.Y = 0; var wall = new IceWall(id, foot, top, Scale(facing, 1 / Length(facing)), wide, over, rot ?? ((_, _) => 0)) { Dark = dark }; Walls.Add(wall); level.Add(new(id, wall.Point(0, 1.4f), text, w => w.Be(new Climb(wall))) { Grip = "strike", Reach = 2.6f, Again = true, Stays = true }); return wall;
    }
    /// <summary>A crack from 45 centimetres on, in which the body turns sideways. The box holds the crack and half a metre before and behind it.</summary>
    public void Crack(Vector3 low, Vector3 high) => _cracks.Add((low, high));
    /// <summary>Water to wade through. Its surface is the top of the box. It slows, chills and is loud.</summary>
    public void Pool(Vector3 low, Vector3 high) => _pools.Add((low, high));

    // ---- What Walk asks

    private static bool In(Vector3 at, Vector3 low, Vector3 high) => at.X >= low.X && at.X <= high.X && at.Y >= low.Y && at.Y <= high.Y && at.Z >= low.Z && at.Z <= high.Z;
    public bool Narrow(Vector3 feet) { foreach (var (low, high) in _cracks) if (In(feet + new Vector3(0, .1f, 0), low, high)) return true; return false; }
    public float Wet(Vector3 feet) { foreach (var (low, high) in _pools) if (In(feet + new Vector3(0, .02f, 0), low, high)) return high.Y - feet.Y; return 0; }
    public float Deep(Vector3 feet, Stuff stuff) => stuff != Stuff.Snow ? 0 : Snow?.Invoke(feet) ?? .1f;
    public Handrail? Rail(Vector3 hand, float reach) { Handrail? found = null; foreach (var line in Lines) { float far = Length(line.Near(hand).At - hand); if (far < reach) (reach, found) = (far, line); } return found; }

    // ---- Holding and throwing

    public void Take(World world, Thing thing) { thing.Held = true; thing.Flies = false; level.Rigid.SetEnabled(thing.Body, false); world.Hero.Carries = thing; world.Say("take", thing.At, default, 1, thing.Id, thing.Sort.Name); }
    /// <summary>Let the thing in the hands go with a velocity.</summary>
    public void Free(World world, Vector3 velocity, bool thrown)
    {
        if (world.Hero.Carries is not { } thing) return; world.Hero.Carries = null; thing.Held = false; thing.Flies = thrown; thing.Quiet = world.Tick + 3; var hero = world.Hero; var ahead = Direction(hero.Yaw, Math.Clamp(hero.Pitch, -.9, .9)); var from = hero.Eye - new Vector3(0, .15f, 0); float far = .45f + thing.Sort.Half.Z;
        // Never through a wall.
        if (level.Rigid.CastRay(from, from + Scale(ahead, far + .15f), out var hit, new() { Dynamic = false })) far = MathF.Max(0, hit.Fraction * (far + .15f) - .15f); var at = from + Scale(ahead, far); level.Rigid.SetEnabled(thing.Body, true); level.Rigid.SetPose(thing.Body, at, Exact.Turn(Vector3.UnitY, -hero.Yaw));
        level.Rigid.SetVelocity(thing.Body, velocity, thrown ? Rotate(new(-6, 1, 2), Exact.Turn(Vector3.UnitY, -hero.Yaw)) : default); (thing.At, thing.WasAt) = (at, at); world.Say(thrown ? "throw" : "drop", at, velocity, 1, thing.Id, thing.Sort.Name);
    }
    /// <summary>The velocity of a throw: a stone flies about 25 metres, a crate two.</summary>
    public static Vector3 Hurl(Hero hero, Sort sort) => Scale(Direction(hero.Yaw, hero.Pitch + .12), sort.Heavy ? 3.6f : 14 - 2 * MathF.Min(2, sort.Weight));

    /// <summary>The throw that he means: where he looks, and at the thing to hit or the foe that is nearly there. The points of its way go into <paramref name="way"/>.</summary>
    public (Vector3 Speed, Vector3 Lands, Vector3 Up, Arc.Ends Ends) Aim(World world, Sort sort, List<Vector3> way)
    {
        var hero = world.Hero; var speed = Hurl(hero, sort); var from = hero.Eye - new Vector3(0, .15f, 0) + Scale(Direction(hero.Yaw, Math.Clamp(hero.Pitch, -.9, .9)), .45f + sort.Half.Z); float hard = Length(speed), best = .13f; Vector3? means = null; float wide = 0;
        void Try(Vector3 at, float radius)
        {
            var off = at - from; double flat = Math.Sqrt(off.X * off.X + off.Z * off.Z), turn = Math.IEEERemainder(Math.Atan2(off.X, -off.Z) - hero.Yaw, Math.Tau), v = hard, root = v * v * v * v - 9.81 * (9.81 * flat * flat + 2 * off.Y * v * v); if (root < 0 || flat < 1) return; double pitch = Math.Atan2(v * v - Math.Sqrt(root), 9.81 * flat), nod = pitch - (hero.Pitch + .12);
            float miss = (float)Math.Sqrt(turn * turn + nod * nod) - radius / (float)flat; if (miss < best) (best, means, wide, speed) = (miss, at, radius, Scale(Direction(hero.Yaw + turn, pitch), hard));
        }
        foreach (var mark in Marks) if (level.Handle(mark.Id) is { Used: false }) Try(mark.At(), mark.Radius); foreach (var being in world.Beings) if (being is { Foe: true, Dead: false }) Try(being.Feet + new Vector3(0, being.Tall * .6f, 0), being.Girth);
        way.Clear(); way.Add(from); var at = from; var move = speed; if (means == null) move += new Vector3(hero.Pace.X, 0, hero.Pace.Y);
        for (int i = 0; i < 60; i++)
        {
            var next = at; for (int k = 0; k < 3; k++) { move.Y -= 9.81f * World.Dt; next += Scale(move, World.Dt); } if (means is { } aim && Length(next - aim) < MathF.Max(.4f, wide)) { way.Add(aim); return (speed, aim, Scale(hero.Forward, -1), Arc.Ends.Hits); }
            if (level.Rigid.CastRay(at, next, out var hit, new() { Dynamic = false })) { var there = Lerp(at, next, hit.Fraction); way.Add(there); return (speed, there, hit.Normal, Arc.Ends.Safe); } way.Add(at = next);
        }
        return (speed, at, Vector3.UnitY, Arc.Ends.Safe);
    }

    public void Tick(World world)
    {
        var rigid = level.Rigid; foreach (var slab in Slabs) slab.Was = rigid[slab.Body].Position;
        for (int i = 0; i < rigid.ContactCount && Things.Count > 0; i++)
        {
            var contact = rigid.Contact(i); if (contact.Speed < 1.3f) continue; foreach (var thing in Things) if ((thing.Body == contact.BodyA || thing.Body == contact.BodyB) && !thing.Held && !thing.Gone) { Knock(world, thing, contact.Speed, contact.BodyA == thing.Body ? contact.BodyB : contact.BodyA); break; }
        }
        foreach (var thing in Things)
        {
            if (thing.Gone) continue; (thing.WasAt, thing.WasTurn) = (thing.At, thing.Turn); if (thing.Held) { thing.At = world.Hero.Eye; continue; } var pose = rigid[thing.Body]; (thing.At, thing.Turn) = (pose.Position, pose.Orientation); if (thing.At.Y < -400) { Lose(thing); continue; } if (!thing.Flies) continue;
            foreach (var mark in Marks) if (level.Handle(mark.Id) is { Used: false } handle && Length(thing.At - mark.At()) < mark.Radius + thing.Sort.Half.X) { handle.Used = true; world.Say("mark", thing.At, pose.Velocity, 1, mark.Id, thing.Sort.Name); mark.Use?.Invoke(world, thing); }
            foreach (var being in world.Beings)
            {
                if (being.Dead) continue; var off = thing.At - being.Feet; if (off.X * off.X + off.Z * off.Z > (being.Girth + .1f) * (being.Girth + .1f) || off.Y < 0 || off.Y > being.Tall) continue; float speed = Length(pose.Velocity); thing.Flies = false; rigid.SetVelocity(thing.Body, Scale(pose.Velocity, -.2f));
                if (being.Foe) being.Hurt(world, new(world.Hero.Eye, Scale(pose.Velocity, 1 / MathF.Max(1, speed)), .012f * speed * MathF.Min(3, .4f + thing.Sort.Weight), "throw", "hero") { At = thing.At }); Hit(world, thing, speed, Stuff.Cloth); break;
            }
        }
    }
    private void Knock(World world, Thing thing, float speed, int against) { if (world.Tick < thing.Quiet) return; thing.Quiet = world.Tick + 9; Hit(world, thing, speed, level.Of(against, thing.At)); }
    private void Hit(World world, Thing thing, float speed, Stuff on)
    {
        var sort = thing.Sort; float soft = on is Stuff.Snow or Stuff.Packed or Stuff.Cloth or Stuff.Water ? .25f : 1, loud = sort.Loud * soft * MathF.Min(1, speed / 6); bool first = thing.Flies || sort.Breaks && speed > 4; thing.Flies = false;
        // Whoever listens hears it there, and not at the player.
        world.Say("clatter", thing.At, Vector3.UnitY, MathF.Min(1, speed / 8) * soft, thing.Id, sort.Name); level.Racket = (thing.At, loud, world.Tick);
        if (first) thing.Lands?.Invoke(world, thing, thing.At); if (sort.Breaks && speed > 4) { world.Say("smash", thing.At, Vector3.UnitY, 1, thing.Id, sort.Name); Lose(thing); }
    }
    /// <summary>Take a thing out of the world.</summary>
    public void Lose(Thing thing) { thing.Gone = true; if (!thing.Held) level.Rigid.SetEnabled(thing.Body, false); }

    // ---- The grey stand-ins

    private static readonly Mesh Cube = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .8f) }, Ball = Solid.Sphere(1, 20, 12).With(new PbrMaterial(Vector4.One, 0, .8f));
    /// <summary>A thing at a place of your own, for example in the hands.</summary>
    public static void Show(Scene scene, Thing thing, Matrix4x4 at, bool near = false)
    {
        if (thing.Shows is { } own) own(scene, at); else scene.Batches.Add(new(thing.Sort.Round ? Ball : Cube, [new(Matrix4x4.CreateScale(thing.Sort.Round ? thing.Sort.Half : thing.Sort.Half * 2) * at, new(thing.Sort.Colour, 1))]) { Id = thing.Id, FirstPerson = near });
    }
    /// <summary>A straight piece of rope.</summary>
    public static Instance Piece(Vector3 a, Vector3 b, float radius = .009f)
    {
        var way = b - a; float far = MathF.Max(1e-4f, way.Length()); var up = way / far; var side = Vector3.Normalize(Vector3.Cross(up, MathF.Abs(up.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var front = Vector3.Cross(side, up); var middle = (a + b) / 2;
        return new(new(side.X * radius, side.Y * radius, side.Z * radius, 0, up.X * far, up.Y * far, up.Z * far, 0, front.X * radius, front.Y * radius, front.Z * radius, 0, middle.X, middle.Y, middle.Z, 1), Vector4.One);
    }
    /// <summary>A rope of hemp over some points.</summary>
    public static void Rope(Scene scene, params ReadOnlySpan<Vector3> points) => Cord.Draw(scene, points.ToArray(), .009f);

    public void Draw(Scene scene, World world, float blend)
    {
        foreach (var thing in Things) if (!thing.Gone && !thing.Held) Show(scene, thing, thing.Placed(blend));
        foreach (var slab in Slabs) { var pose = level.Rigid[slab.Body]; var at = Matrix4x4.CreateFromQuaternion(pose.Orientation) * Matrix4x4.CreateTranslation(Vector3.Lerp(slab.Was, pose.Position, blend)); if (slab.Shows is { } own) own(scene, at); else scene.Batches.Add(new(Cube, [new(Matrix4x4.CreateScale(slab.Half * 2) * at, new(.3f, .31f, .31f, 1))]) { Id = slab.Id }); }
        foreach (var line in Lines)
        {
            if (world.Role is not Walk { Rail: { } held } walk || held != line) { Rope(scene, line.Points); continue; }
            // A hand lifts it out of its line, and it falls back a step before and behind.
            var (near, way) = line.Near(walk.Lifts); float Along(Vector3 p) => Vector3.Dot(p - near, way); var points = new List<Vector3>(); bool lifted = false; for (int i = 0; i < line.Points.Length; i++) { points.Add(line.Points[i]); if (lifted || i + 1 == line.Points.Length || Along(line.Points[i]) > 0 || Along(line.Points[i + 1]) < 0) continue; lifted = true; if (Along(line.Points[i]) < -1.3f) points.Add(near - way * 1.2f); points.Add(walk.Lifts); if (Along(line.Points[i + 1]) > 1.3f) points.Add(near + way * 1.2f); } Rope(scene, [.. points]);
        }
         foreach (var (anchor, length) in Ropes) if (world.Role is not Rope rope || rope.Anchor != anchor) Rope(scene, anchor, anchor - new Vector3(0, length, 0));
        foreach (var wall in Walls)
        {
            // Bad ice is white and full of air, and good ice is blue. Tiles stand there until the picture of the wall is made.
            if (!Studio.Grey && IceFace.Draw(scene, world, wall, blend)) continue;
            int wide = Math.Max(1, (int)(wall.Wide / .5f)), tall = Math.Max(1, (int)(wall.Tall / .5f)); var tiles = new Instance[wide * tall]; var turn = Matrix4x4.CreateWorld(Vector3.Zero, wall.Out, wall.Up);
            for (int i = 0; i < wide; i++) for (int k = 0; k < tall; k++) { float u = (i + .5f) / wide * wall.Wide - wall.Wide / 2, v = (k + .5f) / tall * wall.Tall, bad = Math.Clamp(wall.Rot(u, v), 0, 1); tiles[i * tall + k] = new(Matrix4x4.CreateScale(wall.Wide / wide, wall.Tall / tall, .1f) * turn * Matrix4x4.CreateTranslation(wall.Point(u, v)), new(Vector3.Lerp(new(.36f, .62f, .78f), new(.92f, .93f, .94f), bad), 1)); }
            scene.Batches.Add(new(Cube, tiles) { Id = wall.Id });
        }
    }
}
