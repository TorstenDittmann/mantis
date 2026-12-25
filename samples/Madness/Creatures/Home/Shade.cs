using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>One who lived here. Only the light of an old lamp remembers it, and only for as long as the lamp burns.</summary>
internal sealed class Shade(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw)
{
    public override float Tall => 2.45f;
    protected override (float, Vector3) Grey => (1.05f, new(.5f, .6f, .5f));
    /// <summary>How much of it is there, from 0 to 1.</summary>
    public float There { get; set; }
    public Vector3? Target { get; set; }
    private readonly ElderMotion _motion = new(id.Sum(c => c) * 7 % 971); private SkinPose? _pose; private float _was, _now;
    private static SkinnedModel? _model;
    private static ShaderMaterial Light => field ??= Stock.Core.Surface("creatures_shade").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, Cull = MaterialCull.Back, DepthWrite = false, Order = 3 });
    /// <summary>Builds the body a little at a time.</summary>
    public static IEnumerable<float> Load() { if (_model == null) foreach (var step in ElderSkin.Steps(Light, Light, .3f)) { if (step != null) { _model = step.Drawn(); Stock.Passing(() => _model = null); } yield return .5f; } }

    public override void Tick(World world) { base.Tick(world); _was = _now; _now += (There - _now) * .05f; if (_now < .004f && There == 0) return; _motion.Tick(new(Feet, Yaw, Doing, Since, "none", 0, Target, null, false, false), at => world.Level.Floor(at, 1, 1.6f)); }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        float there = float.Lerp(_was, _now, sight.Blend); if (there < .01f || _motion.Bones[0].Name == null) return; if (_model == null) foreach (float _ in Load()) ; var (from, to) = (_motion.PlaceBefore, _motion.Place); _pose ??= _model!.CreatePose(SkinningMode.Gpu); _pose.Blend(_motion.Before, _motion.Bones, sight.Blend); int first = scene.Batches.Count;
        _pose.AddTo(scene, Matrix4x4.CreateRotationY(-float.Lerp(from.Turn, to.Turn, sight.Blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(from.At, to.At, sight.Blend)), new(there, Id.Length * .37f, 0, 1)); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = Id, Passes = RenderPass.Transparent };
    }
}

/// <summary>Lamps of the dead city: a stone with five edges and a dish on it, in which something still shines when one of them touches it.</summary>
internal sealed class OldLamps(params Vector3[] feet) : Place
{
    public static OldLamps Of(World world) => (OldLamps)world.Level.Places.First(p => p is OldLamps);
    private readonly float[] _light = new float[feet.Length], _was = new float[feet.Length], _full = new float[feet.Length]; private readonly int[] _left = new int[feet.Length]; private Batch[]? _stones; private Vector3[] _feet = feet;
    public const float High = 1.35f;
    public Vector3 Dish(int i) => _feet[i] + new Vector3(0, High + .12f, 0);
    public float Shines(int i) => _light[i];
    /// <summary>It shines for some seconds.</summary>
    public void Wake(World world, int i, float seconds, float full = 1) { (_left[i], _full[i]) = ((int)(seconds * 60), full); world.Say("lamp-wakes", Dish(i), Vector3.UnitY, full, $"old-lamp-{i}"); }

    public override void Lay(World world, Level level) { _feet = [.. _feet.Select(f => level.Floor(f, 1.5f, 4))]; foreach (var foot in _feet) level.Solid([RigidShape.Box(new(.30f, High / 2, .30f))], foot + new Vector3(0, High / 2, 0), null, Stuff.Stone); }
    public override IEnumerable<float> Load(World world) => Shade.Load();
    /// <summary>The window nearest to this place stays dark, whatever lamp burns.</summary>
    public Vector3? Nobody { get; init; }
    // How far through the city the windows wake with a lamp, in metres. The third wakes none.
    private float _reach, _reached, _share;
    public override void Tick(World world) { _reached = _reach; int wakes = Array.FindIndex(_left, l => l > 0); if (wakes >= 0 && _full[wakes] > .3f && _left[wakes] > 170) { (float most, _share) = _full[wakes] > .8f ? (4200f, .42f) : (420f, .16f); _reach = MathF.Min(most, _reach * 1.028f + .25f); } else _reach = MathF.Max(0, _reach * .978f - .2f); for (int i = 0; i < _light.Length; i++) { _was[i] = _light[i]; if (_left[i] > 0) _left[i]--; _light[i] += ((_left[i] > 0 ? _full[i] : 0) - _light[i]) * (_left[i] > 0 ? .035f : .028f); } }

