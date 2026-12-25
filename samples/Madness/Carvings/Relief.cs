using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The reliefs on the walls of the city, in courses three feet high. Art/carvings/carve.cs draws them.</summary>
internal static class Relief
{
    /// <summary>How high a course is, in metres, and how long a row of pictures is before the next one begins.</summary>
    public const float Course = .9144f, Row = 8 * Course;
    private static readonly Dictionary<(string, int, string?), ShaderMaterial> Made = Stock.Passing(new Dictionary<(string, int, string?), ShaderMaterial>());

    /// <summary>
    /// What to put on a flat course of a wall. UV is in metres, U to the right as you look at the wall and V up from its lower edge, and the
    /// vertex colour is the tone of the stone. The material finds the depth itself. The same words always give the same material.
    /// </summary>
    /// <param name="kind">"story", "ornament", "dots", "map", or "copy" for what the shoggoths made of it. "master" is the one band that bears to be
    /// seen from close by, eight courses long with an end at each side, and "mock" what they made of that one.</param>
    /// <param name="seed">Any number. Courses above each other should have different ones.</param>
    /// <param name="metres">How long the course is.</param>
    /// <param name="history">For a story: "coming", "rebellion", "wars" or "cold".</param>
    public static ShaderMaterial? Band(string kind, int seed, float metres, string? history = null)
    {
        if (!Stock.Core.Metadata.Any(a => a.Id == "carving_band")) return null; if (Made.TryGetValue((kind, seed, history), out var ready)) return ready;
        var (sheet, first, rows) = kind switch { "ornament" => ("ornament", 0, 6), "dots" => ("ornament", 6, 2), "master" or "mock" => (kind, 0, 2), "copy" => ("copy", seed % 2 == 0 ? 0 : 4, 4), _ => history switch { "coming" => ("early", 0, 6), "rebellion" => ("early", 6, 2), "wars" => ("late", 0, 4), "cold" => ("late", 4, 4), _ => (seed % 2 == 0 ? "early" : "late", 0, 8) } }; int start = kind == "ornament" ? (seed & 0xffff) * 5 % 6 : 0; if (kind == "ornament") (first, rows) = (start, 1);
        var assets = Stock.Of(sheet switch { "copy" => "copies", "master" or "mock" => "masterwork", _ => "carvings" }); if (!assets.Metadata.Any(a => a.Id == "carving_" + sheet)) return null; var maps = assets.Scene($"carving_{sheet}").Primitives[0].Mesh.Maps!; float shift = kind is "master" or "mock" ? 0 : kind is "story" or "copy" ? (seed & 0xffff) / 2 * 24 % 64 : (seed & 0xffff) * 2.618f % 8;
        var band = Stock.Core.Surface("carving_band").CreateMaterial(new PbrMaterial(Vector4.One, 0, .86f)).With("course", new Vector4(first, shift, rows, kind == "ornament" ? .8f : 1)).With("cutface", maps.Normal! with { Anisotropy = 8 }).With("cutdeep", maps.MetallicRoughness! with { Anisotropy = 8 }); return Made[(kind, seed, history)] = sheet is "master" or "mock" ? band.With("sheetsize", new Vector4(4, 2, 64 / 2016f, 16 / 2016f)) : band;
    }
    /// <summary>Forget the pictures, when their group has been unloaded.</summary>
    public static void Forget() => Made.Clear();

    /// <summary>Where a carving wakes, and how much from 0 to 1. There its figures move and the old paint comes back.</summary>
    public static Vector4 Stirs { get; set; }
    /// <summary>How far the shadows think the torch is from where it really is, and the time in seconds.</summary>
    public static Vector4 Swing { get; set; }
    /// <summary>A large wall that tells one history, three courses high, with its lower left corner at <paramref name="low"/>. <paramref name="yaw"/> is the way you look at it.</summary>
    public static IEnumerable<Batch> Wall(string history, Vector3 low, float yaw, float metres = 6 * Course)
    {
        for (int i = 0; i < 3; i++) if (Band("story", i * 2 + (history == "wars" ? 1 : 0), metres, history) is { } band) yield return new(Panel(metres, Course, band), [new(Matrix4x4.CreateRotationY(-yaw) * Matrix4x4.CreateTranslation(low + new Vector3(0, i * Course, 0)), Vector4.One)]) { Id = "relief" };
    }

    private static MaterialGlobals? _globals;
    /// <summary>Tell the reliefs where the torches are, so that figures throw shadows inside the cut. Call it when all lamps are in the scene.</summary>
    public static void Light(Scene scene, Vector3 eye)
    {
        if (!Stock.Core.Metadata.Any(a => a.Id == "carving_band") && !Stock.Core.Groups.Contains("carvings")) return; var all = scene.Globals ?? (_globals ??= Stock.Core.CreateGlobals()); var one = default(Vector4); var two = default(Vector4); float best = 0, next = 0;
        foreach (var lamp in scene.LocalLights) { float power = MathF.Max(lamp.Intensity.X, MathF.Max(lamp.Intensity.Y, lamp.Intensity.Z)), weight = power / (4 + Vector3.DistanceSquared(lamp.Position, eye)); var put = new Vector4(lamp.Position, power); if (weight > best) (two, next, one, best) = (one, best, put, weight); else if (weight > next) (two, next) = (put, weight); }
        all["lampone"] = one; all["lamptwo"] = two; all["stirs"] = Stirs; all["swing"] = Swing; scene.Globals = all;
    }

