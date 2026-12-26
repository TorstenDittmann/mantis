using Mantis.Game;

namespace MantisProject;

/// <summary>When each of the small things over the picture was last worth showing. Nothing stays: whoever knows the goal does not need to read it.</summary>
internal sealed class Hints
{
    private int _now, _goal, _arm, _idle; private Goal? _was;
    public void Reset() { (_now, _goal, _arm, _idle, _was) = (0, -9999, -9999, 0, null); Clue.Reset(); Prompts.Reset(); Marks.Reset(); }
    /// <summary>Where the goal is, for somebody who cannot find it.</summary>
    public Clue Clue { get; } = new();
    /// <summary>What the buttons do, for as long as the player has not understood it.</summary>
    public Prompts Prompts { get; } = new();
    /// <summary>Where the goal is, in the picture.</summary>
    public Pointer Marks { get; } = new();
    /// <summary>Show the goal once more.</summary>
    public void Remind() => _goal = _now;
    private bool _asks;

    public void Tick(World world, in PlayerCommand command)
    {
        Prompts.Tick(world, command); _now++; if (world.Goal != _was) { if (world.Goal != null && world.Goal.Text != _was?.Text) _goal = _now; _was = world.Goal; }
        // Whoever stands around for long may have forgotten what to do.
        _idle = world.Hero.Speed > .3f || world.Talk.Now != null ? 0 : _idle + 1; if (_idle == 1500) { Remind(); _idle = 0; } if (Clue.Tick(world)) Remind();
        // Lean left asks what there is to do, on foot and everywhere else.
        bool asks = command.Lean < -.5; if (asks && !_asks && world.Goal != null) { Remind(); Marks.Ask(); } _asks = asks; Marks.Tick(world, Clue.Given > 0);
        foreach (var cue in world.Cues) if (cue.Name is "shot" or "load" or "empty" or "draw" or "pick") _arm = _now;
    }
    private static float Fade(float age, float whole) => Math.Clamp(age / 20, 0, 1) * Math.Clamp((whole - age) / 50, 0, 1);
    /// <summary>Seconds since the goal was written.</summary>
    public float Written(float blend) => (_now - 1 + blend - _goal) / 60;
    public float Goal(float blend) => Fade(_now - 1 + blend - _goal, 780);
    public float Arm(float blend) => Fade(_now - 1 + blend - _arm + 20, 240);
}
