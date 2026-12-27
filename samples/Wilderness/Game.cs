using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The Wilderness. Follow a trail through dense forest and a clearing up to a mountain ridge, and walk back. The ground and
/// everything on it load around the traveller. The trailhead is gone by the time he reaches the ridge and must return
/// exactly as it was.
/// </summary>
public sealed class ProjectGame : CommandGame
{
    private const float Dt = 1f / TicksPerSecond;
    /// <summary>The visit ends this long after the return.</summary>
    private const int Rest = 90;
    private static readonly Vector3 Body = new(.24f, .88f, .24f);
    private static readonly TerrainScatter[] Trees = [.. Enumerable.Range(0, Valley.Kinds).Select(Valley.Trees)];
    private static readonly TerrainScatter[] Stones = [.. Enumerable.Range(0, 3).Select(Valley.Stones)];

    /// <summary>A gusty morning. Every gust crosses the valley with the wind.</summary>
    public static WeatherTimeline Weather { get; } = new(313, new WeatherKey(0) { Wind = new(-3.6f, 2.4f), Gusts = 1 });

    private static readonly CameraRig Follow = new()
    {
        PivotOffset = new(0, 1.45f, 0), Distance = 3.4f, Shoulder = new(.5f, .1f), FieldOfView = .95f, MinPitch = -.7f, MaxPitch = 1.1f, Radius = .18f, Near = .1f, Far = 3200
    };

    /// <summary>A fixed camera beside the trail, for reviewing the same picture again. Along is where the traveller sees it.</summary>
    private readonly record struct Bookmark(string Name, float Along, Vector3 Eye, Vector3 Aim, float FieldOfView);

    private static Vector3 At(float x, float z, float up) => new(x, Valley.Height(x, z) + up, z);
    private static readonly Bookmark[] Bookmarks =
    [
        new("trailhead", 5, At(1.6f, 6.5f, 1.5f), At(-4, -18, 1.9f), .95f),
        new("ferns", 72, At(20.4f, -75, .75f), At(19.6f, -60, 1.5f), .9f),
        new("clearing", 148, At(23.5f, -150, .95f), At(14.5f, -127, 1.9f), .95f),
        new("last-trees", 342, At(8.6f, -258, 2.5f), At(27, -236, 1), .9f),
        new("ridge", 400, At(-47, -267, 2.6f), At(10, -244, 0), 1.05f),
        new("home", 12, At(5, 5.5f, 1.3f), At(-5, -18, 1.5f), .9f),
    ];

    private readonly Terrain _terrain = new(Valley.Height, capacity: 320);
    private readonly Animator _animator = Traveller.Graph.CreateAnimator();
    private readonly BodyIk _ik = new(Traveller.Model, "pelvis", ["spine_01", "spine_02", "spine_03"],
        [new("left foot", "thigh_l", "calf_l", "foot_l", Vector3.UnitZ), new("right foot", "thigh_r", "calf_r", "foot_r", Vector3.UnitZ)]) { MaxHipShift = .2f };
    private readonly FootPlanter _feet;
    // The picture blends the joints of the last two ticks in a pose of its own.
    private readonly SkinPose _drawn = Traveller.Model.CreatePose(SkinningMode.Gpu);
    private readonly Bone[] _animated = new Bone[Traveller.Model.Bones.Count];
    private Bone[] _bonesBefore = new Bone[Traveller.Model.Bones.Count], _bones = new Bone[Traveller.Model.Bones.Count];
    private Matrix4x4 _placeBefore, _place;
    private readonly CameraDirector _camera;
    private readonly List<PhysicsBox> _solids = [];
    private readonly List<ScatterPoint> _found = [];
    private readonly PlantContacts _pressed = new();
    private CharacterMotor _motor = new(default, Body);
    private View? _view;
    private (Mesh Mesh, RenderPass Passes)[]? _figure;
    private float _yaw, _pitch, _heading, _stride, _walked, _strayed;
    private int _bookmark, _cuts, _loaded, _evicted, _peak, _behind, _homeTick, _bumps;
    private bool _fixed, _turned, _trailhead;
    private string _place0 = "", _region = "";

    public ProjectGame()
    {
        _feet = new(_ik, ["left foot", "right foot"]);
        _camera = new(Follow, default, 0, 0, CameraProbes.Combine(CameraProbes.Boxes(_solids), CameraProbes.Rays(
            (Vector3 origin, Vector3 direction, float distance, out float hit, out Vector3 normal) =>
            {
                bool found = _terrain.Raycast(origin, direction, distance, out var ground);
                (hit, normal) = (ground.Distance, ground.Normal);
                return found;
            })));
        Audio[AudioGroup.Ambience] = .8f;
    }

