using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The Metropolis. From a crowded shopping street over a scramble crossing, by scooter through the evening traffic and up
/// onto a bridge with a view of the city's lights. Left alone, the trip plays like a film. Any key takes over.
/// The seed picks how full the town is.
/// </summary>
public sealed class ProjectGame : CommandGame
{
    private const int Rest = 9 * 60, Settle = 300, Patience = 20 * 60;
    public Life Life { get; private set; } = null!;
    public Rider Rider { get; private set; } = null!;
    /// <summary>The time of day. It moves on with the trip, never back.</summary>
    public double Hour { get; private set; }

    private readonly Film _film = new();
    private View? _view;
    private float _yaw, _pitch, _look;
    private int _density, _idle, _doneAt, _mountedAt, _steps;
    private bool _crossed, _climbed;

    public override string Title => "The Metropolis";
    public override bool SupportsViewSwitch => false;
    public override string BindingId => "mantis.metropolis";
    public override string ActionLabel => "Ride the scooter";
    public override bool IsComplete => _doneAt > 0 && Tick >= _doneAt + Rest;
    /// <summary>Nobody touches the controls: the film from the shopping street to the view.</summary>
    public override Replay<PlayerCommand> CommandReplay { get; } = new([new ScheduledInput<PlayerCommand>(9000, default)]);

    /// <summary>Whether the trip runs by itself.</summary>
    public bool Alone { get; private set; }

    protected override void OnReset()
    {
        _density = Math.Abs(Seed % Density.All.Length);
        Rider = new();
        Fill();
        Hour = 18.24;
        (_yaw, _pitch, _look, _idle, _doneAt, _mountedAt, _steps, _crossed, _climbed) = (0, -.14f, 0, Patience, 0, 0, 0, false, false);
        Alone = true;
        _film.Reset(this);
    }

    private void Fill()
    {
        Life = new(Density.All[_density], Seed, Rider.Now.Position);
        // Let the traffic queue up and the people spread before anyone looks.
        for (int i = 0; i < Settle; i++) Life.Step(i - Settle, Rider.Now.Position, default, true);
    }

    protected override void OnCommand(PlayerCommand input)
    {
        bool touched = input.MoveX != 0 || input.MoveY != 0 || input.LookX != 0 && !input.AbsoluteLook || (input.Pressed & ~PlayerButtons.Reload) != 0;
        _idle = touched ? 0 : _idle + 1;
        Alone = _idle >= Patience;
        _yaw = input.AbsoluteLook ? (float)input.LookX : _yaw + (float)input.LookX;
        _pitch = Math.Clamp(input.AbsoluteLook ? (float)input.LookY : _pitch + (float)input.LookY, -.9f, .6f);
        _look = input.LookX != 0 || input.LookY != 0 ? 0 : _look + 1;
        if ((input.Pressed & PlayerButtons.Reload) != 0)
        {
            _density = (_density + 1) % Density.All.Length;
            Fill();
            Emit(new("density", "town", Density.All[_density].Name));
        }
        if ((input.Pressed & (PlayerButtons.Interact | PlayerButtons.Use)) != 0 && Rider.NearScooter) Rider.Mount();

        float before = Rider.Now.Stride;
        Rider.Step(Alone ? null : new Vector2((float)input.MoveX, (float)input.MoveY), _yaw, (input.Held & PlayerButtons.Sprint) != 0, Life);
        Life.Step(Tick, Rider.Now.Position, Rider.Velocity, !Rider.Mounted);
        // The camera swings behind the rider when nobody turns it.
        if (Alone || Rider.Mounted && _look > 40 || !Rider.Mounted && _look > 150 && Rider.Now.Speed > .5f)
            _yaw = Stance.Wrap(_yaw + Stance.Wrap(Rider.Now.Heading - _yaw) * (Rider.Mounted ? .05f : .025f));
        Hour += Math.Clamp(18.24 + .5 * Rider.Progress - Hour, 0, .00038);
        _film.Step(this, _yaw, _pitch);

        if ((int)(Rider.Now.Stride / .62f) != (int)(before / .62f)) Emit(new("step", "rider", $"{_steps++ % 6}"));
        int into = Life.Traffic.Tick % Town.ScrambleCycle;
        if (into < 9 * 60 && into % 75 == 20) Emit(new("call", "scramble", $"{into / 75 % 2}"));
        if (Rider.Mounted && _mountedAt == 0)
        {
            _mountedAt = Tick;
            Emit(new("mounted", "scooter"));
        }
        if (!_crossed && Rider.Now.Position.Z < -Town.Edge)
        {
            _crossed = true;
            Emit(new("crossed", "scramble"));
        }
        if (!_climbed && Rider.Now.Position.Y > Town.Deck - .2f)
        {
            _climbed = true;
            Emit(new("climbed", "bridge"));
        }
        if (_doneAt == 0 && Rider.Done)
        {
            _doneAt = Tick;
            Emit(new("arrived", "lookout"));
        }
        if (_doneAt > 0 && Tick == _doneAt + Rest) Emit(new("complete", "trip"));
    }

