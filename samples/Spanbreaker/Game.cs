using System.Text.Json.Nodes;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// Spanbreaker. Three laps of the bridge from The Bridge Wakes, against five riders, while the machine above the road
/// wakes up. The rules are in Race.cs, the film's clock is in Course.cs and everything on screen is in View.cs.
/// </summary>
public sealed partial class ProjectGame : CommandGame
{
    public override string Title => "Spanbreaker";
    public override string BindingId => "mantis.spanbreaker";
    public override bool SupportsViewSwitch => false;

    private static readonly Lazy<Replay<PlayerCommand>> Run = new(Pilot.Record);
    public override Replay<PlayerCommand> CommandReplay => Run.Value;

    private Race race = new();
    internal Race Race => race;
    public override bool IsComplete => race.Done;
    public override bool Succeeded => race.Done && race.Finished[Race.Player] > 0;

    protected override void OnReset()
    {
        race = new();
        Remember();
        Remember();
        (_gear, _shifted, _near, _nearLevel, _rpm, _load, _lead, _duck) = (0, 0, 0, 0, 3000, 0, 0, 1);
    }

    protected override void OnCommand(PlayerCommand input)
    {
        race.Step(input);
        foreach (var signal in race.Signals) Emit(new(signal.Kind, signal.Id));
        Remember(input);
        Listen();
    }

    public override JsonObject State
    {
        get
        {
            ref var me = ref race.You;
            var riders = new JsonObject();
            for (int i = 1; i < Race.Field; i++)
                riders[Race.Names[i]] = new JsonObject { ["s"] = race.Riders[i].S, ["z"] = race.Riders[i].Z, ["speed"] = race.Riders[i].Speed };
            return new()
            {
                ["phase"] = race.Phase.ToString(), ["paused"] = race.Paused, ["level"] = race.Level, ["time"] = race.Time,
                ["lap"] = race.Lap + 1, ["place"] = race.Place(Race.Player), ["s"] = me.S, ["x"] = me.X, ["z"] = me.Z, ["y"] = me.Y,
                ["speed"] = me.Speed, ["lean"] = me.Lean, ["charge"] = me.Charge, ["boost"] = me.Burning, ["tow"] = me.Tow,
                ["air"] = me.Air, ["down"] = me.Down, ["streak"] = race.Streak, ["bestStreak"] = race.BestStreak,
                ["crashes"] = race.Crashes, ["film"] = race.Film, ["cells"] = race.Taken.Count(t => t), ["riders"] = riders
            };
        }
    }
}
