using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

// Each camera holds still for three shots, one per prepared mesh.
public sealed class ProjectGame : Game
{
    private readonly MeshDetailSet _urn = Assets.Load(typeof(ProjectGame).Assembly).Details("urn");
    private readonly LodGroup[] _shots;
    private int _distance, _triangle;
    private int Shot => Tick % 120 / 20;
    private int Range => Shot < 3 ? 4 : 8;

    public override string Title => "Turned Clay";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override Replay<GameInput> Replay { get; } = new([new(120, GameInput.None)]);
    public override bool IsComplete => Tick == 120;
    public override JsonObject State => new()
    {
        ["urn"] = new JsonObject
        {
            ["level"] = Shot % 3, ["range"] = Range, ["triangle"] = _triangle, ["hitDistance"] = _distance
        }
    };

    public ProjectGame()
    {
        if (_urn.Levels.Count != 3) throw new InvalidDataException("Expected three mesh levels.");
        Instance[] clay = [new(Identity, new(1, .72f, .38f, 1))];
        // The eyes are 4 and 8 units from the origin but ~3.2 and ~6.9 from
        // the bounds. Vary thresholds to see all three levels at both ranges.
        var fine = _urn.CreateGroup(clay, 3.5f, 7.5f);
        var coarse = _urn.CreateGroup(clay, 2, 5);
        _shots = [fine, coarse, _urn.CreateGroup(clay, 1, 2), _urn.CreateGroup(clay, 9, 10), fine, coarse];

        // Both UV charts use the same OBJ corner at angle zero. Increasing U goes
        // toward +Z on one chart and -Z on the other. Mantis V points down.
        var full = _urn.Levels[0];
        int seam = 0;
        for (int i = 0; i < full.Mesh.Vertices.Length; i++)
        {
            if (full.Mesh.Vertices[i].Position != new Vector3(.775f, 0, 0)) continue;
            var t = full.Tangents.Span[i];
            if (t.Z * t.W > .99f) seam |= t.W > 0 ? 1 : 2;
        }
        if (seam != 3) throw new InvalidDataException("Missing mirrored tangent pair.");
    }

    protected override void OnReset() => Probe();
    protected override void OnTick(GameInput input) => Probe();

    private void Probe()
    {
        var collider = _urn.Collider ?? throw new InvalidDataException("Missing prepared collider.");
        // Hit just inside a face, away from a shared edge. The last ray passes
        // inside the bounds but just outside the neck.
        Vector3 origin = new(.01f, .01f, Range);
        if (!collider.Raycast(origin, -Vector3.UnitZ, Range, out var hit) ||
            !(hit.Normal.Z > .95f && Vector3.Distance(hit.Position, origin - hit.Distance * Vector3.UnitZ) < .0001f) ||
            collider.Raycast(origin, -Vector3.UnitZ, Range - 1, out _) ||
            collider.Raycast(new(.65f, .9f, Range), -Vector3.UnitZ, 2 * Range, out _))
            throw new InvalidDataException("Unexpected urn intersection.");
        _triangle = hit.Triangle;
        _distance = (int)MathF.Round(hit.Distance * 10000);
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        var eye = Range * (Range == 4 ? Vector3.UnitZ : new Vector3(.6f, 0, .8f));
        var scene = new Scene
        {
            ClearColor = new(0, 0, 0, 1),
            ViewProjection = CreateLookAt(eye, Vector3.Zero, Vector3.UnitY) *
                CreatePerspectiveFieldOfView(.8f, aspect, .1f, 20)
        };
        _shots[Shot].AppendVisible(scene, eye);
        return scene;
    }
}
