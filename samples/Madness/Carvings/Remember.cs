using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The torch falls on a carved wall, and the carving begins to move: the player lives through a part of the Old Ones' history, "coming", "rebellion",
/// "wars" or "cold". First the shadows move though the light is still, then the figures, then their colours come back, and then the wall is open and the
/// player is in there. No cut and no loading: <see cref="Passage"/> says how. In the end the wall closes again, and the player stands where the eyes left it.
/// </summary>
/// <param name="wall">Where on the wall it begins, or null for the place that the player looks at.</param>
/// <param name="rehearsed">Behind the title: the wall is about to be open, and everything the histories are made of is in the picture, so that no shader is built while one plays.</param>
internal sealed class Remember(string history, Vector3? wall = null, bool rehearsed = false) : Role
{
    private enum Part { Stir, Open, Inside, Close }
    private const int Stirs = 190, Opens = 210, Blends = 40, Closes = 170; private const float First = .10f, Last = 170;
    private Part _part; private int _ticks; private readonly List<Being> _others = []; private Vector3 _feet, _eye, _spot, _normal; private double _yaw, _toward; private bool _lit; private string? _held; private Air _air; private (string Theme, float Press) _score; private History? _game; private Passage _way;
    public string Which => history;
    public History? Game => _game;
    /// <summary>Whether the hall is gone. The ears need it.</summary>
    public bool Inside => _part == Part.Inside;

    public override void Begin(World world)
    {
        var hero = world.Hero; (_feet, _eye, _yaw, _lit, _held, _air) = (hero.Feet, hero.Eye, hero.Yaw, hero.Lit, hero.Held, world.Air); _score = world.Score; world.Say("remember", hero.Eye, what: history);
        // The wall that the player looks at, or else a wall one could think of.
        var way = wall is { } at ? at - hero.Eye : hero.Forward; way = Scale(way, 1 / MathF.Max(.01f, Length(way)));
        if (world.Level.Rigid.CastRay(hero.Eye, hero.Eye + Scale(way, 12), out var hit) && MathF.Abs(hit.Normal.Y) < .3f) { _spot = hit.Point; _normal = hit.Normal with { Y = 0 }; } else { _spot = hero.Eye + Scale(way with { Y = 0 }, 3); _normal = Scale(way with { Y = 0 }, -1); } _normal = Scale(_normal, 1 / MathF.Max(.01f, Length(_normal)));
        _toward = Math.Round(Math.Atan2(-_normal.X, _normal.Z), 5); _part = Part.Stir; _ticks = 0; if (Studio.History is { } test && !test.EndsWith(":wall")) Enter(world, true);
        _game = history switch { "coming" => new Coming(Memory.Coming), "rebellion" => new Rebellion(Memory.Rebellion), "wars" => new Wars(Memory.Wars), "cold" => new Cold(Memory.Cold), _ => throw new ArgumentException($"There is no history '{history}'.") }; if (_part == Part.Inside) { _game.Begin(world); Leave(world); }
        // One look at the wall while it is open, and 45 ticks later one from inside.
        if (rehearsed && _part == Part.Stir) { var here = hero.Eye; _game.Begin(world); _way = Passage.Between(here, _toward, hero.Eye, hero.Yaw); Enter(world, false); _ticks = Opens - 60; }
    }
    private void Enter(World world, bool cut) { _part = cut ? Part.Inside : Part.Open; _ticks = 0; }
    // From here on nobody is in the hall any more.
    private void Leave(World world) { _others.AddRange(world.Beings); world.Beings.Clear(); world.Blow(new() { Deep = 1, Wind = default, Gusts = 0, Drift = 0, Mist = history == "rebellion" ? .12f : 0, Cold = 2 }, 0); world.Cut = true; }

    /// <summary>How far the wall is open, in metres. It begins slowly and ends as if one fell into it.</summary>
    private static float Wide(float share) => First * MathF.Pow(Last / First, Math.Clamp(share, 0, 1));

    public override void Tick(World world, in PlayerCommand command)
    {
        var hero = world.Hero; _ticks++;
        switch (_part)
        {
            case Part.Stir:
                // The player only looks, and the wall draws the eyes a little closer.
                Turn(world, command, -.8f, .8f, (float)_toward, .75f); var lean = Scale(_normal, -.35f * _ticks / Stirs); hero.Eye = _eye + lean; if (_ticks == 60) world.Say("stir", _spot, _normal, 1, what: history); if (_ticks < Stirs) return;
                var here = hero.Eye; double yaw = hero.Yaw, pitch = hero.Pitch; _game!.Begin(world); _way = Passage.Between(here, _toward, hero.Eye, hero.Yaw); hero.Yaw += yaw - _toward; hero.Pitch = pitch; world.Cut = false; world.Say("wall-opens", _spot, _normal, 1, what: history); Enter(world, false); return;
            case Part.Open:
                _game!.Tick(world, command); var eye = _way.Back(hero.Eye); bool through = Dot(eye - _spot, _normal) < .4f; if (_ticks < Opens && !through) return; _part = Part.Inside; world.Seamless = true; _ticks = _ticks < Opens ? Blends : 0; Leave(world); return;
            case Part.Inside:
                _game!.Tick(world, command); if (!_game.Over) return;
                world.Seamless = true; double turned = hero.Yaw, up = Math.Clamp(hero.Pitch, -.5, .5); var there = hero.Eye; world.Beings.Clear(); world.Beings.AddRange(_others); world.Play(_score.Theme, _score.Press); world.Blow(_air, 0); hero.Place(world, _feet, _yaw); hero.Pitch = up; (hero.Lit, hero.Held) = (_lit, _held); _way = Passage.Between(hero.Eye, _yaw, there, turned); _part = Part.Close; _ticks = 0; world.Say("wall-closes", _spot, _normal, 1, what: history); return;
            case Part.Close: Turn(world, command, -.8f, .8f, (float)_toward, .9f); if (_ticks < Closes) return; world.Know($"walls.{history}"); world.Say("remember-end", hero.Eye, what: history); world.Be(new Walk()); return;
        }
    }

