using System.Numerics;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// The two motors of a gamepad. They follow the cues: blows, shots, steps under a load, ice that breaks far away, and the heart when little life is left.
/// A new shake replaces the last one, so of everything in a tick only the strongest counts, and a weak one never cuts off a strong one.
/// </summary>
internal sealed class Motors
{
    // Strong is the low hum of the big motor, weak the buzz of the small one. Far is how many metres away it can be felt, and 0 is for the hands alone.
    private readonly record struct Shake(float Strong, float Weak, int Long, float Far = 0);
    private static readonly Dictionary<string, Shake> Known = new()
    {
        ["wound"] = new(.85f, .5f, 220), ["shot"] = new(.9f, .7f, 130), ["recoil"] = new(.5f, .6f, 90), ["impact"] = new(.55f, .3f, 90), ["parry"] = new(.6f, .8f, 110), ["grabbed"] = new(.8f, .6f, 300), ["shove"] = new(.4f, .2f, 90),
        ["land"] = new(.55f, .15f, 110), ["stumble"] = new(.5f, .3f, 160), ["bump"] = new(.4f, .2f, 80), ["slam"] = new(.6f, .2f, 140, 6), ["crash"] = new(1, .6f, 420, 30), ["collapse"] = new(.9f, .5f, 500, 45), ["calve"] = new(.7f, .3f, 600, 90), ["quake"] = new(.9f, .6f, 700, 60),
        ["blast"] = new(1, .8f, 420, 60), ["burst"] = new(.6f, .4f, 160, 10), ["shatter"] = new(.4f, .5f, 140, 8), ["crack"] = new(.35f, .55f, 120, 25), ["breach"] = new(.9f, .4f, 400, 25), ["roar"] = new(.6f, .5f, 700, 25), ["thud"] = new(.5f, .1f, 100, 8), ["gong"] = new(.4f, .1f, 500, 20),
        ["haul"] = new(.35f, .15f, 140), ["heave"] = new(.25f, .05f, 160), ["slip"] = new(.2f, .5f, 180), ["grip"] = new(.1f, .3f, 50), ["bite"] = new(.4f, .6f, 80), ["drill"] = new(.55f, .7f, 90), ["chip"] = new(.3f, .5f, 60), ["saw"] = new(.1f, .35f, 90), ["cut"] = new(0, .3f, 60), ["strain"] = new(.15f, .3f, 160),
        ["throw"] = new(.3f, .1f, 90), ["lift"] = new(.25f, .05f, 120), ["pump"] = new(.1f, .25f, 60), ["oar"] = new(.35f, .1f, 200), ["whip"] = new(.1f, .5f, 50), ["scrape"] = new(.3f, .4f, 120), ["gust"] = new(.15f, .25f, 500), ["jump"] = new(.15f, .1f, 60), ["mantle"] = new(.3f, .2f, 140), ["load"] = new(.1f, .3f, 60), ["empty"] = new(0, .3f, 40),
        // In the plane, through the wheel and the seat.
        ["touch"] = new(.75f, .25f, 160), ["ski"] = new(.9f, .7f, 260), ["shudder"] = new(.25f, .55f, 110), ["stall"] = new(.6f, .5f, 260), ["ice-off"] = new(.35f, .6f, 130), ["engine-start"] = new(.6f, .35f, 380), ["engine-cough"] = new(.35f, .2f, 150), ["engine-fail"] = new(.5f, .3f, 320), ["engine-off"] = new(.4f, .1f, 420), ["cable"] = new(.5f, .7f, 140), ["cling"] = new(.8f, .5f, 320, 14), ["rub"] = new(0, .2f, 60),
    };
    /// <summary>The shake that starts in this tick, or null.</summary>
    public Rumble? Now { get; private set; }
    private float _level; private int _left;

    public void Tick(World world)
    {
        Now = null; if (_left > 0) _left--; else _level = 0; float power = world.Settings.Rumble; if (power <= 0) return; Shake best = default; float most = 0;
        foreach (var cue in world.Cues)
        {
            if (!Known.TryGetValue(cue.Name, out var shake)) continue; float near = 1; if (shake.Far > 0) near = 1 - Vector3.Distance(cue.At, world.Hero.Eye) / shake.Far; else if (cue.Who is not ("hero" or "plane") && Vector3.Distance(cue.At, world.Hero.Eye) > 1.6f) continue;
            float much = near * Math.Clamp(cue.Strength, .35f, 1.25f); if (much > .05f) Take(shake with { Strong = shake.Strong * much, Weak = shake.Weak * much });
        }
        if (world.Needs.Beats && world.Needs.Life < .45f) Take(new(.30f * (1 - world.Needs.Life), 0, 70));
        if (most <= _level) return; (_level, _left) = (most, best.Long * 60 / 1000); Now = new(Math.Clamp(best.Strong * power, 0, 1), Math.Clamp(best.Weak * power, 0, 1), best.Long);
        void Take(Shake s) { float level = MathF.Max(s.Strong, s.Weak * .7f); if (level > most) (most, best) = (level, s); }
    }
}
