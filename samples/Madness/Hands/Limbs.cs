using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The two arms that the player sees. Roles say with <see cref="Reach"/> where a hand should be, and springs bring it there. Whoever says nothing gets
/// arms that swing, hold the torch and lean into the wind. The picture reads it, and rules never do.
/// </summary>
internal sealed class Limbs
{
    /// <summary>One arm. Everything is kept as if it were a right one, and the left one is drawn in a mirror.</summary>
    internal sealed class Side(bool left)
    {
        public readonly bool Left = left; public Vector3 At = new(.3f, -.6f, -.1f), Speed, WasAt = new(.3f, -.6f, -.1f); public Quaternion Turn = Quaternion.Identity, WasTurn = Quaternion.Identity; public readonly float[] Curl = new float[Fist.Size], WasCurl = new float[Fist.Size];
        public Grasp? Want; public Vector3 Spot, WasSpot; public Quaternion SpotTurn = Quaternion.Identity, WasSpotTurn = Quaternion.Identity; public bool Fixed; internal Vector3 WasSpotNow; internal Quaternion WasTurnNow = Quaternion.Identity; public float Firm, WasFirm, Tool, WasTool; /// <summary>The frost has taken the last joints of the ring finger and the little finger.</summary>
        public bool Lost; public float Quick = 1, Frost, Blood, Mitt = 1; public SkinPose? Pose; public Bone[] Bones => field ??= [.. ArmLook.Rest];
    }
    /// <summary>A turn from where the fingers and where the back of the hand point.</summary>
    public static Quaternion Facing(Vector3 fingers, Vector3 back) { fingers = Vector3.Normalize(fingers); back = Vector3.Normalize(back - fingers * Vector3.Dot(back, fingers)); return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateWorld(Vector3.Zero, fingers, back))); }
    private static readonly Spring Give = new(Hertz: 3.6f, Damping: .82f);
    public Side Right { get; } = new(false);
    public Side Left { get; } = new(true);
    private static readonly RigidFilter Solids = new() { Dynamic = false };
    /// <summary>How far the torch is up, from 0 to 1.</summary>
    public float Torch { get; private set; }
    private float _was, _back; private int _strip, _press, _knock; private bool _lit; private bool _bare, _fresh = true;

    /// <summary>Bring a hand to a place in the space of the eyes, for this tick. Call it again in every tick that needs it.</summary>
    /// <param name="quick">1 is the pace of a calm man, 3 a blow.</param>
    public void Reach(bool left, Vector3 at, Vector3 fingers, Vector3 back, string pose, float quick = 1) { var side = left ? Left : Right; side.Want = new(at, Facing(fingers, back), pose, 1); side.Quick = quick; }
    /// <summary>The same for a place and directions in the world. The hand stays there while the head moves.</summary>
    public void Hold(World world, bool left, Vector3 at, Vector3 fingers, Vector3 back, string pose, float quick = 1.6f)
    {
        // No arm is longer than an arm.
        var from = Local(world, at - world.Hero.Eye); var shoulder = new Vector3(left ? -.195f : .195f, -.235f, .10f); float far = Vector3.Distance(from, shoulder); if (far > .78f) { var to = shoulder + (from - shoulder) * (.78f / far); at += (world.Hero.Eye - at) * (1 - to.Length() / from.Length()); }
        Reach(left, Local(world, at - world.Hero.Eye), Local(world, fingers), Local(world, back), pose, quick); var side = left ? Left : Right; side.Spot = at; side.SpotTurn = Facing(fingers, back); if (!side.Fixed && side.Firm <= 0) (side.WasSpot, side.WasSpotTurn) = (side.Spot, side.SpotTurn); side.Fixed = true;
    }
    /// <summary>Close a hand around something long, such as a rope or the shaft of an axe.</summary>
    /// <param name="at">A point on its axis.</param>
    /// <param name="thumb">Which way along it the thumb is.</param>
    /// <param name="back">Where the back of the hand looks.</param>
    public void Grip(bool left, Vector3 at, Vector3 thumb, Vector3 back, string pose = "shaft", float quick = 1) { (thumb, back) = Square(thumb, back); Reach(left, at + back * .020f, Vector3.Cross(back, left ? thumb : -thumb), back, pose, quick); }
    /// <summary>The same around something in the world. The hand stays there while the head moves.</summary>
    public void GripWorld(World world, bool left, Vector3 at, Vector3 thumb, Vector3 back, string pose = "shaft", float quick = 1.6f) { (thumb, back) = Square(thumb, back); Hold(world, left, at + back * .020f, Vector3.Cross(back, left ? thumb : -thumb), back, pose, quick); }
    private static (Vector3, Vector3) Square(Vector3 thumb, Vector3 back) { thumb = Vector3.Normalize(thumb); return (thumb, Vector3.Normalize(back - thumb * Vector3.Dot(back, thumb))); }
    public static Vector3 Local(World world, Vector3 way) { var ahead = world.Hero.Forward; var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)); var up = Vector3.Cross(right, ahead); return new(Vector3.Dot(way, right), Vector3.Dot(way, up), -Vector3.Dot(way, ahead)); }

    public void Tick(World world)
    {
        var hero = world.Hero; var feel = hero.Feel; if (world.Cut) _fresh = true; _was = Torch; bool lights = hero.Lit && hero.Capsule != null && Left.Want == null && Left.Tool < .5f; Torch += ((lights ? 1 : 0) - Torch) * .09f;
        // A thumb on the switch, an arm that gives way to a wall, and a lamp that gets a knock when it dies.
        if (hero.Lit != _lit) { _lit = hero.Lit; _press = 16; } if (_press > 0) _press--; bool blocked = false; float free = 1; if (Torch > .05f && hero.Capsule != null) { blocked = world.Level.Rigid.CastRay(hero.Eye, hero.Eye + hero.Forward * .85f, out var wall, Solids); free = blocked ? wall.Fraction * .85f : 1; } _back += ((blocked ? Math.Clamp(.78f - free, 0, .30f) : 0) - _back) * .14f;
        if (_knock > 0) _knock--; else if (hero.Lit && world.Needs.Battery < .12f && world.Tick % 420 == 0 && Right.Tool < .1f && Right.Want == null && hero.Carries == null) _knock = 54;
        if (_knock is > 4 and < 46 && Right.Want == null) { float hit = MathF.Max(0, MathF.Sin(_knock * .42f)); Reach(false, new(-.045f + .05f * hit, -.150f, -.42f), new(-.35f, .75f, -.55f), new(.9f, .3f, .1f), "palm", 2.4f); }
        // The mitts come off with the teeth, one after the other.
        if (hero.Bare != _bare) { _bare = hero.Bare; _strip = 34; } if (_strip > 0) { _strip--; float t = 1 - _strip / 34f, near = MathF.Sin(t * MathF.PI); if (Right.Want == null) Reach(false, new(.05f + .10f * (1 - near), -.30f + .13f * near, -.30f + .04f * near), new(-.7f, .5f, -.4f), new(.2f, .6f, -.8f), t < .5f ? "pinch" : "loose", 1.6f); if (Left.Want == null || _strip > 0) Reach(true, new(-.02f - .14f * (1 - near), -.32f + .13f * near, -.30f), new(.6f, .4f, -.6f), new(-.3f, .8f, -.5f), "loose", 1.6f); }
        // A weapon leads the hands exactly, and Arms knows how.
        world.Arms.Hold?.Tick(world, Right.Want != null);
        (Right.WasTool, Left.WasTool) = (Right.Tool, Left.Tool); bool armed = world.Role is Walk { Rail: null } && hero.Carries == null && Right.Want == null && world.Arms.Hold != null; var (gl, gr) = armed ? world.Arms.Hold!.At(0) : default; foreach (bool left in (bool[])[true, false]) { var side = left ? Left : Right; var g = left ? gl : gr; float w = armed && !(left && Left.Want != null && world.Arms.Act == Act.Ready) ? g.Weight : 0; side.Tool += Math.Clamp(w - side.Tool, -.14f, .14f); if (w > .3f) { side.Want = g; side.Quick = 3; } }
        Right.Mitt = Left.Mitt = _bare ? _strip > 17 ? 1 : 0 : _strip > 17 ? 0 : 1;
        float snow = world.Air.Snow * (1 - (world.Level.Room(hero.Feet)?.Shelter ?? 0)), frost = Math.Clamp(.25f + .75f * snow, 0, 1) * Math.Clamp((-world.Air.Cold - 2) / 22, 0, 1);
        foreach (var side in (Side[])[Right, Left])
        {
            // A lamp warms the mitten that holds it.
            float white = side.Left ? frost * (1 - .8f * Torch) : frost; side.Frost += (white - side.Frost) * (white > side.Frost ? .0006f : .0025f); if (_fresh) side.Frost = white * .7f; var want = side.Want ?? Idle(world, side); bool own = side.Want == null; side.Want = null; (side.WasFirm, side.WasSpot, side.WasSpotTurn) = (side.Firm, side.WasSpotNow, side.WasTurnNow); (side.WasSpotNow, side.WasTurnNow) = (side.Spot, side.SpotTurn); side.Firm = _fresh ? side.Fixed ? 1 : 0 : Math.Clamp(side.Firm + (side.Fixed ? .07f * side.Quick : -.09f), 0, 1); side.Fixed = false; float quick = own ? 1 : side.Quick; side.Quick = 1;
            var to = want.At; var turn = want.Turn; if (side.Left) { to.X = -to.X; turn = new(turn.X, -turn.Y, -turn.Z, turn.W); }
            (side.WasAt, side.WasTurn) = (side.At, side.Turn); side.Curl.CopyTo(side.WasCurl, 0); if (_fresh) { side.At = side.WasAt = to; side.Turn = side.WasTurn = turn; side.Speed = default; }
            var spring = Give with { Hertz = Give.Hertz * quick }; spring.Step(ref side.At.X, ref side.Speed.X, to.X, World.Dt); spring.Step(ref side.At.Y, ref side.Speed.Y, to.Y, World.Dt); spring.Step(ref side.At.Z, ref side.Speed.Z, to.Z, World.Dt);
            side.Turn = Quaternion.Normalize(Quaternion.Slerp(side.Turn, turn, MathF.Min(1, .16f * quick)));
            var fist = Fist.Of(want.Pose);
            for (int i = 0; i < Fist.Size; i++)
            {
                // The last two fingers catch a handle first. The index and thumb
                // lead on release. Start in the actual pose, even on a partial frame.
                if (_fresh) side.WasCurl[i] = side.Curl[i] = fist[i];
                else
                {
                    float closing = i switch { < 4 => .17f, < 7 => .18f, < 10 => .20f, < 16 => .23f, _ => .20f };
                    float speed = fist[i] > side.Curl[i] ? closing : .4f - closing;
                    side.Curl[i] += (fist[i] - side.Curl[i]) * MathF.Min(1, speed * quick);
                }
            }
        }
        _fresh = false;
    }

    // Arms with nothing to do: they hang low, pump in a run, fly up in a slide and hold the torch.
    private Grasp Idle(World world, Side side)
    {
        var hero = world.Hero; var feel = hero.Feel; float m = side.Left ? -1 : 1, runs = Math.Clamp((hero.Speed - 2.6f) / 1.6f, 0, 1) * (hero.Slides ? 0 : 1), walk = hero.Grounded && !hero.Slides ? Math.Clamp(hero.Speed / 2, 0, 1) : 0, swing = MathF.Sin(feel.Stride * MathF.PI) * m, t = world.Time / 60f;
        if (side.Left && Torch > .02f && hero.Lit)
        {
            // Beside the head, a little lower, with the beam where the eyes look. It rides on the steps, rises when one looks down, and in a run the arm works and the beam flies.
            float pitch = (float)hero.Pitch, heel = MathF.Abs(MathF.Cos(feel.Stride * MathF.PI)), knock = _knock is > 4 and < 46 ? MathF.Max(0, MathF.Sin(_knock * .42f)) : 0, down = hero.Posture == Posture.Crawl ? 1 : hero.Posture == Posture.Crouch ? .5f : 0;
            var at = new Vector3(-.185f + .012f * down, -.150f + .062f * runs + Math.Clamp(-pitch * .07f, -.03f, .05f) - .02f * down + .06f * _back, -.345f - .045f * runs + _back) + new Vector3(.006f * swing, -.011f * heel, .014f * swing) * walk + new Vector3(.030f * swing, .026f * swing, .060f * swing) * runs + new Vector3(.020f, .008f, 0) * knock;
            var fingers = new Vector3(.25f + .05f * swing * walk + .22f * swing * runs, -.55f + .035f * heel * walk - .14f * runs + .25f * swing * runs + .5f * _back, -.80f); return new(at, Facing(fingers, new(-.97f, -.14f - .10f * swing * runs, -.20f)), _press > 5 ? "switch" : "torch", _press > 0 ? 2 : 1);
        }
        if (hero.Slides) return new(new(.40f * m, -.20f, -.42f), Facing(new(.5f * m, .25f, -.8f), new(.3f * m, .9f, .3f)), "open", 1);
        if (!hero.Grounded) return new(new(.34f * m, -.24f, -.40f), Facing(new(.35f * m, .1f, -.9f), new(.35f * m, .9f, .2f)), "open", 1);
        if (hero.Posture == Posture.Crawl) { float reach = MathF.Max(0, swing); return new(new(.17f * m, -.21f + .05f * reach, -.33f - .16f * swing), Facing(new(-.15f * m, -.10f, -1), new(.1f * m, 1, -.1f)), "flat", 1); }
        if (hero.Posture == Posture.Squeeze) return new(new(.20f * m, -.13f, -.34f - .04f * swing), Facing(new(-.2f * m, .8f, -.5f), new(.2f * m, .3f, .9f)), "flat", 1);
        // A strong wind from ahead brings an arm before the face.
        float gale = Math.Clamp((feel.Wind.Y - 12) / 8, 0, 1); if (gale > 0 && !side.Left) return new(Vector3.Lerp(new(.23f, -.42f, -.24f), new(.13f, -.045f, -.31f), gale), Facing(new(-.85f, .35f, -.25f), new(.1f, .25f, -1)), "loose", 1);
        // With the gun at the hip and an icy wind the free hand holds the collar shut. The elbow stays at the body and the wind tugs at the cloth.
        if (side.Left && world.Arms.Hold is { Rests: > .5f } && runs < .3f && world.Air.Cold < -12 && feel.Wind.Length() > 11) { float tug = MathF.Sin(t * 5.1f) * MathF.Sin(t * 1.9f + 1), step = MathF.Abs(MathF.Cos(feel.Stride * MathF.PI)) * walk; return new(new(-.045f + .004f * tug, -.172f + .005f * tug - .006f * step, -.300f), Facing(new(.92f, .30f, .12f), new(-.15f, .75f, -.75f)), "fist", 1); }
        // The fingers point a little across the body, so that one sees a hand from the side and not the end of a stump.
        // In a walk one arm comes forward while the other hangs back, and the right one, that works more, a little further.
        float calm = walk * (1 - runs), more = side.Left ? .85f : 1.1f; var low = new Vector3((.225f + .01f * runs) * m, -.40f + .13f * walk - .035f * calm + .085f * runs + .010f * MathF.Sin(t * 1.7f + m), -.24f - .11f * walk - .03f * runs) + new Vector3(-.02f * m * swing, .03f * MathF.Abs(swing) * (1 - calm) + .062f * swing * calm * more, -.055f * swing - .030f * swing * calm * more) * walk * (1 + 1.1f * runs);
        return new(low, Facing(new(-(.22f + .34f * walk + .20f * MathF.Max(0, swing) * calm) * m, -.35f + .55f * runs + .16f * swing * calm, -1), new(.95f * m, .25f + .10f * runs, .15f * runs)), runs > .5f ? "fist" : "loose", 1);
    }

    // ---- The picture

    private static readonly Vector3 Palm = new(.002f, -.016f, -.060f);
    private static readonly Matrix4x4 Mirror = Matrix4x4.CreateScale(-1, 1, 1);
    // The middle of the palm in the space of the eyes, with the sway of the body, or at its spot in the world. As if it were a right hand.
    private static (Vector3 At, Quaternion Turn) Placed(World? world, Side side, float blend, in Matrix4x4 view)
    {
        var at = Vector3.Lerp(side.WasAt, side.At, blend); var turn = Quaternion.Slerp(side.WasTurn, side.Turn, blend); if (world == null) return (at, turn);
        var feel = world.Hero.Feel.At(blend); if (side.Left) { at = Vector3.Transform(at, Mirror * feel * Mirror); turn = Flip(Quaternion.CreateFromRotationMatrix(feel)) * turn; } else { at = Vector3.Transform(at, feel); turn = Quaternion.CreateFromRotationMatrix(feel) * turn; }
        float tool = float.Lerp(side.WasTool, side.Tool, blend); if (tool > 0 && world.Arms.Hold is { } hold)
        {
            var (l, h) = hold.At(blend); var g = side.Left ? l : h; var to = Vector3.Transform(g.At, feel); var held = Quaternion.CreateFromRotationMatrix(feel) * g.Turn; if (side.Left) { to.X = -to.X; held = Flip(held); } tool = tool * tool * (3 - 2 * tool); return (Vector3.Lerp(at, to, tool), Quaternion.Normalize(Quaternion.Slerp(turn, held, tool)));
        }
        float firm = float.Lerp(side.WasFirm, side.Firm, blend); if (firm <= 0) return (at, turn); firm = firm * firm * (3 - 2 * firm); Matrix4x4.Invert(view, out var eyes); var spot = Vector3.Transform(Vector3.Lerp(side.WasSpot, side.Spot, blend), eyes); var way = Quaternion.CreateFromRotationMatrix(eyes) * Quaternion.Slerp(side.WasSpotTurn, side.SpotTurn, blend);
        if (side.Left) { spot.X = -spot.X; way = Flip(way); } return (Vector3.Lerp(at, spot, firm), Quaternion.Normalize(Quaternion.Slerp(turn, way, firm)));
    }
    private static Quaternion Flip(Quaternion q) => new(q.X, -q.Y, -q.Z, q.W);
    /// <summary>From the space of a hand to the world, to draw what it holds: the middle of the palm is the origin, -Z the fingers, +Y the back of the hand and -X the thumb. A left hand is a mirror.</summary>
    public Matrix4x4 Hand(World world, bool left, in Sight sight) { var view = sight.Frame; var (at, turn) = Placed(world, left ? Left : Right, sight.Blend, view); var m = Matrix4x4.CreateFromQuaternion(turn); m.Translation = at; return left ? m * Mirror * view : m * view; }
    /// <summary>Where the torch of the left hand shines from and to, in the world, for whoever makes its light.</summary>
    public (Vector3 At, Vector3 Way) Beam(World world, in Sight sight) { var m = ArmLook.TorchAt * Hand(world, true, sight); return (Vector3.Transform(new(0, 0, -.17f), m), Vector3.Normalize(Vector3.TransformNormal(new(0, 0, -1), m))); }

    /// <summary>These hands are busy with something else, such as the notebook, and are not in the picture.</summary>
    public bool Away { get; set; }
    public void Draw(Scene scene, World world, in Sight sight)
    {
        world.Hero.Trunk.Draw(scene, world, sight); if (Away) return;
        // What shines from behind him has his own back in the way before it comes to his hands.
        var hands = sight.Eye + sight.Forward * .4f - new Vector3(0, .3f, 0); float behind = 0; foreach (var light in sight.Lights) if (Vector3.Dot(light.Position - sight.Eye, sight.Forward) < -.8f) behind += Lamps.Falls(light, hands); float shade = .8f * behind / (behind + 1.2f);
        var view = sight.Frame;
        foreach (var side in (Side[])[Right, Left])
        {
            var (at, turn) = Placed(world, side, sight.Blend, view);
            if (at.Y < -.55f && side.Firm <= 0) continue;
            Bend(side, at, turn, sight.Blend);
            Add(scene, side, (side.Left ? Mirror : Matrix4x4.Identity) * view, true, world.Needs, shade: shade);
        }
        float up = float.Lerp(_was, Torch, sight.Blend); if (up > .05f) ArmLook.DrawTorch(scene, ArmLook.TorchAt * Hand(world, true, sight), world.Hero.Lit ? .25f + .75f * MathF.Min(1, world.Needs.Battery * 3) : 0, Left.Frost, true);
    }
    private static Side? _spare;
    /// <summary>What hands show only now and then, a bare hand and a rope, so that their shaders are there before. See Game.Looks.</summary>
    public static void Every(Scene scene, Vector3 at)
    {
        _spare ??= new(false) { Mitt = 0, At = new(.2f, -.2f, -.3f) }; Bend(_spare, _spare.At, _spare.Turn, 1); Add(scene, _spare, Matrix4x4.CreateTranslation(at), true, null); Cord.Draw(scene, [at, at + Vector3.UnitY]); Cord.Draw(scene, [at, at + Vector3.UnitY], near: true); Arc.Every(scene, Matrix4x4.CreateTranslation(at));
    }
    /// <summary>An arm for the lamps of MAD_STAGE=show:hands-...</summary>
    public static void Turntable(Scene scene, Side side, Matrix4x4 at) { Bend(side, side.At, side.Turn, 1); Add(scene, side, at, false, null); }
    internal static void Add(Scene scene, Side side, Matrix4x4 at, bool near, Needs? needs, SkinnedModel? model = null, float shade = 0)
    {
        var pose = side.Pose ??= (model ?? ArmLook.Arm).CreatePose(SkinningMode.Gpu); pose.SetLocal(side.Bones); Instance[] one = [new(at, new(side.Frost, 0, side.Mitt > .5f ? -shade : needs == null ? 0 : 1 - needs.Fingers, side.Blood))]; Instance[] fur = [new(at, new(Vector3.Lerp(Vector3.One, new(2.6f, 3.4f, 4.6f), side.Frost * .75f) * (1 - shade), 1))];
        for (int i = 0; i < pose.Meshes.Count; i++) { string part = ArmLook.Arm.Parts[i].Name; if (part is "mitt" or "fur" or "fur-shadow" or "thread" && side.Mitt < .5f || part is "bare" or "knit" && side.Mitt > .5f) continue; scene.Batches.Add(new(pose.Meshes[i], part is "fur" or "fur-shadow" ? fur : one) { Id = "arm-" + part, FirstPerson = near, Passes = part == "fur" ? RenderPass.Color : part == "fur-shadow" ? RenderPass.Shadow : RenderPass.Both }); }
    }

    // Two bones from the shoulder to the wrist, and then the fingers.
    internal static void Bend(Side side, Vector3 at, Quaternion turn, float blend, Vector3? lean = null)
    {
        var wrist = at - Vector3.Transform(Palm, turn); var shoulder = new Vector3(.195f, -.235f, .10f); const float Upper = ArmLook.Upper, Fore = ArmLook.Fore; var way = wrist - shoulder; float far = way.Length();
        // The shoulder follows a far reach.
        if (far > Upper + Fore - .015f) { shoulder.Y -= MathF.Min(.13f, (far - Upper - Fore + .015f) * .6f); way = wrist - shoulder; far = way.Length(); shoulder += way * ((far - Upper - Fore + .015f) / far); way = wrist - shoulder; far = way.Length(); } if (far < .12f) { shoulder -= Vector3.Normalize(way + new Vector3(0, 0, -.001f)) * (.12f - far); way = wrist - shoulder; far = way.Length(); } way /= far;
        var hand = Vector3.Transform(-Vector3.UnitZ, turn); var pole = new Vector3(.50f, -1, .25f) - hand * .55f; pole = Vector3.Normalize(pole - way * Vector3.Dot(pole, way)); float a = (Upper * Upper - Fore * Fore + far * far) / (2 * far), h = MathF.Sqrt(MathF.Max(0, Upper * Upper - a * a)); var elbow = shoulder + way * a + pole * h;
        // Whoever knows where the elbow is gets a shoulder that fits: behind it and above.
        if (lean is { } given) { var along = Vector3.Normalize(wrist - given); elbow = wrist - along * Fore; pole = Vector3.Normalize(new Vector3(.25f, -1, 0) - along * Vector3.Dot(new(.25f, -1, 0), along)); shoulder = elbow - Vector3.Normalize(along - pole * .35f) * Upper; }
        var u = Vector3.Normalize(elbow - shoulder); var f = Vector3.Normalize(wrist - elbow); var bones = side.Bones; var upper = Facing(u, -pole + u * .01f); var bend = Vector3.Cross(u, f); var fore = bend.LengthSquared() < 1e-5f ? upper : Quaternion.Normalize(Between(u, f) * upper);
        // The forearm shares the turn of the hand, more and more toward the wrist.
        var rest = Quaternion.Conjugate(fore) * turn; float roll = 2 * MathF.Atan2(rest.Z, rest.W); if (roll > MathF.PI) roll -= MathF.Tau; if (roll < -MathF.PI) roll += MathF.Tau; fore = fore * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, roll * .25f); var twist = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, roll * .42f);
        bones[0] = bones[0] with { Translation = shoulder, Rotation = upper }; bones[1] = bones[1] with { Rotation = Quaternion.Conjugate(upper) * fore }; bones[2] = bones[2] with { Rotation = twist }; bones[3] = bones[3] with { Rotation = Quaternion.Conjugate(fore * twist) * turn };
        Fist.Fill(bones, side.WasCurl, side.Curl, blend); if (side.Lost) foreach (int end in (int[])[15, 18]) bones[end] = bones[end] with { Scale = new(.30f, .30f, .06f) };
    }
    private static Quaternion Between(Vector3 a, Vector3 b) { var c = Vector3.Cross(a, b); return Quaternion.Normalize(new(c, 1 + Vector3.Dot(a, b))); }
}

