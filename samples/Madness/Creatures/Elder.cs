using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The player is an Old One. It glides instead of walking, a stroke of its wings carries it aside, it sees with five eyes that find whatever is warm, and
/// three of its five arms work before the eyes. The rules are those of <see cref="Walk"/>, so handles, wounds and weapons are the same as for a man.
/// </summary>
internal class Elder() : Walk(Tall)
{
    public const float Tall = 2.3f;
    protected override float Quick => Weak > 0 ? 2.05f * (1 - .6f * Weak) : 2.05f;
    protected override bool Treads => false;
    /// <summary>From 0 to 1, how hard it still is to move, as after a very long sleep.</summary>
    public float Weak { get; set; }
    /// <summary>It holds something small before its eyes, in both hands.</summary>
    public bool Cradles { get; set; }
    /// <summary>From 0 to 1, how far it lets its arms sink, when there is something to look at.</summary>
    public float Sinks { get; set; }
    /// <summary>Where in the world its left hand holds something up by a ring, or null.</summary>
    public Vector3? Carries { get; protected set; }
    /// <summary>How many of the five eyes are closed, see <see cref="OwnBody.Shut"/>.</summary>
    public float Eyelids { get => Body.Shut; set => Body.Shut = value; }
    /// <summary>From 0 to 1, how far it lies on its wings in the air, and how far the last stroke of them has gone.</summary>
    public float Aloft { get; protected set; }
    public float Stroke { get; protected set; }

    protected OwnBody Body { get; } = new(); private int _swoop, _cool, _stride; private Vector3 _dash; private float _lean, _dip;
    /// <summary>How much of a stroke of the wings is left, from 1 to 0.</summary>
    public float Swoops => _swoop / 22f;

    /// <summary>What there is to see while it waits, for whoever plays by himself.</summary>
    public Vector3? Regards { get; set; }
    /// <summary>The same, from wherever it stands.</summary>
    public Func<Vector3>? Gazes { get; set; }
    public override PlayerCommand Guide(World world) => Gazes is { } gaze ? Toward(world, gaze()) with { MoveX = 0, MoveY = 0, Pressed = 0, Held = 0 } : Regards is { } at && Length((world.Hero.Feet - Crack.Way(-3, .9f)) with { Y = 0 }) < .7f ? Toward(world, at) with { MoveX = 0, MoveY = 0, Pressed = 0, Held = 0 } : base.Guide(world);
    public override void Begin(World world) { base.Begin(world); world.Hero.Lit = false; world.Hero.Crouched = false; }
    public override void End(World world) { base.End(world); Thrust = default; }

    public override void Tick(World world, in PlayerCommand command)
    {
        var hero = world.Hero; var (s, c) = SinCos(hero.Yaw); float x = (float)command.MoveX, y = (float)command.MoveY; var way = new Vector3(s * y + c * x, 0, -c * y + s * x); if (_cool > 0) _cool--; if (_swoop > 0) _swoop--;
        if ((command.Pressed & (PlayerButtons.Jump | PlayerButtons.Sprint)) != 0 && _cool == 0 && Weak < .5f && hero.Grounded)
        {
            // Without a wish it goes back, away from what lies before its eyes.
            float far = Length(way); _dash = far > .2f ? Scale(way, 1 / far) : new(-s, 0, c); (_swoop, _cool) = (22, 62); world.Say("swoop", hero.Feet, _dash, 1, "hero");
        }
        var push = Scale(_dash, 12 * Swoops * Swoops); Thrust = new(push.X, push.Z); const PlayerButtons Mans = PlayerButtons.Jump | PlayerButtons.Sprint | PlayerButtons.Crouch | PlayerButtons.Use;
        base.Tick(world, command with { Held = command.Held & ~Mans, Pressed = command.Pressed & ~Mans, Lean = 0 }); if (!ReferenceEquals(world.Role, this)) return;
        if (hero.Speed > .8f && hero.Grounded) { _stride += (int)(hero.Speed * 10); if (_stride > 1500) { _stride = 0; world.Say("glide", hero.Feet, Vector3.UnitY, Math.Clamp(hero.Speed / 5, .2f, 1), "hero"); hero.Noise = MathF.Max(hero.Noise, 5); } }
        _lean += ((_swoop > 0 ? (_dash.X * c + _dash.Z * s) * .13f : x * .022f) - _lean) * .12f; hero.Roll = _lean; _dip += ((_swoop > 0 ? .45f : 0) - _dip) * .15f; hero.Eye += new Vector3(0, SinCos(world.Time * .045).Sin * .03f - _dip, 0);
        Body.Tick(world, this);
    }