    private static Mesh Column(ShaderMaterial look)
    {
        // Five edges that twist by a tenth of a turn on the way up, and a dish like an open flower.
        (float R, float Y, float Edge)[] line = [(.34f, -.1f, .10f), (.33f, .03f, .10f), (.27f, .09f, .16f), (.205f, .24f, .24f), (.175f, .55f, .28f), (.165f, .90f, .28f), (.19f, 1.10f, .22f), (.27f, 1.20f, .14f), (.40f, 1.29f, .10f), (.445f, 1.345f, .16f), (.42f, 1.365f, .16f), (.33f, 1.325f, .10f), (.18f, 1.285f, .06f), (.001f, 1.275f, 0)]; const int Round = 80; var points = new List<Vertex>(); var faces = new List<uint>();
        Vector3 At(int j, int i) { var (r, y, edge) = line[Math.Clamp(j, 0, line.Length - 1)]; float a = i * MathF.Tau / Round, off = MathF.Abs(MathF.IEEERemainder(a - y * .62f, MathF.Tau / 5)) / (MathF.PI / 5); r *= 1 + edge * (.5f - MathF.Pow(off, .8f)) + .02f * (Grain.At(new(MathF.Cos(a) * 3, y * 7, MathF.Sin(a) * 3)) - .5f); return new(r * MathF.Sin(a), y, -r * MathF.Cos(a)); }
        for (int j = 0; j < line.Length; j++) for (int i = 0; i <= Round; i++) { var u = At(j, i + 1) - At(j, i - 1); var v = At(j + 1, i) - At(j - 1, i); var n = Vector3.Cross(v, u); n = n.LengthSquared() < 1e-12f ? Vector3.UnitY : Vector3.Normalize(n); points.Add(new(At(j, i), n, Vector4.One, new(i * 1.6f / Round, line[j].Y))); }
        for (int j = 0; j + 1 < line.Length; j++) for (int i = 0; i < Round; i++) { uint a = (uint)(j * (Round + 1) + i), b = a + Round + 1; faces.AddRange([a, b, a + 1, b, b + 1, a + 1]); } return Matter.Dress(new Mesh([.. points], [.. faces]), look, 21);
    }
    // The nearest of them light the wall around them and the snow below, as pane.glsl wakes them.
    private readonly List<(float Far, Cyclopean.Lit Pane, float On)> _near = [];
    private void Shine(Cyclopean walls, in Sight sight, float reach)
    {
        const float Far = 42; _near.Clear(); foreach (var pane in walls.Panes)
        {
            float far = Vector3.Distance(pane.At, sight.Eye); if (far > Far || pane.Own > _share * 1.9f || Vector3.Dot(sight.Eye - pane.At, pane.Out) < 0 || Vector3.Dot(pane.At - sight.Eye, sight.Forward) < -9) continue; float two = pane.Own * 57.31f; two -= MathF.Floor(two); float on = Range.Smooth(reach + 1, reach * .8f, far * (.8f + .4f * two)); if (on > .01f) _near.Add((far, pane, on));
        }
        _near.Sort((a, b) => a.Far.CompareTo(b.Far)); float last = _near.Count > 22 ? _near[22].Far : Far;
        foreach (var (far, pane, on) in _near.Take(22)) sight.Lights.Add(LocalLight.Point(pane.At + pane.Out * 1.5f - new Vector3(0, .5f, 0), new Vector3(.40f, 1, .58f) * (9 * pane.Size * on * Range.Smooth(last, last * .75f, far)), 12));
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        _stones ??= [new(Column(Matter.Of("sandstone", new Wear(Dirt: .6f, Edges: .8f, Frost: .35f) { Uneven = .9f }, .55f)), [.. _feet.Select((f, i) => new Instance(Matrix4x4.CreateRotationY(i * 1.1f) * Matrix4x4.CreateTranslation(f), Vector4.One))]) { Id = "old-lamps" }]; foreach (var stone in _stones) scene.Batches.Add(stone);
        float reach = float.Lerp(_reached, _reach, sight.Blend); if (reach > 1) { Heaven.Windows = new(1, reach, _share); foreach (var walls in world.Level.Places.OfType<Cyclopean>()) if (walls.Lights(Nobody) is { } lights) { scene.Batches.Add(new(lights, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Transparent, Id = "windows" }); Shine(walls, sight, reach); } }
        for (int i = 0; i < _light.Length; i++)
        {
            float light = float.Lerp(_was[i], _light[i], sight.Blend); if (light < .01f) continue; float t = sight.Seconds, beat = 1 + .07f * MathF.Sin(t * 2.3f + i) + .05f * MathF.Sin(t * 5.1f); var at = Dish(i) + new Vector3(0, .16f, 0); OwnBody.Stars(scene, at, sight, .30f * light * beat, t + i * 3, .30f);
            sight.Lights.Add(LocalLight.Point(at + new Vector3(0, .15f, 0), new Vector3(.62f, 1, .72f) * (11 * light * beat), 30, shadows: true) with { Scatter = .6f });
        }
    }
}

