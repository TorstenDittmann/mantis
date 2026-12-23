using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Rendering;
using static MantisProject.Mannequin;

namespace MantisProject;

/// <summary>
/// Three mannequins follow the same orders to stop, turn back and change direction. The first blends its walk and run
/// clips, the second fades between trimmed starts, stops and turns, and the third uses motion matching.
/// </summary>
internal sealed class Trial
{
    public const int Length = 1500;
    private const float Dt = 1 / 60f;
    /// <summary>A foot this close to the ground should stand still. All three are measured alike.</summary>
    public const float Contact = Ankle + .015f;

    // Seconds, speed and heading in degrees. No angle and no moment of these is in the takes on purpose.
    public static readonly (float At, string Name, float Speed, float Heading)[] Orders =
    [
        (0, "stand", 0, 0),
        (.7f, "walk", WalkSpeed, 0),
        (2.55f, "stop", 0, 0),
        (3.9f, "walk left", WalkSpeed, 70),
        (5.63f, "turn back", WalkSpeed, -105),
        (7.4f, "stop", 0, -105),
        (8.65f, "run", RunSpeed, 10),
        (10.27f, "cut right", RunSpeed, -65),
        (11.7f, "turn back", RunSpeed, 112),
        (13.35f, "cut left", RunSpeed, 178),
        (14.72f, "stop", 0, 178),
        (16.4f, "run", RunSpeed, 60),
        (17.62f, "turn back", RunSpeed, -122),
        (19.1f, "walk", WalkSpeed, -122),
        (20.5f, "turn back", WalkSpeed, 45),
        (22.07f, "cut left", WalkSpeed, 95),
        (23.3f, "stop", 0, 95),
    ];

    /// <summary>All three walk the same path, so their lanes only have to be a few steps apart.</summary>
    public static Vector3 Lane(int runner) => new((runner - 1) * 2.1f, 0, 0);

    public static readonly string[] Names = ["blended", "authored", "matched"];

    private static readonly Lazy<(Moves Moves, AnimatorGraph Blend, AnimatorGraph Authored, MotionDatabase Database)> Shared = new(() =>
    {
        var moves = new Moves(Mannequin.Build());
        return (moves, ProjectGame.Drillbook(moves.Rig), moves.Graph(), new(moves.Rig, Moves.Features, moves.Takes));
    });

    public static SkinnedModel Rig => Shared.Value.Moves.Rig;
    public static MotionDatabase Database => Shared.Value.Database;
    public static Moves Clips => Shared.Value.Moves;

    /// <summary>One of the three characters with what is measured on it.</summary>
    public sealed class Runner
    {
        public readonly FootSlide Left = new(Contact), Right = new(Contact);
        public Bone[] Before = new Bone[Rig.Bones.Count], Bones = new Bone[Rig.Bones.Count];
        public Vector2 LastPosition, Position;
        public float LastYaw, Yaw;
        public Vector3 LeftFoot, RightFoot;
        /// <summary>Largest turn of a joint in the last tick, and the largest change of that speed, in degrees.</summary>
        public float Turn, Jolt;
        public readonly Quaternion[] Joints = new Quaternion[Rig.Bones.Count];
        public readonly Vector3[] Rates = new Vector3[Rig.Bones.Count];
    }

    public readonly Runner[] Runners = [new(), new(), new()];
    private readonly Animator _blend = Shared.Value.Blend.CreateAnimator(), _authored = Shared.Value.Authored.CreateAnimator();
    private readonly MotionMatcher _matcher = new(Database, "stand");
    private readonly MotionTarget[] _path = new MotionTarget[Moves.Features.Horizons.Length];
    private readonly SkinPose _probe = Rig.CreatePose(SkinningMode.Gpu);
    private MotionSteering _body = new();
    private int _order;
    // The rest of a turn that the authored clip does not cover, spread over its length.
    private float _warp;
    private float _speed;
    private readonly bool[] _planted = new bool[2];
    // The gait before an order that waits for a foot to lift, or a negative number.
    private float _waiting = -1;