    public override CameraPose Eyes(World world) { var hero = world.Hero; var kick = world.Arms.Kick; return new(hero.Eye, hero.Eye + Direction(hero.Yaw + kick.Y * .5f, hero.Pitch + kick.X * .5f), 1.36f * world.Settings.Field / 1.15f * (1 + .05f * Swoops) * world.Arms.Zoom, hero.Roll + kick.Z * .5f); }
    public override void Draw(Scene scene, World world, in Sight sight) 
    {
        // They see where men see nothing. What is near them stands out of the dark, and it comes and goes like breath.
        float night = Math.Clamp(world.Air.Deep * world.Air.Dark * 1.2f, 0, 1); if (night > .05f) { float ahead = world.Level.Rigid.CastRay(sight.Eye, sight.Eye + sight.Forward * 5, out var wall) ? Math.Clamp(wall.Fraction * 5 - 2.4f, -.4f, 2.2f) : 2.2f, t = sight.Seconds, breath = .85f + .15f * MathF.Sin(t * .8f); sight.Lights.Add(LocalLight.Point(sight.Eye + new Vector3(0, .5f, 0) + sight.Forward * ahead, new Vector3(.42f, .95f, .85f) * (NightSight * night * breath), 22) with { Scatter = 0 }); }
        Body.Draw(scene, world, sight); FiveEyes.See(scene, world, sight, Body.Lids, 1, Body.Dark);
    }
    private const float NightSight = 2.6f;
}

/// <summary>The body of the player as an Old One, seen from its own eyes. Nothing here reaches the rules.</summary>
internal sealed class OwnBody
{
    private readonly ElderPose _want = new(), _now = new(); private readonly Bone[] _bones = new Bone[Elderly.Bones], _before = new Bone[Elderly.Bones]; private SkinPose? _pose; private bool _started;
    private float _sinks, _pitch, _turned, _yaw, _fire, _touch, _hurt, _wings, _glow, _glowed, _high = Elder.Tall, _highed = Elder.Tall, _near = 1; private Vector3 _go, _spot; private readonly int[] _shut = [90, 210, 330, 150, 400];
    private readonly List<(Vector3 From, Vector3 To, int At)> _rays = []; private Vector3 _star, _starred;
    public float[] Lids { get; } = [1, 1, 1, 1, 1];
    /// <summary>How many of the five eyes are closed for good, one after the other. The picture in the middle goes with the last one.</summary>
    public float Shut { get; set; }
    public float Dark => Math.Clamp(Shut - 4, 0, 1);
    /// <summary>Close all of them for a moment.</summary>
    public void Blink() { for (int k = 0; k < 5; k++) _shut[k] = 0; }
    // Side 0 points ahead and a little down, 1 is the right hand and 4 the left one.
    private const int Middle = 0, Right = 1, Left = 4;

