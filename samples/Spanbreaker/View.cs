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

    private void Remember()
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
        }
        var scene = frame.Phase switch
        {
            // Three shots from the start of the film play behind the title.
            Phase.Title => stage.Draw(At(frame.Ticks / 60 % 14.8f), aspect),
            // The leap is over the gap already. The film shows how it ends.
            Phase.Escape => stage.Draw(At(Min(74.9f, Launch + .02f + frame.Ticks / 60)), aspect),
            _ => stage.DrawRace(frame, race, aspect)
        };
        (_hud ??= new()).Draw(scene, aspect, race, frame);
        return scene;
    }
}
