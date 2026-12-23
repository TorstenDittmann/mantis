using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Lights and draws the mountain. Everything follows from the state of the tick, so a seek shows the same frame.</summary>
internal sealed class View
{
    /// <summary>A clear morning in September. The sun rises at +X and rakes over the cliff, which faces +Z.</summary>
    private static readonly DaySky Sky = new(new() { Latitude = 46, DayOfYear = 266, MoonAge = 4 });
    public const float Far = 9000;

    public static Vector3 Sun(float hour) => Sky.At(hour).SunDirection;

    private readonly TerrainGeometry _ground;
    private readonly TerrainFoliage _stones;
    private readonly List<Batch> _still = [];
    private readonly (Mesh Near, Mesh Middle, Matrix4x4 Place)[] _walls;
    private readonly MaterialGlobals _globals;
    private readonly Scene _scene = new();
    private readonly DetailStream _details = new() { Ahead = 12 };
    private readonly SkinPose _pose = Climber.Model.CreatePose(SkinningMode.Gpu);
    private readonly List<(string Name, Mesh Mesh, RenderPass Passes)> _figure;
    private readonly (ClothMesh Cut, Mesh Mesh)[] _cloths;
    private readonly (ClothMesh Cut, Mesh Mesh) _flag;
    private readonly Mesh _hair, _hairFar, _line;
    private readonly Matrix4x4 _headAtRest;
    private readonly Hud _hud = new();
    private readonly Typeface _type;
    private bool _started;

