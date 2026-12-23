using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>
/// Old blood in the snow. Wherever somebody vanished, the blood leads to a wall and then up it: the lord of the castle
/// walks on walls long before anyone says so. The marks are the ones of a fight, see <see cref="Effects"/>, but these were there before.
/// </summary>
internal sealed class Traces
{
    private const float Sight = 60;
    private readonly record struct Group(Vector3 Low, Vector3 High, Instance[] Places, Vector4[] Data);
    private readonly Mesh _mark = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = StoneLook.Mark };
    private readonly List<Group> _groups = [];
    private readonly List<(Vector3 At, Instance Place, float Deep)> _open = []; private readonly Dice _dice = new(4711);

    public Traces()
    {
        // The guard who climbed out of the gatehouse. He got as far as his boot.
        Pool(Winch.Helmet + new Vector3(.35f, 0, .35f), 1.15f, Ward.Top); Drag(Winch.Helmet + new Vector3(.3f, 0, .5f), new(-5.05f, 0, GateNorth - .25f), .52f, Ward.Top); Climb(new(-5.05f, 0, GateNorth), -Vector3.UnitZ, 4.6f, .5f); Close();
        // The coachman, from the box of his coach to the cliff.
float cliff = Pass.Face()[(int)(138.4f - Pass.CliffEnd)]; Pool(new(1.55f, 0, 135.6f), 1.2f, Road); Drag(new(1.4f, 0, 135.7f), new(cliff + .35f, 0, 138.4f), .52f, Road); Climb(new(cliff - .3f, Road(cliff, 138.4f), 138.4f), Vector3.UnitX, 4.6f, .9f); Close();
        // Where the siege was hand to hand: at the breach, around the wagon and before the gate.
        foreach (var (x, z, size) in (ReadOnlySpan<(float, float, float)>)[(16.4f, 19.2f, 1.4f), (17.6f, 14.6f, 1.0f), (15.1f, 16.9f, .9f), (10.7f, 12.7f, 1.0f), (9.4f, 20.1f, 1.3f), (6.9f, 26.4f, .9f), (-10.1f, 16.3f, 1.1f), (-7.0f, 27.1f, .8f)]) Pool(new(x, 0, z), size, Ward.Top); Close();
    }

    private static float Road(float x, float z) => Pass.Snow(x, z).Y;

    private void Pool(Vector3 at, float size, Func<float, float, float> ground) => Lay(at with { Y = ground(at.X, at.Z) }, Vector3.UnitY, Around(_dice.Range(0, Tau)), .85f, size, .16f, .92f);
    private static Vector3 Around(float turn) => new(Sin(turn), 0, Cos(turn));

    // Somebody was pulled along here: long smears that overlap and grow thin.
    private void Drag(Vector3 from, Vector3 to, float wide, Func<float, float, float> ground)
    {
        var way = to - from; float far = way.Length(); way /= far; var side = new Vector3(way.Z, 0, -way.X); int count = Math.Max(2, (int)(far / .40f));
        for (int k = 0; k <= count; k++)
        {
            float t = k / (float)count; var at = from + way * far * t + side * (.16f * Sin(t * 7 + from.X) * Sin(PI * t) + _dice.Swing(.04f)); at.Y = ground(at.X, at.Z);
            Lay(at, Vector3.UnitY, Vector3.Normalize(way + side * _dice.Swing(.22f)), wide * _dice.Range(.7f, 1.15f), _dice.Range(.95f, 1.45f), .16f, _dice.Range(.75f, 1) * (1 - .3f * t));
        }
    }

    // Up the wall, in marks that lie farther and farther apart.
    private void Climb(Vector3 foot, Vector3 outward, float high, float deep)
    {
        var along = Vector3.Cross(Vector3.UnitY, outward); float y = .25f, step = .42f;
        for (int k = 0; y < high; k++, y += step, step *= 1.24f) Lay(foot + new Vector3(0, y, 0) + along * (.13f * (k % 2 * 2 - 1) + _dice.Swing(.06f)), outward, Vector3.Normalize(Vector3.UnitY + along * _dice.Swing(.35f)), _dice.Range(.42f, .62f), Max(.42f, 1.15f - .12f * k), deep, 1 - .06f * k);
    }

    private void Lay(Vector3 at, Vector3 up, Vector3 ahead, float wide, float length, float deep, float opacity)
    {
        var side = Vector3.Normalize(Vector3.Cross(up, ahead)); ahead = Vector3.Cross(side, up); float across = length * wide, tall = deep * 2;
        _open.Add((at, new(new(side.X * across, side.Y * across, side.Z * across, 0, up.X * tall, up.Y * tall, up.Z * tall, 0, ahead.X * length, ahead.Y * length, ahead.Z * length, 0, at.X, at.Y, at.Z, 1), new(_dice.Range(.01f, .99f), opacity, -1000, wide)), deep));
    }

    private void Close()
    {
        Vector3 low = new(1e9f), high = new(-1e9f); foreach (var (at, _, _) in _open) { low = Vector3.Min(low, at - new Vector3(1.6f)); high = Vector3.Max(high, at + new Vector3(1.6f)); }
        _groups.Add(new(low, high, [.. _open.Select(m => m.Place)], [.. _open.Select(m => new Vector4(m.At, m.Deep))])); _open.Clear();
    }

    public void Draw(Scene scene, Vector3 eye)
    {
        foreach (var g in _groups) if (Vector3.DistanceSquared(eye, Vector3.Clamp(eye, g.Low, g.High)) < Sight * Sight) scene.Batches.Add(new(_mark, g.Places) { Passes = RenderPass.Transparent, Data = g.Data, Bounds = new(g.Low, g.High) });
    }
}
