using System.Numerics;
using MantisProject.Blade;
using MantisProject.Pass;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The guard of the hall. Their lord stopped in the middle of an order, and now and then he gives it again. Then those in the ice take one step, all together, and whoever does not stand as still as they do is somebody who does not belong to them.
/// The sun and a fire take the ice off them, and then they do not hear him any more.
/// </summary>
internal sealed class LordGuards
{
    /// <summary>How long the spears take to come down, how long the step lasts, and how long somebody who has been seen has before the spear is there.</summary>
    public const int Warns = 78, Steps = 66, Comes = 46; private const int Jerk = 5, Grace = 14; private const float Spear = 2.95f;
    private sealed class Man { public Vector3 Feet, Was, Ahead, To; public int Drill, Drilled, Seen = -1, Sun; public bool Rests, Struck; }
    private readonly Man[] _men = [.. Castle.Watch.Select(p => { var at = Castle.Hall + p; var man = new Man { Feet = at, Was = at, To = at, Ahead = new(p.X < 0 ? 1 : -1, 0, 0) }; return man; })];
    private readonly ProjectGame _w; private Vector3 _you; private int _age;
    /// <summary>Ticks since the order. Below zero nobody has given one.</summary>
    public int Since { get; private set; } = -1;
    /// <summary>For the tests.</summary>
    public int Orders, Caught, Pierced; public int Awake => _men.Count(m => !m.Rests);
    public LordGuards(ProjectGame w) { _w = w; _you = w.Hunter.Feet; }

    /// <summary>Whether now is the moment in which nobody may move.</summary>
    public bool Watches => Since is >= Warns and < Warns + Steps;
    /// <summary>Ticks until a spear is there, for whoever has been seen.</summary>
    public int Soon { get { int best = -1; foreach (var m in _men) if (m.Seen >= 0 && !m.Struck) best = best < 0 ? Comes - m.Seen : Math.Min(best, Comes - m.Seen); return best; } }
    public bool Over => Since < 0;
    public void Order() { Since = 0; Orders++; foreach (var m in _men) { m.Seen = -1; m.Struck = false; } }

    /// <summary>The sun on him, or a fire beside him: then he is only wet.</summary>
    private void Warms(Man m, bool sun)
    {
        if (m.Rests) return; bool warm = sun && Castle.Falls(m.Feet + new Vector3(0, 1.2f, 0)); string fires = _w.Fact("castle.fires"); for (int i = 0; i < Castle.Basins.Length && !warm; i++) warm = fires.Contains((char)('a' + i)) && Far(Castle.Hall + Castle.Basins[i], m.Feet) < 2.1f;
        if (!warm) { m.Sun = Math.Max(0, m.Sun - 1); return; } if (m.Sun++ % 60 == 0) _w.Cue("hiss", m.Feet + new Vector3(0, 1.3f, 0), .35f); if (m.Sun < 90) return;
        m.Rests = true; m.Seen = -1; m.Drill = 1; _w.Cue("ice-crack", m.Feet, .8f); _w.Once("One of them has thawed. He does not hear the order any more.", 280);
    }

    public void Tick(Lord lord, bool sun)
    {
        _age++; var h = _w.Hunter; float moved = Length(Flat(h.Feet - _you)); _you = h.Feet; foreach (var m in _men) { m.Was = m.Feet; m.Drilled++; Warms(m, sun && lord.Hostile); }
        if (Since >= 0)
        {
            Since++; int t = Since - Warns; if (Since is 20 or 40 or 60) { _w.Cue("guard-spears", Castle.Hall + new Vector3(Since == 40 ? 4 : -4, 1.5f, 0), 1); foreach (var m in _men) if (!m.Rests && m.Drill < 2) (m.Drill, m.Drilled) = (Math.Min(2, Since / 20), 0); }
            if (t == 0) { _w.Cue("guard-step", Castle.Hall, 1); _w.Quake(Castle.Hall, .35f); foreach (var m in _men) if (!m.Rests) { var p = m.Feet - Castle.Hall; m.To = MathF.Abs(p.X) > 3.9f ? m.Feet + Scale(m.Ahead, .80f) : m.Feet; } }
            // One step, in three jerks.
            if (t is >= 0 and < 3 * Jerk * 2) foreach (var m in _men) if (!m.Rests && m.Seen < 0) { if (t == 0) (m.Drill, m.Drilled) = (3, 0); if (t == Jerk * 3) (m.Drill, m.Drilled) = (Orders % 2 == 0 ? 2 : 4, 0); Goes(m, m.To, .045f); }
            // Who moves is not one of them. The nearest two come.
            if (Watches && t > Grace && (moved > .012f || h.Dodging || h.JustSwung) && h.Act is not (Act.Down or Act.Thrown or Act.Held) && !_men.Any(m => m.Seen >= 0))
            {
                bool any = false; foreach (var m in _men.Where(m => !m.Rests && Far(m.Feet, h.Feet) < 9.5f).OrderBy(m => Far(m.Feet, h.Feet)).Take(2)) { m.Seen = 0; any = true; } if (any) { Caught++; _w.Cue("guard-sees", _men.First(m => m.Seen == 0).Feet + new Vector3(0, 1.6f, 0), 1); _w.Once("They have seen you move.", 220); }
            }
            if (t > Steps && _men.All(m => m.Seen < 0)) Since = -1;
        }
        foreach (var m in _men) if (m.Seen >= 0) Hunts(m, h);
        // Nobody walks through them.
        foreach (var m in _men) { var o = Flat(h.Feet - m.Feet); float d = Length(o); if (d is > .01f and < .62f && h.Act != Act.Held) h.Shove(Scale(o, MathF.Min(.05f, .62f - d) / d)); }
    }
    private void Goes(Man m, Vector3 to, float speed) { var o = Flat(to - m.Feet); float l = Length(o); if (l < .02f) return; m.Feet = Ground.Walk(m.Feet, Scale(o, MathF.Min(1, speed / l)), .32f); }

