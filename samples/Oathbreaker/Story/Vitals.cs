namespace MantisProject;

/// <summary>What the interface shows of a body. The only place in this folder that knows how the fight counts.</summary>
/// <param name="Stance">How far the body is out of balance. At the most it breaks open.</param>
internal readonly record struct Vitals(float Health, float HealthMost, float Stamina, float StaminaMost, float Stance, float StanceMost, int Flasks, int FlasksMost)
{
    public static Vitals Of(Fighter f) => new(f.Health, f.HealthMost, f.Stamina, f.StaminaMost, f.StanceMost - f.Stance, f.StanceMost, f.Flasks, f.FlasksMost);
    public static void Fill(Fighter f) => f.Restore();
}

/// <summary>
/// The gauges as they are drawn. They follow the numbers with weight: health lost stays behind for a moment, and what
/// is full and still fades away. They move in ticks so that a replay shows the same picture.
/// </summary>
internal sealed class Gauges
{
    public float Health, HealthLost, Stamina, Stance, Shown, FoeHealth, FoeLost, FoeStance, FoeShown, Hurt;
    public Fighter? Foe { get; private set; }
    private int _calm, _lostHold, _foeHold, _foeCalm;
    private float _last, _foeLast;

    public void Reset(Fighter hero)
    {
        var v = Vitals.Of(hero); Health = HealthLost = _last = v.Health / v.HealthMost; Stamina = 1; (Stance, Shown, FoeShown, Hurt) = (0, 0, 0, 0); (Foe, _calm) = (null, 999);
    }

    public void Tick(World world)
    {
        var v = Vitals.Of(world.Hero); float health = Math.Clamp(v.Health / v.HealthMost, 0, 1), stamina = Math.Clamp(v.Stamina / v.StaminaMost, 0, 1);
        if (health < _last - .001f) { _lostHold = 42; Hurt = Math.Min(1, Hurt + .35f + 1.6f * (_last - health)); }
        _last = health; Health += (health - Health) * .35f; Stamina += (stamina - Stamina) * .4f; Stance += (Math.Clamp(v.Stance / v.StanceMost, 0, 1) - Stance) * .3f; Hurt *= .955f;
        if (_lostHold > 0) _lostHold--; else HealthLost += (Health - HealthLost) * .09f; HealthLost = Math.Max(HealthLost, Health);
        var foe = Watch(world); bool near = foe != null || world.Foes.Any(f => f.Alive && f.Mind != null && System.Numerics.Vector3.Distance(f.Feet, world.Hero.Feet) < 12);
        _calm = near || stamina < .98f || health < .98f || Stance > .02f ? 0 : _calm + 1; Shown += ((_calm < 150 ? 1 : 0) - Shown) * .07f;
        if (foe != null && foe != Foe) { Foe = foe; var n = Vitals.Of(foe); FoeHealth = FoeLost = _foeLast = n.Health / n.HealthMost; FoeStance = 0; }
        if (foe != null) _foeCalm = 0; else _foeCalm++;
        FoeShown += ((_foeCalm < 70 && Foe != null ? 1 : 0) - FoeShown) * .08f;
        if (Foe == null) return;
        var w = Vitals.Of(Foe); float now = Math.Clamp(w.Health / w.HealthMost, 0, 1);
        if (now < _foeLast - .001f) _foeHold = 42; _foeLast = now; FoeHealth += (now - FoeHealth) * .35f; FoeStance += (Math.Clamp(w.Stance / w.StanceMost, 0, 1) - FoeStance) * .3f;
        if (_foeHold > 0) _foeHold--; else FoeLost += (FoeHealth - FoeLost) * .09f; FoeLost = Math.Max(FoeLost, FoeHealth);
    }

    // Only those with a name get a bar with their name on it.
    private static Fighter? Watch(World world) =>
        world.Foes.Find(f => Script.Names.ContainsKey(f.Id) && f.Alive && System.Numerics.Vector3.Distance(f.Feet, world.Hero.Feet) < 26 && world.Facts.Contains(f.Id == "radu" ? "radu-risen" : f.Id + "-met"));
}
