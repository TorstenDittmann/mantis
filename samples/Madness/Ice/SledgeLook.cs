using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A place in which a sledge comes by with these loads, so that nobody has to pack it while he drives.</summary>
internal sealed class Lashed(params string[] loads) : Place
{
    public override void Lay(World world, Level level) { }
    public override IEnumerable<float> Load(World world) => SledgeLook.Pack(loads);
}

/// <summary>The sledge with its lashed loads, the harness and the traces, and the snow that the runners throw up.</summary>
internal sealed class SledgeLook
{
    private static readonly List<Mesh> Frame = []; private static readonly Dictionary<string, List<Mesh>> Goods = Stock.Passing(new Dictionary<string, List<Mesh>>()); private static ShaderMaterial? _made; private static Mesh? _rope;
    /// <summary>What fell off and lies in the snow.</summary>
    public List<(Vector3 At, float Yaw, string Load)> Fallen { get; } = [];
    private ParticleEmitter? _left, _right, _chips;

    private static void Make()
    {
        if (_made == Looks.Wood) return; _made = Looks.Wood; Frame.Clear(); Goods.Clear(); Shape wood = new(), cord = new(), iron = new();
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            var run = new Vector3[19]; for (int i = 0; i < 19; i++) { float z = 2.49f - i * .235f, up = MathF.Max(0, -z - .95f); run[i] = new(s * .30f, .025f + up * up * .72f, z); } for (int i = 0; i < 18; i++) { var d = run[i + 1] - run[i]; wood.Box((run[i] + run[i + 1]) / 2, new(.075f, .035f, d.Length() + .012f), Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.Atan2(d.Y, -d.Z)), 3); iron.Box((run[i] + run[i + 1]) / 2 - new Vector3(0, .02f, 0), new(.06f, .006f, d.Length() + .012f), Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.Atan2(d.Y, -d.Z))); }
            foreach (float z in (ReadOnlySpan<float>)[-.9f, -.3f, .3f, .9f]) { wood.Tube(new(s * .30f, .04f, z), new(s * .27f, .30f, z), .020f, 7); Lash(cord, new(s * .27f, .28f, z), .032f); Lash(cord, new(s * .30f, .065f, z), .034f); }
            wood.Tube([new(s * .27f, .32f, 1.15f), new(s * .27f, .32f, -.95f), new(s * .28f, .36f, -1.45f), new(s * .30f, .43f, -1.70f)], _ => .020f, 7);
            // The uprights to hold on to.
            wood.Tube([new(s * .30f, .05f, 1.05f), new(s * .28f, .66f, 1.22f), new(s * .27f, 1.16f, 1.47f)], _ => .021f, 8); wood.Tube(new(s * .27f, .32f, .50f), new(s * .272f, .92f, 1.34f), .016f, 7); Lash(cord, new(s * .272f, .90f, 1.34f), .03f); wood.Box(new(s * .30f, .050f, 2.02f), new(.105f, .014f, .52f), seed: 5);
        }
        foreach (float z in (ReadOnlySpan<float>)[-.9f, -.3f, .3f, .9f]) wood.Tube(new(-.29f, .295f, z), new(.29f, .295f, z), .019f, 7); for (int k = -2; k <= 2; k++) wood.Box(new(k * .115f, .345f, .05f), new(.07f, .014f, 2.3f), seed: (uint)(k + 9)); wood.Tube([new(-.33f, 1.17f, 1.48f), new(0, 1.17f, 1.48f), new(.33f, 1.17f, 1.48f)], _ => .017f, 12); wood.Tube([new(-.30f, .43f, -1.70f), new(0, .43f, -1.84f), new(.30f, .43f, -1.70f)], _ => .02f, 7); Lash(cord, new(-.27f, 1.155f, 1.47f), .028f); Lash(cord, new(.27f, 1.155f, 1.47f), .028f);
        for (int k = 0; k < 9; k++) cord.Rope(new(-.27f, .33f, -.8f + k * .2f), new(.27f, .33f, -.7f + k * .2f), .007f, 0, 1, 4); Frame.Add(wood.Build(Looks.Wood).Drawn()); Frame.Add(cord.Build(Looks.Rope).Drawn()); Frame.Add(iron.Build(Looks.Iron).Drawn()); var one = new Shape(); one.Tube([Vector3.Zero, new(0, 0, -.5f), new(0, 0, -1)], _ => 1, 5, false); _rope = one.Build(Looks.Rope).Drawn();
    }
    private static void Lash(Shape cord, Vector3 at, float r) { for (int k = 0; k < 4; k++) cord.Tube([.. Enumerable.Range(0, 9).Select(i => { var (s, c) = MathF.SinCos(i * MathF.Tau / 8); return at + new Vector3(c * r, (k - 1.5f) * .011f, s * r); })], _ => .0055f, 4, false); }

    /// <summary>A load as it is lashed onto the sledge, standing on its lower side.</summary>
    public static List<Mesh> Good(string name)
    {
        Make(); return Goods.TryGetValue(name, out var old) ? old : Goods[name] = Packed(name);
    }
    /// <summary>All of them, for a chapter in which they lie about. The writing on a crate alone takes a tenth of a second.</summary>
    public static IEnumerable<float> Pack(IReadOnlyList<string> names) { Make(); string[] missing = [.. names.Where(n => !Goods.ContainsKey(n))]; var made = new List<Mesh>[missing.Length]; foreach (float done in Work.Steps(missing, Packed, made)) yield return done; for (int i = 0; i < made.Length; i++) Goods[missing[i]] = made[i]; }
    private static List<Mesh> Packed(string name)
    {
        Shape wood = new(), iron = new(), cloth = new(), dark = new(), cord = new(), tin = new(); uint seed = (uint)name.Sum(c => c);
        switch (name)
        {
            case "dynamite": Arkham.Crate(wood, iron, new(0, .15f, 0), new(.52f, .30f, .44f), Quaternion.Identity, seed); break;
            case "fuel": for (int k = 0; k < 2; k++) { tin.Tone = new(1.5f, .55f, .3f, 1); var m = new Vector3((k - .5f) * .27f, .17f, 0); tin.Box(m, new(.25f, .34f, .36f)); tin.Box(m + new Vector3(0, .18f, 0), new(.21f, .015f, .32f)); iron.Tube([m + new Vector3(0, .17f, -.1f), m + new Vector3(0, .23f, -.08f), m + new Vector3(0, .23f, .08f), m + new Vector3(0, .17f, .1f)], _ => .008f, 6); iron.Tube(m + new Vector3(.07f, .17f, .12f), m + new Vector3(.07f, .21f, .12f), .022f, 10); } break;
            case "rifle": Arkham.Crate(wood, iron, new(0, .10f, 0), new(.30f, .20f, 1.15f), Quaternion.Identity, seed); break;
            case "food": Bag(cloth, cord); break;
            case "rope": for (int j = 0; j < 7; j++) for (int k = 0; k < 2; k++) cord.Tube([.. Enumerable.Range(0, 25).Select(i => { var (s, c) = MathF.SinCos(i * MathF.Tau / 24); float r = .22f - .02f * (j % 3) - k * .05f; return new Vector3(s * r, .03f + j * .035f, c * r); })], _ => .018f, 6, false); break;
            case "wireless": Arkham.Crate(wood, iron, new(0, .19f, 0), new(.50f, .38f, .42f), Quaternion.Identity, seed); dark.Lump(new(0, .40f, 0), new(.27f, .06f, .23f), seed, .1f, 16, 8, .7f); break;
            default: dark.Lump(new(0, .20f, 0), new(.27f, .20f, .40f), seed, .10f, 22, 14, .6f); break;
        }
        if (name is not ("rope" or "fuel" or "food")) { float high = name == "rifle" ? .205f : name == "food" ? .39f : name == "dynamite" ? .305f : name == "wireless" ? .465f : .40f, half = name == "rifle" ? .155f : name == "food" ? .34f : .27f; foreach (float z in (ReadOnlySpan<float>)[-.12f, .12f]) cord.Tube([new(-half, -.03f, z), new(-half, high * .8f, z), new(-half * .8f, high, z), new(half * .8f, high, z), new(half, high * .8f, z), new(half, -.03f, z)], _ => .009f, 5, false); }
        var list = new List<Mesh>(); foreach (var (shape, look) in new[] { (wood, Looks.Crate), (iron, Looks.Iron), (cloth, Looks.Sack), (dark, Looks.Tarpaulin), (cord, Looks.Rope), (tin, Looks.Funnel) }) if (shape.Triangles > 0) list.Add(shape.Build(look).Drawn()); foreach (var (text, size, at) in Marks(name)) list.Add(Stencil(text, size, at)); return list;
    }
    // A sack of dogs' food that lies on its side: heavy at the bottom, flat where it lies, drawn together at the neck and tied three times round.
    private static void Bag(Shape cloth, Shape cord)
    {
        const float Long = .60f, Neck = .80f; float Round(float t) => t < Neck ? .148f * MathF.Pow(MathF.Max(0, MathF.Sin(MathF.Min(1, t / Neck * 1.06f + .04f) * MathF.PI * .93f)), .42f) * (1 - .16f * t) : float.Lerp(.030f, .085f, MathF.Pow((t - Neck) / (1 - Neck), .7f)); float Tie(float t) => South.Smooth(Neck - .20f, Neck, t);
        Vector3 At(float u, float v)
        {
            float a = u * MathF.Tau, r = MathF.Max(.004f, float.Lerp(Round(v), .032f, v < Neck ? MathF.Pow(Tie(v), 1.6f) : 0)), folds = .22f * Tie(v) * MathF.Sin(a * 9 + 1.2f * MathF.Sin(a * 2)) + .09f * Tie(v) * MathF.Sin(a * 17), lumps = .09f * (FloeShape.Murk(new Vector2(MathF.Cos(a) * 1.3f + 7, v * 5 + MathF.Sin(a) * 1.3f), 3, 97) * 2 - 1) * (1 - Tie(v)); r *= 1 + folds + lumps;
            float x = MathF.Cos(a) * r * 1.12f, y = MathF.Sin(a) * r, low = -.098f * (1 - .6f * Tie(v)); if (y < low) y = low + (y - low) * .18f; float lift = .10f + .05f * Tie(v); return new(x + .02f * MathF.Sin(v * 5), y + lift, (v - .5f) * Long);
        }
        cloth.Sheet((u, v) => At(1 - u, v), 72, 56, (u, v) => new(u * .92f, v * Long)); var middle = Vector3.Zero; for (int i = 0; i < 24; i++) middle += At(i / 24f, Neck) / 24; for (int k = 0; k < 3; k++) cord.Tube([.. Enumerable.Range(0, 21).Select(i => { var (s, c) = MathF.SinCos(i * MathF.Tau / 20); return middle + new Vector3(c * .040f, s * .040f, (k - 1) * .012f); })], _ => .0062f, 6, false);
        cord.Tube([middle + new Vector3(.035f, .02f, 0), middle + new Vector3(.075f, -.01f, .03f), middle + new Vector3(.085f, -.09f, .06f), middle + new Vector3(.12f, -.125f, .11f)], t => .0055f, 6); cord.Tube([middle + new Vector3(.03f, .03f, 0), middle + new Vector3(.08f, .03f, -.03f), middle + new Vector3(.11f, -.06f, -.06f), middle + new Vector3(.10f, -.125f, -.10f)], t => .0055f, 6);
    }
    // What somebody has painted on a crate through a sheet of zinc.
    private static (string Text, float Size, Matrix4x4 At)[] Marks(string name)
    {
        static Matrix4x4 Side(float x, float y, float z, float turn = 0) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(x, y, z);
        static Matrix4x4 Top(float x, float y, float z, float turn = 0) => Matrix4x4.CreateRotationX(-MathF.PI / 2) * Side(x, y, z, turn);
        return name switch { "dynamite" => [("DYNAMITE", .066f, Top(0, .2965f, .03f)), ("M.U.A.E.", .040f, Top(0, .2965f, .12f)), ("DYNAMITE", .062f, Side(0, .165f, .2262f)), ("HANDLE WITH CARE", .026f, Side(0, .115f, .2262f)), ("DYNAMITE", .062f, Side(0, .165f, -.2262f, MathF.PI))], "rifle" => [("M.U.A.E.", .070f, Top(.02f, .1965f, .37f, MathF.PI / 2)), ("RIFLES", .070f, Top(.02f, .1965f, -.37f, MathF.PI / 2)), ("M.U.A.E.", .055f, Side(.1562f, .105f, .22f, MathF.PI / 2)), ("ARKHAM MASS.", .034f, Side(.1562f, .085f, -.22f, MathF.PI / 2)), ("M.U.A.E.", .055f, Side(-.1562f, .105f, 0, -MathF.PI / 2))], "wireless" => [("WIRELESS", .058f, Side(0, .235f, .2162f)), ("THIS SIDE UP", .032f, Side(0, .175f, .2162f)), ("WIRELESS", .058f, Side(0, .235f, -.2162f, MathF.PI))], _ => [] };
    }
    private static Mesh Stencil(string text, float size, Matrix4x4 at) { var flat = Solid.Text(text, Stock.Core.Font("story_text"), size, .0005f, centered: true, curveSteps: 2).With(new PbrMaterial(new(.012f, .012f, .014f, 1), 0, .85f)); return new([.. flat.Vertices.Select(v => v with { Position = Vector3.Transform(v.Position, at), Normal = Vector3.TransformNormal(v.Normal, at) })], flat.Indices) { Material = flat.Material }; }
    public static void Good(Scene scene, string name, Matrix4x4 at) { foreach (var part in Good(name)) scene.Batches.Add(new(part, [new(at, Vector4.One)]) { Id = "load" }); }
    /// <summary>Where the loads lie on the sledge, the first at the back.</summary>
    internal static readonly Vector3[] Places = [new(0, .355f, .62f), new(0, .355f, .02f), new(0, .355f, -.58f), new(0, .78f, .35f), new(0, .74f, -.25f), new(0, .70f, -.72f)];

    /// <summary>The sledge alone, for one that stands somewhere.</summary>
    public static void Still(Scene scene, Matrix4x4 pose, IReadOnlyList<string> loads) { Make(); foreach (var part in Frame) scene.Batches.Add(new(part, [new(pose, Vector4.One)]) { Id = "sledge" }); for (int i = 0; i < loads.Count && i < Places.Length; i++) Good(scene, loads[i], Matrix4x4.CreateTranslation(Places[i]) * pose); }

    /// <summary>The traces of a sledge that waits: they lie on the snow, and rise to every dog that is tied in. The dogs stand where <see cref="Team"/> has them.</summary>
    public static void Traces(Scene scene, Matrix4x4 pose, Func<Vector3, float> ground, bool leader, bool others)
    {
        Make(); var ropes = new List<Instance>(); var back = Vector3.Transform(new(0, .40f, -1.80f), pose); const int parts = 40;
        Vector3 At(int k)
        {
            float t = k / (float)parts, far = 1.80f + (Lead - 1.80f) * t; var p = Vector3.Transform(new(.10f * MathF.Sin(k * .55f) * MathF.Sin(MathF.PI * t), 0, -far), pose); p.Y = ground(p) + .015f; float up = MathF.Max(MathF.Max(0, 1 - far / 2.6f) * .5f, 0);
            if (others) for (int pair = 1; pair <= 3; pair++) up = MathF.Max(up, .36f * MathF.Max(0, 1 - MathF.Abs(far - Lead + pair * Pair + .9f) / 1.1f)); if (leader) up = MathF.Max(up, .42f * MathF.Max(0, 1 - (Lead - far) / 1.3f)); p.Y += up * (2 - up / .5f) * .5f + up * .5f; return k == 0 ? back : p;
        }
        var last = At(0); for (int k = 1; k <= parts; k++) { var p = At(k); ropes.Add(Between(last, p, .011f)); last = p; }
        for (int i = 1; i < 7; i++) { int pair = (i + 1) / 2; float far = Lead - pair * Pair - .9f, side = i % 2 == 1 ? -.48f : .48f; var knot = At((int)MathF.Round((far - 1.80f) / (Lead - 1.80f) * parts)); var end = Vector3.Transform(new(side, 0, -far - (others ? .9f : .7f)), pose); end.Y = ground(end) + (others ? .42f : .015f); ropes.Add(Between(knot, end, .008f)); }
        scene.Batches.Add(new(_rope!, [.. ropes]) { Id = "traces" });
    }
    /// <summary>How far before the middle of a sledge the leader stands, and how far one pair stands behind the other.</summary>
    public const float Lead = 1.5f + Team.Slack + Team.Trace, Pair = 2.35f;
    private static Instance Between(Vector3 a, Vector3 b, float r) { var d = a - b; float l = MathF.Max(.001f, d.Length()); var z = d / l; var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, z)); var y = Vector3.Cross(z, x); return new(new(x.X * r, x.Y * r, x.Z * r, 0, y.X * r, y.Y * r, y.Z * r, 0, z.X * l, z.Y * l, z.Z * l, 0, a.X, a.Y, a.Z, 1), Vector4.One); }

    public void Draw(Scene scene, World world, Sledge sledge, in Sight sight)
    {
        var team = sledge.Team; var pose = team.Pose(sight.Blend); Still(scene, pose, team.Loads); foreach (var (at, yaw, load) in Fallen) Good(scene, load, Matrix4x4.CreateRotationZ(.5f) * Matrix4x4.CreateRotationY(-yaw) * Matrix4x4.CreateTranslation(at));
        // One long trace, and a short one from each dog to it.
        var ropes = new List<Instance>(); var front = Vector3.Transform(new(0, .40f, -1.80f), pose); var up = new Vector3(0, .42f, 0); var last = Vector3.Zero; float sag = team.Down || team.Pace < .4f ? .28f : .04f; for (int k = 0; k <= 12; k++) { var p = k == 0 ? front : team.Drawn(k, sight.Blend) + up - new Vector3(0, sag * MathF.Abs(MathF.Sin(k * 1.3f)), 0); if (k > 0) ropes.Add(Between(last, p, .011f)); last = p; }
        for (int i = 1; i < 7; i++) ropes.Add(Between(team.Drawn(11 + i * 2, sight.Blend) + up, team.Drawn(12 + i * 2, sight.Blend) + up, .008f)); scene.Batches.Add(new(_rope!, [.. ropes]) { Id = "traces" });
        // Snow from the runners.
        var effect = Spray; _left ??= new(effect, 5, team.At, sight.Seconds); _right ??= new(effect, 6, team.At, sight.Seconds); float hard = team.Flies || team.Down ? 0 : (MathF.Min(1, MathF.Max(0, team.Speed - 1.5f) / 6) + team.Drift) * (1 - team.Glides); int n = 0;
        foreach (var emitter in new[] { _left, _right }) { emitter.Position = hard < .08f ? new(0, -500, 0) : Vector3.Transform(new(n++ == 0 ? -.32f : .32f, .05f, 1.2f), pose); emitter.Wind = new Vector3(world.Air.Wind.X, .2f, world.Air.Wind.Y) * .4f + team.Move * .35f; emitter.Advance(sight.Seconds); emitter.Draw(scene); }
        // On bare ice they throw no snow but splinters, which catch the sun.
        _chips ??= new(Splinters, 7, team.At, sight.Seconds); _chips.Position = team.Glides < .3f || team.Speed < 2.5f || team.Down ? new(0, -500, 0) : Vector3.Transform(new(0, .03f, 1.3f), pose); _chips.Wind = team.Move * .5f; _chips.Advance(sight.Seconds); _chips.Draw(scene);
    }
    private static readonly ParticleEffect Splinters = new() { Capacity = 160, Rate = 130, Lifetime = new(.3f, .9f), Shape = ParticleShape.Box, ShapeSize = new(.34f, .02f, .2f), Direction = Vector3.UnitY, Spread = .9f, Speed = new(1.2f, 3.6f), Gravity = new(0, -8, 0), Size = new(.012f, .045f), Opacity = new(.95f, .9f, .8f, 0), StartColor = new(.80f, .92f, 1), EndColor = new(.80f, .92f, 1), Look = ParticleLook.Lit };
    private static readonly ParticleEffect Spray = new() { Capacity = 220, Rate = 90, Lifetime = new(.5f, 1.3f), Shape = ParticleShape.Sphere, ShapeSize = new(.10f), Direction = Vector3.UnitY, Spread = .8f, Speed = new(.6f, 2.4f), Gravity = new(0, -2.4f, 0), Drag = 1.4f, Size = new(.12f, .42f), SizeCurve = new(.5f, 1, 1.6f, 2.2f), Opacity = new(.0f, .34f, .16f, 0), StartColor = new(.88f, .91f, .95f), EndColor = new(.88f, .91f, .95f), Look = ParticleLook.Lit, SoftDistance = .3f };
}