    public void Tick(World world, Elder role)
    {
        var hero = world.Hero; int tick = world.Tick; float time = world.Time / 60f; _bones.CopyTo(_before, 0); _starred = _star; _glowed = _glow; _highed = _high;
        foreach (var cue in world.Cues)
            if (cue.Name == "shot" && cue.What == "disturber")
            {
                float far = 60; if (world.Level.Rigid.CastRay(hero.Eye, hero.Eye + cue.Direction * far, out var hit)) far *= hit.Fraction; foreach (var being in world.Beings) { var to = being.Feet + new Vector3(0, being.Tall * .5f, 0) - hero.Eye; float along = Vector3.Dot(to, cue.Direction); if (along > 0 && along < far && (to - cue.Direction * along).Length() < being.Girth + .5f) far = along; }
                _fire = 1; _rays.Add((_star, hero.Eye + cue.Direction * far, tick));
            }
            else if (cue.Name is "use" or "take") { _touch = 1; _spot = cue.At; } else if (cue.Name == "wound") _hurt = 1;
        _rays.RemoveAll(r => tick - r.At > 40); _fire *= .90f; _touch = Math.Max(0, _touch - .03f); _hurt *= .95f;
        // The body comes a little late when the eyes turn.
        float turn = (float)Math.IEEERemainder(hero.Yaw - _yaw, Math.Tau); _yaw = (float)hero.Yaw; if (MathF.Abs(turn) > 1) turn = 0; _turned = (_turned + turn) * .82f; _pitch += ((float)hero.Pitch - _pitch) * .55f; _high = hero.Eye.Y - hero.Feet.Y;
        var (s, c) = SinCos(hero.Yaw); var flat = new Vector3(hero.Pace.X, 0, hero.Pace.Y); if (hero.Speed < .2f) flat = default; if (flat.Length() > 4) flat *= 4 / flat.Length(); var go = new Vector3(flat.X * c + flat.Z * s, 0, -flat.X * s + flat.Z * c); _go += (go - _go) * .1f; _wings += ((role.Swoops > 0 ? 1 : 0) - _wings) * (role.Swoops > 0 ? .30f : .06f);
        // Arms do not go through a wall.
        float free = world.Level.Rigid.CastRay(hero.Eye, hero.Eye + hero.Forward * 1.5f, out var wall) ? wall.Fraction * 1.5f : 1.5f; _near += (Math.Clamp((free - .25f) / .85f, .35f, 1) - _near) * .2f;
        for (int k = 0; k < 5; k++) { if (--_shut[k] < -7) _shut[k] = 160 + (int)(((tick * 7919 + k * 104729) % 997) * .42f); float open = _shut[k] < 0 ? 0 : 1 - .45f * _hurt - .5f * role.Weak * (.5f + .5f * MathF.Sin(time * .9f + k * 1.3f)); open = MathF.Min(open, Math.Clamp(k + 1 - Shut, 0, 1)); Lids[k] += (open - Lids[k]) * (open < Lids[k] ? .45f : .16f); }

        _want.Calm(time); _want.Head = 0; var look = Quaternion.CreateFromAxisAngle(Vector3.UnitX, _pitch); var eye = new Vector3(0, _high, 0);
        Vector3 View(float x, float y, float z) => eye + Vector3.Transform(new(x + _turned * .5f, y - _hurt * .06f, -z * (z > 0 ? _near : 1)), look) - _go * .018f;
        // The barrel stands behind and below the eyes, and leans with the way it goes.
        _want.Shift += new Vector3(_turned * .2f, _high - Elder.Tall - .16f - .30f * role.Aloft, .40f + .50f * role.Aloft + .45f * MathF.Max(0, -_pitch)); _want.Lean = Quaternion.Normalize(ElderMotion.Tilt(_go * .035f) * _want.Lean); _want.Stand(); for (int k = 0; k < 5; k++) { var o = Elderly.Out(Elderly.Way(k)); _want.Feet[k] = new(o * (.95f + .10f * MathF.Sin(time * (1.2f + hero.Speed) + k * 2.5f)) + new Vector3(0, 0, .40f), Vector3.UnitY, .05f * MathF.Max(0, MathF.Sin(time * (1.2f + hero.Speed) + k * 2.5f)) * Math.Min(1, hero.Speed)); }
        void Put(int arm, Vector3 at, Vector3 bow, float splay, float curl, float long_ = 1, float stir = 1) => _want.Arms[arm] = new(at, bow, splay, curl, long_, stir);
        float slow = time * .55f, n = role.Weak * .16f + .42f * (_sinks += (role.Sinks - _sinks) * .04f);
        Put(Right, View(.50f + .03f * MathF.Sin(slow), -.40f - n + .025f * MathF.Sin(slow * 1.3f), .62f), new(.16f, -.10f, 0), .30f + .06f * MathF.Sin(slow * .8f), .20f + .16f * MathF.Sin(slow * .9f)); Put(Left, View(-.52f + .03f * MathF.Sin(slow + 2), -.43f - n + .025f * MathF.Sin(slow * 1.1f + 1), .58f), new(-.16f, -.10f, 0), .34f + .06f * MathF.Sin(slow * .7f + 3), .24f + .16f * MathF.Sin(slow * .8f + 2));
        Put(Middle, View(.05f + .04f * MathF.Sin(slow * .7f + 4), -.66f - n, .60f), new(0, -.12f, -.05f), .26f, .35f + .1f * MathF.Sin(slow));
        bool armed = world.Arms.Now == Weapon.Disturber && role.Carries == null && role.Aloft < .5f, ready = armed && world.Arms.Rounds.In > 0; float aims = armed ? world.Arms.Aimed : 0, up = armed ? .55f + .45f * MathF.Max(aims, _fire) : 0;
        var heart = View(.0f, float.Lerp(-.40f, -.25f, MathF.Max(aims, _fire * .8f)), .86f - .14f * _fire); _star = hero.Eye + Vector3.Transform(heart - eye, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -_yaw)); _glow += ((ready ? .35f + .5f * aims + 1.2f * _fire : 0) - _glow) * .25f;
        if (armed)
        {
            // Three hands stand round one point, and what is between them does not want to be there.
            float ring = .235f + .10f * _fire - .03f * aims; void Ring(int arm, float x, float y, Vector3 bow) => _want.Arms[arm] = Limb.Lerp(_want.Arms[arm], new(heart + Vector3.Transform(new Vector3(x, y, .16f) * ring / .235f, look), bow, .30f + .5f * _fire, .62f - 1.0f * _fire, .82f, .35f + _fire), up);
            Ring(Right, .30f, -.05f, new(.18f, -.05f, 0)); Ring(Left, -.30f, -.05f, new(-.18f, -.05f, 0)); Ring(Middle, .0f, -.27f, new(0, -.10f, 0));
        }
        // What it uses it takes with the nearest hand, and a second one feels along it.
        bool works = role.Aimed != null && role.Share > 0; if (works || _touch > 0 || role.Aimed != null)
        {
            var at = role.Aimed?.At ?? _spot; var local = eye + Vector3.Transform(at - hero.Eye, Quaternion.CreateFromAxisAngle(Vector3.UnitY, _yaw)); var to = local - eye; float far = to.Length(), most = 1.35f; if (far > most) to *= most / far; float much = works ? MathF.Min(1, role.Share * 6) : role.Aimed != null ? .12f : _touch; var side = new Vector3(1, 0, 0); var into = Vector3.Normalize(to + new Vector3(0, 0, -1e-3f));
            void Hand(int arm, Vector3 off, float splay, float curl, float m) => _want.Arms[arm] = Limb.Lerp(_want.Arms[arm], new(eye + to - into * .26f + off, new(0, .10f, 0), splay, curl, .9f, .4f), m);
float share = role.Share; switch (works ? role.Aimed?.Grip : null)
            {
                case "wipe":
                    // Flat on the wall or the snow, one to each side, and to and fro.
                    float sweep = .16f * MathF.Sin(share * 14); Hand(Right, side * (.24f + sweep) + new Vector3(0, .06f, 0), .95f, .06f, much); Hand(Left, side * (-.24f + sweep) + new Vector3(0, .02f, 0), .95f, .06f, much); Hand(Middle, new(-sweep, -.20f, 0), .9f, .08f, much); break;
                case "pull":
                    // Into the same slit, and then apart.
                    float open = share * share * (3 - 2 * share); var back = into * -.22f * open; Hand(Right, side * (.05f + .44f * open) + back, .25f, .95f, much); Hand(Left, side * (-.05f - .44f * open) + back, .25f, .95f, much); Hand(Middle, new Vector3(0, -.10f - .16f * open, 0) + back, .3f, .9f, much * .8f); break;
                case "write":
                    // One draws the five lines, the others wait beside it.
                    float line = share * 5, part = line - MathF.Floor(line); static Vector3 Tip(int k) { float a = k * MathF.Tau * 2 / 5; return new(.21f * MathF.Sin(a), .21f * MathF.Cos(a), 0); } Hand(Right, Vector3.Lerp(Tip((int)line), Tip((int)line + 1), part) + into * .05f, .10f, .15f, much); Hand(Left, side * -.42f + new Vector3(0, -.10f, 0), .5f, .5f, much * .5f); break;
                case "take":
                    // Laid down with both, slowly, so that it does not blow away.
                    var low = new Vector3(0, .26f * (1 - share), 0); Hand(Right, side * .13f + low, .45f, .7f, much); Hand(Left, side * -.13f + low, .45f, .7f, much); break;
                default:
                    Hand(Right, side * .10f + new Vector3(0, .04f + .03f * MathF.Sin(time * 2.1f), 0), .62f, .42f + .12f * MathF.Sin(time * 2.6f), much); Hand(Left, side * -.14f + new Vector3(0, .05f * MathF.Sin(time * 1.7f), 0), .70f, .30f + .15f * MathF.Sin(time * 2.2f + 1), much * .92f); if (works) Hand(Middle, new(.02f, -.20f, 0), .75f, .20f, much * .8f); break;
            }
        }
        if (role.Carries is { } hold)
        {
            // The hand hangs from above over the ring, and only the body behind it breathes.
            var to = eye + Vector3.Transform(hold - hero.Eye, Quaternion.CreateFromAxisAngle(Vector3.UnitY, _yaw)); _want.Arms[Left] = new(to + new Vector3(-.03f, .17f, .05f), new(-.10f, .22f, 0), .10f, .95f, .85f, .06f);
        }
        if (role.Cradles)
        {
            // From both sides and from below, with the tips only.
            Vector3 At(float x, float y) => View(x, -.18f + y + .012f * MathF.Sin(slow * 1.7f), .90f); _want.Arms[Right] = new(At(.33f, -.03f), new(.16f, -.12f, 0), .34f, .70f, .92f, .3f); _want.Arms[Left] = new(At(-.33f, -.02f), new(-.16f, -.12f, 0), .34f, .70f, .92f, .3f); _want.Arms[Middle] = new(At(0, -.30f), new(0, -.14f, 0), .42f, .55f, .9f, .3f);
        }
        if (role.Aloft > .01f)
        {
            // Five sails. The two at its sides carry it, and one sees them bend at each stroke.
            float beat = MathF.Sin(role.Stroke * MathF.Tau); for (int k = 0; k < 5; k++) { _want.Wings[k] = new(role.Aloft, 0, .16f + .42f * beat, 1.25f - .22f * beat, -.16f * MathF.Cos(role.Stroke * MathF.Tau)); var o = Elderly.Out(Elderly.Way(k)); _want.Feet[k] = Fin.Lerp(_want.Feet[k], new(o * .35f + new Vector3(0, -.45f, 1.3f), Vector3.Normalize(o + new Vector3(0, .1f, 0)), 0), role.Aloft); }
            _want.Lean = Quaternion.Slerp(_want.Lean, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -1.0f), role.Aloft * .7f); _want.Shift += new Vector3(0, .30f, .35f) * role.Aloft; _want.Stand(); foreach (int k in (ReadOnlySpan<int>)[Right, Left]) { float m = k == Right ? 1 : -1; _want.Arms[k] = Limb.Lerp(_want.Arms[k], new(View(.46f * m, -.46f + .03f * beat, .50f), new(.1f * m, -.05f, 0), .12f, .1f, 1, .5f), role.Aloft); }
        }
        for (int k = 0; k < 5; k++) if (_wings > .01f && role.Aloft < .5f) { _want.Wings[k] = new(_wings, 0, .22f + .35f * MathF.Sin(role.Swoops * 5), 1.0f, .1f); if (k is Right or Left) { float m = k == Right ? 1 : -1; _want.Arms[k] = Limb.Lerp(_want.Arms[k], new(View(.74f * m, -.36f, .40f), new(.1f * m, 0, 0), .15f, -.2f, 1.1f, .5f), _wings * (armed ? .4f : .8f)); } }
        if (_hurt > .02f) for (int k = 0; k < 5; k++) _want.Arms[k] = _want.Arms[k] with { Curl = _want.Arms[k].Curl + .9f * _hurt, Splay = _want.Arms[k].Splay + .3f * _hurt };
        if (!_started) { ElderSkin.Rest.CopyTo(_bones, 0); _now.Copy(_want); } else _now.Mix(_now, _want, .24f); _now.Ground = 0; _now.Solve(_bones); if (!_started || world.Cut) { _bones.CopyTo(_before, 0); _highed = _high; _starred = _star; _glowed = _glow; } _started = true;
    }

    private static readonly Mesh Plate = new([new(new(-1, -1, 0), Vector3.UnitZ, Vector4.One, new(-1, -1)), new(new(1, -1, 0), Vector3.UnitZ, Vector4.One, new(1, -1)), new(new(1, 1, 0), Vector3.UnitZ, Vector4.One, new(1, 1)), new(new(-1, 1, 0), Vector3.UnitZ, Vector4.One, new(-1, 1))], [0, 1, 2, 0, 2, 3]);
    private static ShaderMaterial Star => field ??= Stock.Core.Surface("creatures_disturb").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, Cull = MaterialCull.None, DepthWrite = false, Order = 5 });

    private static Matrix4x4 At(Vector3 at, Vector3 x, Vector3 y, Vector3 z, float size, float roll) { var (s, c) = MathF.SinCos(roll); var u = (x * c + y * s) * size; var v = (y * c - x * s) * size; return new(u.X, u.Y, u.Z, 0, v.X, v.Y, v.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1); }
    private static Instance[] Three(Vector3 heart, in Sight sight, float glow, float seconds, float size)
    {
        var ahead = sight.Forward; var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)); var top = Vector3.Cross(right, ahead); var stars = new Instance[3];
        for (int i = 0; i < 3; i++) stars[i] = new(At(heart - ahead * (.18f * size * (i - 1)), right, top, -ahead, size * (1 + .15f * i + .12f * MathF.Sin(seconds * 3 + i)), seconds * (.5f + .3f * i) * (i % 2 * 2 - 1)), new(.12f * i, glow * (.75f - .2f * i), seconds * .3f + i, i == 0 ? 1 : 0)); return stars;
    }
    /// <summary>The light that they make out of air: three stars that turn against each other.</summary>
    public static void Stars(Scene scene, Vector3 at, in Sight sight, float glow, float seconds, float size) => scene.Batches.Add(new(new Mesh(Plate.Vertices, Plate.Indices) { Shading = Star }, Three(at, sight, glow, seconds, size)) { Id = "old-light", Passes = RenderPass.Transparent });

    public void Draw(Scene scene, World world, in Sight sight)
    {
        if (!_started) return; float high = float.Lerp(_highed, _high, sight.Blend); var ahead = sight.Forward; float yaw = MathF.Atan2(ahead.X, -ahead.Z); _pose ??= ElderLook.Near.CreatePose(SkinningMode.Gpu); _pose.Blend(_before, _bones, sight.Blend); int first = scene.Batches.Count;
        _pose.AddTo(scene, Matrix4x4.CreateRotationY(-yaw) * Matrix4x4.CreateTranslation(sight.Eye - new Vector3(0, high, 0)), new(0, .65f, 0, 1.12f)); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = "own-body" };
        var stars = new List<Instance>(); float now = world.Tick - 1 + sight.Blend, seconds = now / 60;
        float glow = float.Lerp(_glowed, _glow, sight.Blend); if (glow > .02f)
        {
            var heart = Vector3.Lerp(_starred, _star, sight.Blend); stars.AddRange(Three(heart, sight, glow, seconds, .17f));
            sight.Lights.Add(LocalLight.Point(heart, new Vector3(.75f, 1, .85f) * (1.1f * glow), 7));
        }
        foreach (var (from, to, born) in _rays)
        {
            // It is no beam. Stars leave the hands one after another and grow until something stops them.
            float age = (now - born) / 60, far = Vector3.Distance(from, to); if (far < .3f || age < 0) continue; var way = (to - from) / far; var x = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) > .95f ? Vector3.UnitX : Vector3.UnitY)); var y = Vector3.Cross(x, way); int count = (int)Math.Clamp(far / .9f, 3, 26);
            for (int i = 0; i < count; i++) { float along = far * (i + .5f) / count, own = (age - along / 170) / .34f; if (own is < 0 or > 1) continue; stars.Add(new(At(from + way * (along + own * .5f), x, y, -way, .16f + .05f * MathF.Sqrt(along) + own * (.35f + .03f * along), i * .31f + own), new(own, .85f, born * .13f + i, 0))); }
            float hit = (age - far / 170) / .5f; if (hit is >= 0 and <= 1) { for (int i = 0; i < 4; i++) stars.Add(new(At(to - way * (.15f + .1f * i), x, y, -way, .3f + (1.1f + .5f * i) * MathF.Sqrt(hit), i + hit * 2), new(hit, 1.3f - .2f * i, born + i, i == 0 ? 1 - hit : 0))); }
            float front = Math.Clamp(age * 170, 0, far), left = Math.Clamp(1 - age / .5f, 0, 1); sight.Lights.Add(LocalLight.Point(from + way * Math.Max(0, front - .4f), new Vector3(.95f, 1, 1.15f) * (46 * left * left), 13));
        }
        if (stars.Count > 0) scene.Batches.Add(new(new Mesh(Plate.Vertices, Plate.Indices) { Shading = Star }, [.. stars]) { Id = "disturbance", Passes = RenderPass.Transparent });
    }
}

