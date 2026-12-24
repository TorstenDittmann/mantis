using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Eight marbles race down a run that is built from code. Use opens the gate.</summary>
public sealed class ProjectGame : Game
{
    public const int Marbles = 8, Length = 1913;
    public static readonly string[] Names = ["red", "orange", "yellow", "green", "teal", "blue", "violet", "white"];

    private readonly JointPose[] _now = new JointPose[Marbles], _before = new JointPose[Marbles];
    private readonly int[] _bodies = new int[Marbles], _way = new int[Marbles];
    private readonly float[] _done = new float[Marbles];
    private readonly List<int> _finished = [];
    private RigidWorld _world = null!;
    private int _gate, _opened, _last;
    private Vector3 _focus, _focusBefore;
    private float _near, _nearBefore;
    private View? _view;

    public override string Title => "Marble Run";
    public override string ActionLabel => _opened == 0 ? "Open the gate" : "";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => _finished.Count == Marbles && Tick >= _last + 240;
    public override Replay<GameInput> Replay { get; } = new([new(60, GameInput.None), new(61, GameInput.Use), new(Length, GameInput.None)]);

    /// <summary>Marbles in the order in which they reached the tray.</summary>
    public IReadOnlyList<int> Finished => _finished;

    protected override void OnReset()
    {
        _world = new RigidWorld { RollingResistance = .01f, AngularDamping = .05f };
        foreach (var piece in Track.Pieces)
        {
            // Polished where several marbles meet, so that they cannot hold each other up.
            float friction = piece.Finish is Finish.Blue or Finish.Green or Finish.Glass ? .03f : .5f;
            if (piece.Hits) _world.Add(RigidMotion.Static, piece.Solid.Collider(), piece.At, piece.Turn, friction, restitution: .15f);
        }
        var gate = Track.Path[0].At(Track.Gate);
        _gate = _world.Add(RigidMotion.Kinematic, [RigidShape.Box(new(.02f, .3f, .3f))], gate.Position);
        for (int i = 0; i < Marbles; i++)
        {
            // The first marble waits at the gate and the others behind it.
            var at = Track.Path[0].At(Track.Gate - .16f - i * .245f);
            _bodies[i] = _world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(Track.Marble, density: 2.5f)], at.Position - at.Up * (.2f - Track.Marble), friction: .3f, restitution: .25f);
            _now[i] = _before[i] = At(i);
        }
        Array.Clear(_way);
        Array.Clear(_done);
        _finished.Clear();
        _opened = _last = 0;
        _focus = _focusBefore = Look();
        _near = _nearBefore = 1;
    }

    private JointPose At(int i) => new(_world[_bodies[i]].Position, _world[_bodies[i]].Orientation);

    protected override void OnTick(GameInput input)
    {
        _now.CopyTo(_before, 0);
        (_focusBefore, _nearBefore) = (_focus, _near);
        if (input == GameInput.Use && _opened == 0)
        {
            _opened = Tick;
            _world.SetEnabled(_gate, false);
            Emit(new("open", "gate"));
        }
        _world.Step();
        for (int i = 0; i < Marbles; i++)
        {
            _now[i] = At(i);
            Follow(i);
        }
        _focus += (Look() - _focus) * .045f;
        _near += ((_finished.Count < Marbles ? 1 : 0) - _near) * .02f;
    }

    // A marble moves on to the next part of the way once it is closer to that one.
    private void Follow(int i)
    {
        if (_finished.Contains(i)) return;
        var p = _now[i].Position;
        int way = _way[i];
        float along = Track.Path[way].Nearest(p);
        if (way + 1 < Track.Path.Length)
        {
            float next = Track.Path[way + 1].Nearest(p);
            if (Vector3.Distance(Track.Path[way + 1].At(next).Position, p) < Vector3.Distance(Track.Path[way].At(along).Position, p) &&
                along > Track.Path[way].Length * .8f)
            {
                _way[i] = ++way;
                along = next;
                if (way == 1) Emit(new("stairs", Names[i]));
                if (way == 4) Emit(new("dropped", Names[i]));
            }
        }
        _done[i] = Track.Starts[way] + along;
        var off = Vector3.Abs(p - Track.Tray);
        if (off.X > .9f || off.Z > .6f || p.Y > .2f) return;
        _finished.Add(i);
        _last = Tick;
        Emit(new("finished", Names[i], $"{_finished.Count}"));
    }

    // Watch the marbles in front, then the whole run once they are all down.
    private Vector3 Look()
    {
        if (_finished.Count == Marbles) return new(0, 2.6f, 0);
        Vector3 sum = default;
        float weight = 0;
        for (int i = 0; i < Marbles; i++)
        {
            int ahead = 0;
            for (int k = 0; k < Marbles; k++) if (_done[k] > _done[i]) ahead++;
            float w = 1f / (1 + ahead * ahead);
            sum += _now[i].Position * w;
            weight += w;
        }
        return sum / weight;
    }

    private static double Q(float v) => Math.Round(v, 4);

    public override JsonObject State
    {
        get
        {
            var marbles = new JsonObject();
            for (int i = 0; i < Marbles; i++)
            {
                var p = _now[i].Position;
                marbles[Names[i]] = new JsonObject { ["x"] = Q(p.X), ["y"] = Q(p.Y), ["z"] = Q(p.Z), ["done"] = Q(_done[i]), ["part"] = _way[i], ["place"] = _finished.IndexOf(i) + 1 };
            }
            return new()
            {
                ["race"] = new JsonObject { ["open"] = _opened > 0, ["finished"] = _finished.Count, ["length"] = Q(Track.Length) },
                ["marbles"] = marbles,
                ["world"] = new JsonObject { ["digest"] = _world.Digest().ToString("x16") }
            };
        }
    }

    internal bool Open => _opened > 0;
    internal JointPose Marble(int i, float blend) => JointPose.Lerp(_before[i], _now[i], blend);
    internal (Vector3 Focus, float Near) Watch(float blend) => (Vector3.Lerp(_focusBefore, _focus, blend), _nearBefore + (_near - _nearBefore) * blend);

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, aspect, yaw, blend);
}
