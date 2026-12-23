using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// OATH_STAGE=paces: one fighter on an empty floor under the armoury's lamps, who stands, walks, runs, turns, rolls and strikes, for judging
/// everything that hangs on a body and moves with it. OATH_WHO names a kind of <see cref="Sheet.Kinds"/>, OATH_SIDE turns the camera by degrees and
/// OATH_NEAR is its distance and OATH_HEIGHT the height it looks at. OATH_MOVE names the move that starts at tick 330 instead of the usual blows. OATH_CALM=1 shows him at ease. OATH_FAR=20 shows him as he is drawn from 20 metres.
/// </summary>
internal sealed class Paces
{
    private readonly World _world; private readonly Bodies _bodies = new(); private readonly Kind _kind; private int _tick;
    private readonly float _side = float.TryParse(Environment.GetEnvironmentVariable("OATH_SIDE"), out float d) ? d * PI / 180 : 0;
    private readonly float _far = float.TryParse(Environment.GetEnvironmentVariable("OATH_FAR"), out float f) ? f : 0;
    private readonly float _near = float.TryParse(Environment.GetEnvironmentVariable("OATH_NEAR"), out float n) ? n : 3.6f;
    private readonly float _at = float.TryParse(Environment.GetEnvironmentVariable("OATH_HEIGHT"), out float a) ? a : 1;
    private readonly string? _shown = Environment.GetEnvironmentVariable("OATH_MOVE");
    private static WindField Wind(int tick) => WindField.Steady(new(1.6f, -1.1f), .9f, tick / 60.0);

    public Paces()
    {
        _kind = Sheet.Kinds[Environment.GetEnvironmentVariable("OATH_WHO") ?? "knight"]();
        var level = new Level([new Floor()]); level.Reset(); _world = new(level); _world.Hero = new("hero", default, 0, _kind) { Ready = Environment.GetEnvironmentVariable("OATH_CALM") != "1" };
        _bodies.Tick(_world, Wind(0));
    }

    private void Advance()
    {
        int t = _tick++; var self = _world.Hero;
        Intent will = t switch { < 60 => default, < 120 => new(new(0, 1), Pace.Walk), < 200 => new(new(0, 1), Pace.Run), < 260 => new(new(1, 0), Pace.Sprint), < 330 => default, _ => default };
        string? move = t switch { 330 => "cut1", 366 => "cut2", 440 => "dodge", 520 => "heavy", _ => null };
        if (_shown != null) move = t == 330 ? _shown : null; if (move != null && _kind.Moves.TryGetValue(move, out var m)) self.Start(m);
        self.Step(_world, will); _bodies.Tick(_world, Wind(t));
    }

    public void To(int tick) { while (_tick < tick) Advance(); }

    public void Draw(Scene scene, Armoury room, float blend, float aspect)
    {
        var hero = _world.Hero; var feet = Vector3.Lerp(hero.Before, hero.Feet, blend); float yaw = _side + 2.6f;
        var eye = feet + new Vector3(_near * Sin(yaw), .55f + _at, _near * Cos(yaw)); room.Light(scene, feet, eye, feet + new Vector3(0, _at, 0), 34, aspect);
        _bodies.Draw(scene, _world, blend, _far > 0 ? hero.Feet + new Vector3(0, 0, _far) : eye);
    }

    private sealed class Floor : Place { public override void Lay(Level level) => level.Box(-500, 500, -1, 0, -500, 500); public override void Draw(Scene scene, World world, in Sight sight) { } }
}
