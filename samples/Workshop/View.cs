using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    private View? _view;
    private Interface? _interface;

    private void ResetView() { }

    /// <summary>The probes stand just inside the walls.</summary>
    public static readonly BatchBounds Lit = new(new(Room.West + .2f, .22f, Room.North + .2f), new(Room.East - .2f, Room.Top - .22f, Room.South - .2f));

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        _view ??= new(_things);
        var pose = _camera.PoseAt(blend);
        // Leaving closes the eyes.
        float gone = _left == 0 ? 0 : Math.Clamp((float)(TickAt(blend) - _left - 25) / (Leaving - 45), 0, 1);
        var scene = _view.Draw(new(_things, Pose.Lerp(_lampBefore, _lampNow, blend), float.Lerp(_glowBefore, _glow, blend), float.Lerp(_dayBefore, _day, blend), Openness,
            pose, _camera.Shot, (float)(TickAt(blend) / TicksPerSecond), _music > 0 ? (float)(TickAt(blend) - _music) / TicksPerSecond : -1, gone, blend), aspect);
        if (_left == 0) (_interface ??= new()).Draw(scene, aspect, Prompt());
        return scene;
    }

    private (string? Use, string? Act) Prompt()
    {
        if (Holding is { } held)
            return (AtHome(held) ? held.Board >= 0 ? "Put the board back" : $"Hang up the {held.Title}" : $"Put down the {held.Title}", held.Strikes ? "Strike" : "Toss");
        return _aimed switch
        {
            LampThing => (_lit ? "Turn the lamp off" : "Turn the lamp on", "Push"),
            BoxThing => ("Wind the music box", null),
            DoorThing => ("Leave", null),
            >= 0 when _things[_aimed] is { } thing => thing.Board >= 0 && thing.Status == Status.Fixed ? ("Nailed. A hammer would loosen it", null)
                : ($"Take the {thing.Title}", thing.Status == Status.Fixed ? null : "Push"),
            _ => (null, null)
        };
    }
}

/// <summary>What the picture depends on at one moment.</summary>
internal readonly record struct Shown(Thing[] Things, Pose Lamp, float Glow, float Day, float Open, CameraPose Camera, int Shot, float Seconds, float Music, float Gone, float Blend);

