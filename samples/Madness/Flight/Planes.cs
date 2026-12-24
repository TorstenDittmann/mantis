using System.Numerics;
using Mantis.Core;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>How one of the four planes looks: ready, stripped for the pass, seen from inside in the air, broken by the storm on its left side or on its nose, or under snow.</summary>
internal enum PlaneLook { Whole, Light, Flown, WreckLeft, WreckNose, Buried }

/// <summary>
/// The planes as things that stand, lie or fly. In a plane's own frame the origin is the middle of its weight, forward is -Z and up is Y, in metres. The skis
/// stand 2.35 below. The cabin is 2 wide (X -1 to 1), 1.95 high (floor -.95) and 6.5 long (Z -2.9 to 3.6), with its door on the left at Z 1.6 to 2.8.
/// </summary>
internal static class Planes
{
    // What it is to bump into: boxes from corner to corner.
    private static readonly (Vector3 Low, Vector3 High, float Shade)[] Hull =
    [
        (new(-1.1f, -1.05f, -2.9f), new(1.1f, -.95f, 3.6f), .30f), (new(-1.1f, 1.0f, -3.2f), new(1.1f, 1.1f, 3.6f), .36f), // Floor and roof.
        (new(-1.1f, -.95f, -2.9f), new(-1.0f, 0, 1.6f), .36f), (new(-1.1f, .62f, -2.9f), new(-1.0f, 1, 1.6f), .36f), (new(-1.1f, -.95f, 2.8f), new(-1.0f, 1, 3.6f), .36f), (new(1.0f, -.95f, -2.9f), new(1.1f, 0, 3.6f), .36f), (new(1.0f, .62f, -2.9f), new(1.1f, 1, 3.6f), .36f), // Walls with a band of windows.
        (new(-.7f, -.6f, 3.6f), new(.7f, .95f, 7.2f), .36f), (new(-.35f, 0, 7.2f), new(.35f, .8f, 9.6f), .36f), (new(-.06f, .6f, 7.6f), new(.06f, 2.9f, 9.8f), .4f), (new(-4.2f, .55f, 7.9f), new(4.2f, .66f, 9.7f), .4f), // Tail.
        (new(-13.5f, 1.1f, -3.1f), new(13.5f, 1.45f, .7f), .4f), // The wing.
        (new(-1.05f, -1.05f, -5.4f), new(1.05f, -.6f, -2.9f), .3f), (new(-1.05f, -.6f, -5.4f), new(-1.0f, .25f, -2.9f), .34f), (new(1.0f, -.6f, -5.4f), new(1.05f, .25f, -2.9f), .34f), (new(-.8f, -.75f, -6.6f), new(.8f, .12f, -5.3f), .34f), // Cockpit and nose.
        (new(-1.04f, .25f, -5.32f), new(-.98f, 1.05f, -5.24f), .2f), (new(.98f, .25f, -5.32f), new(1.04f, 1.05f, -5.24f), .2f), (new(-.03f, .15f, -5.36f), new(.03f, 1.05f, -5.28f), .2f), (new(-1.05f, .25f, -4.0f), new(-1.0f, 1.05f, -3.9f), .2f), (new(1.0f, .25f, -4.0f), new(1.05f, 1.05f, -3.9f), .2f), (new(-1, -.2f, -5.2f), new(1, .2f, -5.05f), .12f), // Window posts and the board.
        (new(-.55f, -.55f, -7.5f), new(.55f, .55f, -6.6f), .2f), (new(-4.7f, -.5f, -4.0f), new(-3.7f, .5f, -1.4f), .24f), (new(3.7f, -.5f, -4.0f), new(4.7f, .5f, -1.4f), .24f), // Engines.
        (new(-4.3f, .5f, -2.6f), new(-4.1f, 1.1f, -1.6f), .3f), (new(4.1f, .5f, -2.6f), new(4.3f, 1.1f, -1.6f), .3f),
        (new(-2.45f, -2.35f, -2.8f), new(-1.75f, -2.25f, .7f), .3f), (new(1.75f, -2.35f, -2.8f), new(2.45f, -2.25f, .7f), .3f), (new(-2.15f, -2.25f, -1.2f), new(-2.05f, 1.1f, -1.0f), .2f), (new(2.05f, -2.25f, -1.2f), new(2.15f, 1.1f, -1.0f), .2f), (new(-.1f, -1.25f, 7.2f), new(.1f, 0, 8.0f), .2f), // Skis.
    ];
    /// <summary>The middle of each propeller: nose, left, right.</summary>
    public static readonly Vector3[] Propellers = [new(0, -.25f, -7.36f), new(-4.2f, 0, -4.12f), new(4.2f, 0, -4.12f)];
    private static readonly Dictionary<PlaneLook, (Mesh Body, Mesh Glass)> Built = []; private static readonly Dictionary<string, Mesh> Parts = [];
    /// <summary>The surface function of everything but the glass.</summary>
    /// <param name="cold">Rime, snow on top, how far the wind has polished it, light of the dials.</param>
    public static ShaderMaterial Skin(Vector4 cold, Vector4 weather) => Stock.Core.Surface("flight_skin").CreateMaterial(new PbrMaterial(Vector4.One, 1, 1), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None }).With("cold", cold).With("storm", weather);
    public static ShaderMaterial Glass(Vector4 frost) => Stock.Core.Surface("flight_glass").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1) { TranslucencyDepth = .1f }, new MaterialState { Blend = MaterialBlend.Mix, Cull = MaterialCull.None }).With("frost", frost);
    private static Mesh Part(string name, Action<Smith> make, ShaderMaterial look) { if (!Parts.TryGetValue(name, out var mesh)) { var smith = new Smith(); make(smith); Parts[name] = mesh = smith.Done(look); } return mesh; }

    private static (Mesh Body, Mesh Glass) Build(PlaneLook look)
    {
        if (Built.TryGetValue(look, out var ready)) return ready; var smith = new Smith(); bool left = look != PlaneLook.WreckLeft, nose = look != PlaneLook.WreckNose, wreck = !left || !nose;
        Airframe.Body(smith, Metal.Ribbed, 0, .1f, 0); Airframe.Nose(smith); Airframe.Frames(smith); Airframe.Tail(smith); Airframe.Fittings(smith, Stock.Core.Font("story_text")); Airframe.Wing(smith, left ? -1 : -.18f, 1); Airframe.Leg(smith, 1); Airframe.Bearers(smith, 1); if (left) { Airframe.Leg(smith, -1); Airframe.Bearers(smith, -1); }
        Airframe.Hatch(smith, look is PlaneLook.Flown or PlaneLook.Buried ? 0 : -2.6f); foreach (int e in (int[])[0, 1, 2]) if (e == 0 ? nose : e != 1 || left) { smith.At = Matrix4x4.CreateTranslation(Propellers[e] + new Vector3(0, 0, .12f)); Airframe.Engine(smith, e > 0); smith.At = Matrix4x4.Identity; }
        return Built[look] = (smith.Done(Skin(look switch { PlaneLook.Flown => new(.12f, 0, .1f, 0), PlaneLook.Buried => new(.9f, 1, .2f, 0), _ when wreck => new(.35f, .8f, 1, 0), _ => new(.35f, .35f, .15f, 0) }, new(.3f, .954f, wreck ? .2f : .45f, 0))), Airframe.Glass(Glass(new(look == PlaneLook.Flown ? .3f : .8f, 0, 1, 0)), wreck));
    }

    /// <summary>Draw one at a transform.</summary>
    /// <param name="turns">How often each propeller has turned, or null for a plane that stands.</param>
    /// <param name="rates">Turns a second. A fast one is a shimmer instead of blades.</param>
    public static void Draw(Scene scene, Matrix4x4 at, PlaneLook look, double[]? turns = null, float[]? rates = null, bool panes = true)
    {
        var (body, glass) = Build(look); scene.Batches.Add(new(body, [new(at, Vector4.One)]) { Id = "plane" });
        var blades = Part("propeller", Airframe.Propeller, Skin(new(.1f, 0, .2f, 0), new(.3f, .954f, .2f, 0))); var spin = new List<Instance>(); var blur = new List<Instance>(); for (int i = 0; i < 3; i++) if ((look != PlaneLook.WreckNose || i > 0) && (look != PlaneLook.WreckLeft || i != 1)) if (rates?[i] > 5) blur.Add(new(Matrix4x4.CreateRotationZ((float)(turns![i] * .13 * Math.Tau % Math.Tau)) * Matrix4x4.CreateTranslation(Propellers[i]) * at, new(Math.Clamp((rates[i] - 4) / 8, 0, 1), rates[i], 0, 1))); else spin.Add(new(Matrix4x4.CreateRotationZ((float)((turns?[i] ?? .1 + i * .13) * Math.Tau % Math.Tau)) * Matrix4x4.CreateTranslation(Propellers[i]) * at, Vector4.One));
        if (spin.Count > 0) scene.Batches.Add(new(blades, [.. spin]) { Id = "propellers" });
        if (blur.Count > 0) scene.Batches.Add(new(Part("blur", s => s.Sheet(Metal.Smooth, [0, .5f, 1], Smith.Steps(0, 1, 40), (r, a) => new(MathF.Sin(a * MathF.Tau) * r * 1.47f, MathF.Cos(a * MathF.Tau) * r * 1.47f, 0), (r, a) => new Vector2(MathF.Sin(a * MathF.Tau), MathF.Cos(a * MathF.Tau)) * r, _ => Vector3.UnitZ), Stock.Core.Surface("flight_blur").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f), new MaterialState { Blend = MaterialBlend.Mix, Cull = MaterialCull.None })), [.. blur]) { Passes = RenderPass.Transparent, Id = "blur" }); if (panes) scene.Batches.Add(new(glass, [new(at, Vector4.One)]) { Passes = RenderPass.Transparent, Id = "panes" });
    }

    /// <summary>A transform for a plane that stands on snow at a point between its skis, its nose to a side.</summary>
    /// <param name="yaw">Radians to the right of north.</param>
    public static Matrix4x4 Standing(Vector3 snow, float yaw) => Matrix4x4.CreateRotationX(Plane.Standing) * Matrix4x4.CreateRotationY(-yaw) * Matrix4x4.CreateTranslation(snow + new Vector3(0, 2.35f, 0));

    /// <summary>The solids of a plane that stands or lies on the snow, for bodies to bump into. Inside it is open.</summary>
    public static void Lay(Level level, Vector3 snow, float yaw, PlaneLook look)
    {
        var turn = Exact.Mul(Exact.Turn(Vector3.UnitY, -yaw), Exact.Turn(Vector3.UnitX, Plane.Standing)); var middle = snow + new Vector3(0, 2.35f, 0);
        foreach (var (low, high, _) in Hull) { if (look == PlaneLook.WreckLeft && high.X < -1.7f || look == PlaneLook.WreckNose && high.Z < -5.4f) continue; var half = Exact.Scale(high - low, .5f); level.Solid([RigidShape.Box(half)], middle + Exact.Rotate(Exact.Scale(low + high, .5f), turn), turn, Stuff.Metal); }
    }

    [ModuleInitializer]
    internal static void Shows()
    {
        foreach (var look in Enum.GetValues<PlaneLook>()) Show.Add("plane-" + look.ToString().ToLowerInvariant(), (scene, _) => Draw(scene, Standing(default, 0), look), 9);
        Show.Add("engine", (scene, _) => scene.Batches.Add(new(Part("engine", s => Airframe.Engine(s, true), Skin(new(.1f, 0, .1f, 0), new(.3f, .954f, .4f, 0))), [new(Matrix4x4.CreateTranslation(0, .8f, 0), Vector4.One)])), 1.6f);
    }
}
