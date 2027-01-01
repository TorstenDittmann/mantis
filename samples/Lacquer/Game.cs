using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Lacquer. A sports car in a garage at night, in flake paint under clear lacquer. The lamps come on, the camera passes
/// behind a post that covers the headlamps one after the other, and ends close to the paint. The button takes the lacquer
/// off and puts it back, for comparison.
/// </summary>
public sealed class ProjectGame : CommandGame, IProfileGame
{
    private const PlayerButtons Switch = PlayerButtons.Jump | PlayerButtons.Use | PlayerButtons.Interact | PlayerButtons.Fire;
    /// <summary>How long the camera stays where a viewer has turned it.</summary>
    private const int Patience = 240;
    private View? _view;
    private int _idle, _switched;
    private Vector2 _turn, _turnBefore;

    public override string Title => "Lacquer";
    public override string ActionLabel => "Lacquer on or off";
    public override bool SupportsViewSwitch => false;
    public GameProfile Profile { get; } = new("mantis-lacquer", version: 1);
    /// <summary>The film ends for a replay. A viewer sees it again and again.</summary>
    public override bool IsComplete => !Profile.Enabled && Tick >= Garage.Length;
    public override Replay<PlayerCommand> CommandReplay { get; } = new([new ScheduledInput<PlayerCommand>(Garage.Length, default)]);

    /// <summary>Whether the paint has its clear coat.</summary>
    public bool Coated { get; private set; }

    protected override void OnReset()
    {
        (Coated, _idle, _switched) = (true, Patience, 0);
        _turn = _turnBefore = default;
    }

    protected override void OnCommand(PlayerCommand input)
    {
        if ((input.Pressed & Switch) != 0)
        {
            Coated = !Coated;
            _switched = Tick;
            Emit(new("switched", "lacquer", Coated ? "on" : "off"));
        }
        // The viewer looks around, and the film takes the camera back after a while.
        _turnBefore = _turn;
        Vector2 look = input.AbsoluteLook ? new Vector2((float)input.LookX, (float)input.LookY) - _turn : new((float)input.LookX, (float)input.LookY);
        _idle = look == default ? _idle + 1 : 0;
        _turn += look;
        if (_idle >= Patience)
        {
            float ease = Math.Min(1, (_idle - Patience) / 36f);
            _turn *= 1 - .05f * ease * ease * (3 - 2 * ease);
        }
        if (_turn.LengthSquared() < 1e-7f) _turn = default;
        _turn = new(Math.Clamp(_turn.X, -1.2f, 1.2f), Math.Clamp(_turn.Y, -.7f, .7f));

        int into = Tick % Garage.Length;
        if (into == Garage.LampsOn) Emit(new("lit", "ceiling"));
        if (into == Garage.HeadlampsOn) Emit(new("lit", "headlamps"));
        if (into == Garage.HeadlampsOff) Emit(new("dark", "headlamps"));
        if (into == 0) Emit(new("returned", "camera"));
    }

    private static double Q(float v) => Math.Round(v, 3);

    public override JsonObject State
    {
        get
        {
            var camera = Garage.Camera(Tick, _turn);
            return new()
            {
                ["camera"] = new JsonObject { ["x"] = Q(camera.Eye.X), ["y"] = Q(camera.Eye.Y), ["z"] = Q(camera.Eye.Z) },
                ["lamps"] = new JsonObject { ["ceiling"] = Q(Garage.Lamps(Tick)), ["headlamps"] = Q(Garage.Headlamps(Tick)) },
                ["behindPost"] = new JsonObject { ["left"] = Garage.Covered(camera, 1), ["right"] = Garage.Covered(camera, -1) },
                ["lacquer"] = Coated,
            };
        }
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        double tick = TickAt(blend);
        float since = (float)(tick - _switched) / 60, ink = Math.Clamp((_switched == 0 ? 6 : 3) - since, 0, 1);
        return (_view ??= new()).Draw(tick, Garage.Camera(tick, Vector2.Lerp(_turnBefore, _turn, blend)), aspect, Coated, ink);
    }
}