internal sealed class View
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(.42f, .6f, -.72f));
    // The lamp's own shadows are the subject here, so they get the finest tile.
    private readonly Scene _scene = new() { LocalShadowSize = 512 };
    private readonly List<Batch> _still = [];
    private readonly (Mesh Mesh, DynamicInstances Place)[][] _moving;
    private readonly Mesh _shade, _inner, _bulb, _innerOff, _bulbOff, _drum;
    private readonly Mesh _cord;
    private readonly DynamicInstances _lamp = new(1), _rope = new(1), _turning = new(1);
    private readonly LiveLight _light = new(ProjectGame.Lit, .82f) { Reach = 9 };
    private readonly ReflectionProbe _inside;

    public View(Thing[] things)
    {
        string Scan(Thing thing) => thing.Name switch { "small-hammer" => "mallet", "oil-can" => "oilcan", var name => name };
        Scenes.Prepare(Interior.Names.Concat(things.Where(t => t.Board < 0).Select(Scan)));
        var m = new Carpenter(5);
        Interior.Build(m);
        // The live light needs the large shapes, not every chip in them, and only the ones around the room.
        _light.Add(m.Plain());
        Yard.Build(m);
        _light.Add(m.Plain());
        m.Submit(_still);
        Interior.Place(_still);
        _still.Add(Yard.Sky(Sun));

        foreach (var batch in _still)
            if (batch.Id is "drawers" or "shelves" or "crate") _light.Add(batch);
        _moving = new (Mesh, DynamicInstances)[things.Length][];
        for (int i = 0; i < things.Length; i++)
        {
            var place = new DynamicInstances(1);
            if (things[i].Board >= 0)
            {
                var (wood, nails, plain) = Interior.Plank(m, things[i].Board);
                _moving[i] = [(wood, place), (nails, place)];
                _light.Add(place.Bind(plain));
                continue;
            }
            _moving[i] = [.. Scenes.Load(Scan(things[i])).Select(mesh => (mesh, place))];
        }

        // Dark green enamel outside and white inside. The rope ends at the ring on the cap.
        var green = Carpenter.Tone(0x24483c);
        m.Turn(Stuff.Enamel, default, 40, green, false, (.176f, -.062f), (.1795f, -.0605f), (.1795f, -.0565f), (.174f, -.054f), (.172f, -.05f), (.158f, -.021f), (.14f, .0f), (.114f, .025f), (.085f, .045f), (.055f, .058f), (.0525f, .062f), (.0525f, .067f), (.047f, .069f), (.046f, .098f), (.049f, .1f), (.049f, .104f), (.03f, .112f), (.012f, .1145f), (.012f, .12f), (.001f, .121f));
        _shade = m.Single(Stuff.Enamel);
        _light.Add(_lamp.Bind(_shade), Carpenter.Tone(0x24483c));
        m.Turn(Stuff.Glass, default, 40, new(.86f, .84f, .78f), false, (.01f, .05f), (.045f, .05f), (.083f, .036f), (.137f, -.006f), (.168f, -.053f), (.176f, -.062f));
        var inner = m.Single(Stuff.Glass);
        _innerOff = inner;
        _inner = new(inner.Vertices, inner.Indices) { Material = new(new(0, 0, 0, 1), 0, .9f, new Vector3(1, .74f, .46f) * 1.6f) };
        m.Turn(Stuff.Glass, new(0, -.012f, 0), 16, new(.9f, .88f, .82f), false, (.004f, -.036f), (.02f, -.031f), (.032f, -.016f), (.034f, 0), (.028f, .018f), (.014f, .035f), (.012f, .055f));
        _bulbOff = m.Single(Stuff.Glass);
        _bulb = new(_bulbOff.Vertices, _bulbOff.Indices) { Material = new(new(0, 0, 0, 1), 0, .9f, new Vector3(1, .72f, .42f) * 14) };
        m.Beam(Stuff.Cord, default, Vector3.UnitY, .008f, .008f, new(.05f, .045f, .04f));
        _cord = m.Single(Stuff.Cord);
        // The music box's drum, along X, with its pins.
        for (int i = 0; i < 12; i++)
        {
            float a = i * Tau / 12, b = (i + 1) * Tau / 12;
            Vector3 P(float x, float t) => new(x, Sin(t) * .021f, Cos(t) * .021f);
            m.Quad(Stuff.Brass, P(-.055f, a), P(.055f, a), P(.055f, b), P(-.055f, b), new(0, Sin((a + b) / 2), Cos((a + b) / 2)), Carpenter.Tone(0xd9b15c));
        }
        for (int i = 0; i < 70; i++)
        {
            float a = i * 2.39996f, x = -.05f + .1f * (i * .7548777f % 1);
            var n = new Vector3(0, Sin(a), Cos(a));
            m.Beam(Stuff.Brass, new Vector3(x, 0, 0) + n * .019f, new Vector3(x, 0, 0) + n * .0245f, .0016f, .0016f, Carpenter.Tone(0xf0d080), 0, Vector3.UnitX);
        }
        _drum = m.Single(Stuff.Brass);

        m.Turn(Stuff.Glass, default, 24, Vector3.One, false, (.02f, -.052f), (.043f, -.034f), (.055f, 0), (.043f, .034f), (.02f, .051f), (.003f, .055f));
        var globe = m.Single(Stuff.Glass);
        _still.Add(new(new(globe.Vertices, globe.Indices) { Material = new(new(0, 0, 0, 1), 0, .9f, new Vector3(1, .74f, .46f) * 1.5f) },
            [new(CreateTranslation(Interior.Sconce), Vector4.One)]) { Passes = RenderPass.Color, Id = "sconce" });

        var sky = Yard.Bake(n => Yard.Around(n, Sun));
        // A room of pale brick and dark timber with one lamp. It only feeds the reflections.
        var room = Yard.Bake(n =>
        {
            var wall = n.Y > .55f ? new Vector3(.05f, .036f, .024f) : n.Y < -.4f ? new Vector3(.06f, .042f, .028f) : new Vector3(.11f, .088f, .062f);
            float bulb = Pow(MathF.Max(0, Vector3.Dot(n, Vector3.Normalize(new(-.75f, .28f, -.15f)))), 90);
            return wall + new Vector3(3, 2.1f, 1.2f) * bulb;
        });
        _scene.Environment = new(sky, Intensity: 1.7f);
        _inside = new(room, new(0, 1.4f, 0), new(Room.East + .2f, 1.7f, Room.South + .25f), .3f);
        _scene.ReflectionProbes.Add(_inside);
        _scene.LiveLight = _light;
    }

    public Scene Draw(in Shown now, float aspect)
    {
        var eye = now.Camera.Eye;
        _scene.ViewProjection = now.Camera.ViewProjection(aspect, .04f, 300);
        _scene.CameraShot = now.Shot;
        _scene.Lighting = new(Lighting.DirectionalShadow(default, Sun, 30), new(eye, now.Seconds), new(Sun, 1), default, default);
        _scene.SunLight = new Vector3(1, .87f, .68f) * 2.2f;
        _scene.SunShadows = new() { Cascades = 3, Distance = 22, Resolution = 2048, Softness = .035f, ContactLength = .12f, CasterReach = 25 };
        _scene.HdrExposure = float.Lerp(2.15f, -.55f, now.Day) - 9 * now.Gone * now.Gone;
        _scene.Grading = new(.02f, 0, 1.03f, 1);
        _scene.AmbientOcclusion = new(.35f, 1) { HalfResolution = true };
        _scene.Bloom = new(1.8f, .3f, .6f);
        _scene.Temporal = new(.9f);
        _scene.ClearColor = new(.3f, .36f, .42f, 1);
        _scene.ReflectionProbes[0] = _inside with { Intensity = MathF.Max(.05f, .85f * now.Glow + 1.6f * now.Open) };
        // Fine dust hangs in the room. It shows the sun in the gaps between the boards.
        _scene.Atmosphere = new()
        {
            Density = .0015f, Falloff = .05f, Ambient = new(.05f, .06f, .075f), SunIntensity = .8f, LocalLights = .5f, Distance = 24, Anisotropy = .55f, HalfResolution = true,
            Volumes = [FogVolume.Box(new(0, 1.4f, -.1f), new(3.05f, 1.45f, 2.5f), .02f, new(.95f, .9f, .82f), .1f) with { Billows = .5f, Drift = new(.02f, .015f, .03f) }]
        };

        // The bulb sits in the shade, which keeps its light off the ceiling.
        var lamp = now.Lamp.Matrix;
        var bulb = Vector3.Transform(new(0, -.025f, 0), lamp);
        var warm = new Vector3(1, .73f, .47f) * now.Glow;
        var globe = LocalLight.Point(Interior.Sconce, new Vector3(1, .74f, .46f) * .42f, 4.5f);
        _scene.LocalLights = now.Glow < .01f ? [globe] :
        [
            globe, LocalLight.Point(bulb, warm * 2.6f, 8, shadows: true) with { Scatter = .6f }
        ];

        // Eyes adapt to what the hands hold. A weak light at the eye stands in for that, and reaches no wall.
        _scene.LocalLights = [.. _scene.LocalLights, LocalLight.Point(eye + new Vector3(0, .12f, 0), new Vector3(1, .95f, .88f) * (.04f + 1.1f * now.Day), .8f)];

        var batches = _scene.Batches;
        batches.Clear();
        batches.AddRange(_still);
        for (int i = 0; i < _moving.Length; i++)
        {
            var thing = now.Things[i];
            foreach (var (mesh, place) in _moving[i])
            {
                place[0] = new(Pose.Lerp(thing.Before, thing.Now, now.Blend).Matrix, Vector4.One);
                batches.Add(place.Bind(mesh) with { Id = thing.Name });
            }
        }
        _lamp[0] = new(lamp, Vector4.One);
        batches.Add(_lamp.Bind(_shade) with { Id = "lamp" });
        bool on = now.Glow > .5f;
        batches.Add(_lamp.Bind(on ? _inner : _innerOff, RenderPass.Color) with { Id = "lamp" });
        batches.Add(_lamp.Bind(on ? _bulb : _bulbOff, RenderPass.Color) with { Id = "lamp" });
        // The cord is a unit beam stretched from the cap to the hook.
        var foot = Vector3.Transform(new(0, .1f, 0), lamp);
        var y = Room.Hook - foot;
        var x = Vector3.Normalize(Vector3.Cross(y, Vector3.UnitZ));
        var z = Vector3.Normalize(Vector3.Cross(x, y));
        _rope[0] = new(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, foot.X, foot.Y, foot.Z, 1), Vector4.One);
        batches.Add(_rope.Bind(_cord) with { Id = "lamp" });
        _turning[0] = new(CreateRotationX(now.Music < 0 ? 0 : now.Music * Tau / Sounds.MelodySeconds) * Interior.Drum, Vector4.One);
        batches.Add(_turning.Bind(_drum, RenderPass.Color) with { Id = "music-box" });
        return _scene;
    }
}

