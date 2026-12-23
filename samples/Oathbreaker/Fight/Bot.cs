using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A sparring partner that plays with a given skill from 0 to 1. It sees a foe as late as a person does, presses a little too
/// early or too late, and only ever returns an <see cref="Intent"/>. It plays the knight in test fights and stands in for a foe.
/// </summary>
internal sealed class Bot(float skill, uint seed) : IMind
{
    private uint _state = seed * 2654435761u + 77; private Fighter? _seen; private Move? _reading; private int _answerAt = -1, _wait = 40, _guardFor, _chain, _away; private Answer _answer; private float _circle = 1;
    private enum Answer : byte { None, Parry, Dodge, Block }

    /// <summary>Whom it takes notice of. Everybody, unless this says otherwise.</summary>
    public Func<Fighter, bool> Heeds { get; init; } = _ => true;

    public float Next() { _state ^= _state << 13; _state ^= _state >> 17; _state ^= _state << 5; return (_state & 0xffffff) / 16777216f; }
    private float Bell() => Next() + Next() + Next() - 1.5f;

    public Intent Think(Fighter self, World world)
    {
        var foe = self == world.Hero ? world.Foes.Where(f => f.Alive && Heeds(f)).MinBy(f => Vector3.DistanceSquared(f.Feet, self.Feet)) : world.Hero;
        if (foe is not { Alive: true }) return default;
        self.Target = foe; if (_seen != foe) (_seen, _reading) = (foe, null);
        var to = foe.Feet - self.Feet; float far = new Vector2(to.X, to.Z).Length(); var way = far > .01f ? new Vector2(to.X, to.Z) / far : Vector2.UnitY; var side = new Vector2(way.Y, -way.X); var will = new Intent(Face: foe.Middle, Pace: Pace.Run);
        if (_wait > 0) _wait--; if (_guardFor > 0) _guardFor--; if (_away > 0) _away--;

        // Read the foe's blow once, some ticks after it began, and settle on an answer.
        int late = (int)float.Lerp(20, 9, skill);
        if (foe.Doing == Doing.Moving && foe.Motion is { Cuts.Length: > 0 } move && far < 4.2f && (_reading != move || foe.At < 2) && foe.At >= Math.Min(late, move.Cuts[0].From - 3))
        {
            _reading = move; int left = move.Cuts[0].From - (int)foe.At; var cut = move.Cuts[0]; float dice = Next(); bool wall = (cut.Traits & Traits.NoBlock) != 0, sly = (cut.Traits & Traits.NoParry) != 0;
            _answer = dice > .35f + .62f * skill ? Answer.None : !wall && !sly && self.Kind.ParryFor > 0 && Next() < .15f + .45f * skill ? Answer.Parry : !wall && Next() < .4f ? Answer.Block : Answer.Dodge;
            _answerAt = world.Tick + Math.Max(0, left - (_answer switch { Answer.Parry => 3, Answer.Dodge => 5, _ => 8 }) + (int)Round(Bell() * float.Lerp(11, 2.5f, skill)));
        }
        if (foe.Motion == null) _reading = null;
        if (_answer != Answer.None && world.Tick >= _answerAt)
        {
            var answer = _answer; _answer = Answer.None;
            if (answer == Answer.Dodge) return will with { Act = Act.Dodge, Move = Next() < .5f ? side * _circle : -way };
            _guardFor = answer == Answer.Parry ? 14 : 34;
        }
        if (self.Answers && far < 2.6f && foe.Alive && self.Stamina > 20 && Next() < .04f + .16f * skill) { _guardFor = 0; return will with { Act = Act.Heavy }; }
        if (_guardFor > 0) return will with { Guard = true, Move = far > 3 ? way * .5f : default };

        if (self.Doing is Doing.Reeling or Doing.Broken or Doing.Caught) { _wait = Math.Max(_wait, (int)(12 * (1 - skill))); return will; }
        // Make room for a flask when it goes badly, the sooner the wiser.
        if (self.Health < self.HealthMost * float.Lerp(.25f, .45f, skill) && self.Flasks > 0)
        {
            if (far > 3.8f || foe.Doing is Doing.Broken || foe.Doing == Doing.Reeling && far > 2.4f) { if (self.Doing == Doing.Free) return will with { Act = Act.Heal, Move = -way }; }
            else if (_away == 0 && Next() < .02f + .05f * skill) _away = 55;
        }
        if (_away > 0) return self.Doing == Doing.Free ? will with { Move = -way, Pace = Pace.Sprint, Face = null } : will;
        if (foe.Open) return far < 2 ? will with { Act = Act.Light } : will with { Move = way, Pace = Pace.Sprint };

        bool tired = self.Stamina < self.StaminaMost * float.Lerp(.05f, .34f, skill), reels = foe.Doing is Doing.Reeling, spent = foe.Motion is { } m && (m.Cuts.Length > 0 && foe.At > m.Cuts[^1].To || m.Sip.At > 0), chance = reels || spent;
        if (self.Motion is { Cuts.Length: > 0 } mine)
        {
            // Follow up while it works. The careful one stops when the foe is ready again.
            if (self.At >= mine.Next - 6 && _chain > 0 && !tired && (chance || Next() > skill * .8f)) { _chain--; return will with { Act = Next() < .16f ? Act.Heavy : Act.Light }; }
            return will with { Move = way * .5f };
        }
        if (far < 2.6f && !tired && (_wait == 0 || chance && Next() < .05f + .3f * skill))
        {
            _wait = (int)(float.Lerp(70, 95, skill) * (.6f + .8f * Next())); _chain = (int)(Next() * 3.2f); if (Next() < .3f) _circle = -_circle; float pick = Next();
            // A foe with its arm flung open has time for a heavy blow.
            if (foe.Doing == Doing.Reeling && foe.Since < 12 && Next() < skill * .7f && foe.Stance < foe.StanceMost * .7f) return will with { Act = Act.Heavy };
            return pick < .13f ? will with { Act = Act.Bash } : pick < .28f ? will with { Act = Act.Heavy } : will with { Act = Act.Light };
        }
        float want = tired ? 3.6f : _wait > 12 ? float.Lerp(2.3f, 2.9f, skill) : 2.0f; var step = way * Math.Clamp((far - want) * 1.4f, -1, 1) + side * (_circle * .55f); if (step.LengthSquared() > 1) step = Vector2.Normalize(step);
        return will with { Move = step, Pace = far > 7 ? Pace.Sprint : far > 3.4f ? Pace.Run : Pace.Walk };
    }
}
