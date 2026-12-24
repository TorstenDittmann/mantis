using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>
/// A cellar that collects marks over twelve seconds: grime around a pillar and along the walls, footprints
/// that fade, puddles under a dripping pipe that dry, and chips in a wall panel that breaks and is rebuilt.
/// </summary>
public sealed class ProjectGame : Game
{
    public const int Length = 720, Breach = 420, Rebuilt = 540;
    private Cellar? _cellar;

    public override string Title => "Undercroft";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Length;
    public override Replay<GameInput> Replay { get; } = new([new(Length, GameInput.None)]);

    /// <summary>The panel is missing between the breach and its repair.</summary>
    public static bool PanelStanding(int tick) => tick is < Breach or >= Rebuilt;

    protected override void OnReset() { }
    protected override void OnTick(GameInput input)
    {
        if (Tick == Breach) Emit(new("breached", "panel"));
        if (Tick == Rebuilt) Emit(new("rebuilt", "panel"));
    }

    /// <summary>The film loops, so the last tick shows the clean cellar of tick 0.</summary>
    private int Phase => Tick % Length;

    public override JsonObject State => new()
    {
        ["panel"] = PanelStanding(Phase) ? "standing" : "breached",
        ["steps"] = Marks.Steps.Count(s => s.Tick <= Phase),
        ["chips"] = Phase < Breach ? Marks.Impacts.Count(s => s.Tick <= Phase)
            : Phase < Rebuilt ? 0 : Marks.Impacts.Count(s => s.Tick >= Rebuilt && s.Tick <= Phase),
        ["puddles"] = Marks.Puddles.Count(s => s.Tick <= Phase)
    };

    /// <summary>
    /// The film traces its bounced light live. Set this and run mantis bake to compare it with light that a CPU traced
    /// ahead for each state of the wall.
    /// </summary>
    internal static readonly bool Baked = false;

    public override IEnumerable<LightBake> LightBakes() => Baked ? (_cellar ??= new()).Bakes() : [];

    /// <summary>Hosts prepare the first wet footprints and the breach while loading.</summary>
    public override IEnumerable<Scene> Looks(bool is3D, float aspect) => new[] { 120, Breach }.Select(tick => (_cellar ??= new()).Draw(tick, tick, aspect));

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_cellar ??= new()).Draw(Phase, (float)(TickAt(blend) % Length), aspect);
}

/// <summary>When and where each mark lands. Every list is a fixed schedule, so any tick can be redrawn.</summary>
internal static class Marks
{
    public readonly record struct Mark(int Tick, Vector3 Position, float Angle = 0, float Size = 1);

    // A walk from the front left toward the pillar. Feet alternate either side of the path.
    public static readonly Mark[] Steps = Enumerable.Range(0, 22).Select(i =>
    {
        var start = new Vector3(-5.2f, 0, 3.4f);
        var end = new Vector3(1.4f, 0, -1.6f);
        var heading = Vector3.Normalize(end - start);
        var side = Vector3.Cross(Vector3.UnitY, heading) * (i % 2 == 0 ? .13f : -.13f);
        var position = Vector3.Lerp(start, end, i / 21f) + side;
        return new Mark(30 + 14 * i, position, Atan2(-heading.X, -heading.Z));
    }).ToArray();

    // Chips in the panel. The last one evicts the first, which fades out.
    public static readonly Mark[] Impacts =
    [
        new(120, new(-.45f, 1.9f, -3.8f), .4f, .55f), new(165, new(.5f, 1.35f, -3.8f), 2.1f, .45f),
        new(210, new(-.1f, .8f, -3.8f), 4.4f, .6f), new(255, new(.62f, 2.45f, -3.8f), 1.2f, .4f),
        new(300, new(-.6f, .95f, -3.8f), 3.3f, .5f),
        // After the rebuild, a new chip lands on the clean panel.
        new(600, new(.2f, 1.6f, -3.8f), 5.1f, .5f)
    ];

    // The pipe drips onto the floor. Each puddle dries over four seconds.
    public static readonly Mark[] Puddles =
    [
        new(60, new(-3.1f, 0, -2.7f), .3f, 1.3f), new(250, new(-2.6f, 0, -2.2f), 1.9f, 1), new(470, new(-3.3f, 0, -2f), 3.7f, 1.1f)
    ];
}