    public MotionMatcher Matcher => _matcher;
    public MotionSteering Body => _body;
    public string Order => Orders[_order].Name;
    public int OrderIndex => _order;

    public Trial() => Reset();

    public void Reset()
    {
        _blend.Reset();
        _authored.Reset();
        _matcher.Reset();
        _body = new();
        _order = 0;
        (_warp, _speed, _waiting) = (0, 0, -1);
        for (int i = 0; i < 3; i++)
        {
            var r = Runners[i];
            r.Left.Clear();
            r.Right.Clear();
            (r.Position, r.Yaw) = (default, 0);
            Pose(i, first: true);
        }
        Hold();
    }

    // After a reset or a restore there is no previous tick to blend from.
    private void Hold()
    {
        foreach (var r in Runners)
        {
            r.Bones.CopyTo(r.Before, 0);
            (r.LastPosition, r.LastYaw) = (r.Position, r.Yaw);
        }
    }

    /// <summary>Advance to a tick of the trial. Returns the order when it is a new one.</summary>
    public string? Update(int tick)
    {
        string? started = null;
        foreach (var r in Runners)
        {
            (r.Before, r.Bones) = (r.Bones, r.Before);
            (r.LastPosition, r.LastYaw) = (r.Position, r.Yaw);
        }
        if (_order + 1 < Orders.Length && tick >= Orders[_order + 1].At * 60 - .5f)
        {
            var from = Orders[_order++];
            var (_, name, speed, degrees) = Orders[_order];
            float heading = degrees * MathF.PI / 180;
            _body.Wish(new Vector2(MathF.Sin(heading), MathF.Cos(heading)) * speed, heading);
            // The clips start as a foot lifts, so a moving character waits for that.
            _waiting = from.Speed;
            started = name;
        }
        _body.Update(Dt);
        if (_waiting >= 0 && (_waiting == 0 || Lifting() >= 0))
        {
            Choose(_waiting, Orders[_order].Speed, Lifting());
            _waiting = -1;
        }

        // The first runner is where the steering is, and its clips follow.
        var local = _body.Velocity.Length() < .01f ? default : Turned(_body.Velocity, -_body.Yaw);
        _blend.SetFloat("vx", local.X);
        _blend.SetFloat("vz", local.Y);
        _blend.SetFloat("speed", local.Length());
        _blend.Update(Dt);
        (Runners[0].Position, Runners[0].Yaw) = (_body.Position, _body.Yaw);

        // The other two go where their clips carry them, with a small correction toward the steering.
        // Keep the stride while an order waits, then catch up without a jump.
        if (_waiting < 0) _speed += Math.Clamp(_body.Velocity.Length() - _speed, -8 * Dt, 8 * Dt);
        _authored.SetFloat("speed", _speed);
        bool turning = _authored.State() != "move";
        _authored.Update(Dt);
        var step = _authored.RootDelta;
        // Its walk and run turn with the steering. A trimmed turn makes up for the angle it was not made for.
        Follow(Runners[1], step, turning ? _warp * Dt : (_body.Yaw - Runners[1].Yaw) * .15f);

        _body.Predict(Moves.Features.Horizons, Runners[2].Position, Runners[2].Yaw, _path);
        _matcher.Update(Dt, _path);
        Follow(Runners[2], _matcher.RootDelta);

        for (int i = 0; i < 3; i++) Pose(i, first: false);
        return started;
    }

    private static Vector2 Turned(Vector2 v, float yaw) => new RootStep(v, 0).Velocity(yaw, 1);

    private void Follow(Runner runner, RootStep step, float? turn = null)
    {
        var (move, correction) = _body.Correct(runner.Position, runner.Yaw, step, Dt);
        runner.Position += step.Velocity(runner.Yaw, 1) + move;
        runner.Yaw += step.Turn + (turn ?? correction);
    }