    public override string Title => "The Wilderness";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => _homeTick > 0 && Tick >= _homeTick + Rest;
    public override Replay<PlayerCommand> CommandReplay { get; } = Route.Record();
    public override IEnumerable<ImpostorBake> ImpostorBakes() => Plants.Impostors();
    internal Terrain Terrain => _terrain;

    protected override void OnReset()
    {
        foreach (var tile in _terrain.Tiles.ToArray()) _terrain.Unload(tile);
        var start = Valley.Walk[0];
        _terrain.Stream(start, Valley.Radius);
        _motor = new(new(start.X, _terrain.Height(start.X, start.Y), start.Y), Body);
        _animator.Reset();
        _feet.Reset();
        _pressed.Clear();
        _yaw = _pitch = _stride = _walked = _strayed = 0;
        _heading = -.25f;
        _bookmark = -1;
        _cuts = _loaded = _evicted = _behind = _homeTick = _bumps = 0;
        _peak = _terrain.Count;
        _fixed = _turned = false;
        _trailhead = true;
        _place0 = Digest();
        _region = "";
        Surround();
        Pose();
        _bones.CopyTo(_bonesBefore, 0);
        _placeBefore = _place;
        _camera.Look(0, 0);
        _camera.Cut(Follow, new(_motor.Feet));
    }

    private static float Wrap(float a) => a - Tau * Floor((a + PI) / Tau);

    protected override void OnCommand(PlayerCommand command)
    {
        _yaw = command.AbsoluteLook ? (float)command.LookX : _yaw + (float)command.LookX;
        _pitch = Math.Clamp(command.AbsoluteLook ? (float)command.LookY : _pitch + (float)command.LookY, -1, .7f);
        Load();
        Surround();
        Walk(command);

        if ((command.Pressed & PlayerButtons.Inventory) != 0) _fixed = !_fixed;
        int bookmark = !_fixed ? -1 : Nearest();
        _camera.Look(-_yaw, -_pitch);
        var focus = new CameraFocus(_motor.Feet, bookmark < 0 ? null : Bookmarks[bookmark].Aim);
        if (bookmark != _bookmark)
        {
            _bookmark = bookmark;
            _camera.Cut(bookmark < 0 ? Follow : CameraRig.Fixed(Bookmarks[bookmark].Eye, Bookmarks[bookmark].FieldOfView) with { Near = .1f, Far = 3200 }, focus);
            _cuts++;
            Emit(new("camera", "camera", bookmark < 0 ? "follow" : Bookmarks[bookmark].Name));
        }
        else _camera.Tick(focus);
        if (_homeTick > 0 && Tick == _homeTick + Rest) Emit(new("complete", "trail"));
    }

    // The bookmark for this part of the trail. The last one is for the way home.
    internal CameraPose NearbyView()
    {
        var shot = Bookmarks[Nearest()];
        return new(shot.Eye, shot.Aim, shot.FieldOfView);
    }

    private int Nearest()
    {
        float along = Along;
        int best = 0;
        if (_turned && along < 60) return Bookmarks.Length - 1;
        for (int i = 1; i < Bookmarks.Length - 1; i++)
            if (Abs(Bookmarks[i].Along - along) < Abs(Bookmarks[best].Along - along)) best = i;
        return best;
    }

    private float Along => Valley.Trail.Find(_motor.Feet.X, _motor.Feet.Z, out var point) ? point.Along : 0;

    private void Load()
    {
        var center = new Vector2(_motor.Feet.X, _motor.Feet.Z);
        int before = _terrain.Count;
        int missing = _terrain.Stream(center, Valley.Radius, maxLoads: 0);
        _evicted += before - _terrain.Count;
        // One tile per tick spreads the cost. The radius leaves far more ground than a tick of walking needs.
        if (missing > 0)
        {
            _terrain.Stream(center, Valley.Radius, maxLoads: 1);
            _loaded++;
        }
        _behind = Math.Max(_behind, missing);
        _peak = Math.Max(_peak, _terrain.Count);
        bool there = Trailhead.All(_terrain.Contains);
        if (there == _trailhead || !there && Trailhead.Any(_terrain.Contains)) return;
        _trailhead = there;
        Emit(new(there ? Digest() == _place0 ? "restored" : "damaged" : "evicted", "trailhead"));
    }

    // The ground around the start must come back exactly as it was left.
    private static readonly TerrainTile[] Trailhead = [new(-1, -1), new(0, -1), new(-1, 0), new(0, 0)];

