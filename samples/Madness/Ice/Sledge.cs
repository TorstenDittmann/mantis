using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Stand on the runners behind a sledge and drive seven dogs. Call them left and right, let them sprint, brake with your heel, crack the whip when
/// they get lazy but not too often, and cut a load loose when they cannot pull it any more.
/// </summary>
/// <param name="end">Where the drive ends. The player walks again from there.</param>
/// <param name="speed">How hard the dogs are driven by the one who plays by itself, 6 for a usual drive.</param>
internal sealed class Sledge(Vector3 end, float speed = 6) : Role
{
    public Team Team { get; private set; } = null!;
    /// <summary>The next point to steer for, from a point on the way. For the one who plays by itself.</summary>
    public Func<Vector3, Vector3>? Course { get; set; }
    /// <summary>Where the leader turns by herself as long as nobody calls, or nothing where she waits for a call.</summary>
    public Func<Vector3, Vector3?>? Home { get; set; }
    private float Toward(Vector3 to) { var way = to - Team.Lead; var lead = Team.Way(Team.LeadYaw); return MathF.Atan2(lead.X * way.Z - lead.Z * way.X, lead.X * way.X + lead.Z * way.Z); }
    /// <summary>What lies on the sledge at the start.</summary>
    public string[] Loads { get; init; } = Usual;
    /// <summary>What lies on a sledge on the way to a camp.</summary>
    public static readonly string[] Usual = ["tents", "food", "fuel"];
    public Func<Vector3, float>? Soft { get; init; }
    public Func<Vector3, float>? Slick { get; init; }
    /// <summary>Called when a load is lost, by a fall or by the knife.</summary>
    public Action<World, string>? Lost { get; init; }
    /// <summary>Where the sledge stands and points at the start, or null for the player's place.</summary>
    public (Vector3 At, float Yaw)? From { get; init; }
    private double _last; private static int _calls, _runs; private int _driven, _lift, _whip = 999, _cut = 999; private float _dip, _high, _brakes; private readonly Musher _hands = new(); private float _leans, _rolls; private readonly SledgeLook _look = new();
    /// <summary>Ticks since the whip.</summary>
    public int Whipped => _whip;

    public override void Begin(World world)
    {
        var hero = world.Hero; var (at, yaw) = From ?? (hero.Feet + Direction(hero.Yaw, 0) * 1.2f, (float)hero.Yaw); var dogs = world.Beings.OfType<Dog>().Where(d => !d.Dead).Take(7).ToArray();
        Harness(world, at, yaw, dogs, Loads); _came.Clear(); _jam = _heave = 0; hero.Yaw = yaw; hero.Pitch = -.06; _last = yaw; Stand(world); _high = hero.Eye.Y; world.Cut = true;
    }
    private void Harness(World world, Vector3 at, float yaw, Dog[] dogs, string[] loads) { Team = new(world, at, yaw, dogs) { Soft = Soft, Slick = Slick, Fell = w => { if (Team.Loads.Count > 1) Drop(w); } }; Team.Loads.AddRange(loads); }
    // Whoever has run her into a corner gets off, takes the leader by the collar and brings them all round, a few lengths back on their own tracks.
    private readonly List<Vector3> _came = []; private int _jam, _heave; private const int Jammed = 60 * 4;
    private void Free(World world, bool holds)
    {
        if (Team.Speed > 1.2f) { _jam = 0; if (_came.Count == 0 || Length(_came[^1] - Team.At) > 1.5f) _came.Add(Team.At); if (_came.Count > 30) _came.RemoveAt(0); } else if (Team.Drive > .5f && !Team.Balks && !Team.Flies && Team.Speed < .4f) _jam++;
        if (_jam < Jammed) { _heave = 0; return; } _heave = holds ? _heave + 1 : Math.Max(0, _heave - 2); if (_heave % 25 == 1) world.Say("haul", Team.At, Vector3.UnitY, _heave / 80f, "hero"); if (_heave < 80) return;
        var at = _came.Count > 7 ? _came[^7] : _came.Count > 0 ? _came[0] : Team.At; var back = _came.Count > 7 ? at - _came[^3] : Scale(Team.Way(Team.Yaw), -1); Harness(world, at, MathF.Atan2(back.X, -back.Z), [.. world.Beings.OfType<Dog>().Where(d => !d.Dead).Take(7)], [.. Team.Loads]);
        (_jam, _heave) = (0, 0); _came.Clear(); world.Hero.Yaw = _last = Team.Yaw; world.Cut = true; world.Say("lift", Team.At, who: "sledge");
    }
    private void Drop(World world) { if (Team.Loads.Count == 0) return; string load = Team.Loads[^1]; Team.Loads.RemoveAt(Team.Loads.Count - 1); _look.Fallen.Add((Team.At, Team.Yaw + 1.1f, load)); world.Say("drop", Team.At, who: "sledge", what: load); Lost?.Invoke(world, load); }

    private static readonly RigidFilter Solid = new() { Dynamic = false };
    private void Stand(World world)
    {
        var hero = world.Hero; var way = Team.Way(Team.Yaw); hero.Feet = Team.At - Scale(way, 2.10f + .07f * _brakes); hero.Speed = Team.Speed; hero.Grounded = !Team.Flies; float want = Team.At.Y + (Team.Down ? .75f : 1.62f - .05f * _brakes) - Team.Pitch * 2.10f; _high += (want - _high) * (world.Cut ? 1 : .28f); _dip *= .88f;
        _leans += (Team.Tilt - _leans) * (world.Cut ? 1 : .22f); var (s, c) = SinCos(_leans * .55f); var right = new Vector3(-way.Z, 0, way.X); hero.Eye = new Vector3(hero.Feet.X, _high - _dip, hero.Feet.Z) + Scale(right, s * .8f);
        // No head inside of the ice that she scrapes along.
        var chest = Team.At + new Vector3(0, 1.6f, 0) + Scale(right, s * .8f); if (world.Level.Rigid.CastRay(chest, hero.Eye, out var ice, Solid) && ice.Fraction > .05f) hero.Eye = Lerp(chest, hero.Eye, ice.Fraction - .05f); float rolls = Team.Down ? .22f * MathF.Sign(Team.Tilt) : Team.Tilt * .42f; hero.Roll = _rolls += (rolls - _rolls) * (world.Cut ? 1 : .15f);
    }