    private static double Q(float v) => Math.Round(v, 3);

    public override JsonObject State
    {
        get
        {
            var p = Rider.Now;
            var cars = Enumerable.Range(0, Life.Cars.Length).Select(Life.CarNow).ToArray();
            return new()
            {
                ["rider"] = new JsonObject
                {
                    ["x"] = Q(p.Position.X), ["y"] = Q(p.Position.Y), ["z"] = Q(p.Position.Z), ["speed"] = Q(p.Speed), ["riding"] = Rider.Mounted, ["waits"] = Rider.Waits,
                    ["progress"] = Q(Rider.Progress), ["arrived"] = Rider.Done, ["alone"] = Alone
                },
                ["town"] = new JsonObject
                {
                    ["density"] = Life.Density.Name, ["people"] = Life.People.Length, ["vehicles"] = Life.Cars.Length, ["waiting"] = Life.Street.Waiting, ["crossing"] = Life.Street.Crossing,
                    ["arrivals"] = Life.Arrivals, ["standing"] = cars.Count(c => c.Speed < .1f), ["longestStop"] = Life.LongestStop, ["driven"] = Q(cars.Sum(c => c.Rolled)), ["hour"] = Q((float)Hour)
                },
                ["camera"] = new JsonObject { ["shot"] = _film.Name, ["cuts"] = _film.Cuts, ["x"] = Q(_film.Pose.Eye.X), ["y"] = Q(_film.Pose.Eye.Y), ["z"] = Q(_film.Pose.Eye.Z) },
            };
        }
    }

    // ---- Sound

    public override AudioListener Listener
    {
        get
        {
            var camera = _film.Pose;
            return new(camera.Eye, Vector3.Normalize(Vector3.Cross(Vector3.Normalize(camera.Target - camera.Eye), Vector3.UnitY)));
        }
    }

    private static SpatialSound At(SoundClip clip, Vector3 at, float volume, float reference = 2, float range = 40, float pitch = 1, AudioGroup group = AudioGroup.Effects) =>
        new(clip, at, volume, ReferenceDistance: reference, MaxDistance: range, Pitch: pitch, Group: group);

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
    {
        "step" => At(Sounds.Steps[item.Reason![0] - '0'], Rider.Now.Position, .5f),
        "mounted" => At(Sounds.Start, Rider.Now.Position + Vector3.UnitY, .5f),
        "arrived" => At(Sounds.Horn, new(-160, 4, _film.Pose.Eye.Z + 60), .3f, 160, 900, group: AudioGroup.Ambience),
        "call" => At(item.Reason == "0" ? Sounds.Cuckoo : Sounds.Chirp, new(item.Reason == "0" ? 8 : -8, 2.4f, item.Reason == "0" ? 8 : -8), .5f, 5, 60),
        _ => null
    };

    public override void Loops(AudioLoops loops)
    {
        var eye = _film.Pose.Eye;
        // How much town there is around: the most at the scramble, none on the bridge.
        float town = Math.Clamp(1 - (Town.Quay + 30 - eye.Z) / 90, 0, 1), middle = 1 / (1 + new Vector2(eye.X, eye.Z - 10).LengthSquared() / 2500), full = MathF.Sqrt(Life.People.Length / 1000f);
        void Bed(string name, SoundClip clip, float volume)
        {
            if (volume > .01f) loops.Add(name, new(clip, Volume: MathF.Min(1, volume), Group: AudioGroup.Ambience));
        }
        float people = town * middle * full;
        Bed("street", Sounds.Street, .85f * people);
        Bed("voices", Sounds.Voices, .95f * people);
        Bed("crossing", Sounds.Crossing, .7f * town * middle);
        Bed("avenue", Sounds.Avenue, .3f + .5f * town * (1 - .5f * middle));
        Bed("pier", Sounds.Pier, .8f * (1 - town));
        if (!Rider.Mounted) return;
        float speed = MathF.Abs(Rider.Now.Speed);
        // An automatic clutch: the engine speeds up first, then stays at its best revolutions.
        loops.Add("engine", At(Sounds.Scooter, Rider.Now.Position + Vector3.UnitY * .5f, Rider.Done ? .25f : .9f, 4, 80, .5f + .5f * MathF.Min(1, speed / 5) + .01f * speed));
        if (speed > 4) Bed("wind", Sounds.Wind, Math.Clamp((speed - 4) / 22, 0, .6f));
    }

    /// <summary>The street, the avenue at dusk and the bridge at night use everything there is to load.</summary>
    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        _view ??= new();
        yield return _view.Draw(this, _film.Pose, 0, aspect, 1);
        yield return _view.Draw(this, new(new(4, 2, -20), new(3, 2, -90), .9f), 0, aspect, 1, 18.6);
        yield return _view.Draw(this, new(Town.Lookout + new Vector3(8, 3, 8), Town.Lookout, .9f), 0, aspect, 1, 18.6);
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, _film.At(blend), _film.Cuts, aspect, blend);
}