    /// <summary>A flat piece of wall for a course, standing at the origin and looking along +Z, for turntables and tests.</summary>
    public static Mesh Panel(float metres, float high, ShaderMaterial material) { var tone = new Vector4(.27f, .262f, .245f, 1); return new([new(new(0, 0, 0), Vector3.UnitZ, tone, new(0, 0)), new(new(metres, 0, 0), Vector3.UnitZ, tone, new(metres, 0)), new(new(metres, high, 0), Vector3.UnitZ, tone, new(metres, high)), new(new(0, high, 0), Vector3.UnitZ, tone, new(0, high))], [0, 1, 2, 0, 2, 3]) { Shading = material }; }

    private static readonly EnvironmentMap Night = EnvironmentMap.Bake(16, 8, [.. Enumerable.Repeat(new Vector3(.006f, .0065f, .008f), 128)]);
    private static Mesh[]? _wall, _pair;
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Shows() => Show.Add("carvings", (scene, tick) =>
    {
        // Six courses of a wall, and a torch that walks along them.
        _wall ??= [.. Enumerable.Range(0, 5).Select(i => Panel(Row, Course, Band(i % 2 == 0 ? "ornament" : i == 3 ? Studio.History is "copy" ? "copy" : "story" : "dots", i == 3 ? 0 : i * 3 + 1, Row, i == 3 ? Studio.History : null)!))];
        scene.Batches.Clear(); for (int i = 0; i < _wall.Length; i++) scene.Add(_wall[i], [new(Matrix4x4.CreateTranslation(0, (i - 1) * Course, 0), new(.50f, .49f, .45f, 1))]);
        float x = tick / 60; var eye = new Vector3(x, 1.45f, 1.9f); scene.ViewProjection = new CameraPose(eye, eye + new Vector3(.45f, .05f, -1), 1.15f).ViewProjection(16f / 9, .02f, 100); scene.Lighting = new(default, new(eye, tick / 60), new(0, 1, 0, 1), default, default); scene.SunLight = default; scene.SunShadows = null; scene.Bloom = new Bloom(1.1f, .3f, .7f, .5f); scene.HdrExposure = 1; scene.ClearColor = new(0, 0, 0, 1); scene.Environment = new EnvironmentLighting(Night); scene.AmbientOcclusion = null;
        scene.LocalLights = [LocalLight.Spot(eye + new Vector3(-.55f, .35f, -.9f), new Vector3(1, .86f, .66f) * 11, 30, Vector3.Normalize(new(.8f, -.12f, -.62f)), .35f, 1.0f)]; Light(scene, eye);
    });
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void ShowsMaster() => Show.Add("master", (scene, tick) =>
    {
        // The good band and the bad one end to end, and somebody who walks past them with a torch in the hand. MAD_EYE looks from elsewhere.
        _pair ??= [Panel(Row, Course, Band("master", 0, Row)!), Panel(Row, Course, Band("mock", 0, Row)!), Panel(Row * 2, Course, Band("ornament", 4, Row * 2)!), Panel(Row * 2, Course, Band("ornament", 9, Row * 2)!)]; scene.Batches.Clear(); for (int i = 0; i < 4; i++) scene.Add(_pair[i], [new(Matrix4x4.CreateTranslation(i == 1 ? Row : 0, .95f + (i < 2 ? 0 : i == 2 ? Course : -Course), 0), new(.50f, .49f, .45f, 1))]);
        // Before tick 1000 the walk; later one place for each hundred ticks, with the torch coming closer.
        (float X, float Y, float Z, float Turn)[] places = [(2.65f, .72f, .55f, 0), (3.85f, .40f, .60f, .2f), (5.2f, .55f, .5f, -.2f), (9.8f, .50f, .75f, 0), (11.4f, .5f, .7f, .1f), (1.3f, .5f, .6f, 0)]; int place = (int)(tick / 100) - 10; var (x, y, z, turn) = place >= 0 ? places[place % places.Length] : (tick / 60, .60f, 1.05f, .22f); var eye = new Vector3(x, .95f + y, z); scene.ViewProjection = new CameraPose(eye, eye + new Vector3(turn, place >= 0 ? 0 : -.10f, -1), 1.15f).ViewProjection(16f / 9, .02f, 100); scene.Lighting = new(default, new(eye, tick / 60), new(0, 1, 0, 1), default, default); scene.SunLight = default; scene.SunShadows = null; scene.Bloom = new Bloom(1.1f, .3f, .7f, .5f); scene.HdrExposure = 1; scene.ClearColor = new(0, 0, 0, 1); scene.Environment = new EnvironmentLighting(Night); scene.AmbientOcclusion = null;
        scene.LocalLights = [LocalLight.Spot(new Vector3(x - 1.35f, 1.85f, .80f), new Vector3(1, .86f, .66f) * 11, 30, Vector3.Normalize(new(1.5f, -.42f, -.72f)), .30f, 1.1f)]; Light(scene, eye);
    });
}