    // The authored runner's foot that left the ground in the last tick, or -1.
    private int Lifting()
    {
        var r = Runners[1];
        bool Lifts(FootSlide meter, Vector3 foot) => _planted[meter == r.Left ? 0 : 1] && foot.Y > Contact;
        return Lifts(r.Left, r.LeftFoot) ? 0 : Lifts(r.Right, r.RightFoot) ? 1 : -1;
    }

    // What a hand-made state machine needs: the kind of move, the gait, the nearest angle and the foot that lifts next.
    private void Choose(float before, float speed, int foot)
    {
        var clips = Clips;
        var runner = Runners[1];
        float angle = _body.WishedYaw - runner.Yaw;
        if (speed > 0 && before > 0 && MathF.Abs(angle) < .6f) return; // The blend space covers it.
        var choices = speed == 0 ? clips.Stops : before == 0 ? clips.Starts : clips.Turns;
        float gait = speed == 0 ? before : speed;
        var best = choices.Where(m => m.Speed == gait && (before == 0 || m.Foot == foot)).MinBy(m => MathF.Abs(m.Turn - angle));
        _authored.SetTrigger(best.Name);
        _warp = (angle - best.Turn) / (Rig.Clips.First(c => c.Name == best.Name).Duration * best.Exit);
    }

    public Matrix4x4 Placement(int i) => Place(Runners[i].Position, Runners[i].Yaw);
    public static Matrix4x4 Place(Vector2 position, float yaw) => Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(position.X, 0, position.Y);

    private void Pose(int i, bool first)
    {
        var r = Runners[i];
        if (i == 0) _blend.Evaluate(r.Bones);
        else if (i == 1) _authored.Evaluate(r.Bones);
        else _matcher.Evaluate(r.Bones);
        _probe.SetLocal(r.Bones);
        var placement = Placement(i);
        if (i == 1) (_planted[0], _planted[1]) = (r.LeftFoot.Y <= Contact, r.RightFoot.Y <= Contact);
        r.LeftFoot = (_probe.BoneWorld(FootL) * placement).Translation;
        r.RightFoot = (_probe.BoneWorld(FootR) * placement).Translation;
        r.Turn = r.Jolt = 0;
        for (int b = 0; b < r.Joints.Length; b++)
        {
            // In the character's frame, so an ordinary turn of the whole body does not count.
            var now = Quaternion.CreateFromRotationMatrix(_probe.BoneWorld(b));
            var turn = Turn(now * Quaternion.Conjugate(r.Joints[b]));
            if (!first)
            {
                r.Turn = MathF.Max(r.Turn, turn.Length());
                r.Jolt = MathF.Max(r.Jolt, (turn - r.Rates[b]).Length());
            }
            r.Joints[b] = now;
            r.Rates[b] = first ? default : turn;
        }
        if (first) return;
        r.Left.Add(r.LeftFoot, Dt);
        r.Right.Add(r.RightFoot, Dt);
    }

    private static double Q(float v) => Math.Round(v, 4);

    /// <summary>What a trace shows of the trial.</summary>
    public JsonObject State
    {
        get
        {
            var state = new JsonObject
            {
                ["order"] = Order,
                ["body"] = new JsonObject { ["x"] = Q(_body.Position.X), ["z"] = Q(_body.Position.Y), ["yaw"] = Q(_body.Yaw), ["speed"] = Q(_body.Velocity.Length()) }
            };
            for (int i = 0; i < 3; i++)
            {
                var r = Runners[i];
                var runner = new JsonObject
                {
                    ["x"] = Q(r.Position.X), ["z"] = Q(r.Position.Y), ["yaw"] = Q(r.Yaw),
                    ["clip"] = i switch { 0 => _blend.State(), 1 => _authored.State(), _ => _matcher.Clip },
                    ["leftPlanted"] = r.Left.InContact, ["rightPlanted"] = r.Right.InContact,
                    ["slide"] = Q(r.Left.Distance + r.Right.Distance), ["sink"] = Q(MathF.Max(0, Ankle - MathF.Min(r.LeftFoot.Y, r.RightFoot.Y))),
                    ["away"] = Q(Vector2.Distance(r.Position, _body.Position)),
                    ["stepDegrees"] = Math.Round(r.Turn, 2), ["joltDegrees"] = Math.Round(r.Jolt, 2)
                };
                if (i == 2)
                {
                    runner["clipTime"] = Q(_matcher.ClipTime);
                    runner["cost"] = Q(_matcher.Cost);
                    runner["compared"] = _matcher.Compared;
                    runner["changes"] = _matcher.Changes;
                }
                state[Names[i]] = runner;
            }
            return state;
        }
    }

