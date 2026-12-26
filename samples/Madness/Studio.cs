using System.Globalization;
using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Switches for people who build the game. They change nothing unless they are set.
///   MAD_STAGE=camp                start in a chapter, by its name or number. "camp:graves" starts at a beat of it, and "end" at the last page
///   MAD_STAGE=show:oldone         look at one thing under lamps, see <see cref="Show"/>
///   MAD_RUN=1                     the game plays itself: it follows the goals and presses the buttons. With MAD_STAGE from there
///   MAD_HOP=20                    leave each chapter after so many seconds for the next one, to see in some minutes what one session keeps in memory
///   MAD_EYE=x,y,z:x,y,z:degrees   take the picture from a point toward another one. Several with ";" between them take turns, tick by tick
///   MAD_CHASE=orca-1:8,3,2       the camera goes with somebody, so many metres beside him, above and behind him in the world. Add :degrees for another lens
///   MAD_AIR=snow=1,wind=18,mist=.4  another weather: height, way, wind, gusts, snow, drift, cloud, mist, cold, deep, dark
///   MAD_FACTS=walls.coming        what has already happened, separated by commas
///   MAD_CUE=crack,step            say these cues in turn, one a second from tick 20, two metres before the player
///   MAD_HISTORY=rebellion:2       with MAD_STAGE=walls, begin inside one of the four histories, at one of its stages
///   MAD_GREY=1                    draw only the stand-ins and the solids
///   MAD_PAGE=text:4               look at a page of the notebook, or at two: draw:4,text:4
///   MAD_READ=list@60            read a loose paper from this tick on, see Story/Papers.cs
///   MAD_PRESS=pause@60,down@90    press these buttons at these ticks, for four ticks: up, down, left, right, or an action such as interact or pause
///   MAD_HAND=file                 play by hand from a terminal, see <see cref="Hand"/>
///   MAD_BACK=1200                with MAD_RUN, whoever flees looks over the shoulder for a second from this tick of the beat
///   MAD_COUNT=file                write what the scene submits, heaviest first, and how much is in view, into a file when the picture is taken
/// </summary>
internal static class Studio
{
    private static string? Read(string name) => Environment.GetEnvironmentVariable("MAD_" + name) is { Length: > 0 } text ? text : null;
    public static readonly string? Stage = Read("STAGE") is { } stage && !stage.StartsWith("show:") ? stage : null;
    /// <summary>What to look at under lamps.</summary>
    public static readonly string? Showing = Read("STAGE") is { } stage && stage.StartsWith("show:") ? stage[5..] : null;
    /// <summary>A paper to read, and when.</summary>
    public static readonly (string Paper, int At)? Paper = Read("READ")?.Split('@') is { } read ? (read[0], read.Length > 1 ? int.Parse(read[1]) : 60) : null;
    public static readonly bool Run = Read("RUN") != null, Grey = Read("GREY") != null;
    public static readonly string[] Facts = Read("FACTS")?.Split(',') ?? [];
    private static readonly CameraPose[] Eyes = Read("EYE")?.Split(';').Select(e => Pose(e)!.Value).ToArray() ?? [];
    /// <summary>The camera of MAD_EYE. Of several, each tick shows the next, so that one run of the game can take them all.</summary>
    public static CameraPose? Eye => s_chased ?? (Eyes.Length == 0 ? null : Eyes[Turn % Eyes.Length]);
    private static CameraPose? s_chased; private static readonly string[]? s_chase = Read("CHASE")?.Split(':');
    /// <summary>Move the camera of MAD_CHASE along. While he is not there it stays where it was.</summary>
    public static void Chase(World world) { if (s_chase == null || world.Beings.Find(b => b.Id == s_chase[0]) is not { } being) return; var off = s_chase[1].Split(',').Select(Number).ToArray(); s_chased = new(being.Feet + new Vector3(off[0], off[1], off[2]), being.Feet, (s_chase.Length > 2 ? Number(s_chase[2]) : 60) * MathF.PI / 180); }
    /// <summary>Art/stops.cs hears which part of a picture is done, to name the one that took so long.</summary>
    public static Action<string>? Passed { get; set; }
    public static int Turn { get; set; }
    private static readonly string[] Cues = Read("CUE")?.Split(',') ?? [];
    public static readonly string[]? Page = Read("PAGE")?.Split(',');
    private static readonly string? Tally = Read("COUNT");
    public static readonly string? History = Read("HISTORY");
    public static readonly string? Weather = Read("AIR");

