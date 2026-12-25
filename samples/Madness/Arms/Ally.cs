using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// A friend who fights beside the player: he looks for the closest foe, aims, shoots, loads and steps back. A foe can take him, and then somebody has
/// to help him within a few seconds. The kinds draw <see cref="Doing"/> and <see cref="Aim"/>.
/// </summary>
internal sealed class Ally(Being me, Weapon weapon, int rounds)
{
    public Weapon Weapon { get; } = weapon;
    public int In { get; private set; } = Math.Min(rounds, weapon.Holds);
    public int Spare { get; private set; } = Math.Max(0, rounds - weapon.Holds);
    /// <summary>The foe that has him.</summary>
    public Fighter? Held { get; private set; }
    /// <summary>"aim", "load", "held", "back", "empty" or "ready", and ticks since it began.</summary>
    public string Doing { get; private set; } = "ready";
    public int Since { get; private set; }
    /// <summary>What he aims at.</summary>
    public Vector3? Aim { get; private set; }
    /// <summary>How good he is, from 0 to 1. A shaken man is worse.</summary>
    public float Skill { get; set; } = .45f;
    /// <summary>He stays within some metres of this place, or of the player.</summary>
    public (Vector3 At, float Reach)? Post { get; set; }
    private CharacterCapsule? _body; private static readonly RigidFilter Still = new() { Dynamic = false };
    private void Do(string what) { if (Doing != what) (Doing, Since) = (what, 0); }

    public void Give(int more) => Spare += more;
    public void Take(World world, Fighter by) { Held = by; Do("held"); world.Say("taken", me.Head, who: me.Id, what: by.Me.Id); }
    public void Drop(World world) { if (Held == null) return; Held = null; _body = null; me.Put(world.Level.Floor(me.Feet), me.Yaw); Do("ready"); if (!me.Dead) world.Say("freed", me.Head, who: me.Id); }

    /// <summary>Fight for one tick. Returns false when there is nobody to fight, so that he goes on with his orders.</summary>
    public bool Tick(World world)
    {
        Since++; if (Held != null) { if (Held.Holds != me) Drop(world); return true; }
        Being? foe = null; float near = MathF.Min(30, world.Fray.View * 1.15f); foreach (var being in world.Beings) if (being.Foe && !being.Dead && !being.Fight.Hides && being.Fight is not { Beaten: true, Wish: not null }) { var to = being.Feet - me.Feet; to.Y = 0; float far = Length(to); if (far < near && world.Level.Sees(me.Head, being.Feet + new Vector3(0, being.Tall * .7f, 0))) (foe, near) = (being, far); }
        if (foe == null) { Aim = null; if (Doing != "load") { if (In < Weapon.Holds && Spare > 0) Do("load"); else { Do("ready"); _body = null; return false; } } }
        else { Aim = foe.Feet + new Vector3(0, foe.Tall * .75f, 0); me.Look(foe.Feet - me.Feet, .14); if (Doing is "ready" or "back") Do(In > 0 ? "aim" : Spare > 0 ? "load" : "empty"); }
        if (Doing == "load") { if (Since % 26 == 0) world.Say("round", me.Head, who: me.Id, what: Weapon.Id); if (Since == 1) world.Say("load", me.Head, who: me.Id, what: Weapon.Id); if (Since > Weapon.Load * 75) { int more = Math.Min(Weapon.Holds - In, Spare); In += more; Spare -= more; Do("ready"); } }
        if (Doing == "aim" && foe != null && Since > (Weapon == Weapon.Rifle ? 100 : 62)) Shoot(world, foe, near);
        // Away from whoever comes close, and never far from the others.
        // He has walked on since the last fight, so his body is not where it was.
        if (_body != null && Length(_body.Feet - me.Feet) > .6f) _body = null; _body ??= new(world.Level.Rigid, me.Feet + new Vector3(0, .02f, 0), Hero.Body); var way = Vector3.Zero; if (foe != null && near < 5) { way = me.Feet - foe.Feet; way.Y = 0; way = Scale(way, 1 / MathF.Max(.1f, near)); }
        var home = Post ?? (world.Hero.Feet, 5); var back = home.At - me.Feet; back.Y = 0; float off = Length(back); if (off > home.Reach) way += Scale(back, 1.2f / off); float n = Length(way); if (n > 1) way = Scale(way, 1 / n);
        var side = me.Feet - world.Hero.Feet; side.Y = 0; float close = Length(side); if (close is < 1.1f and > .01f) way += Scale(side, .8f / close); var before = _body.Feet; _body.Move(new(new(way.X * 1.7f, way.Z * 1.7f))); var moved = _body.Feet - before; moved.Y = 0; me.Step(_body.Feet, Length(moved) / World.Dt); return true;
    }

    private void Shoot(World world, Being foe, float far)
    {
        // He never shoots past the player's ear.
        var from = me.Feet + new Vector3(0, 1.45f, 0); var way = Aim!.Value - from; way = Scale(way, 1 / Length(way)); if (Fray.Near(world.Hero.Eye - new Vector3(0, .4f, 0), from + Scale(way, .3f), from + Scale(way, far)) < .7f) { Since -= 12; return; }
        Since = 0; In--; float stray = (1.05f - Skill) * .11f; var off = world.Fray.Dice.InSphere() * stray; way += off; way = Scale(way, 1 / Length(way)); world.Say("shot", from + Scale(way, .5f), way, 1, me.Id, Weapon.Id); world.Strike(new(from, way, Weapon.Harm, Weapon.Kind, me.Id) { Weight = Weapon.Weight * .8f }, Weapon.Reach); Do("ready");
    }
}
