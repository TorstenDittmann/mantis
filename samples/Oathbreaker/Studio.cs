using System.Globalization;
using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Switches for people who build the game. They change nothing unless they are set.
///   OATH_STAGE=hall               start in a place named in <see cref="Layout.Stages"/>, a cutscene of Story/Cutscenes.cs, or "armoury" for the knight's equipment
///   OATH_STAGE=rest:chapel        kneel at a fire of <see cref="Layout.Braziers"/>
///   OATH_EYE=x,y,z:x,y,z:degrees  take the picture from a point toward another one
///   OATH_EYE=...:degrees&gt;...:degrees@60-240  move the camera from the first picture to the second one between two ticks. For sequences
///   OATH_RUN=down                 play the whole game by itself, down through the crypt or up over the walls, see Story/Walkthrough.cs
///   OATH_KEYS=70:down,80:jump     press buttons at these ticks: names of PlayerButtons, or up, down, left and right for the stick. "80-200:up" holds one
///   OATH_GREY=1                   draw the solids as plain boxes
///   OATH_STAGE=paces              one fighter who moves about under lamps, see <see cref="Paces"/>
///   OATH_STAGE=sheet              contact sheets of movements, see <see cref="Sheet"/>
///   OATH_STAGE=yard               a plain court to practise fighting and climbing in, see <see cref="Yard"/>
///   OATH_CUE=clash,parry          say these cues in turn, one a second from tick 20, at chest height a step before the player
///   OATH_COUNT=file               write what the scene submits, heaviest first, into a file when the picture is taken
///   OATH_SHOW=radu:wings@40       let somebody, by their id, perform a move at a tick, wherever they stand
///   OATH_BREAK=3,14               break these pillars of the great hall in turn, one a second from tick 10. 10 to 15 are the tables, 20 to 28 the pews, 40 to 43 the coffins
///   OATH_FACTS=roof-open          what has already happened when the place is set up, separated by commas
///   OATH_DAWN=0.6                 the morning, from 0 to 1, without the story that leads to it
///   OATH_STILL=0                  draw as in play even with a stage or an eye: smoothed over time, with reflections of the last frame. For sequences
///   OATH_DETAIL=0                 the level of detail of the options menu, from 0 to 2
/// </summary>
internal static class Studio
{
    public static readonly string? Stage = Environment.GetEnvironmentVariable("OATH_STAGE");
    public static readonly string? Run = Environment.GetEnvironmentVariable("OATH_RUN");
    /// <summary>A picture out of a long run needs its cloaks only for the last seconds before it.</summary>
    public static readonly long Seen = Run != null && Environment.GetCommandLineArgs() is var words && Array.IndexOf(words, "--tick") is > 0 and var at && long.TryParse(words[at + 1], out long until) ? until - 300 : 0;
    public static readonly string? Keys = Environment.GetEnvironmentVariable("OATH_KEYS");
    public static readonly bool Grey = Environment.GetEnvironmentVariable("OATH_GREY") is "1";
    public static readonly float? Dawn = float.TryParse(Environment.GetEnvironmentVariable("OATH_DAWN"), CultureInfo.InvariantCulture, out float up) ? up : null;
    private static readonly string[] Path = Environment.GetEnvironmentVariable("OATH_EYE")?.Split('>', '@') ?? [];
    public static readonly CameraPose? Eye = Read(Path.ElementAtOrDefault(0));
    private static readonly CameraPose? Goal = Read(Path.ElementAtOrDefault(1));
    private static readonly float[] Ride = [.. Path.ElementAtOrDefault(2)?.Split('-').Select(v => float.Parse(v, CultureInfo.InvariantCulture)) ?? [0, 1]];
    /// <summary>The camera of OATH_EYE at a tick.</summary>
    public static CameraPose? EyeAt(float tick)
    {
        if (Eye is not { } from || Goal is not { } to) return Eye;
        float share = Math.Clamp((tick - Ride[0]) / (Ride[1] - Ride[0]), 0, 1);
        return new(Vector3.Lerp(from.Eye, to.Eye, share), Vector3.Lerp(from.Target, to.Target, share), float.Lerp(from.FieldOfView, to.FieldOfView, share));
    }

    public static readonly int? Detail = int.TryParse(Environment.GetEnvironmentVariable("OATH_DETAIL"), out int level) ? Math.Clamp(level, 0, 2) : null;
    public static readonly string[] Facts = Environment.GetEnvironmentVariable("OATH_FACTS")?.Split(',') ?? [];

    private static readonly string[] Cues = Environment.GetEnvironmentVariable("OATH_CUE")?.Split(',') ?? [];