    private static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);
    private static CameraPose? Pose(string? text)
    {
        if (text?.Split(':') is not { Length: >= 2 } parts) return null;
        static Vector3 Point(string s) { var n = s.Split(',').Select(Number).ToArray(); return new(n[0], n[1], n[2]); }
        return new(Point(parts[0]), Point(parts[1]), (parts.Length > 2 ? Number(parts[2]) : 60) * MathF.PI / 180);
    }

    private static readonly int s_back = int.TryParse(Read("BACK"), out int back) ? back : int.MaxValue;
    /// <summary>After how many ticks a chapter gives way to the next one, or -1.</summary>
    public static readonly int Hop = int.TryParse(Read("HOP"), out int hop) ? hop * 60 : -1;
    /// <summary>Whether whoever plays by itself looks over the shoulder now.</summary>
    public static bool Glances(int tick) => tick >= s_back && tick < s_back + 60;

    /// <summary>The weather with the changes of MAD_AIR.</summary>
    public static Air Air(Air air)
    {
        foreach (string change in Weather?.Split(',') ?? [])
        {
            var (name, value) = (change.Split('=')[0], Number(change.Split('=')[1]));
            air = name switch
            {
                "height" => air with { SunHeight = value }, "way" => air with { SunWay = value }, "wind" => air with { Wind = Vector2.Normalize(air.Wind + new Vector2(.01f, 0)) * value }, "gusts" => air with { Gusts = value }, "snow" => air with { Snow = value },
                "drift" => air with { Drift = value }, "cloud" => air with { Cloud = value }, "mist" => air with { Mist = value }, "cold" => air with { Cold = value }, "deep" => air with { Deep = value }, "dark" => air with { Dark = value }, _ => throw new ArgumentException($"MAD_AIR: unknown '{name}'."),
            };
        }
        return air;
    }

    private static readonly (string Name, int At)[] Keys = Read("PRESS")?.Split(',').Select(k => (k.Split('@')[0], int.Parse(k.Split('@')[1]))).ToArray() ?? [];
    /// <summary>Nobody plays but MAD_PRESS.</summary>
    public static bool Hands => Keys.Length > 0;
    /// <summary>The buttons of MAD_PRESS.</summary>
    public static PlayerCommand Press(PlayerCommand command, int tick)
    {
        foreach (var (name, at) in Keys) if (tick >= at && tick < at + 4) command = name switch { "up" => command with { MoveY = 1 }, "down" => command with { MoveY = -1 }, "left" => command with { MoveX = -1 }, "right" => command with { MoveX = 1 }, _ => Button(command, Enum.Parse<PlayerButtons>(name, true), tick == at) };
        return command;
        static PlayerCommand Button(PlayerCommand c, PlayerButtons b, bool first) => c with { Held = c.Held | b, Pressed = first ? c.Pressed | b : c.Pressed };
    }

    /// <summary>
    /// MAD_HAND=file plays what stands in the file, and waits for more lines at its end, so that one can look at the pictures and then decide. "end" stops it.
    /// A line is SECONDS and then what the hands do for so long: w a s d, names of buttons such as interact or sprint, "look=30,-5" for degrees to the right and up. "1.5 w sprint look=20,0"
    /// </summary>
    public static bool ByHand => s_script != null;
    private static readonly string? s_script = Read("HAND"); private static readonly List<PlayerCommand> Script = []; private static int s_lines;
    public static PlayerCommand Hand(int tick)
    {
        while (Script.Count <= tick)
        {
            // Only whole lines count. Somebody may be writing just now.
            string text = File.Exists(s_script!) ? File.ReadAllText(s_script!) : ""; string[] lines = text[..(text.LastIndexOf('\n') + 1)].Split('\n', StringSplitOptions.RemoveEmptyEntries);
            if (s_lines >= lines.Length) { Thread.Sleep(100); continue; } if (lines[s_lines] == "end") return default;
            var words = lines[s_lines++].Split(' ', StringSplitOptions.RemoveEmptyEntries); int ticks = Math.Max(1, (int)(Number(words[0]) * 60)); var all = new PlayerCommand();
            foreach (string word in words[1..]) if (word.StartsWith("look=")) { var turn = word[5..].Split(','); all = all with { LookX = Number(turn[0]) * Math.PI / 180 / ticks, LookY = Number(turn[1]) * Math.PI / 180 / ticks }; } else all = word switch { "w" => all with { MoveY = 1 }, "s" => all with { MoveY = -1 }, "a" => all with { MoveX = -1 }, "d" => all with { MoveX = 1 }, _ => all with { Held = all.Held | Enum.Parse<PlayerButtons>(word, true) } };
            var before = Script.Count > 0 ? Script[^1].Held : 0; for (int i = 0; i < ticks; i++) Script.Add(i > 0 ? all : all with { Pressed = all.Held & ~before, Released = before & ~all.Held });
        }
        return Script[tick];
    }

    /// <summary>Say the cues of MAD_CUE, to see and hear an effect before anyone causes it.</summary>
    public static void Prompt(World world)
    {
        if (Cues.Length == 0 || world.Tick < 20 || (world.Tick - 20) % 60 != 0) return;
        var ahead = Exact.Direction(world.Hero.Yaw, 0); world.Say(Cues[(world.Tick - 20) / 60 % Cues.Length], world.Hero.Feet + ahead * 2, Vector3.UnitY, 1, "studio");
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Mesh, Tuple<Vector3, Vector3>> Boxes = [];
    // How many instances of a batch the camera sees. The renderer leaves out the others by itself.
    private static int Seen(Batch b, in Matrix4x4 view)
    {
        if (b.Mesh.VertexCount == 0 || b.Mesh.CpuCopyDropped) return b.Instances.Length;
        if (!Boxes.TryGetValue(b.Mesh, out var box)) { Vector3 a = new(float.MaxValue), c = new(float.MinValue); foreach (var v in b.Mesh.Vertices) (a, c) = (Vector3.Min(a, v.Position), Vector3.Max(c, v.Position)); Boxes.Add(b.Mesh, box = new(a, c)); }
        int seen = 0; foreach (var i in b.Instances) if (Geometry.Visible(box.Item1, box.Item2, i.Model * view)) seen++; return seen;
    }

    /// <summary>Write the triangles of every batch before anything is culled, how many are in view, and the lamps.</summary>
    public static void Count(Scene scene)
    {
        if (Tally == null) return;
        static long Size(Batch b) => (long)b.Mesh.IndexCount / 3 * b.Instances.Length; static bool Casts(Batch b) => (b.Passes & RenderPass.Shadow) != 0;
        var view = scene.ViewProjection; var seen = scene.Batches.Where(b => (b.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0).Select(b => (Batch: b, Seen: Seen(b, view))).ToList();
        var rows = scene.Batches.OrderByDescending(Size).Take(40).Select(b => $"{Size(b),9} = {b.Instances.Length} x {b.Mesh.IndexCount / 3}, {b.Passes}, {b.Id}");
        File.WriteAllText(Tally, $"{scene.Batches.Count} batches, {scene.Batches.Sum(Size)} triangles, {scene.Batches.Where(Casts).Sum(Size)} cast shadows, {scene.LocalLights.Length} lamps\n{seen.Count(s => s.Seen > 0)} batches, {seen.Sum(s => s.Seen * (long)s.Batch.Mesh.IndexCount / 3)} triangles in view\n{string.Join('\n', rows)}\n");
    }
}

/// <summary>
/// One thing under lamps on a grey floor, for MAD_STAGE=show:NAME. The picture turns around it once in 600 ticks. Every piece adds its own things
/// in a file of its folder: <c>Show.Add("oldone", (scene, tick) => ...)</c> inside a <c>[ModuleInitializer]</c>.
/// </summary>
internal static class Show
{
    private static readonly SortedDictionary<string, (Action<Scene, float> Draw, float Size)> Things = new(StringComparer.Ordinal);
    /// <param name="draw">Adds the thing to the picture, standing at the origin and looking north. The number is the tick.</param>
    /// <param name="size">How many metres the picture should hold.</param>
    public static void Add(string name, Action<Scene, float> draw, float size = 2.4f) => Things[name] = (draw, size);

    private static readonly EnvironmentMap Room = EnvironmentMap.Bake(16, 8, [.. Enumerable.Range(0, 128).Select(i => i / 16 < 3 ? new Vector3(.55f, .60f, .68f) : new(.10f, .10f, .11f))]);
    private static readonly Mesh Floor = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.16f, .165f, .17f, 1), 0, .8f) };
    // Still air and snow that nobody has walked on, for surfaces that let snow lie on them.
    private static MaterialGlobals Calm(Vector3 toSun)
    {
        if (_calm == null) { _calm = Stock.Core.CreateGlobals(); _calm.SetTexture("crust", new TextureMap(Weave.Crust(512), Anisotropy: 8)); _calm.SetTexture("tread", new TextureMap(new Atlas(1, 1, [0, 0, 0, 0]))); _calm["sunshine"] = new(1, .96f, .9f, 0); _calm["skylight"] = new(.5f, .56f, .64f, .6f); _calm["breeze"] = new(1, 0, 1, 1); }
        _calm["sunward"] = new(toSun, 1); return _calm;
    }
    private static MaterialGlobals? _calm;
    public static Scene Draw(string name, float tick, float aspect)
    {
        if (!Things.TryGetValue(name, out var thing)) throw new ArgumentException($"MAD_STAGE=show:{name}: there are {string.Join(", ", Things.Keys)}.");
        float size = thing.Size, turn = tick / 600 * MathF.Tau + .5f; var middle = new Vector3(0, size * .42f, 0); var eye = middle + new Vector3(MathF.Sin(turn), .22f, -MathF.Cos(turn)) * size * 1.75f; var key = Vector3.Normalize(new Vector3(.5f, .75f, -.6f));
        var scene = new Scene
        {
            ViewProjection = (Studio.Eye ?? new CameraPose(eye, middle, .72f)).ViewProjection(aspect, .02f, 200), Lighting = new(Lighting.DirectionalShadow(middle, key, size * 3), new(Studio.Eye?.Eye ?? eye, tick / 60), new(key, 1), default, default), SunLight = new Vector3(1, .95f, .88f) * 2.6f,
            SunShadows = new SunShadows { Distance = size * 6 }, Environment = new EnvironmentLighting(Room), HdrExposure = -.7f, ClearColor = new(.10f, .105f, .11f, 1), Globals = Calm(key), AmbientOcclusion = new AmbientOcclusion(.8f, size * .3f),
        };
        scene.Add(Floor, [new Instance(Matrix4x4.CreateScale(size * 12, .1f, size * 12) * Matrix4x4.CreateTranslation(0, -.05f, 0), Vector4.One)]); thing.Draw(scene, tick); return scene;
    }
}