internal sealed class Cellar
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(-.55f, .75f, .45f));
    private readonly Scene _scene = new() { HdrExposure = -1.1f };
    private readonly List<Batch> _room = [];
    private readonly Batch _panel, _floor, _pillar, _west, _east;
    private static readonly BatchBounds Inside = new(new(-6.2f, .2f, -3.4f), new(6.2f, 3, 5));
    // The probes trace whatever the scene draws, so the storeroom lamp lights the cellar as soon as the panel breaks.
    private readonly LiveLight _light = new(Inside, 1.4f);
    private readonly BakedLight? _standing, _breached;
    private readonly ImpactEffects _impacts = new();
    private static readonly LocalLight[] Lamps =
    [
        LocalLight.Point(new(0, 2.4f, -5.6f), new Vector3(6, 4.2f, 2.4f), 6),
        LocalLight.Point(new(-1.2f, 2.6f, 1.5f), new Vector3(5, 4.4f, 3.6f), 9, shadows: true)
    ];
    private readonly DecalSet _grime = new(16), _steps = new(14), _chips = new(4), _wet = new(3);
    private int _drawn = -1;

    public Cellar()
    {
        var stone = new PbrMaterial(new(.3f, .27f, .24f, 1), 0, .8f);
        var flags = new PbrMaterial(new(.24f, .22f, .2f, 1), 0, .6f);
        var plaster = new PbrMaterial(new(.5f, .46f, .4f, 1), 0, .9f);
        var iron = new PbrMaterial(new(.12f, .12f, .13f, 1), .85f, .4f);

        _floor = Box("floor", flags, new(0, -.2f, 0), new(14, .4f, 11));
        _west = Box("wall-west", stone, new(-3.6f, 1.6f, -4), new(5.2f, 3.2f, .4f));
        _east = Box("wall-east", stone, new(3.6f, 1.6f, -4), new(5.2f, 3.2f, .4f));
        _panel = Box("panel", plaster, new(0, 1.6f, -4), new(2, 3.2f, .4f));
        // The pillar is turned 45 degrees so a corner faces the camera.
        _pillar = new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = stone },
            [new(CreateScale(.6f, 3.2f, .6f) * CreateRotationY(PI / 4) * CreateTranslation(2.5f, 1.6f, -1.2f), Vector4.One)])
        { Id = "pillar" };
        _room.AddRange([_floor, _west, _east, _pillar]);
        _room.Add(Box("wall-side", stone, new(-6.8f, 1.6f, 0), new(.4f, 3.2f, 11)));
        _room.Add(Box("pipe", iron, new(-1.5f, 2.9f, -3.6f), new(9, .12f, .12f)));
        _room.Add(Box("pipe-drop", iron, new(-3.1f, 2.6f, -3.6f), new(.1f, .5f, .1f)));
        // A lit storeroom behind the wall shows through the breach.
        _room.Add(Box("storeroom", plaster with { BaseColor = new(.7f, .6f, .45f, 1) }, new(0, 1.6f, -7), new(6, 3.2f, .4f)));
        _room.Add(Box("storeroom-floor", flags, new(0, -.2f, -5.5f), new(6, .4f, 3)));

        _scene.LocalLights = Lamps;
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        if (ProjectGame.Baked) (_standing, _breached) = (assets.BakedLight("standing"), assets.BakedLight("breached"));
        // The strikes and the breach are recorded once. ImpactEffects rebuilds them for whichever tick is drawn.
        foreach (var chip in Marks.Impacts)
            _impacts.Record(new((ulong)chip.Tick, chip.Tick / 60f, chip.Position, Vector3.UnitZ, Seed: (uint)chip.Tick), Looks.Strike);
        _impacts.Record(new(ProjectGame.Breach, ProjectGame.Breach / 60f, new(0, 1.3f, -3.8f), Vector3.UnitZ, Seed: 7), Looks.Collapse);

        Batch Box(string id, PbrMaterial material, Vector3 center, Vector3 size) =>
            new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = material },
                [new(CreateScale(size) * CreateTranslation(center), Vector4.One)]) { Id = id };
    }

    public IEnumerable<LightBake> Bakes() => [Bake("standing", [.. _room, _panel]), Bake("breached", _room)];

    private static LightBake Bake(string id, List<Batch> batches) => new LightBake(id)
    {
        Sun = Sun, LocalLights = Lamps, ProbeVolume = Inside, ProbeSpacing = 1.4f, Bounces = 16
    }.Add(batches, lightmap: false);

    /// <summary>Place every mark due by <paramref name="tick"/>. Drawing an earlier tick replays the schedule.</summary>
    private void Advance(int tick)
    {
        if (tick < _drawn)
        {
            foreach (var set in new[] { _grime, _steps, _chips, _wet }) set.Clear();
            _drawn = -1;
        }
        bool Due(int at) => at > _drawn && at <= tick;
        if (Due(0)) Grime();
        foreach (var step in Marks.Steps)
            if (Due(step.Tick))
                _steps.Add(_floor, new(step.Position, Vector3.UnitY, new(.16f, .34f, .2f), step.Angle), Looks.Footprint, step.Tick);
        foreach (var puddle in Marks.Puddles)
            if (Due(puddle.Tick))
                _wet.Add(_floor, new(puddle.Position, Vector3.UnitY, new Vector3(1.3f, 1, .3f) * puddle.Size, puddle.Angle), Looks.Puddle, puddle.Tick);
        // The wall breaks and takes its chips with it. The rebuilt panel starts clean.
        foreach (var chip in Marks.Impacts)
            if (Due(chip.Tick) && chip.Tick < ProjectGame.Breach) Chip(chip);
        if (Due(ProjectGame.Breach)) _chips.Remove("panel");
        foreach (var chip in Marks.Impacts)
            if (Due(chip.Tick) && chip.Tick >= ProjectGame.Rebuilt) Chip(chip);
        _drawn = tick;

        void Chip(Marks.Mark chip) =>
            _chips.Add(_panel, new(chip.Position, Vector3.UnitZ, new(chip.Size, chip.Size, .5f), chip.Angle), Looks.Chip, chip.Tick);
    }

    private void Grime()
    {
        // One box wraps the pillar's front corner. The two faces meet with no seam.
        _grime.Add(_pillar, new(new(2.5f, .45f, -1.2f + .3f * Sqrt(2)), Vector3.UnitZ, new(1.1f, .9f, 1.4f)), Looks.Grime, 0);
        // Boxes across the floor-wall corner. Place each on both surfaces so the mark bends over the corner.
        foreach (var (x, width) in new[] { (-4.8f, 1.8f), (-2.2f, 1.2f), (3.6f, 2.2f) })
        {
            var box = new DecalBox(new(x, 0, -3.8f), Vector3.Normalize(new(0, 1, 1)), new(width, .9f, .9f));
            _grime.Add(_floor, box, Looks.Grime, 0);
            _grime.Add(x < 0 ? _west : _east, box, Looks.Grime, 0);
        }
        // Soot above the pipe's drop.
        _grime.Add(_west, new(new(-3.1f, 2.2f, -3.8f), Vector3.UnitZ, new(.7f, 1.4f, .5f), PI), Looks.Grime, 0);
    }

    // Marks land on whole ticks. The camera, the debris and every fade follow the time between ticks.
    public Scene Draw(int tick, float time, float aspect)
    {
        Advance(tick);
        float t = time / (float)ProjectGame.Length, eased = t * t * (3 - 2 * t);
        var camera = CameraPose.Lerp(new(new(-4.6f, 2.3f, 6.4f), new(-.6f, .8f, -2.4f), 50 * PI / 180),
            new(new(3.4f, 1.9f, 5.6f), new(.3f, 1, -2.6f), 46 * PI / 180), eased);
        _scene.ViewProjection = camera.ViewProjection(aspect, .1f, 60);
        _scene.ClearColor = new(.02f, .02f, .025f, 1);
        float seconds = time / 60f;
        _scene.Lighting = new(Lighting.DirectionalShadow(new(0, 1, -2), Sun, 18), new(camera.Eye, seconds),
            new(Sun, 1.1f), default, new(0, 0, 0, 0));
        bool standing = ProjectGame.PanelStanding(tick);
        if (ProjectGame.Baked) _scene.BakedLight = standing ? _standing : _breached;
        else _scene.LiveLight = _light;
        var batches = _scene.Batches;
        batches.Clear();
        batches.AddRange(_room);
        if (standing) batches.Add(_panel);
        _scene.SortTransparent(camera.Eye);
        // Older marks draw first. Grime lies under footprints, footprints under puddles.
        _grime.Submit(_scene, time);
        _chips.Submit(_scene, time);
        _steps.Submit(_scene, time);
        _wet.Submit(_scene, time);
        _impacts.Advance(seconds);
        _impacts.Draw(_scene);
        return _scene;
    }
}
