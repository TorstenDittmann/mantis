using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed class ProjectGame : Game
{
    private readonly Scene _scene = new() { ClearColor = new(.65f, .8f, .92f, 1) };
    private readonly SkinPose _pose;
    private readonly int _lamp, _width, _height;
    private readonly int[] _tip;
    private Vector3 _position;

    public override string Title => "Semaphore";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override Replay<GameInput> Replay { get; } = new([new(60, GameInput.None)]);
    public override bool IsComplete => Tick == 60;
    public override JsonObject State => new()
    {
        ["signal"] = new JsonObject
        {
            ["widthMm"] = _width, ["heightMm"] = _height,
            ["lampX"] = Mm(_position.X), ["lampY"] = Mm(_position.Y)
        }
    };

    private static int Mm(float metres) => checked((int)MathF.Round(1000 * metres));

    public ProjectGame()
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        var source = assets.Scene("signal");
        int root = source.FindNode("Signal"), foot = source.FindNode("Foot"), post = source.FindNode("Post");
        int pivot = source.FindNode("PivotSocket");
        var mount = source.CreatePose().GetWorld(pivot);
        if (source.Nodes[root].Parent != -1 || source.Nodes[foot].Parent != root ||
            source.Nodes[post].Parent != root || source.Nodes[pivot].Parent != post ||
            Vector3.Distance(mount.Translation, new(0, 2, 0)) > .0001f)
            throw new InvalidDataException("Signal hierarchy or pivot changed.");

        int Slot(int node) => Enumerable.Range(0, source.Primitives.Count).Single(i =>
            source.Primitives[i].NodeIndex == node && source.Primitives[i].MaterialName == "Enamel");
        int a = Slot(foot), b = Slot(post);
        var enamel = new PbrMaterial(new(.07f, .24f, .19f, 1), 0, .5f);
        var paint = enamel with { BaseColor = new(.98f, .59f, .08f, 1) };
        var signal = source.WithMaterial("Foot", "Enamel", paint);
        var draws = signal.Instantiate();
        if (source.Primitives[a].MaterialIndex != source.Primitives[b].MaterialIndex ||
            source.Primitives[a].Mesh.Material != enamel || source.Primitives[b].Mesh.Material != enamel ||
            draws[a].Mesh.Material != paint || draws[b].Mesh.Material != enamel)
            throw new InvalidDataException("Foot paint must leave the source and post untouched.");
        var baseVertices = draws[a].Mesh.Vertices;
        _width = Mm(baseVertices.Max(v => v.Position.X) - baseVertices.Min(v => v.Position.X));

        var rig = assets.Rig("paddle");
        int arm = rig.FindBone("Semaphore"), joint = rig.FindBone("Base"), hinge = rig.FindBone("Hinge");
        _lamp = rig.FindBone("LampSocket");
        if (rig.Bones[arm].Parent != -1 || rig.Bones[joint].Parent != arm ||
            rig.Bones[hinge].Parent != joint || rig.Bones[_lamp].Parent != hinge ||
            rig.Clips.Single() is not { Name: "Raise", Duration: 1 })
            throw new InvalidDataException("Paddle skeleton or clip changed.");
        var paddle = rig.Mesh.Vertices;
        _height = Mm(paddle.Max(v => v.Position.Y) - paddle.Min(v => v.Position.Y));
        _tip = Enumerable.Range(0, paddle.Length).Where(i => paddle[i].Position.X == 1).ToArray();
        _pose = rig.CreatePose();
        signal.AppendTo(_scene);
        _scene.Batches.Add(new(_pose.Mesh, [new(mount, Vector4.One)]));
    }

    protected override void OnReset() => Sample();
    protected override void OnTick(GameInput input) => Sample();

    private void Sample()
    {
        _pose.Sample("Raise", Tick / 60f, loop: false);
        _position = _pose.BoneWorld(_lamp).Translation;
        Vector3 tip = default;
        foreach (int i in _tip) tip += _pose.Mesh.Vertices[i].Position;
        if (_tip.Length == 0 || !(Vector3.Distance(tip / _tip.Length, _position) < .0001f))
            throw new InvalidDataException($"Paddle missed its lamp at tick {Tick}.");
        if (Tick % 30 != 0) return;
        float angle = Tick * MathF.PI / 180;
        if (Vector3.Distance(_position, new(MathF.Cos(angle), MathF.Sin(angle), 0)) > .0001f)
            throw new InvalidDataException($"Unexpected lamp position at tick {Tick}.");
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        Vector3 aim = new(.3f, 1.45f, 0), eye = new(1.6f, 2.2f, 4), sun = Vector3.Normalize(new(-1, 2, 1));
        _scene.Lighting = new(Lighting.DirectionalShadow(aim, sun, 5), new(eye, 0), new(sun, 1), default, default);
        _scene.ViewProjection = CreateLookAt(eye, aim, Vector3.UnitY) * CreateOrthographic(3.5f * aspect, 3.5f, .1f, 10);
        return _scene;
    }
}
