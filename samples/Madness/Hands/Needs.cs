namespace MantisProject;

/// <summary>What the player has to watch: life, warmth, breath, the battery of the torch and paper. Each from 0 to 1, except paper. Hands makes them count.</summary>
internal sealed class Needs
{
    /// <summary>What is left of the player's life. It comes back slowly when nothing has hurt the player for a while.</summary>
    public float Life { get; private set; } = 1;
    private int _hurt;
    public void Mend(float much) => Life = MathF.Min(1, Life + much);
    public void Wound(float harm) { Life -= harm; _hurt = 360; }
    public float Warmth { get; set; } = 1;
    public float Breath { get; set; } = 1;
    public float Battery { get; set; } = 1;
    /// <summary>Handfuls of torn paper left to mark the way with.</summary>
    public int Paper { get; set; }

    public void Reset() => (Warmth, Breath, Life, _hurt) = (1, 1, 1, 0);

    public void Tick(World world)
    {
        bool runs = world.Hero.Speed > 3; Breath = Math.Clamp(Breath + (runs ? -1 / 14f : 1 / 9f) * World.Dt, 0, 1);
        if (_hurt > 0) _hurt--; else Life = MathF.Min(1, Life + World.Dt / 12);
        if (world.Hero.Lit) Battery = MathF.Max(0, Battery - World.Dt / 900);
    }
}