    public override void Tick(World world, in PlayerCommand command)
    {
        var hero = world.Hero; if (Team.Down) { Turn(world, command); bool lifts = (command.Held & PlayerButtons.Interact) != 0; _lift = lifts ? _lift + 1 : Math.Max(0, _lift - 2); if (lifts && _lift % 25 == 1) world.Say("haul", Team.At, Vector3.UnitY, _lift / 80f, "hero"); if (_lift > 80) { _lift = 0; Team.Right(); world.Say("lift", Team.At, who: "sledge"); } }
        else
        {
            _driven++; if (Math.Abs(command.MoveX) > .3) _calls++; if ((command.Held & PlayerButtons.Sprint) != 0) _runs++; Team.Steer = (float)Math.Round(Math.Clamp(command.MoveX, -1, 1), 4); if (Math.Abs(command.MoveX) < .1 && Home?.Invoke(Team.Lead) is { } home) Team.Steer = Toward(home) is var off && MathF.Abs(off) > .06f ? Math.Clamp(off * 1.2f, -.6f, .6f) : 0; Team.Drive = command.MoveY < -.1 ? 0 : (float)Math.Round(command.MoveY > .1 ? 1 : .62, 3); Team.Sprint = (command.Held & PlayerButtons.Sprint) != 0; Team.Brake = (command.Held & PlayerButtons.Jump) != 0 || command.MoveY < -.1;
            if ((command.Pressed & (PlayerButtons.Interact | PlayerButtons.Fire)) != 0 && _whip > 45 && _cut > 45) _whip = 0; if ((command.Pressed & PlayerButtons.Crouch) != 0 && Team.Loads.Count > 0 && _cut > 45 && _whip > 45) _cut = 0;
            if (_whip == Musher.Crack) Team.Whip(world); if (_cut == Musher.Through) { world.Say("cut", Team.At, who: "hero"); Drop(world); }
        }
        _brakes += ((Team.Brake && !Team.Down && Team.Speed > .5f ? 1 : 0) - _brakes) * .12f; bool flew = Team.Flies; float fall = Team.Move.Y; Team.Tick(world); Free(world, (command.Held & PlayerButtons.Interact) != 0); if (flew && !Team.Flies) _dip = MathF.Min(.45f, -fall * .06f);
        // The head goes with the sledge.
        double turned = Team.Yaw - _last; _last = Team.Yaw; if (!Team.Down) { if (!command.AbsoluteLook) hero.Yaw += turned; Turn(world, command); } Stand(world); _hands.Tick(world, Team.Pose(1), _whip, _cut, Team.Down ? _lift / 80f : -1, _brakes); _whip++; _cut++; if (hero.Flat(end) < 6) { hero.Feet = world.Level.Floor(hero.Feet, 3, 6); world.Be(new Walk()); }
    }

    public override IEnumerable<(string, string)> Prompts(World world)
    {
        if (Team.Down) { yield return ("interact", _lift > 0 ? $"Lift the sledge  {_lift * 100 / 80} %" : "Lift the sledge"); yield break; }
        if (_jam >= Jammed) { yield return ("interact", _heave > 0 ? $"Bring them round  {_heave * 100 / 80} %" : "Bring the dogs round"); yield break; }
        if (_calls < 40 && _driven < 60 * 9) yield return ("move", "Call left and right"); else if (_runs < 50 && _driven < 60 * 24) yield return ("sprint", "Let them run"); if (Team.Balks) yield return ("move", "They will not go. Wait"); else if (Team.Effort.Sum() < 5.0f && Team.Pace > .5f) yield return ("fire", "Whip"); if (Team.Pace < 1.6f && Team.Drive > .5f && Team.Loads.Count > 1 && Team.Pitch > .2f) yield return ("crouch", $"Cut the {Team.Loads[^1]} loose");
    }

    public override PlayerCommand Guide(World world)
    {
        if (Team.Down || _jam >= Jammed) return new(MoveY: 1, Held: PlayerButtons.Interact); var to = Course?.Invoke(Team.Lead) ?? end; var lead = Team.Way(Team.LeadYaw); float turn = Toward(to); var command = Walk.Toward(world, Team.Lead + Scale(lead, 6) + new Vector3(0, .8f, 0));
        PlayerButtons hold = 0, press = 0; if (Team.Wind > (_sprints ? .06f : .6f) && MathF.Abs(turn) < .5f && Team.Pace < speed + 2) { hold |= PlayerButtons.Sprint; _sprints = true; } else _sprints = false; if (Team.Speed > speed + 5 || MathF.Abs(turn) > 1.0f && Team.Speed > 5) hold |= PlayerButtons.Jump; if (Team.Effort.Sum() < 4.8f && Team.Will > .5f && _whip > 200 && Team.Pace > .2f) press |= PlayerButtons.Fire;
        return command with { MoveX = Math.Round(Math.Clamp(turn * 1.7f, -1, 1), 3), MoveY = 1, Held = hold, Pressed = press };
    }
    private bool _sprints;

    public override void Draw(Scene scene, World world, in Sight sight) { _look.Draw(scene, world, this, sight); _hands.Draw(scene, world, sight); }
}
