using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    /// <summary>
    /// Two lanterns hang from the shutter's lintel on ropes. The motor jolts them when the shutter opens, and they
    /// swing until they come to rest. They run in the simulation, so every replay swings them the same way.
    /// </summary>
    private sealed class Lanterns
    {
        public const float Cord = .42f, Half = .09f;
        private static readonly Vector3[] Hooks = [new(-1.15f, 3.06f, GateZ + .72f), new(1.15f, 3.06f, GateZ + .72f)];
        private RigidWorld _world = null!;
        private readonly int[] _lamps = new int[2];
        private readonly JointPose[] _before = new JointPose[2];

        public void Reset()
        {
            _world = new RigidWorld { LinearDamping = .5f };
            int lintel = _world.Add(RigidMotion.Static, [RigidShape.Box(new(GateHalf, .1f, .1f))], new(0, 3.2f, GateZ + .72f));
            for (int i = 0; i < 2; i++)
            {
                _lamps[i] = _world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(Half, .13f, Half))], Hooks[i] - Vector3.UnitY * (Cord + .13f));
                _world.AddRope(lintel, _lamps[i], Hooks[i], Hooks[i] - Vector3.UnitY * Cord);
            }
            Remember();
        }

        public void Jolt()
        {
            foreach (int id in _lamps)
                _world.ApplyImpulse(id, new Vector3(id == _lamps[0] ? .5f : -.4f, 0, 1.1f) * _world[id].Mass, _world[id].CenterOfMass);
        }

        public void Step()
        {
            Remember();
            _world.Step();
        }

        private void Remember()
        {
            for (int i = 0; i < 2; i++) _before[i] = At(i);
        }

        private JointPose At(int i) => new(_world[_lamps[i]].Position, _world[_lamps[i]].Orientation);

        public IEnumerable<(Vector3 Hook, Matrix4x4 Pose)> Poses(float blend)
        {
            for (int i = 0; i < 2; i++)
            {
                var body = JointPose.Lerp(_before[i], At(i), blend);
                yield return (Hooks[i], Matrix4x4.CreateFromQuaternion(body.Rotation) * Matrix4x4.CreateTranslation(body.Position));
            }
        }

        public JsonObject State
        {
            get
            {
                var left = _world[_lamps[0]];
                return new() { ["x"] = Q(left.Position.X), ["z"] = Q(left.Position.Z), ["resting"] = left.Sleeping };
            }
        }
    }
}