    private void Hunts(Man m, Hunter h)
    {
        int t = m.Seen++; var to = Flat(h.Feet - m.Feet); float far = Length(to); if (t < Comes - 6 && far > .05f) m.Ahead = Turn(m.Ahead, Unit(to), .16f);
        if (t < Comes - 12) { if (t % (Jerk + 1) == 0) { (m.Drill, m.Drilled) = (m.Drill == 3 ? t / (Jerk + 1) % 4 == 1 ? 2 : 4 : 3, 0); _w.Cue("armour-step", m.Feet, .6f); } if (far > 2.0f && t % (Jerk + 1) < 4) Goes(m, h.Feet, .20f); }
        if (t == Comes - 12) { (m.Drill, m.Drilled) = (5, 0); _w.Cue("whoosh", m.Feet + new Vector3(0, 1.2f, 0), .9f); }
        if (t == Comes)
        {
            (m.Drill, m.Drilled) = (6, 0); m.Struck = true; float side = MathF.Abs(Dot(to, Right(m.Ahead))); if (far < Spear && side < .55f && Dot(to, m.Ahead) > 0) { var a = h.Struck(7, m.Feet, true, "order.spear"); if (a == Answer.Parried) { _w.Cue("ice-chip", h.Eyes, 1.2f); _w.Once("The shaft is only ice, too.", 200); } else if (a != Answer.Miss) Pierced++; }
        }
        if (t > Comes + 34) { m.Seen = -1; (m.Drill, m.Drilled) = (2, 0); }
    }

    public void Draw(Canvas canvas)
    {
        for (int i = 0; i < _men.Length; i++)
        {
            var m = _men[i]; var at = canvas.Between(m.Was, m.Feet); if (m.Rests) at.Y += 0; float turn = MathF.Atan2(m.Ahead.X, m.Ahead.Z); // The ice cracks as he moves, and he trembles for a moment.
            float shakes = MathF.Exp(-(m.Drilled + canvas.Blend) * .5f) * .02f * MathF.Sin((m.Drilled + canvas.Blend) * 2.4f + i); Castle.Guard(m.Drill, i is 2 or 5).Draw(canvas, Matrix4x4.CreateScale(1.22f) * Matrix4x4.CreateRotationY(turn + shakes) * Matrix4x4.CreateTranslation(at), moves: true, copy: i);
            // What little the ice gives back. It grows while he gives the order, and turns red in him who has seen somebody.
            float heard = Since < 0 ? 0 : Math.Clamp((Since + canvas.Blend) / Warns, 0, 1) * Math.Clamp((Warns + Steps - Since) / 20f, 0, 1); var cold = m.Rests ? new Vector3(.34f, .40f, .42f) * .5f : m.Seen >= 0 ? new Vector3(1, .16f, .08f) * 3.2f : new Vector3(.30f, .78f, 1) * (.8f + 2.0f * heard);
            canvas.Lights.Add(Mantis.Rendering.LocalLight.Point(at + new Vector3(m.Ahead.X, 0, m.Ahead.Z) * .85f + new Vector3(0, 1.75f, .35f), cold, 2.7f, false) with { Scatter = 0, Falloff = 1.2f });
        }
    }
}
