using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The men as one sees them. It watches what the rules do with each of them and turns that into steps, gestures and falls,
/// one pose a tick. Nothing in here flows back into the game.
/// </summary>
internal sealed class Cast
{
    public readonly RigidWorld World = new() { AngularDamping = 1.2f, SleepVelocity = .06f };
    public readonly Actor[] Actors;
    private int _tick = -1;

    public Cast(ProjectGame game)
    {
        ProjectGame.Ground(World);
        Actors = [.. game.Men.Select(m => new Actor(m.Who, m.Number, World))];
        foreach (var a in Actors) a.Tick(game, game.Men[a.Number]);
    }

    public void Tick(ProjectGame game)
    {
        if (_tick == game.Tick) return;
        // Whoever looks in later finds the dead where they fell, and not on their way down.
        for (int left = _tick < 0 && Actors.Any(a => a.Falls) ? 150 : 1; left > 0; left--)
        {
            foreach (var a in Actors) a.Tick(game, game.Men[a.Number]);
            if (Actors.Any(a => a.Falls)) World.Step();
            foreach (var a in Actors) a.Settle();
        }
        _tick = game.Tick;
    }
}

internal sealed class Actor
{
    public readonly Person Who;
    public readonly int Number;
    private readonly RigidWorld _world;
    private readonly Ragdoll _doll;
    private readonly int _lantern;
    private readonly Bone[] _now = [.. Figure.Bind], _before = [.. Figure.Bind], _from = [.. Figure.Bind], _a = [.. Figure.Bind], _b = [.. Figure.Bind], _c = [.. Figure.Bind];
    private readonly Matrix4x4[] _space = new Matrix4x4[Figure.Bind.Length];
    private Matrix4x4 _place = Matrix4x4.Identity, _placeBefore = Matrix4x4.Identity;
    private JointPose _lamp, _lampBefore;
    private float _phase, _speed, _fade = 1, _fadeFor = 10, _tall, _yaw, _pitch, _aim, _talk, _shake, _seconds, _lift;
    private string _source = "";
    private int _since;
    private bool _dropped, _fresh = true;
    private Person? _dressed;
    private SkinPose? _near, _far, _shade;
    private Mesh? _hat, _weapon;
    private readonly DynamicInstances[] _rigid = [new(1), new(1), new(1)];