/// <summary>What fingers can do. A pose is how far each joint bends in radians, and how far the fingers and the thumb spread.</summary>
internal static class Fist
{
    // Thumb: around the palm, toward it, and its two joints. Then three joints for each finger, and how far they spread.
    public const int Size = 17;
    private static readonly Dictionary<string, float[]> Poses = new()
    {
        ["loose"] = [.35f, .10f, .20f, .20f, .25f, .35f, .20f, .32f, .42f, .24f, .38f, .48f, .28f, .42f, .52f, .30f, .55f], ["open"] = [-.10f, -.25f, .02f, .05f, .02f, .10f, .05f, .0f, .10f, .05f, .02f, .12f, .06f, .05f, .14f, .08f, 1.25f], ["flat"] = [-.05f, .05f, .02f, .05f, .02f, .05f, .02f, .02f, .05f, .02f, .02f, .05f, .02f, .02f, .05f, .02f, .55f],
        ["fist"] = [.95f, .30f, .55f, .60f, 1.25f, 1.45f, .85f, 1.32f, 1.50f, .85f, 1.36f, 1.50f, .85f, 1.40f, 1.50f, .85f, 0], ["torch"] = [.80f, .06f, .30f, .35f, .78f, 1.05f, .60f, .95f, 1.12f, .62f, 1.05f, 1.15f, .62f, 1.12f, 1.15f, .62f, .05f],
        ["switch"] = [.62f, .22f, .62f, .75f, .78f, 1.05f, .60f, .95f, 1.12f, .62f, 1.05f, 1.15f, .62f, 1.12f, 1.15f, .62f, .05f], ["pinch"] = [1.00f, .10f, .25f, .35f, .85f, .65f, .35f, .90f, .75f, .40f, 1.05f, .95f, .50f, 1.15f, 1.05f, .55f, .1f], ["cup"] = [.70f, .02f, .20f, .30f, .45f, .60f, .40f, .48f, .62f, .40f, .52f, .66f, .42f, .60f, .70f, .45f, .55f], ["palm"] = [.10f, -.10f, .05f, .10f, .08f, .22f, .12f, .08f, .20f, .12f, .10f, .22f, .12f, .14f, .26f, .14f, .8f],
        ["shaft"] = [1.00f, .15f, .45f, .55f, 1.05f, 1.35f, .75f, 1.12f, 1.38f, .75f, 1.16f, 1.38f, .75f, 1.20f, 1.38f, .75f, 0], ["pistol"] = [.75f, .12f, .25f, .25f, .25f, .85f, .45f, 1.05f, 1.30f, .70f, 1.10f, 1.32f, .70f, 1.15f, 1.32f, .70f, 0], ["stock"] = [.85f, .10f, .30f, .35f, .30f, .80f, .45f, .90f, 1.20f, .65f, .95f, 1.22f, .65f, 1.00f, 1.22f, .65f, 0],
        ["fore"] = [.35f, -.05f, .15f, .25f, .50f, .85f, .50f, .52f, .88f, .50f, .55f, .90f, .52f, .60f, .92f, .55f, .3f], ["stick"] = [.95f, .20f, .40f, .50f, 1.15f, 1.42f, .80f, 1.20f, 1.45f, .80f, 1.24f, 1.45f, .80f, 1.28f, 1.45f, .80f, 0], ["bottle"] = [.75f, .0f, .20f, .30f, .65f, .85f, .50f, .70f, .88f, .50f, .75f, .92f, .52f, .82f, .95f, .55f, .2f], ["wrap"] = [.95f, .15f, .30f, .40f, .80f, .90f, .45f, .85f, .95f, .50f, .95f, 1.05f, .55f, 1.05f, 1.10f, .60f, .1f], ["hold"] = [1.00f, -.20f, .80f, .90f, .10f, .22f, .15f, .10f, .24f, .15f, .12f, .26f, .16f, .14f, .30f, .18f, .7f], ["book"] = [.55f, -.30f, .25f, .40f, .10f, .22f, .15f, .10f, .24f, .15f, .12f, .26f, .16f, .14f, .30f, .18f, .7f], ["pencil"] = [1.02f, .12f, .35f, .45f, .95f, .80f, .45f, 1.02f, .95f, .55f, 1.10f, 1.05f, .60f, 1.18f, 1.10f, .62f, .05f],
        // A bar of 15 mm in the mittens, a round knob of 20 mm, and a palm against somebody's chest.
        ["bar"] = [1.00f, .15f, .40f, .50f, 1.00f, 1.25f, .70f, 1.06f, 1.28f, .70f, 1.10f, 1.28f, .70f, 1.14f, 1.28f, .70f, 0], ["knob"] = [.90f, .05f, .30f, .40f, .75f, 1.05f, .65f, .80f, 1.08f, .65f, .86f, 1.10f, .66f, .95f, 1.12f, .68f, .25f], ["push"] = [.05f, -.15f, .02f, .05f, -.12f, .12f, .06f, -.12f, .10f, .06f, -.12f, .12f, .06f, -.10f, .14f, .08f, 1.0f],
        ["point"] = [.90f, .25f, .50f, .50f, .05f, .10f, .05f, 1.20f, 1.40f, .80f, 1.25f, 1.42f, .80f, 1.30f, 1.42f, .80f, 0],
    };
    public static IEnumerable<string> Names => Poses.Keys;
    public static float[] Of(string pose) => Poses.TryGetValue(pose, out var found) ? found : Poses["loose"];
    private static readonly float[] Fan = [-42, -9, -2, 5, 13];
    public static void Fill(Bone[] bones, float[] from, float[] to, float blend)
    {
        float At(int i) => float.Lerp(from[i], to[i], blend); float spread = At(16);
        // The thumb swings around the ball of the hand, and bends in a plane of its own.
        var way = new Vector3(-.649f, -.242f, -.721f); var up = Vector3.Normalize(new Vector3(-.62f, .78f, 0) - way * Vector3.Dot(new Vector3(-.62f, .78f, 0), way)); var bend = Vector3.Cross(way, up);
        bones[4] = bones[4] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, At(0) * .85f) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -At(1)) * Quaternion.CreateFromAxisAngle(bend, -.25f * At(0)) }; bones[5] = bones[5] with { Rotation = Quaternion.CreateFromAxisAngle(bend, -At(2)) }; bones[6] = bones[6] with { Rotation = Quaternion.CreateFromAxisAngle(bend, -At(3)) };
        for (int f = 1; f < 5; f++)
        {
            // Rest is spread a little, and a fist closes that.
            float fan = Fan[f] * MathF.PI / 180; var side = new Vector3(MathF.Cos(fan), 0, MathF.Sin(fan)); int b = 4 + f * 3, k = 1 + f * 3; bones[b] = bones[b] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, fan * (1 - spread)) * Quaternion.CreateFromAxisAngle(side, -At(k)) }; bones[b + 1] = bones[b + 1] with { Rotation = Quaternion.CreateFromAxisAngle(side, -At(k + 1)) }; bones[b + 2] = bones[b + 2] with { Rotation = Quaternion.CreateFromAxisAngle(side, -At(k + 2)) };
        }
    }
}

