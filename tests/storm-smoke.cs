// Play The Storm on the CPU. The demo must bring the medicine from the bridge to the helicopter at the bow, tick for tick the
// same each time, and thunder and the tanker's blast must arrive as late as their distance asks. Play it once more with a
// player's keys. Then let go before every wave, stand still until the case is empty, and come back at the last place. Walk
// everywhere and look for traps, and look at the ship from the sea. Prepare frames without a GPU. With a browser, compare
// the game in WebAssembly and the pictures of both renderers.
// Usage: dotnet run -c Release tests/storm-smoke.cs [-- --headless | --out NEW_DIRECTORY]
#:project Support/Mantis.TestSupport.csproj
#:project ../samples/Storm/Game.csproj
#:property PublishAot=false
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Mantis.TestSupport;
using MantisProject;

const int Width = 640, Height = 360, Bars = 97, Every = 20;
return await Check.Run(async () =>
{
    // The demo plays the bundled replay to its end.
    var states = new List<string>();
    var story = new List<(int Tick, string Event)>();
    var pilot = Start();
    double bowIn = 0, heel = 0;
    void Watch(ProjectGame game)
    {
        if (game.Tick % Every == 0) states.Add(Text(game));
        foreach (var e in game.Events) story.Add((game.Tick, $"{e.Kind}:{e.ObjectId}"));
        ref readonly var ship = ref game.Now.Ship;
        (bowIn, heel) = (Math.Max(bowIn, ship.BowDepth), Math.Max(heel, Math.Abs(ship.Heel)));
        foreach (var e in game.Events)
        {
            // Light arrives at once. Sound takes a second for 343 meters, and in a tick the ship comes a little closer to it.
            if (e.Kind != "thunder") continue;
            int shape = int.Parse(e.ObjectId.Split('-')[1]);
            var stroke = game.Now.Sky[shape % Storm.Kept];
            Check.Equal(shape, stroke.Shape);
            double late = Vector2.Distance(stroke.Place, game.Now.Ship.Place) / 343 * 60;
            Check.That(Math.Abs(game.Now.Clock - stroke.At - late) < 1.1, (game.Tick, stroke, late));
        }
    }
    Watch(pilot);
    while (pilot.StepCommand(Recorded(pilot.Tick))) Watch(pilot);
    int home = Seen("home:medicine"), clip = Seen("clip:medicine"), struck = Seen("struck:mast"), blast = Seen("blast:arcturus");
    Check.That(pilot.IsComplete && pilot.Succeeded && clip is > 4000 and < 7000, (pilot.Tick, clip, pilot.State.ToJsonString()));
    string[] beats = ["take:medicine", "stage:Cold", "stage:Fallen", "stage:Fire", "shock:petrel", "take:extinguisher", "out:fire-1", "out:fire-2", "out:fire-3", "burst:tank", "stage:Hold", "struck:mast", "open:bulkhead", "stage:Open", "stage:Bow", "calm:sea", "stage:Home", "home:medicine"];
    Check.Equal(string.Join(' ', beats), string.Join(' ', story.Select(e => e.Event).Where(beats.Contains)));
    // The first job is in the player's hands at once, and every place has something of its own.
    Check.That(Seen("take:medicine") < Crossing.Intro + 60, "the way starts early");
    int Seen(string what) => story.First(e => e.Event == what).Tick;
    foreach (string kind in new[] { "radio", "wave-call", "slam", "slap", "snap", "bang", "splash", "drenched", "surge", "slide", "stop", "wheel", "ignite", "hiss", "thunder", "step" })
        Check.That(story.Any(e => e.Event.StartsWith(kind)), $"nothing {kind}");
    Check.That(!story.Any(e => e.Event.Split(':')[0] is "swept" or "hit" or "lost") && pilot.Now.Doses == Crossing.Full, "the demo breaks no glass");
    // A recording holds one object for each thing.
    Check.That(pilot.State.All(p => p.Value is JsonObject), pilot.State.ToJsonString());
    // She is heavy: the bow dives into the swell, and she rolls far only where the containers slide.
    Check.That(bowIn is > 18 and < 45 && heel < .45, (bowIn, heel));
    Console.WriteLine($"The helicopter had the case at tick {clip}. The bow went {bowIn:0} m deep and she rolled {heel * 57.3:0} degrees at most.");
    Console.WriteLine($"Heard {story.Count(e => e.Event.StartsWith("thunder"))} thunders on time. The blast needed {Seen("shock:petrel") - blast} ticks.");

    Parallel.Invoke(Repeat, Player, Careless, Empty, Places, Body, Parts, Frames);

    // The same crossing once more, and jumps into it and back.
    void Repeat()
    {
        var session = new GameSession(Start());
        foreach (int tick in new[] { home - home % Every, struck - struck % Every + 5 * Every, blast - blast % Every, pilot.Tick - pilot.Tick % Every })
        {
            Check.Equal(tick, session.Seek(tick));
            Check.Equal(states[tick / Every], Text((ProjectGame)session.Game));
        }
    }

    // A player walks after five seconds, sooner with a key. Their keys reach the bow as well. Afterwards R plays again.
    void Player()
    {
        foreach (int skip in new[] { 0, 60 })
        {
            var first = Start();
            while (first.Now.IntroLeft > 0) first.StepCommand(first.Tick == skip && skip > 0 ? new(Pressed: PlayerButtons.Jump) : default);
            Check.That(first.Tick <= (skip > 0 ? 95 : 300) && first.Now.FreeAt == first.Now.Clock, first.Tick);
            var stood = first.Now.Walker.Feet;
            for (int i = 0; i < 60; i++) first.StepCommand(new(MoveY: 1));
            Check.That(Vector3.Distance(stood, first.Now.Walker.Feet) > 1, (skip, stood, first.Now.Walker.Feet));
        }
        var (game, hands) = (Start(), new Pilot());
        while (game.Now.Stage is not (Stage.Home or Stage.Lost) && game.Tick < 9000) Check.That(game.StepCommand(hands.Play(game)) && !game.Piloted, game.Tick);
        Check.That(game.Now.Stage == Stage.Home && game.Now.Doses == Crossing.Full, game.State.ToJsonString());
        for (int i = 0; i < 2400; i++) game.StepCommand(default);
        Check.That(!game.IsComplete, "the score stays until the player leaves");
        game.StepCommand(new(Pressed: PlayerButtons.Reload));
        Check.That(game.Now.Stage == Stage.Bridge && game.Now.Clock == 0 && game.Now.Doses == Crossing.Full && !game.Now.Carrying, game.State.ToJsonString());
    }

    // Without a hand on the rail every wave takes the captain and some of the medicine, but the way goes on.
    void Careless()
    {
        var (game, hands) = (Start(), new Pilot());
        int swept = 0;
        while (game.Now.Stage is not (Stage.Home or Stage.Lost) && game.Tick < 12000)
        {
            var keys = hands.Play(game);
            game.StepCommand(keys with { Held = keys.Held & ~PlayerButtons.Jump });
            swept += game.Events.ToArray().Count(e => e.Kind == "swept");
            Check.That(game.Now.Walker.Feet is { Z: > -16 and < 16, X: > -76 and < 100 }, game.Now.Walker.Feet);
        }
        Check.That(game.Now.Stage == Stage.Home && swept >= 4 && game.Now.Falls == swept && game.Now.Doses is >= 80 and < Crossing.Full, (game.Now.Stage, swept, game.Now.Doses));
        Console.WriteLine($"Swept away {swept} times without the rail, and {game.Now.Doses} doses were left.");
    }

    // Whoever stands on the open hatches and looks at the sea loses all of it, and starts again from there.
    void Empty()
    {
        var (game, hands) = (Start(), new Pilot());
        while (game.Now.Stage != Stage.Open) game.StepCommand(hands.Play(game));
        for (int i = 0; i < 12000 && game.Now.Stage != Stage.Lost; i++) game.StepCommand(default);
        Check.That(game.Now.Stage == Stage.Lost && game.Now.Doses == 0 && game.Now.Falls == 10, game.State.ToJsonString());
        for (int i = 0; i < 95; i++) game.StepCommand(new(Pressed: PlayerButtons.Reload));
        Check.That(game.Now.Stage == Stage.Open && game.Now.Doses == Crossing.Full && game.Now.Falls == 0 && !game.Now.Power, game.State.ToJsonString());
        Console.WriteLine("The case was empty after ten falls, and back at the open hatches.");
    }

    // From every place that a person can walk to, they can also walk on to the next goal.
    void Places()
    {
        foreach (var (area, from, goal) in new (Area, Vector3, Vector3)[]
        {
            (Area.Bridge, Route.Start, Route.WingDoor), (Area.Deck, Route.DeckDoor, Route.Hut), (Area.Hold, Route.Landing, Route.Ladder), (Area.Deck, Route.Out, Route.Circle)
        })
        {
            var places = new Dictionary<(int, int, int), Vector3> { [Key(from)] = from };
            var back = new Dictionary<(int, int, int), List<(int, int, int)>>();
            var next = new Queue<Vector3>([from]);
            while (next.TryDequeue(out var at))
                for (int d = 0; d < 8; d++)
                {
                    var to = at;
                    for (int n = 0; n < 2; n++) to = Route.Move(area, to, new Vector2(to.X, to.Z) + .1f * new Vector2(MathF.Cos(d * MathF.PI / 4), MathF.Sin(d * MathF.PI / 4)), []);
                    if (Key(to) == Key(at)) continue;
                    if (!back.TryGetValue(Key(to), out var list)) back[Key(to)] = list = [];
                    list.Add(Key(at));
                    if (places.TryAdd(Key(to), to)) next.Enqueue(to);
                }
            var good = places.Where(p => Vector3.Distance(p.Value, goal) < .8f).Select(p => p.Key).ToHashSet();
            var open = new Queue<(int, int, int)>(good);
            while (open.TryDequeue(out var key)) foreach (var before in back.GetValueOrDefault(key) ?? []) if (good.Add(before)) open.Enqueue(before);
            Check.That(places.Count > 1000 && places.Keys.All(good.Contains), (area, places.Count, good.Count, places.FirstOrDefault(p => !good.Contains(p.Key)).Value));
            Clear(area, places.Values);
        }
        static (int, int, int) Key(Vector3 p) => ((int)MathF.Round(p.X / .15f), (int)MathF.Round(p.Z / .15f), (int)MathF.Round(p.Y / 1.2f));
    }

    // Wherever the captain stands, nothing that is built into the ship comes so close to the eyes that one looks into it.
    void Clear(Area area, IEnumerable<Vector3> places)
    {
        const float Free = .2f, Cell = .5f;
        var eyes = places.Select(p => p + new Vector3(0, Walker.Eyes, 0)).ToLookup(Cells);
        var game = Start();
        while (game.Now.Walker.Area != area && game.StepCommand(Recorded(game.Tick))) ;
        for (int i = 0; i < 30; i++) game.StepCommand(Recorded(game.Tick));
        Check.Equal(area, game.Now.Walker.Area);
        var pose = game.Now.Ship.Pose;
        Matrix4x4.Invert(Matrix4x4.CreateFromQuaternion(pose.Rotation) * Matrix4x4.CreateTranslation(pose.Position), out var back);
        int near = 0;
        foreach (var batch in game.Draw(true, 16f / 9, 0, 1).Batches)
        {
            if ((batch.Passes & RenderPass.Color) == 0 || batch.Mesh.Shading?.Shader.Name is not (null or "hull")) continue;
            foreach (var instance in batch.Instances)
            {
                // What stands still on the ship has no place of its own.
                var model = instance.Model * back;
                if (model.Translation.Length() > .05f || MathF.Abs(model.M11 - 1) + MathF.Abs(model.M33 - 1) > .01f) continue;
                for (int i = 0; i < batch.Mesh.Indices.Length; i += 3)
                {
                    var (a, b, c) = (Corner(i), Corner(i + 1), Corner(i + 2));
                    var (low, high) = (Cells(Vector3.Min(a, Vector3.Min(b, c)) - new Vector3(Free)), Cells(Vector3.Max(a, Vector3.Max(b, c)) + new Vector3(Free)));
                    for (int x = low.X; x <= high.X; x++)
                        for (int y = low.Y; y <= high.Y; y++)
                            for (int z = low.Z; z <= high.Z; z++)
                                foreach (var eye in eyes[(x, y, z)])
                                {
                                    near++;
                                    Check.That(Vector3.Distance(eye, Nearest(eye, a, b, c)) > Free, (area, eye, Nearest(eye, a, b, c), "is in the way of the eyes"));
                                }
                }
                Vector3 Corner(int i) => batch.Mesh.Vertices[batch.Mesh.Indices[i]].Position;
            }
        }
        Check.That(near > 1000, (area, near));
        static (int X, int Y, int Z) Cells(Vector3 p) => ((int)MathF.Floor(p.X / Cell), (int)MathF.Floor(p.Y / Cell), (int)MathF.Floor(p.Z / Cell));
    }

    static Vector3 Nearest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        var n = Vector3.Cross(b - a, c - a);
        if (n.LengthSquared() > 1e-12f)
        {
            var on = p - n * (Vector3.Dot(p - a, n) / n.LengthSquared());
            if (Vector3.Dot(Vector3.Cross(b - a, on - a), n) >= 0 && Vector3.Dot(Vector3.Cross(c - b, on - b), n) >= 0 && Vector3.Dot(Vector3.Cross(a - c, on - c), n) >= 0) return on;
        }
        return new[] { Side(a, b), Side(b, c), Side(c, a) }.MinBy(q => Vector3.DistanceSquared(p, q));
        Vector3 Side(Vector3 from, Vector3 to) => from + (to - from) * Math.Clamp(Vector3.Dot(p - from, to - from) / MathF.Max(1e-12f, (to - from).LengthSquared()), 0, 1);
    }

    // Seen from the sea, the plates of the ship face the viewer. With their backs to them they are not drawn, and she has no body.
    void Body()
    {
        var hull = Start().Draw(true, 16f / 9, 0, .5f).Batches.Single(b => b.Mesh.Shading?.Shader.Name == "hull").Mesh;
        int plates = 0;
        for (int i = 0; i < hull.Indices.Length; i += 3)
        {
            var (a, b, c) = (At(i), At(i + 1), At(i + 2));
            var middle = (a + b + c) / 3;
            // Where the side rises to the raised deck, it has plates on the inside too.
            if (middle is not { X: > -90 and < 90, Y: > -4 and < 10 } || middle.X is > 76 and < 78) continue;
            Check.That(Vector3.Cross(b - a, c - a).Z * middle.Z > 0, (middle, "faces inwards"));
            plates++;
        }
        Check.That(plates > 2000, plates);
        Vector3 At(int i) => hull.Vertices[hull.Indices[i]].Position;

        // On the way to the bow nobody looks through her either: before the step to the raised deck, on the way up, and at the foremast.
        var game = Start();
        var pose = game.Now.Ship.Pose;
        Matrix4x4.Invert(Matrix4x4.CreateFromQuaternion(pose.Rotation) * Matrix4x4.CreateTranslation(pose.Position), out var back);
        var faces = new List<(Vector3 A, Vector3 Ab, Vector3 Ac, bool Both)>();
        foreach (var batch in game.Draw(true, 16f / 9, 0, 1).Batches)
        {
            if ((batch.Passes & RenderPass.Color) == 0 || batch.Mesh.Shading?.Shader.Name is not (null or "hull")) continue;
            bool both = batch.Mesh.Shading == null && batch.Mesh.Maps is not { DoubleSided: false };
            foreach (var instance in batch.Instances)
            {
                var model = instance.Model * back;
                if (MathF.Abs(model.M41) > 130 || MathF.Abs(model.M42) > 60 || MathF.Abs(model.M43) > 40) continue;
                for (int i = 0; i < batch.Mesh.Indices.Length; i += 3)
                {
                    var (a, b, c) = (Corner(i), Corner(i + 1), Corner(i + 2));
                    if (MathF.Max(a.X, MathF.Max(b.X, c.X)) > 60) faces.Add((a, b - a, c - a, both));
                }
                Vector3 Corner(int i) => Vector3.Transform(batch.Mesh.Vertices[batch.Mesh.Indices[i]].Position, model);
            }
        }
        foreach (var eye in new Vector3[] { new(68, 14.2f, 0), new(75.2f, 14.6f, 0), new(94.4f, 14.9f, .8f), new(99, 13.9f, -2) })
        {
            int seen = 0, through = 0;
            Parallel.For(0, 500, n =>
            {
                float y = 1 - (2 * n + 1) / 500f, turn = n * 2.399963f, flat = MathF.Sqrt(1 - y * y);
                var way = new Vector3(flat * MathF.Cos(turn), y, flat * MathF.Sin(turn));
                float first = 1e9f, drawn = 1e9f;
                foreach (var (a, ab, ac, both) in faces)
                {
                    var p = Vector3.Cross(way, ac);
                    float turned = Vector3.Dot(ab, p);
                    if (MathF.Abs(turned) < 1e-9f) continue;
                    var s = eye - a;
                    var q = Vector3.Cross(s, ab);
                    float u = Vector3.Dot(s, p) / turned, v = Vector3.Dot(way, q) / turned, far = Vector3.Dot(ac, q) / turned;
                    if (u < 0 || v < 0 || u + v > 1 || far < .02f) continue;
                    first = MathF.Min(first, far);
                    if (both || turned > 0) drawn = MathF.Min(drawn, far);
                }
                if (first < 1e9f) Interlocked.Increment(ref seen);
                // The far side of a thin plate counts as closed.
                if (drawn - first > .35f) Interlocked.Increment(ref through);
            });
            Check.That(seen > 200 && through < 3, (eye, seen, through, "looks through the ship"));
        }
    }

    // The ship parts the sea: her bow throws water to both sides, a wave piles up on the side that it hits, and foam stays behind.
    void Parts()
    {
        var game = Start();
        float port = 0, starboard = 0, piled = 0, far = 0;
        while (game.Tick < 960 && game.StepCommand(Recorded(game.Tick)))
        {
            port = MathF.Max(port, Thrown(80, -20));
            starboard = MathF.Max(starboard, Thrown(80, 20));
            far = MathF.Max(far, MathF.Abs(Thrown(150, 0)));
            // The first wave that the mate calls comes from starboard.
            if (game.Tick > 760) piled = MathF.Max(piled, Thrown(0, 20) - Thrown(0, -20));
        }
        Check.That(port > 3 && starboard > 3 && piled > 2 && far < .3f && game.Swash.White > .03f, (port, starboard, piled, far, game.Swash.White));
        Console.WriteLine($"She throws water {port:0.0} m up to port and {starboard:0.0} m to starboard, and a wave stands {piled:0.0} m higher where it hits her.");

        float Thrown(float along, float across) => game.Swash.Height(game.Now.Ship.Place + game.Now.Ship.Way * along + game.Now.Ship.Beam * across);
    }

    // Drawing reads the crossing and changes nothing. Any frame can be the first one.
    void Frames()
    {
        var game = Start();
        int drawn = 0, heard = 0;
        // Whatever shows up on the way was prepared before the start, so no frame waits for it.
        var prepared = new HashSet<(string, RenderPass)>();
        foreach (var look in game.Looks(true, 16f / 9))
        {
            Check.That(RenderGraph.ForScene(look) != null, "looks");
            prepared.UnionWith(Shaders(look));
        }
        while (game.StepCommand(Recorded(game.Tick)))
        {
            foreach (var e in game.Events)
            {
                game.RumbleFor(e);
                if (game.SpatialSoundFor(e) != null) heard++;
            }
            if (game.Tick % Every == 0) Check.Equal(states[game.Tick / Every], Text(game));
            if (game.Tick == 680)
            {
                Check.That(game.Now.Carrying && !game.Draw(true, 16f / 9, 0, .5f).Batches.Any(b => b.FirstPerson),
                    "the medicine rides below view on the open deck");
            }
            if (game.Tick is >= 4008 and <= 4014)
            {
                var reach = game.Draw(true, 16f / 9, 0, .5f);
                Check.That(!reach.Batches.Any(b => b.Id == "line-grip"), "reach for the mast without switching grips");
            }
            if (game.Tick is 895 or 1920 or 1950 or 2500 or 4130)
            {
                // A safety line, carrying and spraying foam, the torch and the foremast.
                CheckHands(game.Draw(true, 16f / 9, 0, .5f), game.Tick);
                CheckHands(game.Draw(true, 9f / 16, 0, .5f), game.Tick);
            }
            if (game.Tick % 53 != 0) continue;
            var scene = game.Draw(true, 16f / 9, 0, .5f);
            Check.That(RenderGraph.ForScene(scene) != null && scene.Batches.Count > 12, (game.Tick, scene.Batches.Count));
            foreach (var shader in Shaders(scene)) Check.That(prepared.Contains(shader), (game.Tick, shader, "was not prepared"));
            drawn++;
        }
        Check.That(heard > 300, heard);
        Console.WriteLine($"Prepared {drawn} frames and played {heard} sounds on the way.");

        static IEnumerable<(string, RenderPass)> Shaders(Scene scene) => scene.Batches.Where(b => b.Mesh.Shading != null).Select(b => (b.Mesh.Shading!.Shader.Name, b.Passes));
    }

    static void CheckHands(Scene scene, int tick)
    {
        Matrix4x4 Pose(string id) => scene.Batches.Single(b => b.Id == id).Instances[0].Model;
        Check.That(!scene.Batches.Any(b => b.Id is "left-glove" or "left-sleeve"), "case stays out of view");
        Check.That(scene.Batches.Any(b => b.Id == "line-grip") == (tick == 895), (tick, "safety line"));
        var hand = Pose("right-glove");
        var sleeve = Pose("right-sleeve");
        var wrist = sleeve.Translation - hand.Translation;
        var along = Vector3.Dot(Vector3.Normalize(wrist), Vector3.TransformNormal(Vector3.UnitX, hand));
        Check.That(wrist.Length() is > .07f and < .11f && MathF.Abs(along) < .72f, (tick, wrist, along));
        var grip = Vector4.Transform(new Vector4(hand.Translation, 1), scene.ViewProjection);
        Check.That(MathF.Abs(grip.X) < grip.W && MathF.Abs(grip.Y) < grip.W, (tick, grip));

        // The last row of the fabric is the shoulder. Its position along the
        // forearm axis changes with the bend, but its texture coordinate does not.
        var vertices = scene.Batches.Single(b => b.Id == "right-sleeve").Mesh.Vertices;
        var project = sleeve * scene.ViewProjection;
        foreach (var v in vertices.Where(v => v.UV.Y == vertices[^1].UV.Y))
        {
            var p = Vector4.Transform(new Vector4(v.Position, 1), project);
            Check.That(p.Z < 0 || MathF.Abs(p.X) > p.W || MathF.Abs(p.Y) > p.W, (tick, p));
        }
        if (tick is 895 or 4130) return; // The player can look away from a fixed rail.
        var bend = Vector3.Dot(Vector3.Normalize(wrist), Vector3.TransformNormal(Vector3.UnitZ, sleeve));
        Check.That(bend > .58f, (tick, bend));

        if (tick != 2500) return;
        var torch = Pose("torch");
        var lens = Vector3.Transform(new Vector3(0, .158f, 0), torch);
        var axis = Vector3.TransformNormal(Vector3.UnitY, torch);
        Check.That(scene.LocalLights.Any(l => l.IsSpot && Vector3.Distance(lens, l.Position) < .001f &&
            Vector3.Dot(axis, l.Direction) > .999f), "torchlight must leave the lens");
        // The wrist is below and behind the barrel. The thumb reaches the
        // switch on top, towards the lens. An overhand grip fails both checks.
        Check.That(Vector3.Dot(wrist, axis) < -.045f &&
            Vector3.Dot(wrist, Vector3.TransformNormal(-Vector3.UnitX, torch)) < -.02f, (tick, wrist));
        var button = Vector3.Transform(new Vector3(-.022f, .045f, -.009f), Pose("switch"));
        var glove = scene.Batches.Single(b => b.Id == "right-glove").Mesh;
        Check.That(glove.Vertices.Any(v => Vector3.Distance(Vector3.Transform(v.Position, hand), button) < .005f),
            "the thumb must touch the switch");
    }
    if (args.Contains("--headless")) return;

    // A wave that stands over the rail, the hold by torchlight, the open hatches with their waterspouts, and the island.
    int[] shots = [Seen("drenched:captain") - 9, struck + 160, Seen("stage:Bow") - 100, home + 100];
    using var scratch = new RenderProbe.Scratch("mantis-storm-");
    var output = RenderProbe.OutDirectory([.. args], "tests/storm-smoke.cs");
    var project = Path.Combine(Repo.Root, "samples", "Storm");
    var site = Path.Combine(scratch.Path, "site");
    Cli.Output(TimeSpan.FromSeconds(900), "export", "web", "--project", project, "--out", site, "--no-aot");
    var native = shots.Select((tick, i) =>
    {
        var path = Path.Combine(scratch.Path, $"native-{tick}.png");
        Cli.Output(TimeSpan.FromSeconds(300), ["capture", "--project", project, .. i > 0 ? ["--no-build"] : Array.Empty<string>(), "--tick", $"{tick}",
            "--width", $"{Width}", "--height", $"{Height}", "--quality", "review", "--out", path]);
        return Rgb.Load(path);
    }).ToArray();
    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    // Pages work side by side, because much of each one runs on a single thread.
    await Task.WhenAll(Enumerable.Range(0, shots.Length).Select(Compare));

    async Task Compare(int i)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = Width, Height = Height + Bars }, DeviceScaleFactor = 1 });
        page.SetDefaultTimeout(600000);
        var errors = Browser.Errors(page);
        await Browser.SmallFirstFrame(page);
        await page.GotoAsync($"{server.Url}?quality=review&profile=1&capture=1&tick={shots[i]}");
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
        // The page draws again once its bars have taken their part.
        await page.WaitForFunctionAsync($"!window.mantisRenderer.busy && document.querySelector('canvas').height === {Height}");
        var picture = await Browser.Frame(page);
        if (output != null)
        {
            File.WriteAllBytes(Path.Combine(output, $"storm-{shots[i]}-native.png"), native[i].Png());
            File.WriteAllBytes(Path.Combine(output, $"storm-{shots[i]}-browser.png"), picture.Png());
        }
        double mean = native[i].MeanDifference(picture);
        Console.WriteLine($"tick {shots[i]}: desktop and browser differ by {mean:0.00} of 255 on average");
        Check.That(mean < 3, mean);
        if (i == 0)
        {
            var web = JsonNode.Parse(await page.EvaluateAsync<string>("""
                async ([last, every]) => {
                    const runtime = getDotnetRuntime(0)
                    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
                    const game = Mantis.Web.Program
                    game.Seek(0)
                    const states = [], start = performance.now()
                    for (let i = every; i <= last; i += every) {
                        if (game.Advance(every, -1) !== i) throw Error('Stopped before tick ' + i)
                        states.push(JSON.parse(game.Snapshot()).state)
                    }
                    return JSON.stringify({ states, ms: (performance.now() - start) / last })
                }
                """, new[] { pilot.Tick - pilot.Tick % Every, Every }))!;
            var seen = web["states"]!.AsArray();
            for (int s = 0; s < seen.Count; s++) Check.Equal(states[s + 1], seen[s]!.ToJsonString());
            Console.WriteLine($"Matched {seen.Count} moments of the crossing in Chromium WebAssembly, {(double)web["ms"]!:0.00} ms per tick.");
        }
        Check.That(errors.Count == 0, string.Join('\n', errors));
        await page.CloseAsync();
    }
});

static ProjectGame Start()
{
    var game = new ProjectGame();
    game.Reset();
    return game;
}

/// The bundled replay: one key starts the demo.
static PlayerCommand Recorded(int tick) => tick == 0 ? new(Pressed: PlayerButtons.Use, Held: PlayerButtons.Use) : tick == 1 ? new(Released: PlayerButtons.Use) : default;

static string Text(ProjectGame game) => game.State.ToJsonString();
