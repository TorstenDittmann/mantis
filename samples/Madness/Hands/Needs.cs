using System.Numerics;

namespace MantisProject;

/// <summary>What the player has to watch: life, warmth, breath, fingers, the battery of the torch and paper. Each from 0 to 1, except paper. They show in the picture, in the sound and in the hands, and never as bars.</summary>
internal sealed class Needs
{
    /// <summary>What is left of the player's life. It comes back slowly when nothing has hurt the player for a while.</summary>
    public float Life { get; private set; } = 1;
    private int _hurt;
    public void Mend(float much) => Life = MathF.Min(1, Life + much);
    public void Wound(float harm) { Life -= harm; _hurt = 360; }
    /// <summary>The warmth of the body. Moving keeps it up, wind and standing still take it, a fire or a tent gives it back.</summary>
    public float Warmth { get; set; } = 1;
    public float Breath { get; set; } = 1;
    public float Battery { get; set; } = 1;
    /// <summary>The warmth of the fingers. Bare hands lose it in a minute or two, and faster in the wind.</summary>
    public float Fingers { get; set; } = 1;
    /// <summary>How well the fingers work, from 0 to 1: a mitt is clumsy, a bare warm hand is quick, and a frozen one is worse than the mitt.</summary>
    public float Nimble { get; private set; } = .5f;
    /// <summary>Handfuls of torn paper left to mark the way with.</summary>
    public int Paper { get; set; }
    /// <summary>Degrees Celsius on the skin, with the wind.</summary>
    public float Feels { get; private set; }
    /// <summary>Beats of the heart in a second.</summary>
    public float Heart { get; private set; } = 1.2f;

    /// <summary>The heart beats in this tick.</summary>
    public bool Beats { get; private set; }
    private float _round, _wasRound; private Vector3 _eyes, _wasEyes;
    /// <summary>What the body does to the sight: frozen, hurt and out of breath from 0 to 1, and the last beat of the heart, which fades.</summary>
    public Vector4 Eyes(float blend)
    {
        var at = Vector3.Lerp(_wasEyes, _eyes, blend); float t = _wasRound + (_round < _wasRound ? _round + 1 - _wasRound : _round - _wasRound) * blend; t -= MathF.Floor(t);
        // Two knocks, the second one weaker.
        float Knock(float since) => since < 0 ? 0 : MathF.Exp(-since * 9) * MathF.Min(1, since * 30); return new(at, MathF.Min(1, 1.35f * Knock(t) + .8f * Knock(t - .28f)));
    }

    public void Reset() => (Warmth, Breath, Life, Fingers, _hurt, Heart) = (1, 1, 1, 1, 0, 1.2f);
    /// <summary>A fire, a stove or a warm stone next to the player, for this tick.</summary>
    /// <param name="heat">1 is a stove at arm's length.</param>
    public void Warm(float heat) { Warmth = MathF.Min(1, Warmth + heat * World.Dt / 12); Fingers = MathF.Min(1, Fingers + heat * World.Dt / 6); }

    public void Tick(World world)
    {
        var hero = world.Hero; bool runs = hero.Speed > 3 && !hero.Slides; float wet = world.Level.Toys.Wet(hero.Feet); Breath = Math.Clamp(Breath + (runs ? -1 / 16f : 1 / 9f * (.5f + .5f * Warmth)) * World.Dt, 0, 1);
        if (_hurt > 0) _hurt--; else Life = MathF.Min(1, Life + World.Dt / 12);
        if (hero.Lit) Battery = MathF.Max(0, Battery - World.Dt / 900);
        var room = world.Level.Room(hero.Feet); var air = world.Air.Wind; float wind = MathF.Sqrt(air.X * air.X + air.Y * air.Y) * (1 - (room?.Shelter ?? 0)) * (hero.Posture == Posture.Stand ? 1 : .6f); Feels = world.Air.Cold + (room?.Warmer ?? 0) - 1.3f * wind; if (wet > .1f) Feels = MathF.Min(Feels, -30 - 50 * wet);
        // From -30 on the furs are not enough for somebody who stands still. Work and walking make up for it up to about -60.
        float cold = Math.Clamp((-30 - Feels) / 40, 0, 1.6f), work = Math.Clamp(hero.Speed / 2, 0, 1) * .8f; float change = cold == 0 ? 1 / 45f : -(cold - work) / 150; if (change > 0 && cold > 0) change = Warmth < .7f ? change * .6f : 0; Warmth = Math.Clamp(Warmth + change * World.Dt, 0, 1);
        if (Warmth <= 0) { Life -= World.Dt / 40; _hurt = Math.Max(_hurt, 60); if (Life <= 0) world.Lose("froze"); }
        float bare = Math.Clamp((-Feels - 2) / 60, 0, 1.2f); Fingers = Math.Clamp(Fingers + (hero.Bare ? -bare / 55 : (.5f + .5f * Warmth) / 22) * World.Dt, 0, 1); Nimble = hero.Bare ? .1f + .9f * MathF.Min(1, Fingers * 1.8f) : .5f * (.6f + .4f * MathF.Min(1, Fingers * 2));
        float shake = MathF.Max(MathF.Max(Math.Clamp(.45f - Warmth, 0, 1) * 2, hero.Bare ? Math.Clamp(.4f - Fingers, 0, 1) * 2 : 0), MathF.Max(Math.Clamp(.5f - Life, 0, 1) * 1.6f, Math.Clamp(.3f - Breath, 0, 1) * 2)); hero.Shake += (MathF.Min(1, shake) - hero.Shake) * .03f;
        float beats = 1.15f + 1.1f * (1 - Breath) + .7f * (1 - Life) + .7f * world.Score.Press * (world.Score.Theme is "fight" or "danger" or "dread" ? 1 : 0); Heart += (beats - Heart) * .01f;
        _wasRound = _round; _round += Heart * World.Dt; Beats = _round >= 1; if (Beats) _round -= 1;
        float Ease(float x) => x * x * (3 - 2 * x); _wasEyes = _eyes; var goal = new Vector3(Ease(Math.Clamp((.62f - Warmth) / .55f, 0, 1)), Ease(Math.Clamp((.92f - Life) / .85f, 0, 1)), Ease(Math.Clamp((.34f - Breath) / .34f, 0, 1))); _eyes += (goal - _eyes) * new Vector3(.03f, goal.Y > _eyes.Y ? .3f : .04f, .05f); if (world.Cut) _wasEyes = _eyes = goal;
    }
}
