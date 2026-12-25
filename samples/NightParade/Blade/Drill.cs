using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// The training ground, for pictures of the sword. NIGHT_STAGE="drill:right,left,down,thrust,heavy,guard,block,parry,step,walk,run,look,flick,charm,rest@21" stands before a rolled
/// straw mat at that hour, and does one thing after the other: the first begins at tick 40, and each next one 40 ticks later. A shipped game never sets it.
/// </summary>
internal static class Drill
{
    public const int First = 40, Each = 40;
    private static readonly string[] Moves = Show.Stage?.StartsWith("drill:") == true ? [.. Show.Stage[6..].Split('@')[0].Split(',').Where(m => m is not ("rain" or "snow"))] : [];
    /// <summary>With "rain" among the moves it rains, and the ground is wet.</summary>
    /// <summary>The word "snow": fresh snow lies on the meadow.</summary>
    public static bool Snows { get; set; } = Show.Stage?.StartsWith("drill:") == true && Show.Stage[6..].Split('@')[0].Split(',').Contains("snow");
    public static bool Rains { get; set; } = Show.Stage?.StartsWith("drill:") == true && Show.Stage[6..].Split('@')[0].Split(',').Contains("rain");
    /// <summary>How far away the mat stands: after a run one is there.</summary>
    public static float Far => 1.45f + 3.9f * Moves.Count(m => m == "run") + (Moves.Contains("run") ? .75f : 0);
    public static bool On => Moves.Length > 0;
    /// <summary>With "ape", or with "sleeps" for one that does not see you, as its last move the beast stands nine metres away, and the mat behind you.</summary>
    public static bool Beast { get; } = Moves.Length > 0 && Moves[^1] is "ape" or "sleeps"; public static bool Sleeps => Beast && Moves[^1] == "sleeps";
    public static (string Name, int Ticks) At(int tick) => tick < First ? ("", tick) : (tick - First) / Each is var n && n < Moves.Length ? (Moves[n], (tick - First) % Each) : ("", 0);

    public static PlayerCommand Press(int tick)
    {
        var (name, t) = At(tick + 1); bool now = t == 0;
        PlayerCommand Do(PlayerButtons press, double x = 0, double y = 0, PlayerButtons held = None, double look = 0) => new(MoveX: x, MoveY: y, LookX: look, Held: held | press, Pressed: press);
        return name switch
        {
            "right" => Do(now ? Fire : None, now ? 1 : 0), "left" => Do(now ? Fire : None, now ? -1 : 0), "down" => Do(now ? Fire : None, 0, now ? -1 : 0), "thrust" => Do(now ? Fire : None, 0, now ? 1 : 0),
            "heavy" => Do(now ? Fire : None, now ? 1 : 0, 0, t < 27 ? Fire : None), "guard" or "block" or "parry" => Do(None, 0, 0, t < 30 && (name != "parry" || t > 7) ? Aim : None),
            "lamp" => Do(now ? HandLamp.Key : None, 0, 0, HandLamp.Key), "throw" => Do(t == 30 ? Fire : None, 0, 0, t <= 30 ? HandLamp.Key : None) with { LookX = t < 12 ? -.03 : 0, LookY = t < 12 ? -.018 : 0 }, "set" => Do(t == 30 ? Interact : None, 0, 0, t <= 30 ? HandLamp.Key : None), "dark" => Do(None, 0, 0, t < 5 ? HandLamp.Key : None),
            "bow" => Do(t == 2 ? Bow.Key : None), "draw" => Do(now ? Fire : None, held: Fire), "hold" => Do(None, held: Fire), "step" => Do(now ? Jump : None, now ? -1 : 0), "walk" => Do(None, 0, 1), "run" => Do(None, 0, 1, Sprint), "look" => Do(None, look: t < 14 ? .05 : 0), _ => default
        };
    }
}

/// <summary>A rolled straw mat on a post, soaked overnight, as one has always tried swords on.</summary>
internal sealed class Straw(ProjectGame game) : Foe(1)
{
    public override bool Here => true;
    public override Vector3 Heart => Feet + new Vector3(0, 1.35f, 0);
    public override Vector3 Head => Feet + new Vector3(0, 1.5f, 0);
    public override void Tick()
    {
        Before[0] = Body[0]; Body[0] = new(Feet + new Vector3(0, .5f, 0), Feet + new Vector3(0, 1.62f, 0), .075f);
        var (name, t) = Drill.At(game.Tick); if (name is "parry" or "block" && t == 14) game.Hunter.Struck(8, Feet, true, "hook"); if (name == "thrown" && t == 0) game.Hunter.Throw(Scale(game.Hunter.Ahead, -3.5f), .35f, 5); if (name == "flick" && t == 0) game.Hunter.Flick(); if (name == "bow" && t == 0 && !game.Hunter.Bow.Owned) game.Hunter.Bow.Give(); if (name == "charm" && t == 0) game.Paper = new(this, "Hihi", () => game.Paper!.Right = true);
    }
    public override float Wound(int part, float force, Vector3 at, string how) { Hurt[part] += force; return force; }
    public override void Draw(Canvas canvas) { canvas.Limb(Feet, Body[0].A, .03f, Canvas.Wood); canvas.Limb(Body[0].A, Body[0].B, .075f, Canvas.Paper); }
}