    public Actor(Person who, int number, RigidWorld world)
    {
        (Who, Number, _world, _tall) = (who, number, world, who.Tall);
        _doll = new(world, Figure.Model, Figure.Limbs(), new() { BraceTime = .35f, Brace = 1.2f, Limp = .3f, StillSpeed = .1f }, .8f);
        _lantern = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.055f, .1f, .055f), density: 2)], default, friction: .5f);
        world.SetEnabled(_lantern, false);
    }

    public bool Falls => _doll.Mode == RagdollMode.Limp || _dropped;
    public bool Shown { get; private set; }
    /// <summary>The middle of the lantern as it is drawn.</summary>
    public Vector3 Light(float blend) => Vector3.Lerp(_lampBefore.Position, _lamp.Position, blend);
    public Vector3 Middle => _place.Translation + new Vector3(0, 1, 0);

    private static readonly Dictionary<string, MotionClip> Clips = Figure.Clips;

    // ---- One tick

    public void Tick(ProjectGame game, Man man)
    {
        _now.CopyTo(_before, 0);
        (_placeBefore, _lampBefore) = (_place, _lamp);
        _seconds += 1 / 60f;
        bool shown = man.Mode is not (Mode.Away or Mode.Gone) && man.Feet != default;
        if (!shown) { if (Shown || _doll.Mode != RagdollMode.Animated) Clear(); Shown = false; return; }
        if (!Shown) { Clear(); _fresh = true; }
        Shown = true;
        bool taken = man.Mode is Mode.Taken or Mode.Dead;
        if (taken && _doll.Mode == RagdollMode.Animated)
        {
            if (_fresh) { Stand(game, man); _doll.Track(_now, Rigid()); }
            Drop();
            _doll.Fall();
            _since = game.Tick;
        }
        if (_doll.Mode == RagdollMode.Limp) { if (!taken) { Clear(); Stand(game, man); } else Hold(game, man); }
        else Stand(game, man);
    }

    private void Clear()
    {
        _doll.Reset();
        _world.SetEnabled(_lantern, false);
        (_dropped, _tall, _source) = (false, Who.Tall, "");
    }

    /// <summary>What the bodies did in this step becomes the pose.</summary>
    public void Settle()
    {
        if (!Shown) return;
        if (_doll.Mode == RagdollMode.Limp) _doll.Apply(_now, _place);
        _doll.Track(_now, Rigid());
        if (_dropped) { var b = _world[_lantern]; _lamp = new(b.Position, b.Orientation); }
        if (!_fresh) return;
        _fresh = false;
        _now.CopyTo(_before, 0);
        (_placeBefore, _lampBefore) = (_place, _lamp);
    }

    // A body in the world of rigid things has the size of the figure.
    private Matrix4x4 Rigid() => _tall == 1 || _doll.Mode == RagdollMode.Limp ? _place : Matrix4x4.CreateScale(1 / _tall) * _place;

    private void Drop()
    {
        _place = Rigid();
        _tall = 1;
        if (_dropped) return;
        _dropped = true;
        _world.SetPose(_lantern, _lamp.Position, _lamp.Rotation);
        _world.SetVelocity(_lantern, new(0, .5f, 0), new(3, 1, 2));
        _world.SetEnabled(_lantern, true);
    }

    private void Pull(string bone, Vector3 to, float quick = 14, float most = 9)
    {
        int id = _doll.Body(bone);
        var body = _world[id];
        var way = (to - body.CenterOfMass) * quick;
        if (way.Length() > most) way *= most / way.Length();
        _world.SetVelocity(id, way, body.AngularVelocity * .9f);
    }

    /// <summary>What claws do with a body.</summary>
    private void Hold(ProjectGame game, Man man)
    {
        int t = game.Tick - _since;
        var you = game.You;
        if (man.Mode == Mode.Taken)
        {
            if (game.Deed == Deed.Haul) Pull("spine_03", you.At - new Vector3(0, .62f, 0), 24, 16);
            else Pull("spine_03", you.At - new Vector3(0, .42f, 0) + you.Ahead * .12f, 18, 9);
            // He fights for every breath.
            if (t % 6 == 0)
            {
                string limb = ((string[])["calf_l", "lowerarm_r", "calf_r", "lowerarm_l"])[t / 6 % 4];
                var body = _world[_doll.Body(limb)];
                float a = t * 2.4f + Number;
                _world.SetVelocity(_doll.Body(limb), body.Velocity + new Vector3(Sin(a) * 3, 1.4f + Sin(a * 1.7f) * 2, Cos(a) * 3), body.AngularVelocity);
            }
        }
        else if (man == game.Victim) Pull("spine_03", you.At - new Vector3(0, game.Deed == Deed.Haul ? .6f : .42f, 0) + (game.Deed == Deed.Haul ? default : you.Ahead * .12f), 14, 7);
        else if (man == game.Carried) Pull("spine_03", game.Creature.Mouth - new Vector3(0, .12f, 0), 22, 14);
        else if (man.Hung is { } hook) Pull("spine_03", hook - new Vector3(0, .30f, 0), 12, 5);
        else if (man.Fling != default) Pull("spine_01", man.Feet, 30, 18);
    }

    // ---- On his feet

    private void Show(string source, float fade)
    {
        if (_source == source) return;
        _now.CopyTo(_from, 0);
        (_fade, _fadeFor, _source) = (_fresh ? 1 : 0, fade, source);
        _since = 0;
    }

    private static void Sample(string clip, Bone[] into, float seconds, bool loop = true)
    {
        Figure.Bind.CopyTo(into, 0);
        var c = Clips[clip];
        c.Sample(into, loop ? seconds : Math.Clamp(seconds, 0, c.Duration * .999f), loop);
    }

    private static void Mix(Bone[] into, Bone[] other, float share, bool[]? mask = null)
    {
        if (share <= 0) return;
        for (int i = 0; i < into.Length; i++) if (mask == null || mask[i]) into[i] = Bone.Lerp(into[i], other[i], share);
    }

    /// <summary>Turn a bone and all below it, in the axes of the figure.</summary>
    private void Bend(Bone[] pose, int bone, Quaternion by)
    {
        var above = Quaternion.Identity;
        for (int b = pose[bone].Parent; b >= 0; b = pose[b].Parent) above = pose[b].Rotation * above;
        pose[bone] = pose[bone] with { Rotation = Quaternion.Normalize(Quaternion.Conjugate(above) * by * above * pose[bone].Rotation) };
    }

    /// <summary>Bring a hand to a place, elbow down and out. The hand keeps the turn it had.</summary>
    private void Arm(Bone[] pose, bool left, Vector3 to, float share)
    {
        if (share <= .01f) return;
        int upper = left ? Figure.ArmL : Figure.ArmR, lower = left ? Figure.ForeL : Figure.ForeR, hand = left ? Figure.HandL : Figure.HandR;
        Figure.World(pose, _space);
        Vector3 a = _space[upper].Translation, b = _space[lower].Translation, c = _space[hand].Translation;
        to = Vector3.Lerp(c, to, share);
        float l1 = (b - a).Length(), l2 = (c - b).Length(), d = Math.Clamp((to - a).Length(), .1f, (l1 + l2) * .985f);
        var way = Vector3.Normalize(to - a);
        var pole = Vector3.Lerp(b - a, new Vector3(left ? .5f : -.5f, -1, -.2f), .5f);
        pole = Vector3.Normalize(pole - way * Vector3.Dot(pole, way));
        float along = (l1 * l1 - l2 * l2 + d * d) / (2 * d), out1 = Sqrt(Max(0, l1 * l1 - along * along));
        var elbow = a + way * along + pole * out1;
        Bend(pose, upper, Turn.Arc(Vector3.Normalize(b - a), Vector3.Normalize(elbow - a)));
        Figure.World(pose, _space);
        b = _space[lower].Translation;
        c = _space[hand].Translation;
        Bend(pose, lower, Turn.Arc(Vector3.Normalize(c - b), Vector3.Normalize(a + way * d - b)));
    }

    private void Stand(ProjectGame game, Man man)
    {
        var ahead = man.Ahead;
        var turn = Turn.Yaw(Atan2(ahead.X, ahead.Z));
        _place = Matrix4x4.CreateScale(_tall) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(man.Feet);
        var moved = (man.Feet - man.Before) * 60;
        float speed = moved.Length() > 8 ? 0 : new Vector2(moved.X, moved.Z).Length(), along = moved.X * ahead.X + moved.Z * ahead.Z;
        if (along < -.2f) speed = -speed;
        _speed = Turn.Damp(_speed, speed, .05f, 1 / 60f);
        float v = Abs(_speed) / _tall;

        // The gait: standing, walking, jogging and running with feet that keep to the floor.
        float walk = Figure.Pace["walk"], jog = Figure.Pace["jog"], run = Figure.Pace["run"];
        string low = v < walk ? "idle" : v < jog ? "walk" : "jog", high = v < walk ? "walk" : v < jog ? "jog" : "run";
        float share = v < walk ? v / walk : v < jog ? (v - walk) / (jog - walk) : Min(1, (v - jog) / (run - jog));
        float stride = v < walk ? Clips["walk"].Duration * walk * (.45f + .55f * share) : float.Lerp(Clips[low].Duration * (low == "walk" ? walk : jog), Clips[high].Duration * (high == "jog" ? jog : run), share);
        _phase = (_phase + (_speed < 0 ? -1 : 1) * v / stride / 60 + 1) % 1;
        Sample(low, _a, low == "idle" ? _seconds + Number * .7f : _phase * Clips[low].Duration);
        Sample(high, _b, _phase * Clips[high].Duration);
        Mix(_a, _b, low == "idle" ? Turn.Smooth(share * 1.6f) : share);

        // What he does on the spot takes over from the gait.
        _since++;
        bool still = v < .35f, upright = true;
        float look = 1;
        switch (man.Mode)
        {
            case Mode.Stagger:
                Show("knock", 4);
                Sample(_since < 48 ? "knock" : "hit", _a, _since < 48 ? _since / 60f : ((_since - 48) % 40) / 60f, false);
                look = .3f;
                break;
            case Mode.Cower: Show("cower", 14); Sample("crouch", _a, _seconds); upright = false; look = .4f; break;
            case Mode.Work when man.Busy && still: Show("busy", 14); Sample(man.Feet.Y < 9 && Number % 2 == 0 ? "kneel" : "reach", _a, _seconds); look = .3f; break;
            case Mode.Flee when man.Busy: Show("push", 8); Sample("push", _a, _seconds * 1.6f); look = 0; break;
            default: Show("gait", 12); break;
        }
        if (upright && man.Mode is not Mode.Stagger)
        {
            int swung = game.Tick - man.Swung;
            if (swung is >= 0 and < 60) { Sample("swing", _b, .28f + swung / 60f * 1.15f, false); Mix(_a, _b, Turn.Smooth(Min(swung / 6f, (60 - swung) / 14f)), Figure.Top); }
            _talk = Turn.Damp(_talk, game.Tick < man.Talks && still ? .75f : 0, .1f, 1 / 60f);
            if (_talk > .02f) { Sample("talk", _b, _seconds); Mix(_a, _b, _talk, Figure.Right); }
        }
        if (_source == "push") { Finish(man, turn, 0, look); return; }

        // The arm with the lantern stays in front of him.
        Sample("lantern", _b, _seconds);
        Mix(_a, _b, .85f, Figure.Left);
        // Fear makes him small.
        float fear = Math.Clamp((man.Fear - .35f) / .6f, 0, 1);
        if (upright && fear > 0) { Sample("creep", _b, still ? _seconds * .2f : _phase * Clips["creep"].Duration); Mix(_a, _b, .38f * fear); }
        bool aims = Who.Arm == MantisProject.Arm.Pistol && man.Mode == Mode.Hunt;
        _aim = Turn.Damp(_aim, aims ? man.Aiming > 0 ? 1 : .55f : 0, .07f, 1 / 60f);
        if (_aim > .02f) { Sample(game.Tick - man.Shot < 36 ? "shoot" : "aim", _b, game.Tick - man.Shot < 36 ? (game.Tick - man.Shot) / 60f : 0, false); Mix(_a, _b, _aim, Figure.Right); }
        Finish(man, turn, 1, look);
        if (fear > .1f || man.Mode is Mode.Hunt or Mode.Cower) _shake = Turn.Damp(_shake, .3f + fear, .3f, 1 / 60f); else _shake = Turn.Damp(_shake, 0, .3f, 1 / 60f);
    }

    /// <summary>Eyes, chest and lantern go where he looks.</summary>
    private void Finish(Man man, Quaternion turn, float arm, float look)
    {
        var back = Quaternion.Conjugate(turn);
        var way = Vector3.Transform(man.Look, back);
        float yaw = Math.Clamp(Atan2(way.X, Max(.02f, way.Z)), -1.3f, 1.3f) * look, pitch = Asin(Math.Clamp(way.Y, -1, 1)) * look;
        (_yaw, _pitch) = (Turn.Damp(_yaw, yaw, .05f, 1 / 60f), Turn.Damp(_pitch, pitch, .05f, 1 / 60f));
        float quiver = _shake * .022f;
        for (int i = 0; i < Figure.Back.Length; i++)
        {
            float share = i < 3 ? .14f : i == 3 ? .22f : .36f;
            Bend(_a, Figure.Back[i], Quaternion.CreateFromAxisAngle(Vector3.UnitY, _yaw * share + quiver * Sin(_seconds * 43 + i)) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -_pitch * (i < 3 ? .10f : share)));
        }
        if (arm > 0)
        {
            // The rules know where the light is. The hand is above it.
            var lamp = Vector3.Transform(man.Lamp - man.Feet, back) / _tall;
            _lift = Turn.Damp(_lift, Max(0, _pitch) * .34f, .06f, 1 / 60f);
            Arm(_a, true, lamp + new Vector3(quiver * Sin(_seconds * 51), .17f + _lift + quiver * Sin(_seconds * 37), 0), arm);
            if (_aim > .3f)
            {
                var to = Vector3.Normalize(Vector3.Transform(man.Barrel - man.Feet - new Vector3(0, 1.4f, 0), back));
                if (man.Aiming <= 0) to = Vector3.Normalize(new(-.15f, -.75f, 1));
                Bend(_a, Figure.ClavR, Quaternion.Slerp(Quaternion.Identity, Turn.Arc(Vector3.UnitZ, Vector3.Normalize(to with { Z = Max(.2f, to.Z) })), .9f * _aim));
            }
        }
        _fade = Min(1, _fade + 1 / _fadeFor);
        if (_fade < 1) { _from.CopyTo(_c, 0); Mix(_c, _a, Turn.Smooth(_fade)); _c.CopyTo(_now, 0); }
        else _a.CopyTo(_now, 0);
        // The lantern hangs from the fist and swings a little.
        Figure.World(_now, _space);
        var hand = Vector3.Transform(Grip(true), _space[Figure.HandL] * _place);
        var swing = Quaternion.CreateFromAxisAngle(Vector3.UnitX, .10f * Sin(_phase * Tau * 2) * Min(1, Abs(_speed)) + quiver * 3 * Sin(_seconds * 29)) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .06f * Sin(_seconds * 2.1f + Number));
        var facing = Turn.Yaw(Atan2(man.Look.X, man.Look.Z)) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.6f * Max(0, _pitch)) * swing;
        // Pivot at the top of the wire loop, in the same frame as the model.
        _lamp = new(hand - Vector3.Transform(Handle, facing), facing);
    }

    /// <summary>The middle of a closed fist, in the frame of the hand.</summary>
    private static Vector3 Grip(bool left) => new(left ? .025f : -.025f, .085f, 0);
    private static readonly Matrix4x4 Lantern = Matrix4x4.CreateTranslation(0, -.20f, 0) * Matrix4x4.CreateScale(.62f);
    private static readonly Vector3 Handle = Vector3.Transform(new Vector3(0, .516f, -.007f), Lantern);

    // ---- The picture

    public void Draw(Scene scene, float blend, Vector3 eye, Mesh[] lantern, bool lit)
    {
        if (!Shown) return;
        if (_dressed == null)
        {
            _dressed = Who;
            var body = Figure.Dress(Who);
            (_near, _far, _shade) = (body.Near.CreatePose(SkinningMode.Gpu), body.Far.CreatePose(SkinningMode.Gpu), body.Shade.CreatePose(SkinningMode.Gpu));
            (_hat, _weapon) = (Figure.Cover(Who), Figure.Weapon(Who.Arm));
        }
        int layer = 1 << (Number + 1);
        // Two placements that differ in nothing but the place blend as matrices.
        var place = Blend(_placeBefore, _place, blend);
        bool near = Vector3.Distance(eye, place.Translation) < 4.5f;
        var pose = near ? _near! : _far!;
        pose.Blend(_before, _now, blend);
        int from = scene.Batches.Count;
        pose.AddTo(scene, place, Vector4.One, RenderPass.Color, layer);
        _shade!.Blend(_before, _now, blend);
        _shade.AddTo(scene, place, Vector4.One, RenderPass.Shadow, layer);
        for (int i = from; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = Who.Name };
        void Put(int k, Mesh mesh, Matrix4x4 at, RenderPass passes = RenderPass.Both)
        {
            _rigid[k][0] = new(at, Vector4.One);
            scene.Batches.Add(_rigid[k].Bind(mesh, passes) with { Layers = layer, Id = Who.Name });
        }
        if (_hat != null) Put(0, _hat, pose.BoneWorld(Figure.Head) * place);
        if (_weapon != null)
        {
            // Along the fist: the fingers point along Y and the thumb side is where the business end is.
            var fist = Matrix4x4.CreateFromQuaternion(Who.Arm == MantisProject.Arm.Pistol ? Barrel : Club) * Matrix4x4.CreateTranslation(Grip(false)) * pose.BoneWorld(Figure.HandR) * place;
            Put(1, _weapon, fist);
        }
        var lamp = new JointPose(Vector3.Lerp(_lampBefore.Position, _lamp.Position, blend), Quaternion.Slerp(_lampBefore.Rotation, _lamp.Rotation, blend));
        if (!_dropped)
        {
            var hand = Vector3.Transform(Grip(true), pose.BoneWorld(Figure.HandL) * place);
            lamp = new(hand - Vector3.Transform(Handle, lamp.Rotation), lamp.Rotation);
        }
        _rigid[2][0] = new(Lantern * lamp.Matrix, lit ? Vector4.One : new(.5f, .5f, .5f, 1));
        foreach (var mesh in lantern) scene.Batches.Add(_rigid[2].Bind(mesh, RenderPass.Color) with { Layers = layer, Id = "lantern" });
    }

    // In the hand of the figure +Y runs to the fingers, X across the knuckles and Z through the palm.
    internal static Quaternion Barrel = Turn.FrameZY(Vector3.UnitY, -Vector3.UnitX), Club = Turn.FrameZY(-Vector3.UnitX, Vector3.UnitY);

    private static Matrix4x4 Blend(Matrix4x4 a, Matrix4x4 b, float t)
    {
        if (t >= 1 || a == b) return b;
        float s = new Vector3(b.M11, b.M12, b.M13).Length(), r = new Vector3(a.M11, a.M12, a.M13).Length();
        var q = Quaternion.Slerp(Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateScale(1 / r) * a), Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateScale(1 / s) * b), t);
        return Matrix4x4.CreateScale(float.Lerp(r, s, t)) * Matrix4x4.CreateFromQuaternion(q) * Matrix4x4.CreateTranslation(Vector3.Lerp(a.Translation, b.Translation, t));
    }
}