/// <summary>The models and materials of the arms, made once.</summary>
internal static class ArmLook
{
    public const float Upper = .28f, Fore = .26f;
    private static readonly Dictionary<string, SurfaceMaps> Skins = Stock.Core.Scene("hands_skins").Primitives.ToDictionary(p => p.MaterialName, p => p.Mesh.Maps!);
    private static ShaderMaterial Made(string surface, string skin, PbrMaterial start) => Stock.Core.Surface(surface).CreateMaterial(start, new MaterialState { Blend = MaterialBlend.Opaque }).With("weave", Skins[skin].BaseColor!).With("relief", Skins[skin].MetallicRoughness!);
    private static readonly Dictionary<(Vector3, bool), SkinnedModel> Dyed = []; private static Mesh? _metal, _mirror, _glass, _bulb;
    public static Bone[] Rest { get; } = [.. Source.Bones];
    private static SkinnedModel Source => Stock.Core.Rig("hands_arm");
    /// <summary>Sleeve, knitted cuff, mitten, its fur and the bare hand.</summary>
    public static SkinnedModel Arm => In(Vector3.One);
    /// <summary>The same arm in another color, for another man.</summary>
    public static SkinnedModel In(Vector3 dye, bool old = false) => Dyed.TryGetValue((dye, old), out var made) ? made : Dyed[(dye, old)] = Build(dye, old);
    private static SkinnedModel Build(Vector3 dye, bool old)
    {
        ShaderMaterial Made(string surface, string skin, PbrMaterial start) => ArmLook.Made(surface, skin, start).With("dye", new Vector4(surface is "hands_skin" or "hands_thread" ? Vector3.One : dye, 1));
        var parts = new List<SkinPart>(); var plain = new PbrMaterial(Vector4.One, 0, .8f);
        foreach (var part in Source.Parts)
        {
            var bare = part.Mesh; var joints = part.Palette.ToArray(); var inverse = joints.Select(j => { var at = Vector3.Zero; for (int b = j; b >= 0; b = Rest[b].Parent) at += Rest[b].Translation; return Matrix4x4.CreateTranslation(-at); }).ToArray(); var weights = part.Influences.ToArray();
            if (part.Name.StartsWith("fur"))
            {
                const int Shells = 22; var hair = FurShells.Build(new Mesh([.. bare.Vertices.Select(v => v with { Color = Vector4.One })], bare.Indices), new PbrMaterial(new(.36f, .27f, .18f, 1), 0, .55f) { Hair = new HairShading(Depth: .012f, Backlight: 1.2f) }, FurShells.Map(256, 44, .7f, 5), .021f, 26, Shells, v => new Vector3(.25f * MathF.Sin(v.Position.X * 160), -.15f, .55f) * .6f);
                parts.Add(new("fur", hair, joints, inverse, [.. Enumerable.Range(0, Shells + 1).SelectMany(_ => weights)]));
                // Every fifth layer is enough for its shadow, which each lamp draws.
                int each = bare.Vertices.Length; uint[] some = [.. hair.Indices.Chunk(3).Where(t => t[0] / each % 5 == 1).SelectMany(t => t)]; parts.Add(new("fur-shadow", hair.WithTriangles(new Mesh(hair.Vertices, some)), joints, inverse, [.. Enumerable.Range(0, Shells + 1).SelectMany(_ => weights)])); continue;
            }
            string name = part.Name.Split('.')[0]; var shading = name switch { "sleeve" => Made("hands_cloth", "twill", plain), "knit" => Made("hands_knit", "knit", plain), "thread" or "hems" => Made("hands_thread", "twill", plain), "bare" => Made("hands_skin", "skin", plain with { Scatter = new(.06f, .045f, .04f), ScatterDepth = .0015f, Translucency = new(.01f) }).With("years", new Vector4(old ? 1 : 0, 0, 0, 0)), _ => Made("hands_leather", "leather", plain) };
            // The wrist stays inside the cuff.
            uint[] order = bare.Indices!; if (old && name == "bare") order = [.. order.Chunk(3).Where(t => t.Any(i => bare.Vertices[i].Position.Z < -.534f)).SelectMany(t => t)];
            parts.Add(new(name, new Mesh([.. bare.Vertices], [.. order]) { Shading = shading }, joints, inverse, weights));
        }
        return new SkinnedModel([.. parts], Rest, []).Drawn();
    }

