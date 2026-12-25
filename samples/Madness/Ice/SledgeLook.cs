using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The sledge with its lashed loads, the harness and the traces, and the snow that the runners throw up.</summary>
internal sealed class SledgeLook
{
    private static readonly List<Mesh> Frame = []; private static readonly Dictionary<string, List<Mesh>> Goods = Stock.Passing(new Dictionary<string, List<Mesh>>()); private static ShaderMaterial? _made; private static Mesh? _rope;
    /// <summary>What fell off and lies in the snow.</summary>
    public List<(Vector3 At, float Yaw, string Load)> Fallen { get; } = [];
    private ParticleEmitter? _left, _right;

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
        for (int k = 0; k < 9; k++) cord.Rope(new(-.27f, .33f, -.8f + k * .2f), new(.27f, .33f, -.7f + k * .2f), .007f, 0, 1, 4); Frame.Add(wood.Build(Looks.Wood)); Frame.Add(cord.Build(Looks.Rope)); Frame.Add(iron.Build(Looks.Iron)); var one = new Shape(); one.Tube([Vector3.Zero, new(0, 0, -.5f), new(0, 0, -1)], _ => 1, 5, false); _rope = one.Build(Looks.Rope);
    }
    private static void Lash(Shape cord, Vector3 at, float r) { for (int k = 0; k < 4; k++) cord.Tube([.. Enumerable.Range(0, 9).Select(i => { var (s, c) = MathF.SinCos(i * MathF.Tau / 8); return at + new Vector3(c * r, (k - 1.5f) * .011f, s * r); })], _ => .0055f, 4, false); }

    /// <summary>A load as it is lashed onto the sledge, standing on its lower side.</summary>
    public static List<Mesh> Good(string name)
    {
        Make(); if (Goods.TryGetValue(name, out var old)) return old; Shape wood = new(), iron = new(), cloth = new(), dark = new(), cord = new(), tin = new(); uint seed = (uint)name.Sum(c => c);
        switch (name)
        {
            case "dynamite": Arkham.Crate(wood, iron, new(0, .15f, 0), new(.52f, .30f, .44f), Quaternion.Identity, seed); wood.Tone = new(1.6f, .35f, .2f, 1); foreach (int s in (ReadOnlySpan<int>)[-1, 1]) wood.Box(new(0, .15f, s * .222f), new(.36f, .07f, .006f)); break;
            case "fuel": for (int k = 0; k < 2; k++) { tin.Tone = new(1.5f, .55f, .3f, 1); var m = new Vector3((k - .5f) * .27f, .17f, 0); tin.Box(m, new(.25f, .34f, .36f)); tin.Box(m + new Vector3(0, .18f, 0), new(.21f, .015f, .32f)); iron.Tube([m + new Vector3(0, .17f, -.1f), m + new Vector3(0, .23f, -.08f), m + new Vector3(0, .23f, .08f), m + new Vector3(0, .17f, .1f)], _ => .008f, 6); iron.Tube(m + new Vector3(.07f, .17f, .12f), m + new Vector3(.07f, .21f, .12f), .022f, 10); } break;
            case "rifle": Arkham.Crate(wood, iron, new(0, .10f, 0), new(.30f, .20f, 1.15f), Quaternion.Identity, seed); break;
            case "food": for (int k = 0; k < 3; k++) cloth.Lump(new((k - 1) * .19f, .16f + (k == 1 ? .06f : 0), (k - 1) * .05f), new(.17f, .17f, .25f), seed + (uint)k, .16f, 18, 12, .3f); break;
            case "rope": for (int j = 0; j < 7; j++) for (int k = 0; k < 2; k++) cord.Tube([.. Enumerable.Range(0, 25).Select(i => { var (s, c) = MathF.SinCos(i * MathF.Tau / 24); float r = .22f - .02f * (j % 3) - k * .05f; return new Vector3(s * r, .03f + j * .035f, c * r); })], _ => .018f, 6, false); break;
            case "wireless": Arkham.Crate(wood, iron, new(0, .19f, 0), new(.50f, .38f, .42f), Quaternion.Identity, seed); dark.Lump(new(0, .40f, 0), new(.27f, .06f, .23f), seed, .1f, 16, 8, .7f); break;
            default: dark.Lump(new(0, .20f, 0), new(.27f, .20f, .40f), seed, .10f, 22, 14, .6f); break;
        }
        if (name is not ("rope" or "fuel" or "food")) { float high = name == "rifle" ? .205f : name == "food" ? .39f : name == "dynamite" ? .305f : name == "wireless" ? .465f : .40f, half = name == "rifle" ? .155f : name == "food" ? .34f : .27f; foreach (float z in (ReadOnlySpan<float>)[-.12f, .12f]) cord.Tube([new(-half, -.03f, z), new(-half, high * .8f, z), new(-half * .8f, high, z), new(half * .8f, high, z), new(half, high * .8f, z), new(half, -.03f, z)], _ => .009f, 5, false); }
        var list = new List<Mesh>(); foreach (var (shape, look) in new[] { (wood, Looks.Wood), (iron, Looks.Iron), (cloth, Looks.Canvas), (dark, Looks.Tarpaulin), (cord, Looks.Rope), (tin, Looks.Funnel) }) if (shape.Triangles > 0) list.Add(shape.Build(look)); return Goods[name] = list;
    }
    public static void Good(Scene scene, string name, Matrix4x4 at) { foreach (var part in Good(name)) scene.Batches.Add(new(part, [new(at, Vector4.One)]) { Id = "load" }); }
    /// <summary>Where the loads lie on the sledge, the first at the back.</summary>
    internal static readonly Vector3[] Places = [new(0, .355f, .62f), new(0, .355f, .02f), new(0, .355f, -.58f), new(0, .78f, .35f), new(0, .74f, -.25f), new(0, .70f, -.72f)];

    /// <summary>The sledge alone, for one that stands somewhere.</summary>
    public static void Still(Scene scene, Matrix4x4 pose, IReadOnlyList<string> loads) { Make(); foreach (var part in Frame) scene.Batches.Add(new(part, [new(pose, Vector4.One)]) { Id = "sledge" }); for (int i = 0; i < loads.Count && i < Places.Length; i++) Good(scene, loads[i], Matrix4x4.CreateTranslation(Places[i]) * pose); }

    public void Draw(Scene scene, World world, Sledge sledge, in Sight sight)
    {
        var team = sledge.Team; var pose = team.Pose(sight.Blend); Still(scene, pose, team.Loads); foreach (var (at, yaw, load) in Fallen) Good(scene, load, Matrix4x4.CreateRotationZ(.5f) * Matrix4x4.CreateRotationY(-yaw) * Matrix4x4.CreateTranslation(at));
        // One long trace, and a short one from each dog to it.
        var ropes = new List<Instance>(); var front = Vector3.Transform(new(0, .40f, -1.80f), pose); var up = new Vector3(0, .42f, 0); var last = Vector3.Zero; float sag = team.Down || team.Pace < .4f ? .28f : .04f; for (int k = 0; k <= 12; k++) { var p = k == 0 ? front : team.Along(Team.Trace * (1 - k / 12f)) + up - new Vector3(0, sag * MathF.Abs(MathF.Sin(k * 1.3f)), 0); if (k > 0) ropes.Add(Between(last, p, .011f)); last = p; }
        for (int i = 1; i < 7; i++) { int pair = (i + 1) / 2; ropes.Add(Between(team.Post(i) + up, team.Along(pair * 2.35f + 1.0f) + up, .008f)); } scene.Batches.Add(new(_rope!, [.. ropes]) { Id = "traces" });
        // Snow from the runners.
        var effect = Spray; _left ??= new(effect, 5, team.At, sight.Seconds); _right ??= new(effect, 6, team.At, sight.Seconds); float hard = team.Flies || team.Down ? 0 : MathF.Min(1, MathF.Max(0, team.Speed - 1.5f) / 6) + team.Drift; int n = 0;
        foreach (var emitter in new[] { _left, _right }) { emitter.Position = hard < .08f ? new(0, -500, 0) : Vector3.Transform(new(n++ == 0 ? -.32f : .32f, .05f, 1.2f), pose); emitter.Wind = new Vector3(world.Air.Wind.X, .2f, world.Air.Wind.Y) * .4f + team.Move * .35f; emitter.Advance(sight.Seconds); emitter.Draw(scene); }
        static Instance Between(Vector3 a, Vector3 b, float r) { var d = a - b; float l = MathF.Max(.001f, d.Length()); var z = d / l; var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, z)); var y = Vector3.Cross(z, x); return new(new(x.X * r, x.Y * r, x.Z * r, 0, y.X * r, y.Y * r, y.Z * r, 0, z.X * l, z.Y * l, z.Z * l, 0, a.X, a.Y, a.Z, 1), Vector4.One); }
    }
    private static readonly ParticleEffect Spray = new() { Capacity = 220, Rate = 90, Lifetime = new(.5f, 1.3f), Shape = ParticleShape.Sphere, ShapeSize = new(.10f), Direction = Vector3.UnitY, Spread = .8f, Speed = new(.6f, 2.4f), Gravity = new(0, -2.4f, 0), Drag = 1.4f, Size = new(.12f, .42f), SizeCurve = new(.5f, 1, 1.6f, 2.2f), Opacity = new(.0f, .34f, .16f, 0), StartColor = new(.88f, .91f, .95f), EndColor = new(.88f, .91f, .95f), Look = ParticleLook.Lit, SoftDistance = .3f };
}
