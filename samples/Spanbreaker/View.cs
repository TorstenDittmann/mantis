using Mantis.Core;

namespace MantisProject;

// Drawing only. Nothing here changes the race.
public sealed partial class ProjectGame
{
    // The film's rider shifts gears on these cues. The race and its engine sound shift with speed instead.
    internal readonly record struct Shift(float At, float Drop, float Recovery, float Seconds);
    internal static readonly Shift[] Shifts = [new(4.31f, 3460, 3240, 6.16f), new(10.72f, 2990, 2910, 5.03f), new(68.41f, 3150, 2780, 4.57f)];

    private Stage? _stage;
    private RaceHud? _hud;
    private Frame _before = Blank(), _now = Blank();
    private readonly Rider[] _shown = new Rider[Race.Field];
    private static Frame Blank() => new() { Riders = new Rider[Race.Field] };

    private void Remember(PlayerCommand input = default)
    {
        (_before, _now) = (_now, _before);
        race.Riders.CopyTo(_now.Riders, 0);
        _now.Phase = race.Phase;
        _now.Ticks = race.Ticks;
        _now.Clock = race.Clock / 60f;
        _now.Time = race.Time;
        _now.Film = race.Film;
        _now.Chase = race.Chase;
        _now.ChaseHeight = race.ChaseHeight;
        _now.Surge = race.Surge;
        _now.Shake = race.Shake;
        _now.View = race.View;
        _now.Cuts = race.Cuts;
        _now.LookBack = race.LookBack;
        float gas = (input.Held & PlayerButtons.Fire) != 0 || race.You.Burning ? 1 : Math.Clamp((float)input.MoveY, 0, 1);
        if (race.You.Down > 0 || (input.Held & PlayerButtons.Aim) != 0) gas = 0;
        if (race.Phase == Phase.Grid) gas = .55f * Max(0, Sin(race.Ticks * .115f)) * S(20, 60, race.Ticks);
        _now.Throttle = race.Phase == Phase.Title ? 0 : float.Lerp(_before.Throttle, gas, race.Paused ? 0 : .24f);
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        var stage = _stage ??= new();
        bool cut = _before.Cuts != _now.Cuts;
        float Mix(float a, float b) => cut ? b : a + (b - a) * blend;
        var frame = _now with
        {
            Riders = _shown, Ticks = Mix(_before.Ticks, _now.Ticks), Clock = Mix(_before.Clock, _now.Clock), Time = Mix(_before.Time, _now.Time),
            Film = Mix(_before.Film, _now.Film), Chase = Mix(_before.Chase, _now.Chase), ChaseHeight = Mix(_before.ChaseHeight, _now.ChaseHeight),
            Surge = Mix(_before.Surge, _now.Surge),
            Throttle = Mix(_before.Throttle, _now.Throttle),
            Shake = Mix(_before.Shake, _now.Shake)
        };
        for (int i = 0; i < Race.Field; i++)
        {
            var (a, b) = (_before.Riders[i], _now.Riders[i]);
            _shown[i] = b;
            // A rival that gets back on the road jumps too.
            if (cut || Math.Abs(b.S - a.S) > 5) continue;
            ref var r = ref _shown[i];
            r.S = a.S + (b.S - a.S) * blend;
            r.Z = Mix(a.Z, b.Z); r.Y = Mix(a.Y, b.Y); r.Speed = Mix(a.Speed, b.Speed); r.Drift = Mix(a.Drift, b.Drift);
            r.Lean = Mix(a.Lean, b.Lean); r.Nose = Mix(a.Nose, b.Nose); r.Fork = Mix(a.Fork, b.Fork); r.Slide = Mix(a.Slide, b.Slide);
            r.Bars = Mix(a.Bars, b.Bars);
            r.Charge = Mix(a.Charge, b.Charge); r.Tow = Mix(a.Tow, b.Tow);
        }
        var scene = frame.Phase switch
        {
            // Three shots from the start of the film play behind the title.
            Phase.Title => stage.Draw(At(frame.Ticks / 60 % 14.8f), aspect),
            // The leap is over the gap already. The film shows how it ends.
            Phase.Escape => stage.Draw(At(Min(74.9f, Launch + .02f + frame.Ticks / 60)), aspect),
            _ => stage.DrawRace(frame, race, aspect)
        };
        Glow(scene);
        (_hud ??= new()).Draw(scene, aspect, race, frame);
        return scene;
    }

    /// <summary>Hosts build the set with this before the first picture.</summary>
    public override IEnumerable<float> Loading()
    {
        // The set asks for the same files again.
        Assets.Load(typeof(ProjectGame).Assembly);
        yield return 0;
        foreach (float done in (_stage ??= new()).Steps()) yield return done;
    }

    // The faintest glow stands in between two flashes. Without it every shader has a second version for the first one.
    private static void Glow(Scene scene) =>
        scene.Weather = (scene.Weather ?? new()) with { Lightning = Max(scene.Weather?.Lightning ?? 0, 1e-5f) };

    // Ticks of the recorded run that show something for the first time. tests/spanbreaker-smoke.cs finds what is missing.
    private static readonly int[] Firsts = [40, 280, 700, 1360, 1640, 1960, 2280, 2440, 2800, 3280, 3600];

    /// <summary>Hosts prepare these while loading.</summary>
    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        // Another game rides ahead on the same set, so that this one stays at its start.
        var scout = new ProjectGame { _stage = _stage ??= new(), _hud = _hud ??= new(), Output = Output };
        scout.Reset();
        foreach (int first in Firsts)
        {
            while (scout.race.Clock < first)
            {
                var input = CommandReplay.Inputs[scout.race.Clock].Input;
                scout.race.Step(input);
                scout.Remember(input);
            }
            yield return scout.Draw(is3D, aspect, 0, 1);
        }
        // The leap at the end draws the rival bikes without the camera's depth, unlike the race. The film's last shot
        // reflects and draws that depth apart from its motion. Both take shaders that the race does not use.
        foreach (float shot in (float[])[Launch + .02f, 67])
        {
            var film = _stage.Draw(At(shot), aspect);
            Glow(film);
            yield return film;
        }
    }
}