    public View(ProjectGame game)
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _type = new(assets.Font("ui"));
        _globals = assets.CreateGlobals();
        _globals.SetTexture("drift", Scenes.Ground("snow"));
        _ground = new(game.Terrain)
        {
            Materials = Peak.Ground,
            Shading = assets.Surface("ground").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f))
                .With("scree", Scenes.Ground("scree")).With("stones", Scenes.Ground("stones")).With("bedrock", Scenes.Ground("bedrock")),
        };
        var rock = assets.Surface("rock").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f));
        ShaderMaterial wall = rock.With("tone", new Vector4(1, .42f, 1, 0)), loose = rock.With("tone", new Vector4(.95f, .52f, 1, 0)), bare = rock.With("tone", new Vector4(1, .15f, .8f, 0));
        _stones = new(game.Terrain, Layer(Peak.Boulders, "boulder", loose, 90, .9f), Layer(Peak.Stones, "stone", loose, 70, .7f),
            new FoliageLayer(Peak.Pebbles, new FoliageLevel(0, Rock("stone-1", bare)), new FoliageLevel(.004f, Rock("stone-2", bare))) { Reach = 26, Dense = .45f, Tilt = 1, ShadowReach = 0 }) { Background = true };

        // One cliff, set beside itself at other angles. A turn by half a circle shows its other end up, never a mirror image.
        Mesh near = Rock("wall-0", wall), middle = Rock("wall-1", wall), low = Rock("wall-2", wall);
        _walls = [(near, middle, CreateTranslation(0, Peak.Rock, 0))];
        foreach (var (x, y, z, scale, turn, over) in ((float, float, float, float, float, bool)[])
            [(-9.8f, -1.3f, -.5f, 1.30f, .20f, false), (9.4f, -1.9f, -.5f, 1.05f, -.22f, false), (-20.5f, -3.4f, -3.6f, 1.15f, .42f, false), (20, -4.6f, -4, 1.62f, -.46f, false),
             (-6.6f, -1.6f, -2.1f, 1.12f, .55f, false), (6.8f, -1.8f, -2.2f, 1.14f, -.6f, false), (-31, -9, -10, 1.6f, .8f, false), (31.5f, -10, -11, 1.6f, -.85f, false)])
        {
            var place = (over ? CreateTranslation(0, -5.06f, 0) * CreateRotationZ(PI) * CreateTranslation(0, 5.06f, 0) : Identity) * CreateScale(scale) * CreateRotationZ(-.011f * Clamp(x)) * CreateRotationY(turn) * CreateTranslation(x, Peak.Rock + y, z);
            _still.Add(new(Abs(x) < 15 ? middle : low, [new(place, Vector4.One)]) { Id = "flank" });
        }
        // Outcrops: the largest boulders, stretched and set deep into the ground.
        Mesh crag = Rock("boulder-0", loose), slab = Rock("stone-0", loose);
        var size = Extent(crag);
        var flat = Extent(slab);
        var crags = new List<Instance>();
        var slabs = new List<Instance>();
        foreach (var (x, z, wide, high, turn) in ((float, float, float, float, float)[])
            [(-5.7f, 2.0f, 2.9f, 2.4f, .6f), (6.0f, 2.2f, 3.2f, 2.0f, 2.3f), (-12.5f, 6, 5, 3.4f, 4), (12.5f, 8, 5.4f, 3.6f, 1), (-10, 17, 4, 2.4f, 5.2f), (10.5f, 25, 4.6f, 3, 3.1f),
             (-11.5f, 36, 5, 3.2f, .3f), (11.5f, 43, 4.4f, 2.6f, 2), (-10.5f, -8, 3.8f, 2.6f, 1.7f), (-11.5f, -20, 4.4f, 3, 4.4f), (12.5f, -17, 4.4f, 3, .9f), (5.8f, -34, 4, 2.4f, 2.8f),
             (-5.5f, -34.5f, 4, 2.2f, 5.7f), (13.5f, -6, 4, 2.4f, 3.6f), (5.9f, -3.5f, 3.2f, 2.6f, 4.2f), (8.8f, -4.4f, 4, 3, .7f), (-14, 27, 5, 3.6f, 1.4f), (14.5f, 34, 5, 3.8f, 5.1f)])
            crags.Add(new(CreateScale(wide / size.X, high / size.Y, wide * .8f / size.Z) * CreateRotationZ(.16f * Sin(turn * 3)) * CreateRotationY(turn) * CreateTranslation(x, Peak.Height(x, z) - .18f * high, z), Vector4.One));
        foreach (var (x, z, wide, high, turn) in ((float, float, float, float, float)[])
            [(-3.5f, 2.9f, 1.5f, .8f, .4f), (4.2f, 3.2f, 1.7f, .7f, 2.1f), (-7.5f, 11, 2.2f, 1.2f, 3.3f), (7.6f, 16, 2.4f, 1.1f, 5), (-8.2f, 28, 2.6f, 1.3f, 1.2f), (6.9f, 35, 2, 1.1f, 4.1f), (-6.6f, 46, 2, 1, 2.9f), (7.4f, 5, 2.2f, 1.2f, 1.1f),
             (5.0f, -2.6f, 1.6f, 1.2f, 2.6f), (-5.5f, -5, 1.6f, .8f, .8f), (8, -8.5f, 2.2f, 1, 3.9f), (-6.9f, -14, 2.4f, 1, 2.2f), (7.9f, -24, 2.2f, 1, 5.5f), (-2.6f, -30, 1.8f, .8f, .2f)])
            slabs.Add(new(CreateScale(wide / flat.X, high / flat.Y, wide * .7f / flat.Z) * CreateRotationX(.2f * Sin(turn * 5)) * CreateRotationY(turn) * CreateTranslation(x, Peak.Height(x, z) - .12f * high, z), Vector4.One));
        _still.Add(new(crag, [.. crags]) { Id = "crags" });
        _still.Add(new(slab, [.. slabs]) { Id = "slabs" });
        _still.Add(new(Land(assets.Surface("land").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f))), [new(Identity, Vector4.One)]) { Passes = RenderPass.Color, Id = "land" });
        _still.Add(new(Sea(assets.Surface("cloud").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1) { Scatter = new(.5f, .5f, .5f), ScatterDepth = 2 })), [new(CreateTranslation(0, Peak.Clouds, 0), Vector4.One)]) { Passes = RenderPass.Color, Id = "clouds" });
        _still.Add(Cairn(Rock("stone-0", bare)));

        // The pole is weathered wood, and its lines are hemp.
        var tube = Tube();
        var wood = Climber.Cloth("canvas", assets).With("look", new Vector4(3, 1.4f, .8f, 1)).With("tint", new Vector4(.17f, .135f, .10f, .9f)).With("wear", new Vector4(0, 0, 0, 0));
        _still.Add(new(new Mesh(tube.Vertices, tube.Indices) { Shading = wood },
            [new(CreateScale(.034f, ProjectGame.PoleHeight + .4f, .034f) * CreateTranslation(ProjectGame.Pole - new Vector3(0, .4f, 0)), Vector4.One)]) { Id = "pole" });
        _line = new(tube.Vertices, tube.Indices) { Shading = Climber.Cloth("rope", assets) };
        _still.Add(new(Rock("stone-0", bare), [.. Enumerable.Range(0, 7).Select(i =>
        {
            var p = ProjectGame.Pole + new Vector3(Sin(i * .9f + .4f) * .17f, 0, Cos(i * .9f + .4f) * .17f - .05f);
            return new Instance(CreateScale(.13f + .05f * Sin(i * 4f)) * CreateRotationY(i * 1.9f) * CreateTranslation(p with { Y = Peak.Height(p.X, p.Z) + .02f }), Vector4.One);
        })]) { Id = "footing" });

        _figure = Climber.Dress(_pose, assets);
        _cloths = [.. game.Clothes.Pieces.Select(p => Shade(p.Cut, Climber.Cloth(Climber.Model.Parts[p.Part].Name, assets)))];
        _flag = Shade(game.Clothes.FlagCut, Climber.Cloth("canvas", assets, new(Emblem(), Anisotropy: 8)).With("look", new Vector4(4, 1.1f, .85f, 1.2f)).With("tint", new Vector4(1, 1, 1, .9f)).With("wear", new Vector4(0, .5f, 0, 0)));
        _hair = Climber.Hair(assets, 1);
        _hairFar = Climber.Hair(assets, .3f);
        Invert(Dress.World([.. Climber.Model.Bones], Climber.Head), out _headAtRest);

        _scene.Globals = _globals;
        _scene.Details = _details;
        _scene.ClearColor = new(.5f, .6f, .7f, 1);
        _scene.Bloom = new(1.4f, .16f, .75f);
        _scene.Temporal = new(.9f) { ShareDepth = true };
        _scene.LodPixelError = 1.2f;
        _scene.Grading = new(-.11f, 0, 1.07f, .98f);
    }

    private static float Clamp(float x) => Math.Clamp(x, -12, 12);

    private static Mesh Rock(string name, ShaderMaterial shading)
    {
        var bare = Scenes.Load(name.StartsWith("wall", StringComparison.Ordinal) ? "cliff" : "rocks").Primitives.Single(p => p.MeshName == name).Mesh;
        return new(bare.Vertices, bare.Indices) { Shading = shading, Material = bare.Material, Maps = bare.Maps, Uv1 = bare.Uv1 };
    }

    private static FoliageLayer Layer(TerrainScatter places, string name, ShaderMaterial shading, float reach, float dense) =>
        new(places, new FoliageLevel(0, Rock(name + "-0", shading)), new FoliageLevel(.012f, Rock(name + "-1", shading)), new FoliageLevel(.05f, Rock(name + "-2", shading)))
        {
            Reach = reach, Dense = dense, Tilt = .8f, Shadow = Rock(name + "-2", shading), ShadowReach = 60, Tint = p => new Vector3(.82f + .36f * p.Rank)
        };

    /// <summary>The cloth's own mesh with a material. The rules made the cloth, which know nothing about materials.</summary>
    private static (ClothMesh, Mesh) Shade(ClothMesh cut, ShaderMaterial look) => (cut, new(cut.Mesh.Vertices, cut.Mesh.Indices) { Shading = look });

    private static Batch Drape((ClothMesh Cut, Mesh Mesh) piece, Cloth cloth, float blend, string name)
    {
        var batch = piece.Cut.Draw(cloth, blend);
        piece.Mesh.MarkVerticesChanged();
        return new(piece.Mesh, batch.Instances) { Id = name };
    }

    public Scene Draw(ProjectGame game, CameraPose camera, int shot, float aspect, double tick, float blend, Moment climber)
    {
        // A capture or a seek shows every stone, and so does the first frame.
        _details.Wait = blend == 1 || !_started;
        _started = true;
        var sky = Sky.At(game.Hour);
        float seconds = (float)(tick / 60), away = Vector3.Distance(camera.Eye, climber.Head);
        _scene.Batches.Clear();
        _scene.ViewProjection = camera.ViewProjection(aspect, .08f, Far);
        _scene.CameraShot = shot;
        _scene.Lighting = new(Lighting.DirectionalShadow(camera.Eye, sky.LightDirection, 60), new(camera.Eye, seconds), new(sky.LightDirection, 1), default, new(Air(1), .000055f));
        _scene.HazeAway = Air(-1);

        // The air takes the color of the sky above the horizon, on the side of the sun and across from it.
        Vector3 Air(float side)
        {
            var toward = sky.SunDirection with { Y = 0 } * side;
            var light = sky.Radiance(Vector3.Normalize(Vector3.Normalize(toward) + new Vector3(0, .07f, 0)));
            return new(Pow(light.X, 1 / 2.2f), Pow(light.Y, 1 / 2.2f), Pow(light.Z, 1 / 2.2f));
        }

        bool close = camera.FieldOfView < .5f;
        _scene.SunShadows = new SunShadows { Cascades = 4, Distance = close ? 60 : 110, Resolution = 2048, Softness = .03f, CasterReach = 90, ContactLength = 0 };
        _scene.AmbientOcclusion = new(close ? .25f : .7f, 1.1f, 8) { HalfResolution = !close };
        _scene.Atmosphere = new() { Density = .035f, Height = Peak.Clouds + 1, Falloff = .16f, Anisotropy = .68f, Distance = 260, SunIntensity = 1.2f, HalfResolution = true };
        var wind = ProjectGame.Weather.Wind(tick);
        wind = wind with { Velocity = wind.Velocity * game.Gale() };
        _scene.Wind = wind;
        // The lens settles on her eyes.
        _scene.DepthOfField = climber.Focus > .01f ? new(Max(.3f, away - .06f), .07f * away, .013f * climber.Focus) : null;
        // The eye closes a little between the snow and the sun.
        sky.Apply(_scene, .15f - .75f * Math.Clamp((game.Hour - 6.35f) / .4f, 0, 1));
        int first = _scene.Batches.Count;
        _ground.AppendVisible(_scene, (int)(1080 * aspect), 1080);
        // The sun is so low that the ground would shade its own facets. Only what stands on it casts a shadow.
        for (int i = _scene.Batches.Count - 1; i >= first; i--)
            if (_scene.Batches[i].Passes == RenderPass.Shadow) _scene.Batches.RemoveAt(i);
        _stones.Append(_scene);
        foreach (var (near, middle, place) in _walls)
            _scene.Batches.Add(new(Vector3.Distance(camera.Eye, new(0, Math.Clamp(camera.Eye.Y, Peak.Rock, Peak.Crest), 0)) < 13 ? near : middle, [new(place, Vector4.One)]) { Id = "wall" });
        _scene.Batches.AddRange(_still);
        Climbing(game, climber, wind, camera, away, blend);
        Interface(game, aspect, tick);
        return _scene;
    }

    private void Climbing(ProjectGame game, Moment m, WindField wind, CameraPose camera, float away, float blend)
    {
        _pose.Blend(m.Before, m.After, m.ShapesBefore, m.ShapesAfter, blend);
        Instance[] here = [new(m.Place, Vector4.One)];
        foreach (var (name, mesh, passes) in _figure)
            if (away < 9 || name is not ("brows" or "lashes" or "teeth")) _scene.Batches.Add(new(mesh, here) { Passes = passes, Id = "climber" });
        var clothes = game.Clothes;
        for (int i = 0; i < _cloths.Length; i++) _scene.Batches.Add(Drape(_cloths[i], clothes.Pieces[i].Cloth, blend, "clothes"));
        _scene.Batches.Add(Drape(_flag, clothes.Flag, blend, "flag"));

        // The hair moves with the head and hangs back in the wind.
        var head = _headAtRest * _pose.BoneWorld(Climber.Head) * m.Place;
        var blow = wind.At(m.Head);
        _globals["breeze"] = new(blow.X * .0045f, .002f, blow.Z * .0045f, .0035f + .0009f * blow.Length());
        _scene.Batches.Add(new(away < 5 ? _hair : _hairFar, [new(head, Vector4.One)]) { Id = "hair" });

        // The halyard: down the pole on her side, from the pulley to the flag and to her hands.
        var pole = ProjectGame.Pole;
        float top = ProjectGame.PoleHeight - .06f;
        _scene.Batches.Add(new(_line, [Rope(pole + new Vector3(0, .1f, .08f), pole + new Vector3(0, top, .045f)), Rope(pole + new Vector3(-.035f, .1f, 0), pole + new Vector3(-.03f, top, 0))]) { Id = "halyard" });

        static Instance Rope(Vector3 from, Vector3 to)
        {
            var up = to - from;
            float length = up.Length();
            up /= length;
            var side = Vector3.Normalize(Vector3.Cross(up, Vector3.UnitZ));
            var front = Vector3.Cross(side, up);
            const float r = .0065f;
            return new(new(side.X * r, side.Y * r, side.Z * r, 0, up.X * length, up.Y * length, up.Z * length, 0, front.X * r, front.Y * r, front.Z * r, 0, from.X, from.Y, from.Z, 1), Vector4.One);
        }
    }

    private (string Text, TextLayout Layout)? _words;
    private string _shownHint = "";
    private double _hintTick;
    private float _hintLight;

    private void Interface(ProjectGame game, float aspect, double tick)
    {
        string? hint = game.Hint;
        if (tick < _hintTick || tick - _hintTick > 30) (_hintLight, _shownHint) = (hint == null ? 0 : 1, hint ?? "");
        float step = (float)(tick - _hintTick) / 24;
        _hintTick = tick;
        if (hint == _shownHint) _hintLight = Min(1, _hintLight + step);
        else if ((_hintLight -= step) <= 0) (_hintLight, _shownHint) = (0, hint ?? "");
        if (_hintLight <= 0 || _shownHint.Length == 0) return;
        _hud.Begin(aspect);
        float w = _hud.Width, h = _hud.Height;
        if (_words?.Text != _shownHint) _words = (_shownHint, TextLayout.Create(_shownHint, new(_type, 8) { LetterSpacing = 1.1f }));
        float x = w / 2 - _words.Value.Layout.Width / 2;
        _hud.Text(_words.Value.Layout, x + .4f, h - 24.4f, new(0, 0, 0, .5f * _hintLight));
        _hud.Text(_words.Value.Layout, x, h - 25, new(.98f, .95f, .89f, .92f * _hintLight));
        _hud.AppendTo(_scene);
    }

    // ---- Things that stand still

    private static Batch Cairn(Mesh flat)
    {
        // Flat stones in rings, each layer smaller than the one below.
        var size = Extent(flat);
        var pile = new List<Instance>();
        float y = Peak.Height(Peak.Cairn.X, Peak.Cairn.Y) - .06f;
        int seed = 0;
        for (int layer = 0; layer < 9; layer++)
        {
            float ring = .42f - layer * .047f, high = .15f - layer * .006f;
            int count = Math.Max(1, 6 - layer * 2 / 3);
            for (int i = 0; i < count; i++)
            {
                float r = Peak.Pick(new(seed * 1.7f, 0, 3), 5), s = Peak.Pick(new(3, 0, seed++ * 2.3f), 6), turn = i * Tau / count + layer * 1.1f + r * .5f;
                float wide = count == 1 ? .34f : ring * 1.05f + .12f * r;
                var place = CreateScale(wide * 1.25f / size.X, high * (1.15f + .3f * s) / size.Y, wide / size.Z) * CreateRotationX((r - .5f) * .16f) * CreateRotationZ((s - .5f) * .16f) * CreateRotationY(turn + (s - .5f) * .8f)
                    * CreateTranslation(new Vector3(Peak.Cairn.X, y, Peak.Cairn.Y) + new Vector3(Sin(turn), 0, Cos(turn)) * (count == 1 ? .02f : ring * .62f));
                pile.Add(new(place, new(new Vector3(.8f + .4f * r), 1)));
            }
            y += high * .93f;
        }
        return new(flat, [.. pile]) { Id = "cairn" };
    }

    private static Vector3 Extent(Mesh mesh)
    {
        Vector3 low = new(float.MaxValue), high = new(float.MinValue);
        foreach (var v in mesh.Vertices) (low, high) = (Vector3.Min(low, v.Position), Vector3.Max(high, v.Position));
        return high - low;
    }

    /// <summary>A round bar of radius one from the ground up to one, with texture coordinates in units of a line of 6 mm.</summary>
    private static Mesh Tube()
    {
        const int Sides = 12, Rows = 24;
        var vertices = new Vertex[(Sides + 1) * (Rows + 1)];
        var indices = new List<uint>();
        for (int j = 0; j <= Rows; j++)
            for (int i = 0; i <= Sides; i++)
            {
                var (sin, cos) = SinCos(i * Tau / Sides);
                vertices[j * (Sides + 1) + i] = new(new(sin, j / (float)Rows, cos), new(sin, 0, cos), new(.9f, .05f, .3f, 1), new(i / (float)Sides * .05f, j / (float)Rows * 4.7f));
                if (i == Sides || j == Rows) continue;
                uint a = (uint)(j * (Sides + 1) + i), b = a + Sides + 1;
                indices.AddRange([a, a + 1, b + 1, a, b + 1, b]);
            }
        return new(vertices, [.. indices]);
    }

    private static readonly TerrainNoise Peaks = new(9, 0, new TerrainLayer(1500, 620, 7, Ridged: true));

    // Mountains that stand out of the clouds, on a ring around the ridge.
    private static Mesh Land(ShaderMaterial shading)
    {
        const int Turns = 720, Rings = 170;
        var points = new Vector3[(Turns + 1) * Rings];
        Parallel.For(0, Rings, j =>
        {
            float r = 480 * Pow(17, j / (Rings - 1f));
            for (int i = 0; i <= Turns; i++)
            {
                var (sin, cos) = SinCos(i % Turns * Tau / Turns);
                float x = sin * r, z = cos * r, near = Math.Clamp((r - 480) / 1500, 0, 1);
                // Leave the sunrise a gap to come through.
                float gap = Exp(-Pow(Ring.Wrap(i * Tau / Turns - PI / 2 - .05f) / .30f, 2));
                float high = Peaks.Height(x + 700, z - 300) * (.35f + .65f * near) - 330 + 210 * near * (1 - .75f * gap) - 170 * gap;
                points[j * (Turns + 1) + i] = new(x, high, z);
            }
        });
        return Sheet(points, Turns + 1, Rings, shading);
    }

    private static Mesh Sea(ShaderMaterial shading)
    {
        const int Turns = 256, Rings = 190;
        var points = new Vector3[(Turns + 1) * Rings];
        for (int j = 0; j < Rings; j++)
            for (int i = 0; i <= Turns; i++)
            {
                float r = 14 * Pow(8600f / 14, j / (Rings - 1f));
                var (sin, cos) = SinCos(i % Turns * Tau / Turns);
                points[j * (Turns + 1) + i] = new(sin * r, 0, cos * r);
            }
        return Sheet(points, Turns + 1, Rings, shading);
    }

    private static Mesh Sheet(Vector3[] points, int wide, int deep, ShaderMaterial shading)
    {
        var vertices = new Vertex[points.Length];
        var indices = new List<uint>();
        for (int j = 0; j < deep; j++)
            for (int i = 0; i < wide; i++)
            {
                int l = i == 0 ? wide - 2 : i - 1, r = i == wide - 1 ? 1 : i + 1;
                Vector3 a = points[j * wide + l], b = points[j * wide + r], c = points[Math.Max(j - 1, 0) * wide + i], d = points[Math.Min(j + 1, deep - 1) * wide + i], p = points[j * wide + i];
                var n = Vector3.Normalize(Vector3.Cross(d - c, b - a));
                vertices[j * wide + i] = new(p, n.Y < 0 ? -n : n, Vector4.One, new(p.X, p.Z));
                if (i == 0 || j == 0) continue;
                uint k = (uint)(j * wide + i), up = k - (uint)wide;
                indices.AddRange([up - 1, k - 1, k, up - 1, k, up]);
            }
        return new(vertices, [.. indices]) { Shading = shading };
    }

    // The emblem of the expedition: a white summit below a sun on crimson, printed by hand and old.
    private static Atlas Emblem()
    {
        const int W = 768, H = 486;
        var noise = new TerrainNoise(5, 0, new TerrainLayer(90, 1, 5));
        var pixels = new byte[W * H * 4];
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                float u = (x - W / 2f) / H, v = (H / 2f - y) / H, rough = noise.Height(x, y) * .010f;
                float ridge(float px, float py, float slope) => py - slope * Abs(u - px + .02f * noise.Height(x * .5f, py * 900));
                float hill = Max(ridge(-.03f, .20f, 1.05f), ridge(.20f, .03f, 1.0f)) - v;
                float body = Min(hill, v + .27f);
                // The shaded side of the summit stays crimson, with a jagged edge.
                float shade = -(u + .03f) + .055f * Sin(v * 42) * (.4f - v);
                bool white = body > rough && !(shade < 0 && hill > .035f + rough && v < .17f);
                float sun = .075f - new Vector2(u - .27f, v - .235f).Length();
                white |= sun > rough;
                float edge = Min(Min(x, W - 1 - x), Min(y, H - 1 - y)) / (float)H;
                white |= Abs(edge - .045f) < .008f + rough * .4f;
                float fade = .86f + .22f * noise.Height(x * 1.7f + 300, y * 1.7f), worn = noise.Height(x * 3 + 90, y * 3) > .62f ? .75f : 1;
                var c = white ? new Vector3(.80f, .74f, .62f) * fade : new Vector3(.46f, .035f, .032f) * fade * worn;
                int i = (y * W + x) * 4;
                for (int k = 0; k < 3; k++) pixels[i + k] = (byte)(255 * Pow(Math.Clamp(k == 0 ? c.X : k == 1 ? c.Y : c.Z, 0, 1), 1 / 2.2f));
                pixels[i + 3] = 255;
            }
        });
        return new(W, H, pixels);
    }
}
