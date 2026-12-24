using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Lake across the table, as the player sees him who holds the lamp: MAD_STAGE=show:lake. The tent is only hinted at. Lamp and canvas give the same light
/// as in chapter 4, so that he can be judged alone.
/// </summary>
internal static class LakeTable
{
    [ModuleInitializer]
    internal static void Stage()
    {
        (Body Body, int Tick)? lake = null;
        var wood = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.10f, .062f, .036f, 1), 0, .62f) }; var canvas = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.36f, .31f, .23f, 1), 0, .9f) };
        void Draw(Scene scene, float tick, string? act, float close)
        {
            // He stands at the origin and faces north, where the player is.
            if (lake is not { } man || man.Tick > tick) man = (new("lake-table"), -1); while (man.Tick < (int)tick) { man.Tick++; int t = man.Tick; man.Body.Tick(new(default, 0, 0, act ?? Work(t).Act, act == null ? Work(t).Since : t, Glance(t), default, 1, 0, null, 0, 0, Said(t), t - From(t), 0, false)); } lake = man;
            var eye = Studio.Eye?.Eye ?? new Vector3(.12f, 1.62f, -close); var to = Studio.Eye?.Target ?? new Vector3(0, close < .8f ? 1.60f : 1.44f, 0);
            scene.ViewProjection = (Studio.Eye ?? new CameraPose(eye, to, close < .8f ? .62f : .84f)).ViewProjection(16 / 9f, .02f, 60);
            float beat = 1 + .04f * Sin(tick * .15f) + .03f * Sin(tick * .39f + 1); var lamp = new Vector3(-.42f, 1.42f, -.72f);
            scene.SunLight = Vector3.Zero; scene.Environment = new EnvironmentLighting(Tent); scene.ClearColor = new(.02f, .018f, .016f, 1); scene.HdrExposure = .1f; scene.LocalShadowSize = 512;
            scene.LocalLights = [LocalLight.Point(lamp, new Vector3(1, .60f, .27f) * (1.15f * beat), 7, shadows: true), LocalLight.Point(new(1.1f, 2.15f, 1.0f), new Vector3(1, .60f, .28f) * 2.2f, 7, shadows: true), LocalLight.Point(new(-1.6f, 1.9f, .9f), new Vector3(.62f, .68f, .76f) * .6f, 7)];
            scene.AmbientOcclusion = new AmbientOcclusion(.8f, .12f);
            scene.Add(wood, [new(Matrix4x4.CreateScale(2.2f, .05f, .85f) * Matrix4x4.CreateTranslation(0, .90f, -.62f), Vector4.One)]); scene.Add(canvas, [new(Matrix4x4.CreateScale(8, 5, .1f) * Matrix4x4.CreateTranslation(0, 1, 2.1f), Vector4.One)]);
            man.Body.Draw(scene, man.Body.Place(default, 0), tick - (int)tick, Vector3.Distance(eye, new(0, 1.5f, 0)));
        }
        Show.Add("lake", (scene, tick) => Draw(scene, tick, null, 1.25f)); Show.Add("lake-room", (scene, tick) => Draw(scene, tick, null, 3)); Show.Add("lake-face", (scene, tick) => Draw(scene, tick, null, .62f)); foreach (string act in Body.Acts.Where(a => a.StartsWith("lake-"))) Show.Add("table-" + act, (scene, tick) => Draw(scene, tick, act, 1.25f));
        // What he looks at: the work, the lamp, Gedney.
        static Vector3? Glance(int t) => (t / 150 % 4) switch { 0 => new(.05f, 1.66f, -1.2f), 1 => new(.1f, .95f, -.55f), 2 => new(-.42f, 1.42f, -.72f), _ => new(.1f, .95f, -.45f) };
        // Where his lines of that night fall.
        static (int At, Line Line)[] Lines() => [(330, Said0("c04.knife")), (770, Said0("c04.knife.2")), (1020, Said0("c04.brain")), (1230, Said0("c04.brain.2")), (1400, Said0("c04.brain.4"))];
        static Line Said0(string id) => Lines04.Knife.All.Concat(Lines04.Brain.All).First(l => l.Id == id);
        static Line? Said(int t) => Lines().LastOrDefault(l => l.At <= t && t < l.At + l.Line.Seconds * 60).Line; static int From(int t) => Lines().LastOrDefault(l => l.At <= t).At;
    }
    /// <summary>Weak light from everywhere: white night through canvas above, and lamplight thrown back from the snow and the table.</summary>
    private static readonly EnvironmentMap Tent = EnvironmentMap.Bake(16, 8, [.. Enumerable.Range(0, 128).Select(i => i / 16 < 3 ? new Vector3(.050f, .055f, .062f) : i / 16 < 5 ? new(.034f, .028f, .022f) : new(.030f, .021f, .013f))]);
    /// <summary>What he does so many ticks after he began, for "dissect".</summary>
    public static (string Act, int Since) Work(int t) { (int At, string Act)[] plan = [(0, "lake-cut"), (400, "lake-lamp"), (592, "lake-cut"), (720, "lake-tug"), (984, "lake-marvel"), (1300, "lake-look"), (1540, "lake-wipe"), (1732, "lake-cut")]; var now = plan.Last(p => p.At <= t); return (now.Act, t - now.At); }
}