    public void Capture(BinaryWriter w)
    {
        foreach (byte[] part in new[] { _blend.Capture(), _authored.Capture(), _matcher.Capture() })
        {
            w.Write(part.Length);
            w.Write(part);
        }
        w.Write(_order);
        Write(w, _body.Position);
        Write(w, _body.Velocity);
        Write(w, _body.Acceleration);
        Write(w, _body.WishedVelocity);
        foreach (float f in new[] { _body.WishedYaw, _body.Yaw, _body.TurnRate, _warp, _speed, _waiting }) w.Write(f);
        foreach (var r in Runners)
        {
            Write(w, r.Position);
            w.Write(r.Yaw);
            foreach (var meter in new[] { r.Left, r.Right })
            {
                var s = meter.Snapshot;
                foreach (float f in new[] { s.Last.X, s.Last.Y, s.Last.Z, s.Distance, s.MaxSpeed }) w.Write(f);
                w.Write(s.Planted);
                w.Write(s.InContact);
                w.Write(s.ContactSamples);
            }
            w.Write(r.Turn);
            w.Write(r.Jolt);
            for (int b = 0; b < r.Joints.Length; b++)
                foreach (float f in new[] { r.Joints[b].X, r.Joints[b].Y, r.Joints[b].Z, r.Joints[b].W, r.Rates[b].X, r.Rates[b].Y, r.Rates[b].Z }) w.Write(f);
        }
    }

    public void Restore(BinaryReader r)
    {
        _blend.Restore(r.ReadBytes(r.ReadInt32()));
        _authored.Restore(r.ReadBytes(r.ReadInt32()));
        _matcher.Restore(r.ReadBytes(r.ReadInt32()));
        _order = r.ReadInt32();
        _body = new()
        {
            Position = ReadVector(r), Velocity = ReadVector(r), Acceleration = ReadVector(r), WishedVelocity = ReadVector(r),
            WishedYaw = r.ReadSingle(), Yaw = r.ReadSingle(), TurnRate = r.ReadSingle()
        };
        (_warp, _speed, _waiting) = (r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        for (int i = 0; i < 3; i++)
        {
            var runner = Runners[i];
            runner.Position = ReadVector(r);
            runner.Yaw = r.ReadSingle();
            Pose(i, first: true);
            foreach (var meter in new[] { runner.Left, runner.Right })
            {
                var last = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                float distance = r.ReadSingle(), max = r.ReadSingle();
                bool planted = r.ReadBoolean(), contact = r.ReadBoolean();
                meter.Snapshot = new(last, planted, contact, distance, max, r.ReadInt32());
            }
            (runner.Turn, runner.Jolt) = (r.ReadSingle(), r.ReadSingle());
            for (int b = 0; b < runner.Joints.Length; b++)
            {
                runner.Joints[b] = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                runner.Rates[b] = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            }
        }
        Hold();
    }

    private static void Write(BinaryWriter w, Vector2 v)
    {
        w.Write(v.X);
        w.Write(v.Y);
    }

    private static Vector2 ReadVector(BinaryReader r) => new(r.ReadSingle(), r.ReadSingle());

    // A rotation as an axis times its angle in degrees.
    private static Vector3 Turn(Quaternion q)
    {
        if (q.W < 0) q = -q;
        var axis = new Vector3(q.X, q.Y, q.Z);
        float sin = axis.Length();
        return sin < 1e-6f ? default : axis * (2 * MathF.Atan2(sin, q.W) / sin * 180 / MathF.PI);
    }
}
