using System.Globalization;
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
    // The cliff in strips from side to side, each at four levels of detail.
    private readonly (Mesh[] Levels, float From, float To)[] _walls;
    private readonly MaterialGlobals _globals;
    private readonly Scene _scene = new();
    private readonly DetailStream _details = new() { Ahead = 12 };
    private readonly SkinPose _pose = Climber.Model.CreatePose(SkinningMode.Gpu);
    private readonly Bone[] _pulling = new Bone[Climber.Model.Bones.Count];
    private readonly float[] _pullShapes = new float[Climber.Model.Morphs.Count];
    private readonly List<(string Name, Mesh Mesh, RenderPass Passes)> _figure;
    private readonly (ClothMesh Cut, Mesh Mesh)[] _cloths;
    private readonly (ClothMesh Cut, Mesh Mesh) _flag;
    private readonly Mesh _hair, _hairFar, _line;
    private readonly (string Name, Mesh[] Levels, List<Instance> Places, float Radius)[] _outcrops;
    private readonly (Mesh Mesh, Vector3 Low, Vector3 High)[] _land;
    private readonly Mesh _print, _puff, _flakes;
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
        _globals.SetTexture("grain", Scenes.Ground("grain"));
        _ground = new(game.Terrain)
        {
            Materials = Peak.Ground,
            Shading = assets.Surface("ground").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f))
                .With("scree", Scenes.Ground("scree")).With("stones", Scenes.Ground("stones")),
        };
        var rock = assets.Surface("rock").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f));
        ShaderMaterial loose = rock.With("tone", new Vector4(.95f, .52f, 1, 0)), bare = rock.With("tone", new Vector4(1, .15f, .8f, 0));
        _stones = new(game.Terrain, Layer(Peak.Boulders, "boulder", loose, 90, .9f), Layer(Peak.Stones, "stone", loose, 70, .7f),
            new FoliageLayer(Peak.Pebbles, new FoliageLevel(0, Rock("stone-1", bare)), new FoliageLevel(.004f, Rock("stone-2", bare))) { Reach = 26, Dense = .45f, Tilt = 1, ShadowReach = 0 }) { Background = true };

        var cliff = assets.Surface("cliff").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f)).With("tone", new Vector4(1, .40f, 1, 0));
        foreach (string name in (ReadOnlySpan<string>)["blocks", "slabs"])
            cliff = cliff.With(name, Scenes.Picture(name + ".jpg")).With(name + "relief", Scenes.Picture(name + "-relief.jpg"));
        const int Strips = 8;
        int strip = (Wall.Columns - 1) / Strips;
        _walls = [.. Enumerable.Range(0, Strips).AsParallel().AsOrdered().Select(i =>
        {
            Mesh[] levels = [.. ((ReadOnlySpan<int>)[1, 2, 4, 8]).ToArray().Select(step => Wall.Cut(i * strip, (i + 1) * strip, step, cliff))];
            return (levels, levels[3].Vertices.Min(v => v.Position.X), levels[3].Vertices.Max(v => v.Position.X));
        })];
        // Outcrops: the largest boulders, set deep into the ground.
        Mesh[] crag = [.. Enumerable.Range(0, 3).Select(i => Rock($"crag-{i}", loose))], slab = [.. Enumerable.Range(0, 3).Select(i => Rock($"slab-{i}", loose))];
        var size = Extent(crag[0]);
        var flat = Extent(slab[0]);
        var crags = new List<Instance>();
        var slabs = new List<Instance>();
        foreach (var (x, z, wide, high, turn) in ((float, float, float, float, float)[])
            [(-5.7f, 2.0f, 2.9f, 2.4f, .6f), (6.0f, 2.2f, 3.2f, 2.0f, 2.3f), (-12.5f, 6, 5, 3.4f, 4), (12.5f, 8, 5.4f, 3.6f, 1), (-10, 17, 4, 2.4f, 5.2f), (10.5f, 25, 4.6f, 3, 3.1f),
             (-11.5f, 36, 5, 3.2f, .3f), (11.5f, 43, 4.4f, 2.6f, 2), (-10.5f, -8, 3.8f, 2.6f, 1.7f), (-11.5f, -20, 4.4f, 3, 4.4f), (12.5f, -17, 4.4f, 3, .9f), (5.8f, -34, 4, 2.4f, 2.8f),
             (-5.5f, -34.5f, 4, 2.2f, 5.7f), (13.5f, -6, 4, 2.4f, 3.6f), (5.9f, -3.5f, 3.2f, 2.6f, 4.2f), (8.8f, -4.4f, 4, 3, .7f), (-14, 27, 5, 3.6f, 1.4f), (14.5f, 34, 5, 3.8f, 5.1f)])
            crags.Add(new(CreateScale(wide / size.X) * CreateScale(1, Math.Clamp(high / size.Y / (wide / size.X), .8f, 1.3f), 1) * CreateRotationZ(.16f * Sin(turn * 3)) * CreateRotationY(turn) * CreateTranslation(x, Peak.Height(x, z) - .18f * high, z), Vector4.One));
        foreach (var (x, z, wide, high, turn) in ((float, float, float, float, float)[])
            [(-3.5f, 2.9f, 1.5f, .8f, .4f), (4.2f, 3.2f, 1.7f, .7f, 2.1f), (-7.5f, 11, 2.2f, 1.2f, 3.3f), (7.6f, 16, 2.4f, 1.1f, 5), (-8.2f, 28, 2.6f, 1.3f, 1.2f), (6.9f, 35, 2, 1.1f, 4.1f), (-6.6f, 46, 2, 1, 2.9f), (7.4f, 5, 2.2f, 1.2f, 1.1f),
             (5.0f, -2.6f, 1.6f, 1.2f, 2.6f), (-5.5f, -5, 1.6f, .8f, .8f), (8, -8.5f, 2.2f, 1, 3.9f), (-6.9f, -14, 2.4f, 1, 2.2f), (7.9f, -24, 2.2f, 1, 5.5f), (-2.6f, -30, 1.8f, .8f, .2f)])
            slabs.Add(new(CreateScale(wide / flat.X) * CreateScale(1, Math.Clamp(high / flat.Y / (wide / flat.X), .8f, 1.3f), 1) * CreateRotationX(.2f * Sin(turn * 5)) * CreateRotationY(turn) * CreateTranslation(x, Peak.Height(x, z) - .12f * high, z), Vector4.One));
        _outcrops = [("crags", crag, crags, size.Length() / 2), ("slabs", slab, slabs, flat.Length() / 2)];
        // Their coarsest mesh is fine enough for a shadow, and one level below the finest for the shadows of the cliff.
        _still.Add(new(crag[2], [.. crags]) { Passes = RenderPass.Shadow, Id = "crags' shadows" });
        _still.Add(new(slab[2], [.. slabs]) { Passes = RenderPass.Shadow, Id = "slabs' shadows" });
        foreach (var (levels, _, _) in _walls) _still.Add(new(levels[1], [new(CreateTranslation(0, Peak.Rock, 0), Vector4.One)]) { Passes = RenderPass.Shadow, Id = "wall's shadow" });
        _land = [.. Range.Build(assets.Surface("land").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f)).With("strata", Scenes.Ground("strata"))).Select(part =>
        {
            Vector3 low = new(float.MaxValue), high = new(float.MinValue);
            foreach (var v in part.Vertices) (low, high) = (Vector3.Min(low, v.Position), Vector3.Max(high, v.Position));
            return (part, low, high);
        })];
        _still.Add(new(Sea(assets.Surface("cloud").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1) { Scatter = new(.5f, .5f, .5f), ScatterDepth = 2 })), [new(CreateTranslation(0, Peak.Clouds, 0), Vector4.One)]) { Passes = RenderPass.Color, Id = "clouds" });
        _still.Add(Cairn(Rock("slab-1", bare)));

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
        _flag = Shade(game.Clothes.FlagCut, Climber.Cloth("canvas", assets, new(Emblem(), Anisotropy: 8)).With("look", new Vector4(4, .9f, .85f, 1.2f)).With("tint", new Vector4(1.3f, 1.3f, 1.4f, .3f)).With("wear", new Vector4(0, .25f, 0, -1)).With("soil", Vector4.Zero));
        _print = Patch(assets.Surface("track").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)), .075f, .16f);
        _puff = Patch(assets.Surface("puff").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1) { Scatter = new(.5f, .5f, .5f), ScatterDepth = 1 }), 1, 1);
        _flakes = Flakes(assets.Surface("flake").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f)));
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
        var bare = Scenes.Load(name.StartsWith("crag", StringComparison.Ordinal) ? "crags" : "rocks").Primitives.Single(p => p.MeshName == name).Mesh;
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
        bool close = camera.FieldOfView < .5f;
        // The portrait needs room on both sides of her face. Keep the wall and the next hold in
        // sight when the shoulder camera retracts against a boulder.
        float lens = Tan(.5f * camera.FieldOfView);
        float narrow = Math.Clamp(1.1f / aspect, 1, 1.55f);
        float tight = Math.Clamp((camera.FieldOfView - .5f) / .3f, 0, 1) * Math.Clamp((2.5f - away) / 1.5f, 0, 1);
        camera = camera with { FieldOfView = 2 * Atan(lens * narrow * (1 + .32f * tight * tight)) };
        _scene.Batches.Clear();
        _scene.ViewProjection = camera.ViewProjection(aspect, .08f, Far);
        _scene.CameraShot = shot;
        _scene.Lighting = new(Lighting.DirectionalShadow(camera.Eye, sky.LightDirection, 60), new(camera.Eye, seconds), new(sky.LightDirection, 1), default, new(Haze(1), .000055f));
        _scene.HazeAway = Haze(-1);

        // Whether any corner of a box may be in the picture: not all of them are outside of the same side.
        bool Seen(Vector3 low, Vector3 high)
        {
            int all = 31;
            for (int i = 0; i < 8 && all != 0; i++)
            {
                var p = Vector4.Transform(new Vector3((i & 1) == 0 ? low.X : high.X, (i & 2) == 0 ? low.Y : high.Y, (i & 4) == 0 ? low.Z : high.Z), _scene.ViewProjection);
                all &= (p.X < -p.W ? 1 : 0) | (p.X > p.W ? 2 : 0) | (p.Y < -p.W ? 4 : 0) | (p.Y > p.W ? 8 : 0) | (p.W < 0 ? 16 : 0);
            }
            return all == 0;
        }

        // The air takes the color of the sky above the horizon, on the side of the sun and across from it.
        Vector3 Haze(float side)
        {
            var toward = sky.SunDirection with { Y = 0 } * side;
            var light = sky.Radiance(Vector3.Normalize(Vector3.Normalize(toward) + new Vector3(0, .07f, 0)));
            return new(Pow(light.X, 1 / 2.2f), Pow(light.Y, 1 / 2.2f), Pow(light.Z, 1 / 2.2f));
        }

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
        foreach (var (levels, from, to) in _walls)
        {
            var eye = camera.Eye - new Vector3(0, Peak.Rock, 0);
            float near = Vector3.Distance(eye, new(Math.Clamp(eye.X, from, to), Math.Clamp(eye.Y, 0, 10), Wall.Body(Math.Clamp((from + to) / 2, -10, 10), 5)));
            if (Seen(new(from - .3f, Peak.Rock - 4, -4), new(to + .3f, Peak.Rock + 12, 3)))
                _scene.Batches.Add(new(levels[near < 6 ? 0 : near < 16 ? 1 : near < 40 ? 2 : 3], [new(CreateTranslation(0, Peak.Rock, 0), Vector4.One)]) { Passes = RenderPass.Color, Id = "wall" });
        }
        foreach (var (part, low, high) in _land)
            if (Seen(low, high)) _scene.Batches.Add(new(part, [new(Identity, Vector4.One)]) { Passes = RenderPass.Color, Id = "land" });
        foreach (var (name, levels, places, radius) in _outcrops)
        {
            var near = new List<Instance>[] { [], [], [] };
            foreach (var place in places)
            {
                var at = place.Model.Translation;
                float wide = radius * 1.3f * new Vector3(place.Model.M11, place.Model.M12, place.Model.M13).Length(), far = Vector3.Distance(camera.Eye, at) - wide;
                if (Seen(at - new Vector3(wide), at + new Vector3(wide))) near[far < 5 ? 0 : far < 22 ? 1 : 2].Add(place);
            }
            for (int i = 0; i < 3; i++) if (near[i].Count > 0) _scene.Batches.Add(new(levels[i], [.. near[i]]) { Passes = RenderPass.Color, Id = name });
        }
        _globals["sunward"] = new(sky.SunDirection, 0);
        _scene.Batches.AddRange(_still);
        Air(game, camera, wind, (float)tick, blend);
        Climbing(game, climber, wind, camera, away, blend);
        Interface(game, aspect, tick);
        return _scene;
    }

    // ---- What the wind carries

    private void Air(ProjectGame game, CameraPose camera, WindField wind, float tick, float blend)
    {
        float seconds = tick / 60, strength = Math.Clamp(game.Gale() / 1.5f, .55f, 1);
        // Air moves on evenly, and gusts only sway what it carries, so that a seek finds every flake where it was.
        var carried = new Vector3(-10.5f, -.8f, -2.75f) * seconds;
        _globals["blown"] = new(carried, strength);
        var eye = camera.Eye;
        _scene.Batches.Add(new(_flakes, [new(Identity, Vector4.One)])
        {
            // The vertex function puts the flakes around the camera, wherever that is.
            Bounds = new(eye - new Vector3(8.5f, 4.5f, 8.5f), eye + new Vector3(8.5f, 4.5f, 8.5f)), Passes = RenderPass.Transparent, Id = "flakes"
        });

        var prints = new List<Instance>();
        foreach (var p in game.Prints)
        {
            float age = tick - p.Tick;
            // A boot covers its print until it lifts, and the wind fills it in time.
            float fresh = Math.Clamp(age / 8, 0, 1) * (1 - .75f * Math.Clamp((age - 900) / 2400, 0, 1));
            if (Vector3.DistanceSquared(p.At, eye) > 900) continue;
            float d = .12f, slopeX = (Peak.Height(p.At.X + d, p.At.Z) - Peak.Height(p.At.X - d, p.At.Z)) / (2 * d), slopeZ = (Peak.Height(p.At.X, p.At.Z + d) - Peak.Height(p.At.X, p.At.Z - d)) / (2 * d);
            var up = Vector3.Normalize(new(-slopeX, 1, -slopeZ));
            var ahead = Vector3.Normalize(new Vector3(Sin(p.Heading), 0, -Cos(p.Heading)) - up * Vector3.Dot(up, new(Sin(p.Heading), 0, -Cos(p.Heading))));
            var side = Vector3.Cross(ahead, up) * (p.Left ? -1 : 1);
            prints.Add(new(new(side.X, side.Y, side.Z, 0, ahead.X, ahead.Y, ahead.Z, 0, up.X, up.Y, up.Z, 0, p.At.X, p.At.Y + .004f, p.At.Z, 1), new(p.Snow, fresh, Peak.Pick(p.At, 3), 1)));
        }
        if (prints.Count > 0) _scene.Batches.Add(new(_print, [.. prints]) { Passes = RenderPass.Transparent, Id = "prints" });

        var puffs = new List<Instance>();
        foreach (var p in game.Puffs)
        {
            float age = (tick - p.Tick) / 60, left = 1 - age / p.Life;
            if (age < 0 || left <= 0) continue;
            // Drag slows it, and then it goes with the wind.
            float slow = (1 - Exp(-4.5f * age)) / 4.5f;
            var at = p.At + p.Way * slow + p.Wind * (age - slow) * .55f - new Vector3(0, p.Fall * .5f * age * age, 0);
            float size = p.Size * (1 + 5.5f * Sqrt(age));
            puffs.Add(new(CreateScale(size) * CreateTranslation(at), new(p.Thick * left * left * Math.Clamp(age * 22, 0, 1), .7f, Peak.Pick(p.At + new Vector3(p.Tick), 4), 0)));
        }
        // Streamers of snow off the ground, each in its own cell of the air around the camera.
        for (int i = 0; i < 64; i++)
        {
            float a = Peak.Pick(new(i * 3.1f, 0, 1), 11), b = Peak.Pick(new(i * 1.7f, 0, 5), 12), c = Peak.Pick(new(i * 2.3f, 0, 9), 13);
            const float Room = 34;
            float x = a * Room + carried.X * (.75f + .4f * c), z = b * Room + carried.Z * (.75f + .4f * c);
            x = eye.X + Ring.Mod(x - eye.X, Room) - Room / 2;
            z = eye.Z + Ring.Mod(z - eye.Z, Room) - Room / 2;
            float rim = 1 - Math.Clamp((Max(Abs(x - eye.X), Abs(z - eye.Z)) / (Room / 2) - .6f) / .4f, 0, 1), snow = .45f + .55f * Peak.Snow(x, z), high = .3f + .7f * c * c;
            if (rim * snow < .05f || z > Peak.Edge(x) - .4f && z < 4) continue;
            puffs.Add(new(CreateScale(2.4f + 3.2f * b, high, 1) * CreateTranslation(x, Peak.Height(x, z) + high * .45f, z), new(.95f * rim * snow * strength * (.4f + .6f * a), .9f, a, 1)));
        }
        // Gusts lift whole veils of it over her head.
        for (int i = 0; i < 9; i++)
        {
            float a = Peak.Pick(new(i * 2.9f, 0, 3), 14), b = Peak.Pick(new(i * 1.3f, 0, 8), 15), c = Peak.Pick(new(i * 3.7f, 0, 6), 16);
            const float Room = 52;
            float x = eye.X + Ring.Mod(a * Room + carried.X * (.9f + .3f * c) - eye.X, Room) - Room / 2, z = eye.Z + Ring.Mod(b * Room + carried.Z * (.9f + .3f * c) - eye.Z, Room) - Room / 2;
            float off = Max(Abs(x - eye.X), Abs(z - eye.Z)), rim = Math.Clamp((off - 4) / 5, 0, 1) * (1 - Math.Clamp((off / (Room / 2) - .65f) / .35f, 0, 1)), high = 1.3f + 1.6f * c;
            if (rim < .05f || z > Peak.Edge(x) - .4f && z < 8) continue;
            puffs.Add(new(CreateScale(6 + 5 * b, high, 1) * CreateTranslation(x, Peak.Height(x, z) + high * .6f, z), new(.75f * rim * strength, 1, a, 1)));
        }
        if (puffs.Count > 0)
        {
            puffs.Sort((p, q) => Vector3.DistanceSquared(q.Model.Translation, eye).CompareTo(Vector3.DistanceSquared(p.Model.Translation, eye)));
            _scene.Batches.Add(new(_puff, [.. puffs]) { Passes = RenderPass.Transparent, SoftDistance = .25f, Id = "puffs" });
        }
        // Banks of cloud lie between the mountains.
        var banks = new List<Instance>();
        for (int i = 0; i < 26; i++)
        {
            float a = Peak.Pick(new(i * 5.3f, 0, 2), 21), b = Peak.Pick(new(i * 4.1f, 0, 7), 22), c = Peak.Pick(new(i * 7.7f, 0, 3), 23);
            float turn = i * Tau / 26 + a * .2f + seconds * .0006f, r = 900 + 2600 * b;
            banks.Add(new(CreateScale(260 + 420 * c + r * .06f, 26 + 44 * a, 1) * CreateTranslation(Sin(turn) * r, Peak.Clouds + 4 + 60 * c * a, Cos(turn) * r), new(.42f + .25f * b, .8f, b, 1)));
        }
        banks.Sort((p, q) => q.Model.Translation.LengthSquared().CompareTo(p.Model.Translation.LengthSquared()));
        _scene.Batches.Add(new(_puff, [.. banks]) { Passes = RenderPass.Transparent, SoftDistance = 60, Id = "banks" });
    }

    /// <summary>A flat card. Its texture coordinates are its places, in its own units.</summary>
    private static Mesh Patch(ShaderMaterial shading, float wide, float high)
    {
        Vertex At(float x, float y) => new(new(x * wide, y * high, 0), Vector3.UnitZ, Vector4.One, new(x * wide, y * high));
        return new([At(-1, -1), At(1, -1), At(1, 1), At(-1, 1)], [0, 1, 2, 0, 2, 3]) { Shading = shading };
    }

    private static Mesh Flakes(ShaderMaterial shading)
    {
        const int Count = 9000;
        var vertices = new Vertex[Count * 4];
        var indices = new uint[Count * 6];
        for (int i = 0; i < Count; i++)
        {
            float R(int k) => Peak.Pick(new(i * .731f, 0, i * .117f + k * 9.7f), 40 + k);
            var own = new Vector4(R(0), R(1), R(2), R(3));
            for (int k = 0; k < 4; k++)
            {
                var at = new Vector2(k is 1 or 2 ? 1 : -1, k > 1 ? 1 : -1);
                vertices[i * 4 + k] = new(new(at, 0), Vector3.UnitZ, own, at);
            }
            uint b = (uint)i * 4;
            ((uint[])[b, b + 1, b + 2, b, b + 2, b + 3]).CopyTo(indices, i * 6);
        }
        return new(vertices, indices) { Shading = shading };
    }

    private void Climbing(ProjectGame game, Moment m, WindField wind, CameraPose camera, float away, float blend)
    {
        float grip = game.GripOnLine(blend);
        if (grip > 0)
        {
            // The extra curl is drawn after IK, without moving the anchors of the simulated coat.
            for (int i = 0; i < _pulling.Length; i++) _pulling[i] = Bone.Lerp(m.Before[i], m.After[i], blend);
            Grip.CurlOnLine(_pulling, game.PullAt(blend), grip);
            for (int i = 0; i < _pullShapes.Length; i++) _pullShapes[i] = float.Lerp(m.ShapesBefore[i], m.ShapesAfter[i], blend);
            _pose.SetLocal(_pulling, _pullShapes);
        }
        else _pose.Blend(m.Before, m.After, m.ShapesBefore, m.ShapesAfter, blend);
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
        // Keep the hauling strand inside the grip through the full pull. Only the section above
        // the highest grip angles back into the pulley.
        var guide = pole + new Vector3(0, 1.8f, .08f);
        _scene.Batches.Add(new(_line, [Rope(pole + new Vector3(0, .1f, .08f), guide), Rope(guide, pole + new Vector3(0, top, .045f)),
            Rope(pole + new Vector3(-.035f, .1f, 0), pole + new Vector3(-.03f, top, 0))]) { Id = "halyard" });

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
        _hud.Panel(new(x - 9, h - 29, _words.Value.Layout.Width + 18, 18), new(new(.025f, .033f, .044f, .65f * _hintLight), Radius: 3));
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

    private static Mesh Sea(ShaderMaterial shading)
    {
        const int Turns = 576, Rings = 300;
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

    /// <summary>
    /// The flag: Appwrite's logomark in its pink on its light gray. The outline follows the path data of the official
    /// drawing, in its units: 112 wide and 98 high, with Y down.
    /// </summary>
    private static Atlas Emblem()
    {
        const int W = 1536, H = 972;
        List<Vector2>[] mark =
        [
            Outline(new(111.1f, 73.4729f), "L 111.1 97.9638 L 48.8706 97.9638 C 30.7406 97.9638 14.9105 88.114 6.44112 73.4729 C 5.2099 71.3444 4.13229 69.1113 3.22835 66.7935 " +
                "C 1.45387 62.2516 .338421 57.3779 0 52.2926 L 0 45.6712 C .0734729 44.5379 .189248 43.4135 .340647 42.3025 C .650124 40.0227 1.11768 37.7918 1.73218 35.6232 " +
                "C 7.54544 15.0641 26.448 0 48.8706 0 C 71.2932 0 90.1935 15.0641 96.0068 35.6232 L 69.3985 35.6232 C 65.0302 28.9216 57.4692 24.491 48.8706 24.491 " +
                "C 40.272 24.491 32.711 28.9216 28.3427 35.6232 C 27.0113 37.6604 25.9782 39.9069 25.3014 42.3025 C 24.7002 44.4266 24.3796 46.6664 24.3796 48.9819 " +
                "C 24.3796 56.0019 27.3319 62.3295 32.0653 66.7935 C 36.4515 70.9369 42.3649 73.4729 48.8706 73.4729"),
            Outline(new(111.1f, 42.3027f), "L 111.1 66.7937 L 65.6759 66.7937 C 70.4094 62.3297 73.3616 56.0021 73.3616 48.9821 C 73.3616 46.6666 73.041 44.4268 72.4399 42.3027")
        ];
        var noise = new TerrainNoise(5, 0, new TerrainLayer(90, 1, 5));
        // A little lighter than #FD366E, which the low sun and the weave would turn to red.
        Vector3 pink = new(253, 66, 128), gray = new(237, 237, 240);
        var pixels = new byte[W * H * 4];
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                const float Size = .60f * H / 98;
                int inside = 0;
                for (int k = 0; k < 16; k++)
                {
                    var p = new Vector2((x + (k % 4 + .5f) / 4 - W / 2f) / Size + 55.55f, (y + (k / 4 + .5f) / 4 - H / 2f) / Size + 49);
                    if (Inside(mark[0], p) || Inside(mark[1], p)) inside++;
                }
                // A stripe along the top and the bottom.
                float stripe = Math.Clamp(H * .055f - Min(y, H - 1 - y), 0, 1), fade = .95f + .10f * noise.Height(x * .85f + 300, y * .85f);
                var c = Vector3.Lerp(gray, pink, Max(stripe, inside / 16f)) * fade;
                int i = (y * W + x) * 4;
                for (int k = 0; k < 3; k++) pixels[i + k] = (byte)Math.Clamp(c[k], 0, 255);
                pixels[i + 3] = 255;
            }
        });
        return new(W, H, pixels);
    }

    /// <summary>The lines (L) and curves (C) of a drawing as one closed ring of points.</summary>
    private static List<Vector2> Outline(Vector2 start, string path)
    {
        var words = path.Split(' ');
        var ring = new List<Vector2> { start };
        for (int i = 0; i < words.Length;)
        {
            Vector2 At(int k) => new(float.Parse(words[i + 1 + k * 2], CultureInfo.InvariantCulture), float.Parse(words[i + 2 + k * 2], CultureInfo.InvariantCulture));
            if (words[i] == "L") { ring.Add(At(0)); i += 3; continue; }
            Vector2 a = ring[^1], b = At(0), c = At(1), d = At(2);
            for (int k = 1; k <= 24; k++)
            {
                float t = k / 24f, s = 1 - t;
                ring.Add(s * s * s * a + 3 * s * s * t * b + 3 * s * t * t * c + t * t * t * d);
            }
            i += 7;
        }
        return ring;
    }

    private static bool Inside(List<Vector2> ring, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = ring.Count - 1; i < ring.Count; j = i++)
        {
            Vector2 a = ring[i], b = ring[j];
            if (a.Y > p.Y != b.Y > p.Y && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
        }
        return inside;
    }
}
