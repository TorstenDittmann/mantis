using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Walls that were written for fingers. Whoever calls as they called hears them answer, one after the other and the nearest one first, and for some
/// seconds five dots shine where the answer came from. A wall that somebody has felt along stays awake.
/// </summary>
/// <param name="from">The middle of the hall.</param><param name="ways">Where the places lie, seen from there. The walls themselves say how far.</param>
internal sealed class TalkingWalls(Vector3 from, params Vector3[] ways) : Place
{
    public static TalkingWalls Of(World world) => (TalkingWalls)world.Level.Places.First(p => p is TalkingWalls);
    private readonly (Vector3 At, Vector3 Face)[] _spots = new (Vector3, Vector3)[ways.Length]; private readonly float[] _light = new float[ways.Length], _was = new float[ways.Length]; private readonly int[] _due = new int[ways.Length]; private readonly bool[] _awake = new bool[ways.Length]; private bool _laid;
    public int Count => ways.Length;
    /// <summary>How many of them somebody has felt along.</summary>
    public int Awake { get { int n = 0; foreach (bool one in _awake) if (one) n++; return n; } }
    public bool Wakes(int i) => _awake[i];
    public Vector3 At(int i) => _spots[i].At;
    public static string Name(int i) => $"wall-{i}";

    public override void Lay(World world, Level level) { }
    /// <summary>Finds the walls. Every place gets something to hold on to.</summary>
    public void Begin(World world, string text)
    {
        _laid = true; Array.Clear(_light); Array.Clear(_was); Array.Clear(_due); Array.Clear(_awake); world.Level.Handles.RemoveAll(h => h.Id.StartsWith("wall-"));
        for (int i = 0; i < ways.Length; i++)
        {
            var way = Scale(ways[i], 1 / Length(ways[i])); if (!world.Level.Rigid.CastRay(from, from + Scale(way, 20), out var hit, new RigidFilter { Dynamic = false })) continue; _spots[i] = (from + Scale(way, 20 * hit.Fraction) + Scale(hit.Normal, .05f), hit.Normal); int me = i;
            world.Level.Add(new(Name(i), _spots[i].At, text, w => { _awake[me] = true; w.Say("piping", _spots[me].At, _spots[me].Face, .7f, "wall"); }) { Hold = 2, Reach = 3.2f, Grip = "wipe" });
        }
    }
    public void Call(Vector3 at) { for (int i = 0; i < ways.Length; i++) if (!_awake[i]) _due[i] = 40 + (int)(Length(_spots[i].At - at) * 9); }

    public override void Tick(World world)
    {
        for (int i = 0; i < ways.Length; i++)
        {
            _was[i] = _light[i]; if (_due[i] > 0 && --_due[i] == 0) { _light[i] = 1; world.Say("piping", _spots[i].At, _spots[i].Face, .45f, "wall"); }
            // Awake it breathes. Otherwise it forgets again.
            float rest = _awake[i] ? .55f + .1f * SinCos(world.Tick * .03 + i).Sin : _laid && Length(world.Hero.Eye - _spots[i].At) < 2.2f ? .10f : 0; _light[i] += (rest - _light[i]) * (_awake[i] ? .03f : .008f);
        }
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (!_laid) return; for (int i = 0; i < ways.Length; i++)
        {
            float light = float.Lerp(_was[i], _light[i], sight.Blend); if (light < .015f) continue; var (at, face) = _spots[i]; var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, face));
            for (int k = 0; k < 5; k++) { float a = k * MathF.Tau / 5, runs = .6f + .4f * MathF.Sin(sight.Seconds * 2.4f - k * 1.25f); OwnBody.Stars(scene, at + side * (.46f * MathF.Sin(a)) + new Vector3(0, .40f * MathF.Cos(a), 0) + face * .03f, sight, light * runs, sight.Seconds + k * 3 + i, .10f); }
            // From near it must not blind anybody.
            float near = Math.Clamp(Vector3.Distance(sight.Eye, at) / 5, .25f, 1); sight.Lights.Add(LocalLight.Point(at + face * .95f, new Vector3(.45f, 1, .72f) * (1.9f * light * near), 7) with { Scatter = .4f * near, Specular = .3f });
        }
    }
}

/// <summary>An Old One in a hall whose walls answer when it calls.</summary>
internal sealed class Asking(TalkingWalls walls) : Elder
{
    private int _rest; private bool _called;
    public override void Tick(World world, in PlayerCommand command)
    {
        base.Tick(world, command); if (!ReferenceEquals(world.Role, this)) return; if (_rest > 0) _rest--;
        if ((command.Pressed & PlayerButtons.Interact) == 0 || Aimed != null || _rest > 0) return; (_rest, _called) = (110, true); world.Say("piping", world.Hero.Eye, world.Hero.Forward, 1, "hero"); walls.Call(world.Hero.Eye);
    }
    public override IEnumerable<(string, string)> Prompts(World world) => Aimed == null && _rest == 0 && walls.Awake < walls.Count ? [("interact", "Call"), .. base.Prompts(world)] : base.Prompts(world);
    public override PlayerCommand Guide(World world) => _called ? base.Guide(world) : new(Pressed: PlayerButtons.Interact, Held: PlayerButtons.Interact);
}
