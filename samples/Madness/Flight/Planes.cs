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
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<PlaneLook, (Mesh Body, Mesh Glass)> Built = Stock.Passing(new System.Collections.Concurrent.ConcurrentDictionary<PlaneLook, (Mesh Body, Mesh Glass)>()); private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Mesh> Parts = Stock.Passing(new System.Collections.Concurrent.ConcurrentDictionary<string, Mesh>());
    /// <summary>The surface function of everything but the glass.</summary>
    /// <param name="cold">Rime, snow on top, how far the wind has polished it, light of the dials.</param>
    public static ShaderMaterial Skin(Vector4 cold, Vector4 weather) => Stock.Core.Surface("flight_skin").CreateMaterial(new PbrMaterial(Vector4.One, 1, 1), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None }).With("cold", cold).With("storm", weather);
    public static ShaderMaterial Glass(Vector4 frost) => Stock.Core.Surface("flight_glass").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1) { TranslucencyDepth = .1f }, new MaterialState { Blend = MaterialBlend.Mix, Cull = MaterialCull.None }).With("frost", frost);
    internal static Mesh Part(string name, Action<Smith> make, ShaderMaterial look) { if (!Parts.TryGetValue(name, out var mesh)) { var smith = new Smith(); make(smith); Parts[name] = mesh = smith.Done(look).Drawn(); } return mesh; }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<PlaneLook, Mesh> Distant = Stock.Passing(new System.Collections.Concurrent.ConcurrentDictionary<PlaneLook, Mesh>());
    /// <summary>From here on a plane is drawn with a simple body, in metres.</summary>
    public const float Afar = 60;
    // The shape of the same plane without its small things, and with engines that are a ring, nine cylinders and a hub.
    private static Mesh Far(PlaneLook look)
    {
        if (Distant.TryGetValue(look, out var ready)) return ready; return Distant[look] = Less(Build(look, true).Body).Drawn();
    }
    private static (Mesh Body, Mesh Glass) Build(PlaneLook look, bool far = false)
    {
        if (!far && Built.TryGetValue(look, out var ready)) return ready; var smith = new Smith(); foreach (float _ in Join(smith, look, far)) { } var made = Finished(smith, look); if (!far) { made.Body.Drawn(); Built[look] = made; } return made;
    }
    // One part after the other, with a rest after each.
    private static IEnumerable<float> Join(Smith smith, PlaneLook look, bool far)
    {
        bool left = look != PlaneLook.WreckLeft, nose = look != PlaneLook.WreckNose;
        Airframe.Body(smith, Metal.Ribbed, 0, .1f, 0); yield return .1f; Airframe.Nose(smith); Airframe.Frames(smith); yield return .2f; Airframe.Tail(smith); yield return .3f; if (!far) foreach (float part in Airframe.Fittings(smith, Stock.Core.Font("story_text"))) yield return .3f + part * .1f; yield return .4f; if (look != PlaneLook.Flown) Airframe.Wing(smith, left ? -1 : -.18f, 1); yield return .5f; if (look != PlaneLook.Flown && !far) { Airframe.Hold(smith, look != PlaneLook.Light, !left ? 1 : !nose ? 2 : 0); yield return .55f; } if (!left) Stump(smith, -1, .18f); Airframe.Leg(smith, 1); Airframe.Bearers(smith, 1); if (left) { Airframe.Leg(smith, -1); Airframe.Bearers(smith, -1); }
        Airframe.Hatch(smith, look is PlaneLook.Flown or PlaneLook.Buried ? 0 : -2.6f); foreach (int e in (int[])[0, 1, 2]) if (e == 0 ? nose : e != 1 || left) { smith.At = Matrix4x4.CreateTranslation(Propellers[e] + new Vector3(0, 0, .12f)); if (far) Airframe.Plain(smith, e > 0, (.1f + e * .13f) * MathF.Tau); else Airframe.Engine(smith, e > 0); smith.At = Matrix4x4.Identity; yield return .7f + e * .1f; }
    }
    private static (Mesh Body, Mesh Glass) Finished(Smith smith, PlaneLook look)
    {
        bool wreck = look is PlaneLook.WreckLeft or PlaneLook.WreckNose; return (smith.Done(Skin(look switch { PlaneLook.Flown => new(.12f, 0, .1f, 0), PlaneLook.Buried => new(.9f, 1, .2f, 0), _ when wreck => new(.35f, .8f, 1, 0), _ => new(.35f, .35f, .15f, 0) }, new(.3f, .954f, wreck ? .2f : .45f, 0))), Airframe.Glass(Glass(new(look == PlaneLook.Flown ? .3f : .8f, 0, 1, 0)), wreck));
    }

    /// <summary>Make both bodies of a plane now, in steps, before somebody sees it.</summary>
    /// <param name="afar">Also the simpler body that <see cref="Draw"/> shows far away. Leave it out for a plane that is drawn without an eye.</param>
    public static IEnumerable<float> Ready(PlaneLook look, bool afar = true)
    {
        if (!Built.ContainsKey(look)) { var smith = new Smith(); foreach (float part in Join(smith, look, false)) yield return part * .5f; var made = Finished(smith, look); made.Body.Drawn(); Built[look] = made; yield return .6f; }
        if (afar && !Distant.ContainsKey(look)) { var smith = new Smith(); foreach (float part in Join(smith, look, true)) yield return .6f + part * .2f; var near = Finished(smith, look).Body; yield return .85f; Distant[look] = Less(near).Drawn(); }
        yield return 1;
    }
    private static Mesh Less(Mesh near) { var small = MeshReducer.Simplify(near, near.Indices.Length / 9); return new(small.Vertices, small.Indices) { Shading = near.Shading }; }
    /// <summary>Draw one at a transform.</summary>
    /// <param name="turns">How often each propeller has turned, or null for a plane that stands.</param>
    /// <param name="rates">Turns a second. A fast one is a shimmer instead of blades.</param>
    /// <param name="eye">Where it is seen from. Far away it is a simpler body.</param>
    public static void Draw(Scene scene, Matrix4x4 at, PlaneLook look, double[]? turns = null, float[]? rates = null, bool panes = true, float[]? scars = null, float time = 0, Vector3? eye = null)
    {
        if (eye is { } from && Vector3.Distance(from, at.Translation) > Afar) { at = Fallen(look) * at; scene.Batches.Add(new(Far(look), [new(at, Vector4.One)]) { Id = "plane" }); if (panes) scene.Batches.Add(new(Build(look).Glass, [new(at, Vector4.One)]) { Passes = RenderPass.Transparent, Id = "panes" }); return; }
        if (look == PlaneLook.WreckLeft) scene.Batches.Add(new(Lost(), [new(Torn * at, Vector4.One)]) { Id = "plane" }); at = Fallen(look) * at;
        if (look == PlaneLook.Flown) Span(scene, at, scars, time);
        var (body, glass) = Build(look); scene.Batches.Add(new(body, [new(at, Vector4.One)]) { Id = "plane" });
        var blades = Part("propeller", Airframe.Propeller, Skin(new(.1f, 0, .2f, 0), new(.3f, .954f, .2f, 0))); var spin = new List<Instance>(); var blur = new List<Instance>(); for (int i = 0; i < 3; i++) if ((look != PlaneLook.WreckNose || i > 0) && (look != PlaneLook.WreckLeft || i != 1)) if (rates?[i] > 5) blur.Add(new(Matrix4x4.CreateRotationZ((float)(turns![i] * .13 * Math.Tau % Math.Tau)) * Matrix4x4.CreateTranslation(Propellers[i]) * at, new(Math.Clamp((rates[i] - 4) / 8, 0, 1), rates[i], 0, 1))); else spin.Add(new(Matrix4x4.CreateRotationZ((float)((turns?[i] ?? .1 + i * .13) * Math.Tau % Math.Tau)) * Matrix4x4.CreateTranslation(Propellers[i]) * at, Vector4.One));
        if (spin.Count > 0) scene.Batches.Add(new(blades, [.. spin]) { Id = "propellers" });
        if (blur.Count > 0) scene.Batches.Add(new(Part("blur", s => s.Sheet(Metal.Smooth, [0, .5f, 1], Smith.Steps(0, 1, 40), (r, a) => new(MathF.Sin(a * MathF.Tau) * r * 1.47f, MathF.Cos(a * MathF.Tau) * r * 1.47f, 0), (r, a) => new Vector2(MathF.Sin(a * MathF.Tau), MathF.Cos(a * MathF.Tau)) * r, _ => Vector3.UnitZ), Stock.Core.Surface("flight_blur").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f), new MaterialState { Blend = MaterialBlend.Mix, Cull = MaterialCull.None })), [.. blur]) { Passes = RenderPass.Transparent, Id = "blur" }); if (panes) scene.Batches.Add(new(glass, [new(at, Vector4.One)]) { Passes = RenderPass.Transparent, Id = "panes" });
    }

    // How much of the wing is left: rock breaks its end off in three steps.
    private static readonly float[] Left = [1, .955f, .915f, .865f]; private static int Broken(float scar) => scar <= .02f ? 0 : scar < .3f ? 1 : scar < .65f ? 2 : 3;
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), Mesh> Wings = Stock.Passing(new System.Collections.Concurrent.ConcurrentDictionary<(int, int), Mesh>());
    private static Mesh Wing(int left, int right)
    {
        if (Wings.TryGetValue((left, right), out var ready)) return ready; var s = new Smith(); Airframe.Wing(s, -Left[left], Left[right]); if (left > 0) Stump(s, -1, Left[left]); if (right > 0) Stump(s, 1, Left[right]); return Wings[(left, right)] = s.Done(Skin(new(.12f, 0, .1f, 0), new(.3f, .954f, .45f, 0))).Drawn();
    }
    // Where the end is gone the skin stands off in strips, up from above and down from below, over the ends of two spars and dark ribs.
    private static void Stump(Smith s, int side, float cut)
    {
        const int Many = 34; for (int k = 0; k < Many; k++)
        {
            float a = Aloft.Noise(k * 3.7f, side, cut * 40), b = Aloft.Noise(k * 5.3f, side, 9), v0 = 2f * k / Many, v1 = 2f * (k + 1) / Many, mid = (v0 + v1) / 2, front = 1 - MathF.Abs(1 - MathF.Abs(1 - mid)), up = Airframe.Foil(side * cut, mid).Y > 1.24f + cut * .22f ? 1 : -1, length = .14f + .42f * MathF.Abs(a) + (k % 7 == 3 ? .45f : 0), curl = (1.1f + 1.3f * b) * up;
            s.Sheet(k % 5 == 0 ? Metal.Smooth : Metal.Ribbed, Smith.Steps(0, 1, 7), [0, .5f, 1], (u, w) =>
            {
                var root = Airframe.Foil(side * cut, v0 + (v1 - v0) * (.5f + (w - .5f) * (1 - .8f * u * u))); float bend = curl * u, x = MathF.Abs(bend) < .01f ? u : MathF.Sin(bend) / curl, y = MathF.Abs(bend) < .01f ? 0 : (1 - MathF.Cos(bend)) / curl; return root + new Vector3(side * x * length, y * length + .02f * MathF.Sin(u * 11 + k), .30f * length * u * u);
            }, (u, w) => new(side * (cut * 13.5f + u * length), mid * 3.4f), _ => new(0, up, 0), .9f, 1);
        }
        float span = cut * 13.5f, high = 1.24f + cut * .22f; s.Slab(Metal.Burnt, new(side * (span - .07f), high, -1.35f), new(.03f, .16f, 2.0f), Quaternion.Identity, .01f, .4f);
        foreach (float z in (float[])[-2.05f, -.75f]) s.Pipe(Metal.Smooth, [new(side * (span - .3f), high, z), new(side * (span + .12f), high - .01f, z + .02f), new(side * (span + .26f), high - .10f, z + .10f)], .028f, 8, .9f);
        for (int k = 0; k < 4; k++) s.Pipe(Metal.Iron, [new(side * (span - .1f), high - .03f, -2.4f + k * .5f), new(side * (span + .25f), high - .12f - .05f * k, -2.35f + k * .5f), new(side * (span + .35f + .1f * k), high - .42f, -2.1f + k * .55f)], .006f, 5, .4f);
    }
    /// <summary>The wing of a plane in flight.</summary>
    /// <param name="scars">What rock has done to its left and right end, each from 0 to 1.</param>
    private static void Span(Scene scene, Matrix4x4 at, float[]? scars, float time)
    {
        int left = Broken(scars?[0] ?? 0), right = Broken(scars?[1] ?? 0); scene.Batches.Add(new(Wing(left, right), [new(at, Vector4.One)]) { Id = "wing" });
        // Two long ribbons at each broken end beat in the wind.
        var ribbon = Part("ribbon", s => s.Sheet(Metal.Smooth, Smith.Steps(0, 1, 14), [-1, 0, 1], (u, v) => new(.10f * u + .05f * MathF.Sin(u * 8), -.16f * u + .05f * MathF.Sin(u * 12), .95f * u + v * .07f * (1 - .7f * u)), (u, v) => new(u, v * .07f), _ => Vector3.UnitY, .9f, .1f), Skin(new(.1f, 0, .4f, 0), new(.3f, .954f, .3f, 0))); var all = new List<Instance>();
        for (int s = 0; s < 2; s++) if ((s == 0 ? left : right) is > 0 and var broken) for (int k = 0; k < broken; k++) all.Add(new(Matrix4x4.CreateRotationX(.22f * MathF.Sin(time * (37 + 6 * k) + k * 2)) * Matrix4x4.CreateRotationY(.20f * MathF.Sin(time * (29 + 5 * k) + k)) * Matrix4x4.CreateTranslation(Left[broken] * 13.5f + .02f, 1.24f + Left[broken] * .22f - .06f + .05f * k, -.55f - k * .75f) * Matrix4x4.CreateScale(s * 2 - 1, 1, 1) * at, Vector4.One));
        if (all.Count > 0) scene.Batches.Add(new(ribbon, [.. all]) { Id = "wing" });
    }

    /// <summary>A transform for a plane that stands on snow at a point between its skis, its nose to a side.</summary>
    /// <param name="yaw">Radians to the right of north.</param>
    public static Matrix4x4 Standing(Vector3 snow, float yaw) => Matrix4x4.CreateRotationX(Plane.Standing) * Matrix4x4.CreateRotationY(-yaw) * Matrix4x4.CreateTranslation(snow + new Vector3(0, 2.35f, 0));

    // How a storm has left it, in the frame of a plane that stands. One without its left leg lies on that side, and one that lost its nose stands on what is left of it.
    private static Matrix4x4 Fallen(PlaneLook look) => look switch
    {
        PlaneLook.WreckLeft => About(new(2.1f, -2.3f, 0), Matrix4x4.CreateFromYawPitchRoll(.12f, 0, .33f), new(0, -.10f, 0)), PlaneLook.WreckNose => About(new(0, -2.3f, -1.6f), Matrix4x4.CreateFromYawPitchRoll(-.08f, -.40f, -.07f), new(0, -.15f, 0)), _ => Matrix4x4.Identity
    };
    private static Matrix4x4 About(Vector3 point, Matrix4x4 turn, Vector3 then) => Matrix4x4.CreateRotationX(Plane.Standing) * Matrix4x4.CreateTranslation(-point) * turn * Matrix4x4.CreateTranslation(point + then) * Matrix4x4.CreateRotationX(-Plane.Standing);
    // The wing it lost lies behind it, with the inner end and the engine deep in the snow.
    private static readonly Matrix4x4 Torn = Matrix4x4.CreateTranslation(8, -1.35f, 1.4f) * Matrix4x4.CreateFromYawPitchRoll(.75f, .22f, -.30f) * Matrix4x4.CreateTranslation(-10, -.75f, 9) * Matrix4x4.CreateRotationX(-Plane.Standing);
    private static Mesh Lost() => Part("lost", s =>
    {
        Airframe.Wing(s, -1, -.2f); Airframe.Bearers(s, -1); s.At = Matrix4x4.CreateTranslation(Propellers[1] + new Vector3(0, 0, .12f)); Airframe.Engine(s, true); s.At = Matrix4x4.Identity;
    }, Skin(new(.7f, .8f, 1, 0), new(.3f, .954f, .2f, 0)));

    /// <summary>How high the snow has drifted against a plane after the storm, in metres, at a place seen from the plane: x to its right, z to its tail.</summary>
    public static float Drift(PlaneLook look, float x, float z)
    {
        float Hill(float cx, float cz, float wide, float along) { float b = (z - cz) / (z < cz ? along * .55f : along * 1.6f), a = (x - cx + 1.3f * Aloft.Noise(z * .16f, cx, 3)) / (wide * (1 - .45f * MathF.Max(0, b))), d = a * a + b * b; return d >= 1 ? 0 : MathF.Pow(1 - MathF.Sqrt(d), 1.35f) * (.85f + .25f * Aloft.Noise(x * .35f + z * .12f, z * .10f, 7)); }
        return look switch
        {
            PlaneLook.Buried => 2.6f * Hill(2.6f, -1, 6.5f, 12) + 1.0f * Hill(-2.6f, 3, 4.5f, 9), PlaneLook.WreckLeft => 1.5f * Hill(-2.5f, -2, 5, 9) + 1.4f * Hill(-6, 7, 6, 7), PlaneLook.WreckNose => 1.9f * Hill(.4f, -5.6f, 5, 6), _ => 0
        };
    }

    /// <summary>The solids of a plane that stands or lies on the snow, for bodies to bump into. Inside it is open.</summary>
    public static void Lay(Level level, Vector3 snow, float yaw, PlaneLook look)
    {
        var turn = Exact.Mul(Exact.Turn(Vector3.UnitY, -yaw), Exact.Turn(Vector3.UnitX, Plane.Standing)); var middle = snow + new Vector3(0, 2.35f, 0);
        if (look == PlaneLook.WreckLeft && Matrix4x4.Decompose(Torn, out _, out var lies, out var off)) { var all = Exact.Mul(turn, lies); level.Solid([RigidShape.Box(new(5.3f, .17f, 1.7f))], middle + Exact.Rotate(off, turn) + Exact.Rotate(new Vector3(-8.1f, 1.3f, -1.3f), all), all, Stuff.Metal); }
        if (Matrix4x4.Decompose(Fallen(look), out _, out var fell, out var moved)) { middle += Exact.Rotate(moved, turn); turn = Exact.Mul(turn, fell); }
        foreach (var (begins, high, _) in Hull) { var low = look == PlaneLook.WreckLeft && begins.X < -5 && high.X > 5 ? begins with { X = -2.5f } : begins; if (look == PlaneLook.WreckLeft && high.X < -1.7f || look == PlaneLook.WreckNose && high.Z < -5.4f) continue; var half = Exact.Scale(high - low, .5f); level.Solid([RigidShape.Box(half)], middle + Exact.Rotate(Exact.Scale(low + high, .5f), turn), turn, Stuff.Metal); }
    }

    [ModuleInitializer]
    internal static void Shows()
    {
        foreach (var look in Enum.GetValues<PlaneLook>()) Show.Add("plane-" + look.ToString().ToLowerInvariant(), (scene, _) => Draw(scene, Standing(default, 0), look), 9);
        Show.Add("plane-far", (scene, _) => Draw(scene, Standing(default, 0), PlaneLook.Whole, eye: new(0, 0, 500)), 9);
        Show.Add("scars", (scene, tick) => { var at = Matrix4x4.CreateTranslation(0, 2.35f, 0); Draw(scene, at, PlaneLook.Flown, scars: [.8f, .2f], time: tick / 60f); }, 9);
        // A wing on the rock, 50 metres in a second. At tick 20 the plane is in the middle, whatever tick it is it has touched since the eighth.
        Show.Add("touch", (scene, tick) =>
        {
            var way = new Vector3(0, 0, -50); Vector3 At(float t) => way * ((t - 20) / 60) + new Vector3(0, 2.35f, 0); var shreds = new Shreds(); for (int t = 8; t < tick; t++) { if (t < 26) shreds.Strike(At(t) + new Vector3(-11.4f, 1.42f, -1), way, Vector3.UnitX); shreds.Tick(); }
            var at = Matrix4x4.CreateTranslation(At(tick)); Draw(scene, at, PlaneLook.Flown, scars: [Math.Clamp((tick - 8) * .03f, 0, .6f), 0], time: tick / 60f); shreds.Draw(scene, new Sight(At(tick), -Vector3.UnitZ, tick, 1, []));
        }, 9);
        Show.Add("engine", (scene, _) => scene.Batches.Add(new(Part("engine", s => Airframe.Engine(s, true), Skin(new(.1f, 0, .1f, 0), new(.3f, .954f, .4f, 0))), [new(Matrix4x4.CreateTranslation(0, .8f, 0), Vector4.One)])), 1.6f);
    }
}