    public override CameraPose Eyes(World world)
    {
        if (_part is Part.Stir or Part.Close) return base.Eyes(world); var pose = _game!.Eyes(world); if (_part == Part.Inside) return pose;
        // The lens of the hall becomes the lens of the history on the way.
        float share = Math.Clamp(_ticks / (float)Opens, 0, 1); return new(_way.Back(pose.Eye), _way.Back(pose.Target), 1.15f + (pose.FieldOfView - 1.15f) * share * share, pose.Roll * share);
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        float ticks = _ticks - 1 + sight.Blend; if (_part == Part.Stir || _part == Part.Open) { float woken = _part == Part.Open ? 1 : Math.Clamp((ticks - 95) / 80, 0, 1), moved = _part == Part.Open ? 1 : Math.Clamp((ticks - 20) / 90, 0, 1); Stir(sight, MathF.Max(.02f, woken), moved); }
        if (_part == Part.Close) Stir(sight, Math.Clamp(1 - (ticks - 40) / 110, 0, 1), 1); if (_part == Part.Inside || _part == Part.Stir) Relief.Stirs = _part == Part.Stir ? Relief.Stirs : default; if (_part == Part.Stir) { world.Hero.Limbs.Draw(scene, world, sight); return; }
        var (clear, air, lights) = (scene.ClearColor, scene.Environment, sight.Lights.Count); bool inside = _part == Part.Inside; float open = _part == Part.Open ? Wide(ticks / Opens) : Wide(1 - ticks / (Closes - 20f));
        // The history is always drawn around its own eye, wherever the picture is taken from.
        // The halls are kilometres away in there, and would only cost time.
        if (inside) { scene.Batches.Clear(); sight.Lights.Clear(); }
        // While the player is down, or the wall closes, nothing in there moves any more, and halfway to where it stands already it would tremble.
        var eye = inside ? sight : sight with { Eye = _way.Over(sight.Eye), Forward = _way.Over(sight.Eye + sight.Forward) - _way.Over(sight.Eye) }; if (_game!.Down >= 0 || _part == Part.Close) eye = eye with { Blend = 1 }; if (_part != Part.Close || ticks < Closes - 20) _game.Draw(scene, world, eye); else return; if (rehearsed) Living.Every(scene, eye);
        if (inside) { if (ticks < Blends) Blend(scene, sight, clear, 1 - ticks / Blends); else Passage.Finish(scene, sight, Cut); return; }
        // The light of the other place comes into the hall as the wall opens.
        var past = scene.ClearColor; float share = Math.Clamp(open / 30, 0, 1); scene.ClearColor = clear; if (scene.Environment is { } bright) scene.Environment = bright with { Intensity = bright.Intensity * share }; if (share <= 0) scene.Environment = air;
        if (_part == Part.Open && _lit) { var right = Vector3.Normalize(Vector3.Cross(sight.Forward, Vector3.UnitY)); var from = sight.Eye + right * .24f - Vector3.UnitY * .22f + sight.Forward * .12f; var way = Vector3.Normalize(sight.Forward * 9 - right * .24f + Vector3.UnitY * .22f); sight.Lights.Add(LocalLight.Spot(from, new Vector3(1, .80f, .56f) * 520, 55, way, .01f, .34f, shadows: true) with { Scatter = .6f }); sight.Lights.Add(LocalLight.Spot(from, new Vector3(1, .80f, .56f) * 60, 22, way, .08f, .95f) with { Scatter = .15f }); }
        /* Whoever stands beside him is seen by the eye over there too, in a picture with fewer lights. */ if (rehearsed) Wardrobe.Every(scene, world, _way.Over(sight.Eye + sight.Forward * 3)); foreach (var being in _others) if (_part == Part.Open) being.Draw(scene, world, sight); _way.Show(scene, sight, past, _spot, _normal, open, Cut);
    }
    private const float Cut = .55f;
    // The first moments inside still show the picture that came through the wall, which has no glow and no smoothing yet.
    private static void Blend(Scene scene, in Sight sight, Vector4 clear, float left) => new Passage(sight.Eye, sight.Eye, 0).Show(scene, sight, scene.ClearColor, sight.Eye + new Vector3(0, 0, -1), Vector3.UnitZ, 1e5f, Cut, left);
    private void Stir(in Sight sight, float woken, float moved) { float t = sight.Seconds; Relief.Stirs = new(_spot, woken); Relief.Swing = new Vector4(new Vector3(MathF.Sin(t * .9f) * 1.6f, MathF.Sin(t * .63f + 1) * .9f, 0) * moved + new Vector3(0, 0, MathF.Sin(t * .8f)) * moved, t); }

    public override PlayerCommand Guide(World world) => _part is Part.Open or Part.Inside ? _game!.Guide(world) : Walk.Toward(world, _spot);
    public override IEnumerable<Vector3> Marks(World world) => _part == Part.Inside ? _game!.Marks(world) : [];
    public override IEnumerable<(string, string)> Prompts(World world) => _part == Part.Inside ? _game!.Prompts(world) : [];
}