    private static readonly string[] Shows = Environment.GetEnvironmentVariable("OATH_SHOW")?.Split(',') ?? [];
    /// <summary>Start the moves of OATH_SHOW. A move of another kind of the same name will do, for foes who fight in several ways.</summary>
    public static void Perform(World world)
    {
        foreach (string show in Shows)
        {
            var parts = show.Split(':', '@'); if (world.Tick != int.Parse(parts[2], CultureInfo.InvariantCulture)) continue;
            if (world.Fighters.FirstOrDefault(f => f.Id == parts[0]) is not { } who) throw new ArgumentException($"OATH_SHOW: nobody here is called '{parts[0]}'.");
            who.Start(who.Kind.Moves.TryGetValue(parts[1], out var move) ? move : Sheet.Kinds.Values.Select(k => k()).First(k => k.Name == who.Kind.Name && k.Moves.ContainsKey(parts[1])).Moves[parts[1]]);
        }
    }

    private static readonly int[] Breaks = [.. Environment.GetEnvironmentVariable("OATH_BREAK")?.Split(',').Select(int.Parse) ?? []];
    /// <summary>Strike the pillars of OATH_BREAK twice each, from the nave outward, and the tables once.</summary>
    public static void Hammer(World world)
    {
        for (int i = 0; i < Breaks.Length; i++) for (int blow = 0; blow < 2; blow++) if (world.Tick == 10 + i * 60 + blow * 30) { if (Breaks[i] >= 20) { if (blow == 0) world.Smash((Breaks[i] >= 40 ? CryptStones.Coffins[Breaks[i] - 40].At : ChapelStones.Pews[Breaks[i] - 20].At) + new Vector3(.3f, .4f, 0), new(.3f, 0, -1)); continue; } if (Breaks[i] >= 10) { var (_, low, high) = HallStones.Wood.First(w => w.Of.Table == Breaks[i] - 10); world.Smash((low + high) / 2 + new Vector3(0, .4f, .5f), new((low + high).X, 0, 3)); continue; } var foot = HallStones.Foot(Breaks[i]); float way = MathF.Sign(foot.X); world.Strike(foot + new Vector3(-way * .7f, 1.4f, .1f), new(way, 0, .15f), 30); }
    }

    /// <summary>Say the cues of OATH_CUE, to look at an effect before anyone causes it.</summary>
    public static void Prompt(World world)
    {
        if (Cues.Length == 0 || world.Tick < 20 || (world.Tick - 20) % 60 != 0) return;
        string name = Cues[(world.Tick - 20) / 60 % Cues.Length]; var hero = world.Hero; var ahead = new Vector3(MathF.Sin(hero.Yaw), 0, MathF.Cos(hero.Yaw));
        if (name == "lightning") { world.Say(name, Storm.Over(Stage ?? "")); return; }
        world.Say(name, hero.Feet + ahead * 1.2f + new Vector3(0, name is "land" or "fall" or "step" or "ash" ? 0 : 1.2f, 0), Vector3.Cross(Vector3.UnitY, ahead), 1, name is "step" ? "hero" : "foe");
    }

    private static CameraPose? Read(string? text)
    {
        if (text?.Split(':') is not { Length: >= 2 } parts) return null;
        static Vector3 Point(string s) { var n = s.Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray(); return new(n[0], n[1], n[2]); }
        return new(Point(parts[0]), Point(parts[1]), (parts.Length > 2 ? float.Parse(parts[2], CultureInfo.InvariantCulture) : 50) * MathF.PI / 180);
    }

    private static readonly string? Tally = Environment.GetEnvironmentVariable("OATH_COUNT");

    /// <summary>Write the triangles of every batch, before anything is culled, and the lamps.</summary>
    public static void Count(Scene scene)
    {
        if (Tally == null) return;
        static long Size(Batch b) => (long)b.Mesh.IndexCount / 3 * b.Instances.Length; bool Casts(Batch b) => (b.Passes & RenderPass.Shadow) != 0;
        var rows = scene.Batches.OrderByDescending(Size).Take(40).Select(b => $"{Size(b),9} = {b.Instances.Length} x {b.Mesh.IndexCount / 3}, {b.Passes}, {b.Mesh.Skin?.GetType().Name} {b.Id}");
        File.WriteAllText(Tally, $"{scene.Batches.Count} batches, {scene.Batches.Sum(Size)} triangles, {scene.Batches.Where(Casts).Sum(Size)} cast shadows, {scene.LocalLights.Length} lamps\n{string.Join('\n', rows)}\n{string.Join('\n', scene.LocalLights.Take(4))}\n");
    }

    private static readonly Mesh Block = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.34f, .33f, .32f, 1), 0, .9f) };
    /// <summary>Plain boxes for every solid, tinted by height so that steps stand out.</summary>
    public static void DrawSolids(Scene scene, Level level) => scene.Add(Block, [.. level.Solids.Where(b => b.Center.Y > -500).Select(b =>
        new Instance(Matrix4x4.CreateScale(b.HalfSize * 2) * Matrix4x4.CreateTranslation(b.Center), new(1, 1 - .02f * MathF.Abs(b.Center.Y % 5), 1 - .04f * MathF.Abs(b.Center.Y % 5), 1)))]);
}
