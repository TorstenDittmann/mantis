using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Kerbside. A taxi calls at a hotel an hour after the rain. The camera looks down until the car and the people are out of
/// the picture, and watches them in the wet street and the polished forecourt. The button switches the live reflection off
/// and on, for comparison, and the film goes on.
/// </summary>
public sealed class ProjectGame : CommandGame, IProfileGame
{
    private const PlayerButtons Switch = PlayerButtons.Jump | PlayerButtons.Use | PlayerButtons.Interact | PlayerButtons.Fire;
    /// <summary>How long the camera stays where a viewer has turned it.</summary>
    private const int Patience = 240;
    private View? _view;
    private int _idle, _switched;
    private Vector2 _turn, _turnBefore;

    public override string Title => "Kerbside";
    public override string ActionLabel => "Reflection on or off";
    public override bool SupportsViewSwitch => false;
    public GameProfile Profile { get; } = new("mantis-kerbside", version: 1);
    /// <summary>The film ends for a replay. A viewer sees it again and again.</summary>
    public override bool IsComplete => !Profile.Enabled && Tick >= Street.Length;
    public override Replay<PlayerCommand> CommandReplay { get; } = new([new ScheduledInput<PlayerCommand>(Street.Length, default)]);

    /// <summary>Whether moving things stay in the reflections when they leave the picture.</summary>
    public bool Live { get; private set; }

    protected override void OnReset()
    {
        (Live, _idle, _switched) = (true, Patience, 0);
        _turn = _turnBefore = default;
    }

    protected override void OnCommand(PlayerCommand input)
    {
        if ((input.Pressed & Switch) != 0)
        {
            Live = !Live;
            _switched = Tick;
            Emit(new("switched", "reflection", Live ? "live" : "still"));
        }
        // The viewer looks around, and the film takes the camera back after a while.
        _turnBefore = _turn;
        Vector2 look = input.AbsoluteLook ? new Vector2((float)input.LookX, (float)input.LookY) - _turn : new((float)input.LookX, (float)input.LookY);
        _idle = look == default ? _idle + 1 : 0;
        _turn += look;
        // Ease into the return instead of jumping several degrees as soon
        // as the viewer's four seconds are up.
        if (_idle >= Patience)
        {
            float ease = Math.Min(1, (_idle - Patience) / 36f);
            _turn *= 1 - .05f * ease * ease * (3 - 2 * ease);
        }
        if (_turn.LengthSquared() < 1e-7f) _turn = default;
        _turn = new(Math.Clamp(_turn.X, -1.2f, 1.2f), Math.Clamp(_turn.Y, -.9f, .9f));

        int into = Tick % Street.Length;
        if (into == Street.Stops) Emit(new("stopped", "taxi"));
        if (into == Street.Leaves) Emit(new("left", "taxi"));
        if (into == 0) Emit(new("returned", "camera"));
    }

    private static double Q(float v) => Math.Round(v, 3);

    public override JsonObject State
    {
        get
        {
            var camera = Street.Camera(Tick, _turn);
            Car taxi = Street.Cars(Tick)[0];
            var guest = Street.People(Tick)[0];
            return new()
            {
                ["camera"] = new JsonObject { ["x"] = Q(camera.Eye.X), ["y"] = Q(camera.Eye.Y), ["z"] = Q(camera.Eye.Z), ["pitch"] = Q(Street.Pitch(Tick)) },
                ["taxi"] = new JsonObject { ["x"] = Q(taxi.X), ["seen"] = Street.Seen(camera, new(taxi.X - 2.35f, .15f, taxi.Z - .87f), new(taxi.X + 2.35f, 1.5f, taxi.Z + .87f)) },
                ["guest"] = new JsonObject { ["x"] = Q(guest.X), ["seen"] = Street.Seen(camera, new(guest.X - .25f, guest.Y, guest.Z - .25f), new(guest.X + .25f, 1.8f, guest.Z + .25f)) },
                ["reflection"] = new JsonObject { ["live"] = Live },
            };
        }
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        double tick = TickAt(blend);
        // The label shows at the start and after a switch.
        float since = (float)(tick - _switched) / 60, ink = Math.Clamp((_switched == 0 ? 6 : 3) - since, 0, 1);
        return (_view ??= new()).Draw(tick, Street.Camera(tick, Vector2.Lerp(_turnBefore, _turn, blend)), aspect, Live, ink);
    }
}
