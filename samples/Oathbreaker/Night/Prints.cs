using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// What boots, dragged feet and fallen bodies press into the snow. Art/outside/snow.glsl shows it as hollows with a rim. The snow that
/// falls all night fills them again within a quarter of an hour.
/// </summary>
internal sealed class Prints
{
    // How far from the eye the map ends, a little inside its edge. Beyond it the flat marks of <see cref="Effects"/> take over.
    public const float From = 11, To = 14.5f;
    private readonly SnowTracks _tracks = new(new WeatherTimeline(1476, new WeatherRates { SnowSeconds = 1100 }, new WeatherKey(0) { Snow = 1, Temperature = -8, Sun = 0 }));
    // Where each part of a body last pressed, so that something that slides leaves one furrow and something that lies still adds nothing.
    private readonly Dictionary<(string Who, int Part), Vector3> _last = [];

    private int _tick;

    public void Reset() { _tracks.Rewind(-1); _last.Clear(); _tick = 0; }

    /// <summary>Called after every tick, before the picture. What happens here never reaches the rules.</summary>
    public void Tick(World world)
    {
        // The snow is clean again when the world is laid out anew.
        if (world.Tick <= _tick) Reset(); _tick = world.Tick;
        foreach (var cue in world.Cues) if (cue.Name == "step") Boot(world, cue);
        foreach (var fighter in world.Fighters)
        {
            Foot(world, fighter, 0, fighter.Soles.Left); Foot(world, fighter, 1, fighter.Soles.Right);
            if (fighter.Ash > 0) continue;
            float scale = fighter.Kind.Scale;
            Rest(world, fighter, Rig.Hips, .44f * scale); Rest(world, fighter, Rig.Chest, .50f * scale); Rest(world, fighter, Rig.Head, .24f * scale);
            Rest(world, fighter, Rig.KneeL, .17f * scale); Rest(world, fighter, Rig.KneeR, .17f * scale);
        }
    }

    // A boot comes down with its heel first. A heavy step goes deeper.
    private void Boot(World world, in Cue cue)
    {
        var ahead = cue.Direction with { Y = 0 }; if (ahead.LengthSquared() < 1e-4f || Snow(world, cue.At) is not { } at) return;
        ahead = Vector3.Normalize(ahead); float deep = Math.Clamp(.50f + .28f * cue.Strength, .5f, .85f);
        Press(world.Tick, at - ahead * .115f, at - ahead * .095f, .105f, deep); Press(world.Tick, at + ahead * .025f, at + ahead * .145f, .135f, deep * .92f);
    }

    // A foot that is dragged along stays in the snow.
    private void Foot(World world, Fighter fighter, int part, in Feet.One foot)
    {
        if (foot is { Up: true, Why: Feet.Why.Drag }) Pull(world, (fighter.Id, part), foot.At, .13f, .5f); else _last.Remove((fighter.Id, part));
    }

    // Whatever of a body lies on the ground, or slides over it, presses a wide hollow.
    private void Rest(World world, Fighter fighter, int bone, float wide)
    {
        var at = fighter.Joint(bone).Position;
        if (at.Y - fighter.Feet.Y < .62f * wide + .04f) Pull(world, (fighter.Id, 100 + bone), at, wide, .62f); else _last.Remove((fighter.Id, 100 + bone));
    }

    private void Pull(World world, (string, int) part, Vector3 to, float wide, float depth)
    {
        bool known = _last.TryGetValue(part, out var start); if (known && Vector3.DistanceSquared(start, to) < .04f * .04f || Snow(world, to) is not { } at) return;
        if (!known || Vector3.DistanceSquared(start, to) > 1) start = to;
        _last[part] = to; Press(world.Tick, start with { Y = at.Y }, at, wide, depth);
    }

    private static Vector3? Snow(World world, Vector3 at) => world.Level.Ground(at, .3f, 1, out var hit) && Effects.InSnow(at with { Y = hit.Height }) ? at with { Y = hit.Height } : null;
    private void Press(int tick, Vector3 from, Vector3 to, float wide, float depth) => _tracks.Press(new(tick, from, to, wide, depth));

    /// <summary>Called when the scene has its weather and its eye.</summary>
    public void Draw(Scene scene, int tick) => _tracks.Update(scene, tick);
}
