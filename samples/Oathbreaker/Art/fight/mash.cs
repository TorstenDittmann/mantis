// Hammer the attack buttons in every rhythm, standing, running, sprinting and behind the shield, and print which swings are broken off before they are done.
// Usage: dotnet run samples/Oathbreaker/Art/fight/mash.cs -- [--tell EVERY:HELD:WAY:FOE]
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=bout
using System.Numerics;
using Mantis.Game;
using MantisProject;

string[] ways = ["stand", "run", "sprint", "guard", "heavy", "both"], foes = ["nobody", "post", "man", "fighter"];
if (args is ["--tell", var rhythm]) { var r = rhythm.Split(':'); Mash(int.Parse(r[0]), int.Parse(r[1]), r[2], r[3], Console.Out); return 0; }
int all = 0, broken = 0; var worst = new SortedDictionary<string, int>(StringComparer.Ordinal);
Parallel.ForEach(ways.SelectMany(way => Enumerable.Range(4, 57).SelectMany(every => Enumerable.Range(1, every - 1).SelectMany(held => foes.Select(foe => (way, every, held, foe))))), one =>
{
    var swings = Mash(one.every, one.held, one.way, one.foe, null);
    lock (worst) foreach (var (what, ends) in swings) { all++; if (ends) { broken++; worst[what] = worst.GetValueOrDefault(what) + 1; } }
});
Console.WriteLine($"{all} swings, {broken} broken off"); foreach (var (what, times) in worst.OrderByDescending(w => w.Value)) Console.WriteLine($"  {times,6} {what}");
return broken == 0 ? 0 : 1;

// Eight seconds of one rhythm. It goes into the air, or at a foe the knight is locked on: a post that no blow moves, a man who reels
// and breaks but never strikes, or one who fights back. A swing is done when its last cut has run out. Only what the knight does
// himself counts as breaking off, and neither a hit he takes nor a blade that stops his.
// A light swing that grows into a heavy one under the same press goes on and is not broken off.
List<(string What, bool Broken)> Mash(int every, int held, string way, string foe, TextWriter? tell)
{
    var level = new Level([new Field()]); level.Reset(); var world = new World(level) { Hero = new("hero", new(0, 0, 3), MathF.PI, Swordsman.Kind with { Stamina = 9999, StaminaBack = 9999 }) };
    var body = Sheet.Kinds["ilie"]() with { Health = 1e6f, Flasks = 0 }; if (foe == "post") body = body with { Stance = 1e6f };
    if (foe != "nobody") world.Foes.Add(new("foe", new(0, 0, 1), 0, body) { Mind = foe == "fighter" ? new Bot(.5f, (uint)(every * 61 + held)) : null });
    var player = new Player(); var hero = world.Hero; var swings = new List<(string, bool)>(); Move? was = null; float at = 0; var before = PlayerButtons.None; bool stopped = false;
    for (int t = 0; t < 480; t++)
    {
        // E and the trigger lean, and the mouse fires. "Both" goes from one to the other.
        bool down = t % every < held, leans = down && (way == "heavy" || way == "both" && t / every % 2 == 1);
        var now = (down && !leans ? PlayerButtons.Fire : 0) | way switch { "sprint" => PlayerButtons.Sprint, "guard" => PlayerButtons.Aim, _ => 0 };
        world.Advance(player.Read(world, new(MoveY: way is "run" or "sprint" ? 1 : 0, Lean: leans ? 1 : t == 2 && foe != "nobody" ? -1 : 0, Held: now, Pressed: now & ~before, Released: before & ~now), MathF.PI)); before = now;
        var move = hero.Doing == Doing.Moving ? hero.Motion : null; bool grows = move?.Name == "heavy" && was?.Name == "cut1" && hero.At > at, begins = !grows && (move != was || move != null && hero.At < at);
        if (grows) tell?.WriteLine($"{t,4} cut1 at {at:0} grows into heavy");
        if (begins && was is { Cuts.Length: > 0 }) { bool cut = at <= was.Cuts[^1].To && !stopped && (hero.Doing is Doing.Moving or Doing.Free); swings.Add(($"{way} {foe}: {was.Name} at {at:0} of {was.Free} by {move?.Name ?? "nothing"}", cut)); tell?.WriteLine($"{t,4} {(cut ? "BROKEN " : "")}{swings[^1].Item1}"); }
        if (begins) stopped = false; stopped |= world.Cues.Any(c => c.Name is "clang" or "clash" or "parry" or "hit" && c.Who == "hero"); (was, at) = (move, hero.At);
    }
    return swings;
}

/// <summary>Nothing but ground.</summary>
sealed class Field : Place
{
    public override void Lay(Level level) => level.Box(-200, 200, -1, 0, -200, 200);
    public override void Draw(Mantis.Rendering.Scene scene, World world, in Sight sight) { }
}