/// <summary>
/// One lamp far away in a window of a tower, the only one in the whole city. It burns while one comes flying, and goes out as soon as one is near
/// enough to hope.
/// </summary>
/// <param name="at">The middle of the window, on the wall.</param><param name="face">Where the wall looks.</param>
internal sealed class LastLight(Vector3 at, Vector3 face) : Place
{
    public static LastLight Of(World world) => (LastLight)world.Level.Places.First(p => p is LastLight);
    private static readonly Mesh Pane = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.02f, .02f, .02f, 1), 0, .9f, Emissive: new(46, 30, 11)) };
    private float _full = 1, _light = 1, _was = 1;
    public bool Burns => _full > 0;
    public override void Lay(World world, Level level) => (_full, _light, _was) = (1, 1, 1);
    public void Quench(World world) { if (_full == 0) return; _full = 0; world.Say("lamp-dies", at, face, 1, "last-light"); }
    public override void Tick(World world) { _was = _light; if (_full == 0) _light = MathF.Max(0, _light - .0065f); }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        // It sinks and flickers before it is gone.
        float light = float.Lerp(_was, _light, sight.Blend); if (light < .01f) return; float t = sight.Seconds, beat = (1 + .08f * MathF.Sin(t * 2.1f) + .05f * MathF.Sin(t * 5.7f)) * (_full > 0 ? 1 : .7f + .3f * MathF.Sin(t * 13) * MathF.Sin(t * 7.3f)); light *= MathF.Max(0, beat);
        // A high window with five edges would be a few points of the picture: three stones wide in the middle, narrower above and below.
        var stand = Matrix4x4.CreateRotationY(MathF.Atan2(face.X, face.Z)) * Matrix4x4.CreateTranslation(at); float s = MathF.Sqrt(light);
        scene.Batches.Add(new(Pane, [new(Matrix4x4.CreateScale(5.2f * s, 6.5f * s, 1.2f) * stand, Vector4.One), new(Matrix4x4.CreateScale(3.2f * s, 10.5f * s, 1.3f) * stand, Vector4.One)]) { Id = "last-light" });
        OwnBody.Stars(scene, at + face * 3, sight, light, t, 9); sight.Lights.Add(LocalLight.Point(at + face * 7, new Vector3(1, .72f, .34f) * (9000 * light), 110) with { Scatter = .8f });
    }
}