/// <summary>The picture as five eyes make it, see Art/creatures/five.glsl.</summary>
internal static class FiveEyes
{
    private static ScreenEffect Effect => field ??= Stock.Core.Screen("creatures_five").CreateEffect();
    /// <param name="lids">How far each eye is open.</param>
    /// <param name="dark">How far the last eye is closed.</param>
    /// <param name="strange">How much of the colours is not for men, from 0 to 1.</param>
    public static void See(Scene scene, World world, in Sight sight, float[] lids, float strange, float dark = 0)
    {
        var eye = sight.Eye; var ahead = sight.Forward; Span<Vector4> warm = stackalloc Vector4[5]; warm.Clear(); int count = 0; float hurt = 1 - world.Needs.Life;
        foreach (var being in world.Beings.Where(b => b is Person or Dog or Penguin or Seal && Vector3.DistanceSquared(b.Feet, eye) < 70 * 70 && Vector3.Dot(b.Feet - eye, ahead) > .5f).OrderBy(b => Vector3.DistanceSquared(b.Feet, eye)).Take(5))
        {
            var at = being.Feet + new Vector3(0, being.Tall * .52f, 0); var p = Vector4.Transform(new Vector4(at, 1), scene.ViewProjection); if (p.W < .3f) continue; var q = Vector4.Transform(new Vector4(at + new Vector3(0, being.Tall * .5f, 0), 1), scene.ViewProjection); float x = p.X / p.W, y = -p.Y / p.W, high = MathF.Abs(q.Y / q.W + y) * .5f, wide = scene.ViewProjection is var m ? new Vector3(m.M12, m.M22, m.M32).Length() / new Vector3(m.M11, m.M21, m.M31).Length() : 1.78f;
            // The dead cool in half an hour. A wall takes most of it, cloth and snow almost nothing.
            float far = Vector3.Distance(at, eye), much = (being.Dead ? .45f : 1) * Math.Clamp((70 - far) / 45, 0, 1); warm[count++] = new(x * .5f * wide, y * .5f, Math.Clamp(high * .75f, .010f, .34f), much * (far < 3 ? .5f + far / 6 : 1));
        }
        scene.Lens = new Lens { Time = sight.Seconds, Screen = Effect.With("look", new Vector4(.018f, .42f, dark, 0)).With("lids", new Vector4(lids[0], lids[1], lids[2], lids[3])).With("mind", new Vector4(lids[4], Math.Clamp(hurt * 1.1f, 0, 1), strange, 0)).With("warmth0", warm[0]).With("warmth1", warm[1]).With("warmth2", warm[2]).With("warmth3", warm[3]).With("warmth4", warm[4]) };
    }
}