/// <summary>A dot in the middle and what the hands can do there.</summary>
internal sealed class Interface
{
    private readonly Hud _hud = new();
    private readonly Typeface _face = new(Assets.Load(typeof(ProjectGame).Assembly).Font("ui"));
    private readonly Dictionary<string, TextLayout> _words = [];

    private TextLayout Words(string text, bool dark = false)
    {
        if (_words.TryGetValue(text + dark, out var ready)) return ready;
        return _words[text + dark] = TextLayout.Create(text, new(_face, dark ? 5 : 6) { Color = dark ? new(.1f, .09f, .08f, 1) : new(.97f, .95f, .9f, 1), Weight = dark ? 700 : 500 });
    }

    public void Draw(Scene scene, float aspect, (string? Use, string? Act) prompt)
    {
        _hud.Begin(aspect);
        float middle = _hud.Width / 2, center = _hud.Height / 2;
        _hud.Panel(new(middle - 1.25f, center - 1.25f, 2.5f, 2.5f), new(new(1, .98f, .94f, prompt.Use == null ? .4f : .85f), Radius: 1.25f));
        float y = _hud.Height * .88f;
        bool can = prompt.Use?.StartsWith("Nailed") != true;
        var rows = new List<(string Key, string Text)>();
        if (prompt.Use != null) rows.Add((can ? "F" : "", prompt.Use));
        if (prompt.Act != null) rows.Add(("Click", prompt.Act));
        float width = -6;
        foreach (var (key, text) in rows) width += Words(text).Width + (key == "" ? 10 : Words(key, true).Width + 18) + 6;
        float x = middle - width / 2;
        foreach (var (key, text) in rows)
        {
            var words = Words(text);
            float cap = key == "" ? 0 : Words(key, true).Width + 6, wide = words.Width + (key == "" ? 10 : cap + 12);
            _hud.Panel(new(x, y, wide, 12), new(new(.03f, .028f, .025f, .6f), Radius: 3.5f));
            if (key != "")
            {
                _hud.Panel(new(x + 3, y + 2, cap, 8), new(new(.95f, .9f, .8f, .95f), Radius: 2));
                var letter = Words(key, true);
                _hud.Text(letter, x + 3 + (cap - letter.Width) / 2, y + 6 - letter.Height / 2);
            }
            _hud.Text(words, x + (key == "" ? 5 : cap + 7), y + 6 - words.Height / 2);
            x += wide + 6;
        }
        _hud.AppendTo(scene);
    }
}
