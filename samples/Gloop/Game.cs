using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

internal enum Phase { Play, Served }

/// <summary>
/// Raspberry jelly that wants out of the plumbing. Hold the button and it goes soft, let go and it is firm again. That is all it needs to
/// squeeze, climb and leap its way to the tap.
/// </summary>
public sealed partial class ProjectGame : CommandGame, IProfileGame
{
    private const PlayerButtons Soften = PlayerButtons.Jump | PlayerButtons.Fire;
    private const int Curtain = 260;

    // Sugar pearls: places on the way, and how far above the middle of the tube.
    private static readonly (int Place, float Up)[] Sweets =
    [
        (30, .55f), (42, -.1f), (56, 0), (68, 0), (96, .75f), (106, .95f), (116, .5f), (140, 0), (157, 0), (173, 0), (190, 0),
        (222, .75f), (238, -.75f), (250, .75f), (284, 0), (296, 0), (318, 0), (336, 0), (352, 0), (376, 1), (388, -1), (400, 1), (436, 0), (460, 0), (486, 0), (512, 0)
    ];
    internal static readonly Vector3[] Pearls = [.. Sweets.Select(p => Pipes.Places[p.Place].At + new Vector3(0, p.Up, 0))];

    private Jelly _jelly = null!;
    private readonly int[] _eaten = new int[Pearls.Length];
    private Phase _phase;
    private int _ticks, _count, _servedAt, _best, _landed;
    private bool _record, _wasTight;
    private float _fell;

    public override string Title => "Gloop";
    public GameProfile Profile { get; } = new("mantis-gloop", version: 1);
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Go soft";
    // A complete game stops, so only a run without a player completes. A player may try again.
    public override bool IsComplete => !Profile.Enabled && _phase == Phase.Served && Tick >= _servedAt + Curtain;
    public override bool Succeeded => IsComplete;

    internal Jelly Jelly => _jelly;
    internal Phase Now => _phase;
    internal int Count => _count;
    internal int Ticks => _ticks;
    internal int Best => _best;
    internal bool Record => _record;
    internal int Since => Tick - _servedAt;
    internal bool Eaten(int pearl) => _eaten[pearl] > 0;
    /// <summary>Counts runs, so the presentation knows when its bodies belong to an older one.</summary>
    internal int Run { get; private set; }

    protected override void OnReset()
    {
        _best = Math.Max(0, (int?)Profile.Current?.Data["ticks"] ?? 0);
        Begin();
    }

    private void Begin()
    {
        _jelly = new();
        Array.Clear(_eaten);
        (_phase, _ticks, _count, _servedAt, _landed, _record, _wasTight, _fell) = (Phase.Play, 0, 0, 0, 0, false, false, 0);
        Run++;
        ResetView();
    }

    protected override void OnCommand(PlayerCommand input)
    {
        if ((input.Pressed & PlayerButtons.Reload) != 0 || _phase == Phase.Served && Since > 90 && (input.Pressed & Soften) != 0)
        {
            Begin();
            Emit(new("started", "run"));
        }
        bool soft = (input.Held & Soften) != 0;
        _jelly.Step(new((float)Math.Clamp(input.MoveX, -1, 1), (float)Math.Clamp(input.MoveY, -1, 1)), soft && _phase == Phase.Play);
        _ticks += _phase == Phase.Play ? 1 : 0;
        var me = _jelly.Bodies[_jelly.Me];
        if (_jelly.Leapt) Emit(new("leapt", "jelly"));
        if (_jelly.Held == 1) Emit(new("softened", "jelly"));
        if (_jelly.Tight != _wasTight) Emit(new(_jelly.Tight ? "squeezed" : "popped", "jelly"));
        _wasTight = _jelly.Tight;

        for (int i = 0; i < Pearls.Length; i++)
        {
            var p = Pearls[i];
            if (_eaten[i] > 0 || p.X < me.Min.X - .08f || p.X > me.Max.X + .08f || p.Y < me.Min.Y - .08f || p.Y > me.Max.Y + .08f) continue;
            _eaten[i] = Tick;
            _count++;
            Emit(new("ate", $"pearl-{i}"));
        }

        // How hard it hit something this tick.
        _fell = 0;
        foreach (var c in _jelly.Bodies.Contacts)
            if (c.Body == _jelly.Me || c.Soft && c.Other == _jelly.Me) _fell = MathF.Max(_fell, c.Speed);
        if (_fell > 2.2f && Tick - _landed > 12)
        {
            _landed = Tick;
            Emit(new("landed", "jelly"));
        }
        if (_phase == Phase.Play && _jelly.Out && me.Min.Y < Pipes.Plate.Y + .1f)
        {
            (_phase, _servedAt) = (Phase.Served, Tick);
            _record = _best == 0 || _ticks < _best;
            Emit(new("served", "jelly", _record ? "record" : null));
            if (_record)
            {
                _best = _ticks;
                Keep();
            }
        }
        TickView();
    }

    private void Keep()
    {
        if (!Profile.Enabled) return;
        try
        {
            Profile.Save(new() { ["ticks"] = _best });
        }
        catch (Exception)
        {
            // Each host throws its own error: a full browser store raises a JSException, a disk an IOException.
            // The time then lasts for this session only. Losing it must not stop the game.
            Emit(new("rejected", "profile", "not-saved"));
        }
    }

    private static double Q(double n) => Math.Round(n, 3);

    // The digest covers every point of every soft body, so a comparison finds the first tick at which any of them differs.
    public override JsonObject State
    {
        get
        {
            var me = _jelly.Bodies[_jelly.Me];
            return new()
            {
                ["jelly"] = new JsonObject
                {
                    ["x"] = Q(me.Center.X), ["y"] = Q(me.Center.Y), ["width"] = Q(me.Max.X - me.Min.X), ["height"] = Q(me.Max.Y - me.Min.Y), ["volume"] = Q(me.Volume / Jelly.Body.Volume),
                    ["softness"] = Q(_jelly.Softness), ["tight"] = _jelly.Tight, ["way"] = Q(Pipes.Places[_jelly.Place].Far / Pipes.End)
                },
                ["result"] = new JsonObject { ["phase"] = _phase.ToString().ToLowerInvariant(), ["pearls"] = _count, ["of"] = Pearls.Length, ["ticks"] = _ticks },
                ["digest"] = _jelly.Bodies.Digest().ToString("x16")
            };
        }
    }
}