    private string Digest()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var tile in Trailhead)
        {
            hash.AppendData(MemoryMarshal.AsBytes(_terrain.Samples(tile)));
            _found.Clear();
            foreach (var kind in Trees) kind.Collect(_terrain, tile, _found);
            hash.AppendData(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(_found)));
        }
        return Convert.ToHexString(hash.GetHashAndReset())[..16];
    }

    // Everything solid within reach of the body and of the camera behind it.
    private void Surround()
    {
        Vector2 here = new(_motor.Feet.X, _motor.Feet.Z), reach = new(4.6f);
        _solids.Clear();
        for (int kind = 0; kind < Trees.Length; kind++)
            foreach (var tree in Find(Trees[kind]))
                _solids.Add(new(tree.Position + new Vector3(0, 2, 0), new(Valley.Trunk[kind] * tree.Scale, 3, Valley.Trunk[kind] * tree.Scale)));
        foreach (var kind in Stones)
            foreach (var stone in Find(kind))
                if (stone.Scale > .5f) _solids.Add(new(stone.Position, new(.75f * stone.Scale, .75f * stone.Scale, .75f * stone.Scale)));
        foreach (var log in Find(Valley.Logs))
        {
            var (sin, cos) = SinCos(log.Turn * Tau);
            for (int i = -3; i <= 3; i++)
                _solids.Add(new(log.Position + new Vector3(cos, 0, -sin) * (i * .42f * log.Scale), new(.16f * log.Scale, .2f * log.Scale, .16f * log.Scale)));
        }
        foreach (var stump in Find(Valley.Stumps)) _solids.Add(new(stump.Position, new(.3f * stump.Scale, .5f * stump.Scale, .3f * stump.Scale)));

        List<ScatterPoint> Find(TerrainScatter kind)
        {
            _found.Clear();
            kind.Collect(_terrain, here - reach, here + reach, _found);
            return _found;
        }
    }

    private void Walk(PlayerCommand command)
    {
        var wish = new Vector2(Sin(_yaw), -Cos(_yaw)) * (float)command.MoveY + new Vector2(Cos(_yaw), Sin(_yaw)) * (float)command.MoveX;
        if (wish.LengthSquared() > 1) wish = Vector2.Normalize(wish);
        var velocity = wish * ((command.Held & PlayerButtons.Sprint) != 0 ? Traveller.RunSpeed : Traveller.WalkSpeed);
        var before = _motor.Feet;
        var hit = _motor.Traverse(velocity, CollectionsMarshal.AsSpan(_solids), stepHeight: .3f, acceleration: 30, terrain: _terrain);
        if (hit.Blocked) _bumps++;
        var feet = _motor.Feet;
        var pace = new Vector2(feet.X - before.X, feet.Z - before.Z) / Dt;
        _walked += pace.Length() * Dt;
        if (Valley.Trail.Nearest(feet.X, feet.Z, out float aside, out _)) _strayed = MathF.Max(_strayed, aside);
        else _strayed = MathF.Max(_strayed, Valley.Trail.Reach);
        float target = pace.Length() > .15f && wish != default ? Atan2(pace.X, -pace.Y) : _heading;
        _heading = Wrap(_heading + Math.Clamp(Wrap(target - _heading), -5 * Dt, 5 * Dt));
        _pressed.Touch(feet, .75f);
        _pressed.Step();

        if (pace.Length() > .2f)
        {
            // One footfall every half cycle of the walk or run.
            int last = (int)(_stride * 2);
            _stride += pace.Length() / float.Lerp(Traveller.WalkSpeed, .68f * Traveller.RunSpeed, Math.Clamp((pace.Length() - Traveller.WalkSpeed) / 1.9f, 0, 1)) * Dt;
            if ((int)(_stride * 2) != last) Emit(new("step", "traveller", Valley.Ground.Find(_terrain, feet.X, feet.Z).Name));
        }
        Arrive(feet);

        _animator.SetFloat("vz", MathF.Min(pace.Length(), Traveller.RunSpeed));
        _animator.Update(Dt);
        (_bonesBefore, _bones) = (_bones, _bonesBefore);
        _placeBefore = _place;
        Pose();
    }

    private void Arrive(Vector3 feet)
    {
        string region = Valley.Shade(feet.X, feet.Z) > .5f ? "forest" : feet.Z < -220 ? "ridge" : "clearing";
        if (region != _region) Emit(new("entered", region));
        _region = region;
        if (!_turned && Vector2.Distance(new(feet.X, feet.Z), Valley.Walk[^1]) < 1)
        {
            _turned = true;
            Emit(new("reached", "cairn"));
        }
        if (_turned && _homeTick == 0 && Vector2.Distance(new(feet.X, feet.Z), Valley.Walk[0]) < 1)
        {
            _homeTick = Tick;
            Emit(new("returned", "trailhead"));
        }
    }

    private void Pose()
    {
        _animator.Evaluate(_animated);
        var root = Matrix4x4.CreateRotationY(PI - _heading) * Matrix4x4.CreateTranslation(_motor.Feet);
        _feet.Update(_animated, root, (Vector3 p, float up, float down, out GroundHit hit) => Physics3D.FindGround(p, up, down, default, default, default, out hit, _terrain), _motor.Grounded, Dt);
        _place = _feet.Placement;
        _animated.CopyTo(_bones, 0);
        _ik.Solve(_bones.AsSpan(), _place, _feet.Goals);
    }

    // ---- Sound

    public override AudioListener Listener
    {
        get
        {
            var pose = _camera.Pose;
            return new(pose.Eye, Vector3.Normalize(Vector3.Cross(Vector3.Normalize(pose.Target - pose.Eye), Vector3.UnitY)));
        }
    }

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind != "step" ? null :
        new(item.Reason is "rock" or "trail" ? Sounds.Gravel : Sounds.Soft, _motor.Feet, .4f, ReferenceDistance: 1.5f, MaxDistance: 25, Pitch: (int)(_stride * 2) % 2 == 0 ? 1 : .93f, Group: AudioGroup.Effects);

    public override void Loops(AudioLoops loops)
    {
        var eye = _camera.Pose.Eye;
        float shade = Valley.Shade(eye.X, eye.Z), gust = Weather.Wind(Tick).At(eye).Length() / 6;
        loops.Add("crowns", new(Sounds.Crowns, eye + new Vector3(0, 9, 0), (.2f + .5f * shade) * gust, ReferenceDistance: 9, MaxDistance: 70, Pitch: 1, Group: AudioGroup.Ambience));
        loops.Add("wind", new(Sounds.Wind, eye + new Vector3(-6, 2, 4), (.1f + .5f * (1 - shade)) * gust, ReferenceDistance: 8, MaxDistance: 70, Pitch: 1, Group: AudioGroup.Ambience));
    }

    // ---- State and picture

    private static double Q(float v) => Math.Round(v, 3);

    public override JsonObject State
    {
        get
        {
            var (feet, eye) = (_motor.Feet, _camera.Pose.Eye);
            return new()
            {
                ["traveller"] = new JsonObject
                {
                    ["x"] = Q(feet.X), ["y"] = Q(feet.Y), ["z"] = Q(feet.Z), ["ground"] = Q(_terrain.Height(feet.X, feet.Z)), ["grounded"] = _motor.Grounded,
                    ["heading"] = Q(_heading), ["on"] = Valley.Ground.Find(_terrain, feet.X, feet.Z).Name, ["in"] = _region,
                },
                ["trail"] = new JsonObject { ["along"] = Q(Along), ["walked"] = Q(_walked), ["strayed"] = Q(_strayed), ["bumps"] = _bumps, ["turned"] = _turned },
                ["terrain"] = new JsonObject { ["tiles"] = _terrain.Count, ["peak"] = _peak, ["loaded"] = _loaded, ["evicted"] = _evicted, ["behind"] = _behind, ["trailhead"] = _place0 },
                ["camera"] = new JsonObject
                {
                    ["name"] = _bookmark < 0 ? "follow" : Bookmarks[_bookmark].Name, ["cuts"] = _cuts, ["x"] = Q(eye.X), ["y"] = Q(eye.Y), ["z"] = Q(eye.Z),
                    ["yaw"] = Q(_yaw), ["pitch"] = Q(_pitch), ["clear"] = Q(eye.Y - _terrain.Height(eye.X, eye.Z)),
                },
            };
        }
    }

    /// <summary>Hosts build the valley with this before the first picture.</summary>
    public override IEnumerable<float> Loading() => View.Build(this, () => _view ??= new(this), _camera.PoseAt(1).Eye);

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        var scene = (_view ??= new(this)).Draw(this, _camera.PoseAt(blend), _camera.Shot, aspect, TickAt(blend), wait: blend == 1);
        scene.PlantContacts = _pressed.At(_motor.Feet, blend);
        _figure ??= Traveller.Dress(_drawn);
        _drawn.Blend(_bonesBefore, _bones, blend);
        Matrix4x4.Decompose(_placeBefore, out _, out var from, out var a);
        Matrix4x4.Decompose(_place, out _, out var to, out var b);
        Instance[] here = [new(Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(from, to, blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(a, b, blend)), Vector4.One)];
        foreach (var (mesh, passes) in _figure) scene.Batches.Add(new(mesh, here) { Passes = passes, Id = "traveller" });
        return scene;
    }
}
