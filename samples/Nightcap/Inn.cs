using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the bar room on a stormy night, the innkeeper behind the counter, and everything that is said.</summary>
internal sealed class Inn
{
    internal static readonly Vector3 Head = new(0, 1.45f, .1f), Eye = new(0, 1.65f, 2), Counter = new(0, 1, .5f), Wireless = new(.62f, 1.12f, .36f),
        Soup = new(.2f, 1.005f, .6f), Lantern = new(-.83f, 1.36f, -.93f), Hearth = new(2.1f, .5f, 1.1f);
    private static readonly Vector3 Candle = new(-.45f, 1.005f, .5f), Rack = new(-.3f, 1.62f, -1.06f), Moon = Vector3.Normalize(new(-.5f, .6f, .62f));
    private const float Wall = -1.1f;

    private readonly Scene _scene = new() { ClearColor = new(.004f, .006f, .012f, 1) };
    private readonly SkinPose _pose = ProjectGame.Rig.CreatePose(SkinningMode.Gpu);
    private readonly Bone[] _bones = [.. ProjectGame.Rig.Bones];
    private readonly float[] _shapes = new float[ProjectGame.Rig.Morphs.Count];
    private readonly Hud _hud = new(640, 360);
    private readonly TextStyle _style;
    private readonly DialogueView _talk;
    private readonly SubtitleView _subtitles;
    private readonly int _fixed;
    private readonly Mesh _flame = Lathe([(0, 0), (.007f, .006f), (.009f, .014f), (.006f, .027f), (0, .045f)], _ => new(1, 1, 1, 1), 1, new Vector3(9, 4.4f, 1.3f));
    private readonly Mesh _glow = Lathe([(0, 0), (.05f, .004f), (.058f, .06f), (.05f, .115f), (0, .12f)], _ => new(1, .8f, .5f, 1), 1, new Vector3(5.5f, 2.9f, 1));
    private readonly Mesh _coin = Lathe([(0, 0), (.016f, 0), (.0165f, .0006f), (.0165f, .0024f), (.016f, .003f), (.0125f, .003f), (.012f, .0024f), (0, .0024f)], _ => Rgb(.86f, .85f, .82f), .3f, metal: 1);
    private readonly Mesh _key = Key();
    private readonly Mesh _bowl = Lathe([(0, 0), (.04f, 0), (.042f, .008f), (.07f, .03f), (.085f, .06f), (.088f, .062f), (.083f, .06f), (.075f, .045f)], y => y > .055f ? Rgb(.35f, .5f, .55f) : Rgb(.75f, .68f, .56f), .35f);
    private readonly Mesh _broth = Lathe([(.0785f, .05f), (.04f, .0505f), (0, .0505f)], _ => Rgb(.82f, .55f, .26f), .12f);
    private readonly Mesh _drop = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new(Vector4.One, 0, .4f, new(.05f, .075f, .1f)) };
    private readonly Mesh _dial = Lathe([(0, 0), (.055f, 0), (.055f, .004f), (0, .004f)], _ => new(1, .9f, .6f, 1), .5f, new Vector3(1.6f, 1, .35f));
    private static readonly ParticleEffect Vapor = new()
    {
        Capacity = 40, Rate = 7, Lifetime = new(.9f, 1.6f), Shape = ParticleShape.Disc, ShapeSize = new(.045f), Spread = .15f, Speed = new(.04f, .1f), Gravity = new(0, .02f, 0),
        Drag = .5f, Size = new(.035f, .06f), SizeCurve = new(.5f, 1, 1.5f, 2), Opacity = new(0, .13f, .08f, 0), StartColor = new(.8f, .75f, .7f), EndColor = new(.7f, .7f, .7f),
        Look = ParticleLook.Puff, Erosion = .8f, Billows = 2
    };
    private VisualEmitter? _steam;
    private int _steamAt = -1;

    public Inn()
    {
        _style = new(new Typeface(new FontFamily(ProjectGame.Files.Font("body"))), 13) { Color = new(1, .97f, .9f, 1), Weight = 600 };
        _talk = new(_style) { MaxWidth = .74f, Margin = 24, Background = new(new(.05f, .032f, .024f, 1), new(.72f, .5f, .26f, .8f), .8f, 5) };
        _subtitles = new(_style) { Margin = 30 };
        Room();
        _fixed = _scene.Batches.Count;
        _scene.Environment = new(Surroundings(), 0, .42f);
        _scene.AmbientOcclusion = new() { Radius = .08f };
        _scene.Temporal = new();
        _scene.Bloom = new Bloom(Threshold: 1.2f, Intensity: .3f);
        _scene.HdrExposure = 0;
    }

    private static Vector4 Rgb(float r, float g, float b) => Puppet.Rgb(r, g, b);

    /// <summary>Oda: Footlight's puppet with gray hair in a bun, a shawl, and arms that rest on the counter.</summary>
    internal static SkinnedModel Innkeeper()
    {
        Vector4 hair = Rgb(.66f, .63f, .6f), wool = Rgb(.5f, .2f, .22f), skin = Rgb(.86f, .62f, .5f);
        var parts = new List<SkinPart>();
        // The hair is a cap of strands that lifts off the forehead, and a bun behind.
        var crown = new List<(Vector3, float, float, Vector4)>();
        for (int i = 0; i <= 30; i++)
        {
            float t = i / 30f * PI / 2;
            crown.Add((new(0, .168f + .092f * Sin(t), -.018f - .006f * Sin(t)), .0965f * Cos(t) + .0005f, .108f * Cos(t) + .0005f, hair));
        }
        var strands = Puppet.Turned(crown, .7f, .005f, 90);
        var tilt = CreateRotationX(-.52f, new(0, .2f, 0));
        for (int i = 0; i < strands.Vertices.Length; i++)
            strands.Vertices[i] = strands.Vertices[i] with { Position = Vector3.Transform(strands.Vertices[i].Position, tilt), Normal = Vector3.TransformNormal(strands.Vertices[i].Normal, tilt) };
        parts.Add(SkinPart.Rigid("hair", strands, Puppet.Head));
        parts.Add(SkinPart.Rigid("bun", Puppet.Ball(new(0, .262f, -.062f), new(.045f, .04f, .042f), hair, .75f), Puppet.Head));
        foreach (int side in new[] { 1, -1 })
        {
            string name = side > 0 ? "left" : "right";
            parts.Add(SkinPart.Rigid($"{name} earring", Puppet.Ball(new(side * .1f, .094f, -.002f), new(.006f, .006f, .006f), Rgb(.9f, .66f, .25f), .25f), Puppet.Head));
            Vector3[] arm = [new(side * .06f, .035f, -.01f), new(side * .165f, .015f, .0f), new(side * .225f, -.055f, .1f), new(side * .185f, -.075f, .235f), new(side * .12f, -.082f, .345f)];
            parts.Add(SkinPart.Rigid($"{name} sleeve", Tube(arm, t => .046f - .012f * t + .0025f * Sin(t * 60) * t, _ => wool, .95f), Puppet.Chest));
            parts.Add(SkinPart.Rigid($"{name} hand", Puppet.Ball(new(side * .095f, -.087f, .372f), new(.036f, .025f, .034f), skin, .55f), Puppet.Chest));
            parts.Add(SkinPart.Rigid($"{name} thumb", Puppet.Ball(new(side * .072f, -.078f, .352f), new(.013f, .013f, .024f), skin, .55f), Puppet.Chest));
        }
        return Puppet.Build(new() { Cap = false, Hair = hair, Jumper = wool, Iris = Rgb(.42f, .5f, .3f) }, [.. parts]);
    }

    public Scene Draw(ProjectGame game, float aspect, float blend)
    {
        float seconds = (float)game.Seconds(blend);
        var look = game.Look(blend);
        var glance = game.Glance(blend);
        _scene.Batches.RemoveRange(_fixed, _scene.Batches.Count - _fixed);

        // The text box takes the lower part, so the camera aims below the face.
        float near = look.Z * look.Z * (3 - 2 * look.Z);
        var eye = new Vector3(.05f * Sin(seconds * .23f) - .04f, 1.68f - .06f * near + .008f * Sin(seconds * .4f), 2.2f - .6f * near);
        var aim = new Vector3(.02f, 1.15f + .04f * near, 0) + new Vector3(glance.X, glance.Y, 0) * 1.4f;
        var camera = new CameraPose(eye, aim, .62f);
        _scene.ViewProjection = camera.ViewProjection(aspect, .05f, 14);
        // Lightning, now and then, for a tenth of a second.
        float storm = seconds % 13.7f - 7.1f, flash = storm is > 0 and < .35f ? Exp(-storm * 14) + .6f * Exp(-Abs(storm - .16f) * 40) : 0;
        _scene.SunLight = new Vector3(.1f, .15f, .26f) * (1 + 22 * flash);
        _scene.Lighting = new(Lighting.DirectionalShadow(new(0, 1.3f, 0), Moon, 1.6f), new(eye, seconds), new(Moon, 1), default, default);
        _scene.DepthOfField = new(Vector3.Distance(eye, new(0, 1.45f, .08f)), .35f, .005f);

        float flicker = Flicker(seconds, 1), blaze = Flicker(seconds * .8f, 2), lit = look.W;
        var lights = new List<LocalLight>
        {
            LocalLight.Point(Candle + new Vector3(0, .2f, .06f), new Vector3(1, .56f, .24f) * .36f * flicker, 3.5f, shadows: true),
            LocalLight.Spot(Hearth + new Vector3(-.2f, 1.35f, .5f), new Vector3(1, .5f, .2f) * 3.6f * blaze, 6, Vector3.Normalize(new(-1.9f, -.15f, -1.35f)), .5f, .85f, shadows: true),
            LocalLight.Spot(new(-.7f, 2.2f, -.7f), new Vector3(.4f, .58f, 1) * .75f, 3, Vector3.Normalize(new(.7f, -.7f, .62f)), .4f, .7f),
            LocalLight.Point(new(.75f, 2.12f, -.6f), new Vector3(1, .6f, .28f) * .3f, 2.4f),
        };
        if (lit > .01f) lights.Add(LocalLight.Point(Lantern + new Vector3(0, .1f, .14f), new Vector3(1, .6f, .25f) * .55f * lit * Flicker(seconds, 3), 3));
        _scene.LocalLights = [.. lights];

        Add(_flame, CreateScale(1, .9f + .2f * flicker, 1) * CreateRotationZ(.12f * (flicker - 1)) * CreateTranslation(Candle + new Vector3(0, .133f, 0)));
        if (lit > .01f) Add(_glow, CreateScale(lit) * CreateTranslation(Lantern + new Vector3(0, .03f, 0)));
        Weather(seconds, flash);
        Props(game, blend);
        if (game.OnAir) Add(_dial, CreateRotationX(PI / 2) * CreateRotationY(-.42f) * CreateTranslation(Wireless + Vector3.Transform(new(.075f, .022f, .072f), CreateRotationY(-.42f))));

        Pose(game, look, seconds, blend);
        _pose.AddTo(_scene, Identity, Vector4.One);
        if (_steam is not null)
        {
            _steam.Advance(seconds);
            _steam.Draw(_scene);
        }
        _scene.SortTransparent(eye);
        Words(game, aspect, blend);
        return _scene;
    }

    private void Add(Mesh mesh, Matrix4x4 at) => _scene.Batches.Add(new(mesh, [new(at, Vector4.One)]));

    private static float Flicker(float seconds, uint seed) => .9f + .28f * SeededNoise.Fractal(new Vector2(seconds * 4.5f, seed * 17), 3, seed);

    private void Pose(ProjectGame game, Vector4 look, float seconds, float blend)
    {
        // She nods along with her own words, a little.
        float speaking = game.Talk.Line is { Speaker: "oda" } && game.Talk.Age < 150 ? 1 : 0, beat = speaking * Sin(seconds * 5.3f) * Min(1, game.Talk.Age / 20f) * Clamp((150 - game.Talk.Age) / 40f);
        Quaternion Turn(float nod, float turn, float tilt) => Quaternion.CreateFromYawPitchRoll(turn * PI / 180, nod * PI / 180, -tilt * PI / 180);
        float nod = look.Y + 1.6f * beat + .8f * Sin(seconds * 1.9f), turn = look.X + .9f * Sin(seconds * 1.3f), tilt = 2.5f * Sin(seconds * .37f) + .8f * beat;
        void Set(int bone, Quaternion rotation) => _bones[bone] = ProjectGame.Rig.Bones[bone] with { Rotation = rotation };
        Set(Puppet.Chest, Turn(.8f * Sin(seconds * 1.6f), turn * .12f, .6f * Sin(seconds * .7f)));
        Set(Puppet.Neck, Turn(nod * .35f, turn * .3f, tilt * .35f));
        Set(Puppet.Head, Turn(nod * .65f, turn * .55f, tilt * .65f));
        // Both eyes turn in a little toward the listener.
        Set(Puppet.EyeL, Turn(-1, turn * .2f - 1.5f, 0));
        Set(Puppet.EyeR, Turn(-1, turn * .2f + 1.5f, 0));
        game.Expression(_shapes, blend);
        _pose.SetLocal(_bones, _shapes);
    }

    private static float Clamp(float x) => Math.Clamp(x, 0, 1);

    private void Weather(float seconds, float flash)
    {
        var drops = new Instance[70];
        for (int i = 0; i < drops.Length; i++)
        {
            float speed = 2.6f + SeededNoise.At(i, 1), fall = (seconds * speed / 1.1f + SeededNoise.At(i, 2)) % 1, x = -1.3f + .95f * SeededNoise.At(i, 3 + (int)(seconds * speed / 1.1f + SeededNoise.At(i, 2)));
            drops[i] = new(CreateScale(.0022f, .05f + .05f * SeededNoise.At(i, 4), .002f) * CreateRotationZ(-.16f) * CreateTranslation(x - .16f * fall, 2.2f - 1.05f * fall, Wall - .12f), new(new Vector3(.6f, .75f, 1) * (1 + 20 * flash), 1));
        }
        _scene.Batches.Add(new(_drop, drops));
    }

    private void Props(ProjectGame game, float blend)
    {
        for (int i = 0; i < game.Rooms; i++) Add(_key, CreateScale(.8f) * CreateRotationX(PI / 2) * CreateTranslation(Rack + new Vector3(-.09f + .09f * i, -.012f, .024f)));
        for (int i = 0; i < game.Coins; i++) Add(_coin, CreateRotationY(i) * CreateTranslation(-.1f + .043f * i, 1.001f, .63f + .008f * i));
        if (game.KeyAt > 0)
        {
            // It slides over the counter to the traveller.
            float t = Easing.Smooth(Clamp((float)(game.Seconds(blend) - game.KeyAt / 60f) / .6f));
            Add(_key, CreateRotationY(.5f + .7f * t) * CreateTranslation(Vector3.Lerp(new(.09f, 1.007f, .44f), new(.02f, 1.007f, .66f), t)));
        }
        if (game.SoupAt == 0)
        {
            _steam = null;
            _steamAt = -1;
            return;
        }
        float served = Easing.Smooth(Clamp((float)(game.Seconds(blend) - game.SoupAt / 60f) / .5f));
        var bowl = CreateTranslation(Vector3.Lerp(Soup + new Vector3(-.03f, 0, -.16f), Soup, served));
        Add(_bowl, bowl);
        Add(_broth, bowl);
        if (_steamAt == game.SoupAt) return;
        var vapor = new VisualEffect { Layers = [new(Vapor)] };
        _steam = new(vapor, 3, Soup + new Vector3(0, .06f, 0), game.SoupAt / 60f + .3f);
        _steamAt = game.SoupAt;
    }

    private void Words(ProjectGame game, float aspect, float blend)
    {
        var texts = game.Texts;
        _hud.Begin(aspect);
        _talk.Settings = _subtitles.Settings = game.Reading;
        _talk.Draw(_hud, game.Talk, texts, blend);
        _subtitles.Clear();
        if (game.OnAir) _subtitles.Add(ProjectGame.Harbour, game.AirSeconds(blend), texts);
        _subtitles.Draw(_hud);

        // The reader's settings on top, and the one button that matters below.
        var small = _style with { Size = 7.5f, Color = new(1, .95f, .85f, .72f) };
        string On(bool on) => texts.Get(on ? "ui.on" : "ui.off");
        (string Key, string Text)[] settings = [("Tab", $"{texts.Get("ui.language")}: {texts.Name}"), ("R", $"{texts.Get("ui.size")}: {Round(game.Reading.Size * 100)} %"),
            ("V", $"{texts.Get("ui.box")}: {Round(game.Reading.Background * 100)} %"), ("C", $"{texts.Get("ui.names")}: {On(game.Reading.Speakers)}")];
        _hud.Fill(new(0, 0, _hud.Width, 28), new(.02f, .014f, .012f, .55f));
        float x = 14;
        foreach (var (key, text) in settings) x = Hint(x, 9, key, text, small) + 12;
        if (game.Talk.Talking)
        {
            bool choice = game.Talk.Options.Count > 0;
            Hint(_talk.Box.X + 3, _hud.Height - 17, choice ? "W/S, F" : "F", texts.Get(choice ? "ui.choose" : "ui.next"), small);
        }
        if (game.Over(blend) is > 0 and var over)
        {
            _hud.Fill(new(0, 0, _hud.Width, _hud.Height), new(.01f, .008f, .012f, Easing.Smooth(Clamp((over - 130) / 80))));
            string ending = texts.Get(game.Bed switch { 1 => "end.room", 2 => "end.hearth", _ => "end.out" });
            var title = TextLayout.Fit([new(ending)], _style with { Size = 22, Color = new(1, .86f, .6f, Easing.Smooth(Clamp((over - 190) / 50))), Align = TextAlign.Center }, _hud.Width * .8f, 60);
            _hud.Text(title, _hud.Width * .1f, (_hud.Height - title.Height) / 2);
        }
        _hud.AppendTo(_scene);
    }

    private float Hint(float x, float y, string key, string text, TextStyle style)
    {
        var name = TextLayout.Create(key, style with { Color = new(1, .82f, .45f, 1) });
        _hud.Panel(new(x, y - 2, name.Width + 7, name.Height + 4), new(new(0, 0, 0, .45f), new(1, .82f, .45f, .5f), .5f, 2));
        _hud.Text(name, x + 3.5f, y);
        return x + name.Width + 11 + _hud.Text(x + name.Width + 11, y, text, style).Width;
    }

    // Everything that never moves.
    private void Room()
    {
        void Fixed(Mesh mesh, Matrix4x4? at = null) => _scene.Add(Geometry.RemoveDegenerateTriangles(mesh), at ?? Identity, Vector4.One);
        void Box(Vector3 center, Vector3 size, Vector4 color, float grain = .3f, uint seed = 1, float rough = .7f) => Fixed(Board(size, color, grain, seed, rough), CreateTranslation(center));
        Vector4 oak = Rgb(.46f, .29f, .17f), dark = Rgb(.27f, .17f, .11f), plaster = Rgb(.5f, .42f, .33f);

        // Counter: a thick top of three boards over a panelled front.
        for (int i = 0; i < 3; i++) Box(new(0, .97f, .34f + .17f * i), new(3.2f, .06f, .167f), oak, .5f, (uint)(10 + i), .42f);
        Box(new(0, .45f, .7f), new(3.2f, .9f, .04f), dark, .4f, 20);
        // The back wall leaves a hole for the window.
        for (int i = 0; i < 24; i++)
        {
            float x = -2.1f + .18f * i;
            bool window = x is > -1.32f and < -.42f;
            var tone = dark * (.8f + .5f * SeededNoise.At(i, 5));
            if (!window) Box(new(x, 1.4f, Wall - .03f), new(.1799f, 2.8f, .04f), tone, .5f, (uint)(30 + i));
            else
            {
                Box(new(x, .62f, Wall - .03f), new(.1799f, 1.24f, .04f), tone, .5f, (uint)(30 + i));
                Box(new(x, 2.5f, Wall - .03f), new(.1799f, .8f, .04f), tone, .5f, (uint)(60 + i));
            }
        }
        // Window: night outside, a frame with a cross, and a deep sill for the lantern.
        Fixed(Night(), CreateTranslation(-.87f, 1.68f, Wall - .3f));
        foreach (float x in new[] { -1.35f, -.87f, -.39f }) Box(new(x, 1.68f, Wall), new(x == -.87f ? .025f : .06f, .92f, .05f), oak, .4f, 90);
        foreach (float y in new[] { 1.72f, 2.13f }) Box(new(-.87f, y, Wall), new(1, y > 2 ? .06f : .025f, .05f), oak, .4f, 91);
        Box(new(-.87f, 1.235f, Wall + .1f), new(1.1f, .05f, .26f), oak, .4f, 92);
        Fixed(Post(Lantern, dark));
        // Beams.
        Box(new(0, 2.5f, -.3f), new(4.4f, .2f, .2f), dark, .6f, 95);
        Box(new(1.62f, 1.4f, -.98f), new(.16f, 2.8f, .16f), dark, .6f, 96);

        // Shelves with bottles, jugs and mugs.
        for (int row = 0; row < 3; row++)
        {
            float y = 1.18f + .36f * row;
            Box(new(.86f, y, Wall + .13f), new(1.3f, .03f, .24f), oak, .5f, (uint)(100 + row));
            for (int i = 0; i < 9; i++)
            {
                uint seed = (uint)(row * 20 + i);
                float x = .29f + .142f * i + .02f * SeededNoise.At((int)seed, 1), z = Wall + .13f + .05f * (SeededNoise.At((int)seed, 2) - .5f);
                if (SeededNoise.At((int)seed, 3) < .12f) continue;
                Fixed(Vessel((int)(SeededNoise.At((int)seed, 4) * 3), seed), CreateTranslation(x, y + .015f, z));
            }
        }
        // Rack of keys.
        Box(Rack, new(.34f, .09f, .02f), oak, .5f, 120);
        for (int i = 0; i < 3; i++) Fixed(Puppet.Ball(default, new(.006f, .006f, .02f), Rgb(.8f, .6f, .25f), .3f), CreateTranslation(Rack + new Vector3(-.09f + .09f * i, .012f, .02f)));

        // Candle in a dish.
        Fixed(Lathe([(0, 0), (.05f, 0), (.062f, .012f), (.06f, .014f), (.03f, .006f), (.022f, .006f), (.021f, .115f), (.017f, .122f), (.004f, .118f), (0, .118f)],
            y => y < .02f ? Rgb(.6f, .45f, .22f) : Rgb(.95f, .88f, .72f), .45f), CreateTranslation(Candle));
        Fixed(Lathe([(.0015f, 0), (.0015f, .02f), (0, .021f)], _ => Rgb(.1f, .08f, .07f), .9f), CreateTranslation(Candle + new Vector3(0, .116f, 0)));

        // The wireless: a walnut box, a cloth grille and two knobs.
        var set = CreateRotationY(-.42f) * CreateTranslation(Wireless);
        Fixed(Board(new(.3f, .22f, .13f), Rgb(.42f, .22f, .12f), .6f, 130, .3f), set);
        Fixed(Board(new(.12f, .16f, .006f), Rgb(.72f, .6f, .4f), .8f, 131, .95f), CreateTranslation(-.07f, .005f, .066f) * set);
        Fixed(Lathe([(0, 0), (.06f, 0), (.06f, .003f), (0, .003f)], _ => Rgb(.5f, .42f, .28f), .4f), CreateRotationX(PI / 2) * CreateTranslation(.075f, .022f, .067f) * set);
        foreach (float x in new[] { .045f, .105f })
            Fixed(Lathe([(0, .014f), (.011f, .012f), (.012f, 0)], _ => Rgb(.16f, .1f, .07f), .3f, reverse: true), CreateRotationX(PI / 2) * CreateTranslation(x, -.07f, .066f) * set);

        Cat(m => Fixed(m, CreateScale(1.05f) * CreateRotationY(.35f) * CreateTranslation(-.8f, 1.002f, .42f)));
    }

    // Asleep on the counter, curled up with the tail around.
    private static void Cat(Action<Mesh> add)
    {
        Vector4 fur = Rgb(.2f, .17f, .16f), pale = Rgb(.85f, .8f, .74f);
        add(Puppet.Ball(new(0, .062f, 0), new(.135f, .068f, .098f), fur, .95f));
        add(Puppet.Ball(new(-.05f, .07f, -.03f), new(.09f, .066f, .075f), fur, .95f));
        add(Puppet.Ball(new(.1f, .05f, .068f), new(.05f, .043f, .045f), fur, .95f));
        add(Puppet.Ball(new(.118f, .038f, .1f), new(.022f, .016f, .018f), pale, .95f));
        add(Puppet.Ball(new(.119f, .046f, .117f), new(.005f, .004f, .004f), Rgb(.75f, .4f, .4f), .5f));
        foreach (int side in new[] { 1, -1 })
            add(Lathe([(.017f, 0), (.009f, .022f), (0, .036f)], _ => fur, .95f, at: CreateRotationZ(-side * .25f) * CreateTranslation(.1f + side * .027f, .082f, .062f)));
        Vector3[] tail = [new(-.13f, .03f, 0), new(-.12f, .024f, .075f), new(-.04f, .022f, .12f), new(.05f, .02f, .125f), new(.09f, .019f, .135f)];
        add(Tube(tail, t => .02f * (1 - .35f * t), t => t > .85f ? pale : fur, .95f));
    }

    private static Mesh Post(Vector3 at, Vector4 color)
    {
        // The lantern's iron cage: foot, cap, ring and four rods, in one mesh.
        var foot = Lathe([(0, 0), (.07f, 0), (.07f, .018f), (.05f, .026f), (0, .026f)], _ => color, .5f, metal: .6f, at: CreateTranslation(at));
        var cap = Lathe([(.066f, .152f), (.07f, .158f), (.03f, .2f), (.012f, .212f), (0, .213f)], _ => color, .5f, metal: .6f, at: CreateTranslation(at));
        var parts = new List<Mesh> { foot, cap };
        for (int i = 0; i < 4; i++)
        {
            float a = PI / 4 + i * PI / 2;
            parts.Add(Lathe([(.004f, .02f), (.004f, .156f)], _ => color, .5f, metal: .6f, at: CreateTranslation(at + new Vector3(Cos(a), 0, Sin(a)) * .06f)));
        }
        return Join(parts);
    }

    private static Mesh Key()
    {
        Vector4 brass = Rgb(.86f, .64f, .28f);
        var ring = new Vector3[25];
        for (int i = 0; i < ring.Length; i++) ring[i] = new(.017f * Cos(Tau * i / 24), 0, .017f * Sin(Tau * i / 24));
        return Join(
        [
            Tube(ring, _ => .0036f, _ => brass, .3f, 1), Tube([new(0, 0, .017f), new(0, 0, .045f), new(0, 0, .085f)], _ => .0036f, _ => brass, .3f, 1),
            Tube([new(0, 0, .066f), new(.011f, 0, .066f), new(.018f, 0, .066f)], _ => .0032f, _ => brass, .3f, 1),
            Tube([new(0, 0, .079f), new(.012f, 0, .079f), new(.022f, 0, .079f)], _ => .0032f, _ => brass, .3f, 1)
        ]);
    }

    private static Mesh Vessel(int kind, uint seed)
    {
        float tall = .85f + .3f * SeededNoise.At((int)seed, 7), tone = SeededNoise.At((int)seed, 8);
        Vector4 glass = tone < .3f ? Rgb(.12f, .3f, .2f) : tone < .55f ? Rgb(.42f, .2f, .07f) : tone < .8f ? Rgb(.14f, .24f, .36f) : Rgb(.45f, .1f, .1f), clay = Vector4.Lerp(Rgb(.62f, .4f, .26f), Rgb(.7f, .66f, .56f), tone);
        (float, float)[] shape = kind switch
        {
            0 => [(0, 0), (.036f, 0), (.038f, .006f), (.038f, .12f), (.03f, .145f), (.013f, .165f), (.012f, .205f), (.015f, .207f), (.015f, .216f), (.009f, .218f), (.009f, .23f), (0, .231f)],
            1 => [(0, 0), (.035f, 0), (.052f, .04f), (.055f, .075f), (.04f, .115f), (.03f, .135f), (.036f, .155f), (.032f, .154f), (.026f, .135f), (0, .13f)],
            _ => [(0, 0), (.036f, 0), (.038f, .005f), (.036f, .085f), (.038f, .09f), (.034f, .089f), (.032f, .02f), (0, .018f)]
        };
        return Lathe([.. shape.Select(p => (p.Item1, p.Item2 * tall))], y => kind == 0 ? y > .216f * tall ? Rgb(.6f, .45f, .3f) : y is > .04f and < .09f ? Rgb(.78f, .7f, .54f) : glass : clay,
            kind == 0 ? .14f : .5f);
    }

    // The sky and the sea behind the glass.
    private static Mesh Night()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int row = 0; row <= 24; row++)
        for (int i = 0; i <= 24; i++)
        {
            float x = i / 24f * 2 - 1, y = row / 24f * 2 - 1, cloud = SeededNoise.Fractal(new Vector2(x * 2, y * 4), 4, 77);
            var color = y < -.35f ? new Vector3(.012f, .02f, .03f) : Vector3.Lerp(new(.035f, .055f, .085f), new(.02f, .03f, .055f), y) * (1 + cloud);
            vertices.Add(new(new(x * .9f, y * .7f, 0), Vector3.UnitZ, new(color * 2.4f, 1), default));
            if (row == 24 || i == 24) continue;
            uint a = (uint)(row * 25 + i);
            indices.AddRange([a, a + 1, a + 25, a + 1, a + 26, a + 25]);
        }
        return new([.. vertices], [.. indices]) { Material = new(Vector4.One, 0, .95f, new(.012f, .018f, .03f)) };
    }

    // A box whose faces are fine enough to carry the grain of the wood in their colors. The grain runs along the longest side.
    private static Mesh Board(Vector3 size, Vector4 color, float grain, uint seed, float rough)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        int along = size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
        for (int axis = 0; axis < 3; axis++)
        foreach (int side in new[] { 1, -1 })
        {
            int u = (axis + 1) % 3, v = (axis + 2) % 3;
            var normal = Vector3.Zero;
            normal[axis] = side;
            int Cells(int a) => Math.Clamp((int)(size[a] / (a == along ? .035f : .008f)), 1, 160);
            int columns = Cells(u), rows = Cells(v);
            uint first = (uint)vertices.Count;
            for (int j = 0; j <= rows; j++)
            for (int i = 0; i <= columns; i++)
            {
                var p = Vector3.Zero;
                p[axis] = side * size[axis] / 2;
                p[u] = (i / (float)columns - .5f) * size[u];
                p[v] = (j / (float)rows - .5f) * size[v];
                float line = p[along] * 1.6f, across = p[(along + 1) % 3] + p[(along + 2) % 3] * 1.3f;
                float rings = SeededNoise.Fractal(new Vector2(line, across * 38 + 3 * SeededNoise.Fractal(new Vector2(line, across * 4), 2, seed + 9)), 3, seed);
                float edge = Min(size[u] / 2 - Abs(p[u]), size[v] / 2 - Abs(p[v]));
                vertices.Add(new(p, normal, color * new Vector4(new Vector3((1 + grain * rings * 1.7f) * (edge < .004f ? .7f : 1)), 1), default));
                if (i == columns || j == rows) continue;
                uint a = first + (uint)(j * (columns + 1) + i), b = a + 1, c = a + (uint)columns + 1, d = c + 1;
                indices.AddRange(side > 0 ? [a, b, c, b, d, c] : [a, c, b, b, c, d]);
            }
        }
        return new([.. vertices], [.. indices]) { Material = new(Vector4.One, 0, rough) };
    }

    // A turned shape from pairs of radius and height, bottom to top.
    private static Mesh Lathe((float Radius, float Height)[] outline, Func<float, Vector4> color, float rough, Vector3 emissive = default, float metal = 0, bool reverse = false, Matrix4x4? at = null)
    {
        if (reverse) Array.Reverse(outline);
        const int Sides = 40;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        var place = at ?? Identity;
        for (int row = 0; row + 1 < outline.Length; row++)
        {
            var (a, b) = (outline[row], outline[row + 1]);
            // Each band has its own normals, so rims stay crisp.
            var slope = Vector2.Normalize(new(b.Height - a.Height, a.Radius - b.Radius));
            uint first = (uint)vertices.Count;
            for (int i = 0; i <= Sides; i++)
            {
                float angle = Tau * i / Sides;
                var side = new Vector3(Sin(angle), 0, Cos(angle));
                var normal = Vector3.Normalize(Vector3.TransformNormal(side * slope.X + Vector3.UnitY * slope.Y, place));
                foreach (var (radius, height) in new[] { a, b })
                    vertices.Add(new(Vector3.Transform(side * radius + new Vector3(0, height, 0), place), normal, color((a.Height + b.Height) / 2), default));
                if (i == Sides) continue;
                uint p = first + (uint)(i * 2);
                if (a.Radius > 0) indices.AddRange([p, p + 2, p + 1]);
                if (b.Radius > 0) indices.AddRange([p + 2, p + 3, p + 1]);
            }
        }
        return new([.. vertices], [.. indices]) { Material = new(Vector4.One, metal, rough, emissive) };
    }

    // A round tube along a smooth curve through points.
    private static Mesh Tube(Vector3[] points, Func<float, float> radius, Func<float, Vector4> color, float rough, float metal = 0)
    {
        const int Sides = 20;
        int rows = (points.Length - 1) * 12;
        Vector3 On(float t)
        {
            t = Math.Clamp(t, 0, points.Length - 1);
            int i = Math.Min((int)t, points.Length - 2);
            Vector3 P(int k) => points[Math.Clamp(k, 0, points.Length - 1)];
            float s = t - i;
            return .5f * (2 * P(i) + (P(i + 1) - P(i - 1)) * s + (2 * P(i - 1) - 5 * P(i) + 4 * P(i + 1) - P(i + 2)) * s * s + (3 * P(i) - P(i - 1) - 3 * P(i + 1) + P(i + 2)) * s * s * s);
        }
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int row = -1; row <= rows + 1; row++)
        {
            // The first and the last row close the ends.
            float t = Math.Clamp(row, 0, rows) / (float)rows, at = t * (points.Length - 1);
            var way = Vector3.Normalize(On(at + .02f) - On(at - .02f));
            var right = Vector3.Normalize(Vector3.Cross(Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.UnitY, way));
            var up = Vector3.Cross(way, right);
            bool end = row < 0 || row > rows;
            for (int i = 0; i <= Sides; i++)
            {
                float angle = Tau * i / Sides;
                var side = Cos(angle) * right + Sin(angle) * up;
                vertices.Add(new(On(at) + (end ? (row < 0 ? -way : way) * radius(t) * .5f + side * radius(t) * .3f : side * radius(t)), end ? Vector3.Normalize((row < 0 ? -way : way) + side * .2f) : side, color(t), default));
                if (row > rows || i == Sides) continue;
                uint a = (uint)((row + 1) * (Sides + 1) + i), b = a + 1, c = a + Sides + 1, d = c + 1;
                indices.AddRange([a, b, c, b, d, c]);
            }
        }
        return new([.. vertices], [.. indices]) { Material = new(Vector4.One, metal, rough) };
    }

    private static Mesh Join(IReadOnlyList<Mesh> parts)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        foreach (var part in parts)
        {
            uint first = (uint)vertices.Count;
            vertices.AddRange(part.Vertices);
            indices.AddRange(part.Indices.Select(i => first + i));
        }
        return new([.. vertices], [.. indices]) { Material = parts[0].Material };
    }

    // Firelight from the traveller's side and a cold window, for the shine of eyes and glass.
    private static EnvironmentMap Surroundings()
    {
        const int Width = 64, Height = 32;
        var pixels = new Vector3[Width * Height];
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            float around = (x + .5f) / Width * Tau - PI, up = PI / 2 - (y + .5f) / Height * PI;
            var d = new Vector3(Cos(up) * Cos(around), Sin(up), Cos(up) * Sin(around));
            float Glow(Vector3 at, float tight) => Exp(tight * (Vector3.Dot(d, Vector3.Normalize(at)) - 1));
            pixels[y * Width + x] = Vector3.Lerp(new(.13f, .085f, .055f), new(.09f, .075f, .07f), .5f + .5f * d.Y)
                + new Vector3(5, 2.6f, 1.1f) * Glow(new(.9f, .1f, .7f), 24) + new Vector3(1.6f, 1, .5f) * Glow(new(-.5f, 0, .9f), 50) + new Vector3(.4f, .7f, 1.2f) * Glow(new(-.8f, .3f, -.6f), 16);
        }
        return EnvironmentMap.Bake(Width, Height, pixels, size: 32, samples: 64);
    }
}