    /// <summary>From the torch to the space of the hand that holds it. It lies across the palm and shines past the thumb.</summary>
    public static readonly Matrix4x4 TorchAt = Matrix4x4.CreateWorld(new(.004f, -.0235f, .008f), Vector3.Normalize(new(-.72f, .02f, -.70f)), Vector3.UnitY);
    /// <param name="shines">From 0 for off to 1 for a fresh battery.</param>
    public static void DrawTorch(Scene scene, Matrix4x4 at, float shines, float frost, bool near)
    {
        if (_metal == null)
        {
            var model = Stock.Of("tools").Rig("hands_torch"); Mesh Part(string name) => model.Parts.First(p => p.Name.StartsWith(name)).Mesh; var metal = Part("metal"); _metal = new(metal.Vertices, metal.Indices) { Shading = Stock.Core.Surface("hands_metal").CreateMaterial(new PbrMaterial(Vector4.One, 1, .3f), new MaterialState { Blend = MaterialBlend.Opaque }) };
            Mesh Plain(string name, PbrMaterial m) { var p = Part(name); return new([.. p.Vertices.Select(v => v with { Color = Vector4.One })], p.Indices) { Material = m }; }
            _mirror = Plain("mirror", new(new(.85f, .84f, .80f, 1), 1, .12f)); _bulb = Plain("bulb", new(new(1, .9f, .7f, 1), 0, .2f, new Vector3(1, .78f, .46f))); _glass = Plain("glass", new(new(.8f, .85f, .88f, .16f), 0, .05f));
        }
        Instance[] one = [new(at, new(frost, 0, 0, 0))], white = [new(at, Vector4.One)]; scene.Batches.Add(new(_metal, one) { FirstPerson = near, Id = "torch" }); scene.Batches.Add(new(_mirror!, white) { FirstPerson = near, Id = "torch" });
        if (shines > 0) scene.Batches.Add(new(_bulb!, [new(at, new(shines, shines * (.6f + .4f * shines), shines * (.3f + .7f * shines), 1))]) { FirstPerson = near, Id = "torch" });
    }

    [ModuleInitializer]
    internal static void Turntable()
    {
        foreach (string name in Fist.Names) foreach (string kind in (string[])["mitt", "bare", "snow"])
        {
            bool bare = kind == "bare"; Limbs.Side? side = null; Show.Add($"{kind}-{name}", (scene, tick) =>
            {
                side ??= new(false); side.Mitt = bare ? 0 : 1; side.Frost = kind == "snow" ? .8f : 0; side.At = side.WasAt = new(.16f, .06f, -.36f); side.Turn = side.WasTurn = Limbs.Facing(new(-.15f, .15f, -1), new(.1f, 1, .1f)); Fist.Of(name).CopyTo(side.Curl, 0); Fist.Of(name).CopyTo(side.WasCurl, 0); var at = Matrix4x4.CreateTranslation(-.16f, .14f, .36f); Limbs.Turntable(scene, side, at);
                if (name == "torch") { var m = Matrix4x4.CreateFromQuaternion(side.Turn); m.Translation = side.At; DrawTorch(scene, TorchAt * m * at, 1, 0, false); }
            }, .40f);
        }
        Show.Add("lantern", (scene, tick) => Lantern.Draw(scene, new(0, .36f, 0), 1, .5f, near: false), .40f);
        Mitts[]? pair = null; Show.Add("wheel", (scene, tick) =>
        {
            pair ??= [new(true), new(false), new(false, new(.45f, .62f, .80f))]; var bar = Bar(.015f, .62f);
            for (int i = 0; i < 3; i++) { var at = new Vector3(-.20f + .20f * i, .14f, 0); pair[i].Draw(scene, Matrix4x4.CreateTranslation(at), at + new Vector3(i == 0 ? -.05f : .05f, -.06f, .30f), i == 2 ? "push" : "bar", near: false); }
            scene.Batches.Add(new(bar, [new(Matrix4x4.CreateTranslation(0, .14f, 0), Vector4.One)]) { Id = "bar" });
        }, .5f);
        Mitts? old = null; Show.Add("old", (scene, tick) => (old ??= new(false, new(.36f, .34f, .36f), true)).Draw(scene, Matrix4x4.CreateRotationX(.35f) * Matrix4x4.CreateTranslation(0, .15f, 0), new(.04f, .10f, .30f), "flat", "loose", .5f, near: false), .30f);
    }
    private static Mesh Bar(float r, float wide)
    {
        var v = new List<Vertex>(); var t = new List<uint>(); const int N = 24; for (int i = 0; i <= N; i++) for (int e = 0; e < 2; e++) { float a = i * MathF.Tau / N; var n = new Vector3(0, MathF.Cos(a), MathF.Sin(a)); v.Add(new(n * r + new Vector3((e - .5f) * wide, 0, 0), n, Vector4.One, new(i / (float)N, e))); } for (uint i = 0; i < N; i++) t.AddRange([i * 2, i * 2 + 2, i * 2 + 1, i * 2 + 1, i * 2 + 2, i * 2 + 3]);
        return new([.. v], [.. t]) { Material = new(new(.30f, .16f, .08f, 1), 0, .5f) };
    }
}
