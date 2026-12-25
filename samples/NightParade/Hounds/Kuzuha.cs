using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// The first face of the vixen. A woman with a lantern stands on the snowy road at night. "The road is gone. Walk where I walk." She is friendly, and she leads whoever follows her along the
/// path to the lake and out on it. Three things say what she is, and nobody points at them: behind her runs one line of small prints, her breath stands at the height of your knee, and the
/// prints of those who walked beside her stop, one after the other.
/// </summary>
internal sealed class Kuzuha
{
    private static readonly ConditionalWeakTable<ProjectGame, Kuzuha> Games = [];
    public static Kuzuha Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    internal enum Does { Away, Stands, Leads, Waits, Turns, Gone }
    public Does Now { get; private set; } public string Ends { get; private set; } = "";
    public Vector3 Feet, Before, Ahead = new(1, 0, 0); private Vector3 _lay, _flees; private List<Vector3> _way = []; private float _s, _pace, _went, _laid; private int _since, _prints, _still, _far, _said, _looks; private string _says = ""; private long _saysAt; private float _twist, _twistWas;
    private readonly FoxMotion _fox = new(5); private FoxSight? _sight; private Vector3 _foxAt, _foxAhead; private int _foxTicks = -1;
    /// <summary>How far she has walked, and how long her way is.</summary>
    public float Along => _s; public float Whole { get; private set; }

    // ---------------------------------------------------------------- the rules

    /// <summary>It is night, one has seen the vixen before, and not only just now.</summary>
    private static bool Ready(ProjectGame w)
    {
        if (w.Fact("fox.first") != "" || w.Fact("fox") == "" || w.Hour is > 5 and < 18.6f || w.Rival != null || w.Running != null) return false;
        return w.Fact("fox.hour") is not { Length: > 0 } at || MathF.Abs(float.Parse(at, System.Globalization.CultureInfo.InvariantCulture) - w.Hour) > 1.2f;
    }
    private const float Leaves = 73;

    public void Tick(ProjectGame w)
    {
        Before = Feet; _twistWas = _twist; Fox(w); if (Now == Does.Gone) { _since++; return; }
        var h = w.Hunter; if (Now == Does.Away) { if (w.Tick % 20 == 0 && Ready(w)) Come(w); return; }
        _since++; _still = Far(h.Feet, h.FeetBefore) < .004f ? _still + 1 : 0; float far = Far(h.Feet, Feet);
        // Steel, or an arrow on the string, while she stands before you: there is nobody in the straw.
        if (Now != Does.Turns && (h.Act == Blade.Act.Cut && far < 18 || h.Bow.Drawn > 30 && far < 26 && Dot(Unit(Feet - h.Eyes), h.Sight) > .9f)) { End(w, "drawn"); return; }
        if (Tarn.Of(w).In == 40) { End(w, "ice"); return; }
        _far = far > 34 ? _far + 1 : 0; if (_far > 500 || far > 90) { End(w, "left"); return; }
        switch (Now)
        {
            case Does.Stands:
                Turn(h.Feet, .06f); Lies(w); if (_since == 210) Say(w, "“You have come far up.”", 150); if (_since == 400) Say(w, "“The road is gone. Walk where I walk.”", 190); if (_since > 560) To(Does.Leads); break;
            case Does.Leads: Leads(w, far); Doubt(w, far); break;
            case Does.Waits:
                // On the ice. She waits where it no longer carries anybody but a fox.
                Turn(h.Feet, .05f); if (_since == 90 && _looks == 0) Say(w, "“Come. It is not far now.”", 170); Doubt(w, far); break;
            case Does.Turns:
                // Her shoulders stay as they are.
                _twist = 2.27f * Smooth(_since / 144f); if (_since == 175) Say(w, "“Somebody small. She had a sling of silk.”", 230); if (_since > 430) End(w, "asked"); break;
        }
        Print(w); if (Now == Does.Gone) return;
        // Your dog comes after you when you go with her, but never past the shore.
        if (Now != Does.Stands && w.Dog.Lies && Far(h.Feet, _lay) > 7) Up(w); bool ice = Tarn.Shore(h.Feet) < .8f && Tarn.Shore(Feet) < 0; var d = w.Dog;
        if (ice && !_calls && d.Mood is not (Dogs.Away or Dogs.Hurt)) { _calls = true; d.Visit(Tarn.Path[^1], Tarn.Middle); } if (_calls && Now != Does.Turns && _since % 170 == 60) w.Cue(_since % 340 == 60 ? "whine" : "bark", d.Feet, .7f);
    }
    private bool _calls;
    /// <summary>She is out on the ice and you stay on the shore. She does not ask twice.</summary>
    private void Doubt(ProjectGame w, float far)
    {
        _looks = Tarn.Shore(Feet) < -2.5f && Tarn.Shore(w.Hunter.Feet) > -1.5f && far < 30 ? _looks + 1 : 0; if (_looks == 420) Say(w, "“Come. It is not far now.”", 170); if (_looks == 900) Say(w, "“You look at the ground.”", 200); if (_looks > 1120) End(w, "read");
    }
    private static float Smooth(float t) => Mantis.Core.Easing.Smooth(Math.Clamp(t, 0, 1));
    private void To(Does now) => (Now, _since) = (now, 0);
    /// <summary>Whether these are her words, for the ear.</summary>
    internal bool Says(string text) => _says == text;
    private void Say(ProjectGame w, string text, int ticks) { (_says, _saysAt) = (text, w.Tick); w.Speak(text, ticks); }
    private void Turn(Vector3 to, float share) { var way = Flat(to - Feet); if (Length(way) < .05f) return; way = Unit(way); if (Dot(way, Ahead) < -.9f) way = Right(Ahead); Ahead = Unit(Mix(Ahead, way, share)); }

    private void Come(ProjectGame w)
    {
        var h = w.Hunter; float along = Vixen.Along(h.Feet); if (along is < 6 or > 92 || Far(h.Feet, Vixen.On(along)) > 7) return;
        bool on = Dot(h.Ahead, Unit(Flat(Vixen.On(along + 2) - Vixen.On(along)))) > 0; float at = Math.Clamp(along + (on ? 15 : -15), 16, Leaves - 2); if (MathF.Abs(at - along) < 9) return;
        _way = []; for (float s = at; s < Leaves; s += 4) _way.Add(Vixen.On(s, .3f)); foreach (var p in Tarn.Path) _way.Add(Ground.On(p)); _way.Add(Ground.On(new(-1158.5f, 0, -304.5f))); _way.Add(Ground.On(Tarn.Middle + new Vector3(-3.5f, 0, .5f)));
        for (int i = 0; i + 1 < _way.Count; i++) Whole += Far(_way[i], _way[i + 1]); Feet = Before = _way[0]; Ahead = Unit(Flat(h.Feet - Feet)); To(Does.Stands);
    }
    private (Vector3 At, Vector3 On) Way(float s)
    {
        for (int i = 0; i + 1 < _way.Count; i++) { var d = Flat(_way[i + 1] - _way[i]); float l = Length(d); if (l < .01f) continue; if (s <= l || i + 2 == _way.Count) return (_way[i] + Scale(d, Math.Clamp(s / l, 0, 1)), Unit(d)); s -= l; } return (_way[^1], Ahead);
    }

    private static readonly (float At, string Says)[] Talk = [(.22f, "“You smell of a warm house.”"), (.50f, "“Do not look down. It makes one dizzy.”"), (.74f, "“They all said that they knew the way.”")];
    private void Leads(ProjectGame w, float far)
    {
        // A little faster when you are close, and she stands still when you fall behind.
        float pace = far > 14 ? 0 : Math.Clamp(1.15f + (8.5f - far) * .28f, .4f, 2.5f); _pace = Mix(_pace, pace, .05f); if (_pace < .06f && pace == 0) { Turn(w.Hunter.Feet, .04f); return; }
        _s += _pace / 60; var (at, on) = Way(_s); Feet = Ground.On(Mix(Feet, at, .2f)); Turn(Way(_s + 1.2f).At, .08f);
        if (_said < Talk.Length && _s > Whole * Talk[_said].At) Say(w, Talk[_said++].Says, 190);
        // Those who came before. Each walked beside her, and not one of them turned round.
        while (_laid < _s + 22 && _laid < Whole) { _laid += .70f; int n = (int)(_laid / .70f); foreach (var (side, until, own) in ((float, float, int)[])[(-1.15f, .46f, 0), (.95f, .68f, 1), (1.75f, .90f, 0)]) if (_laid < Whole * until && _laid > 14) { var (p, way) = Way(_laid + own * .3f); Snowed.Of(w).Foot(w, p + Scale(Right(way), side + .12f * MathF.Sin(_laid * .31f + own * 2)), way, n % 2 == 0, own == 1 ? .86f : 1); } }
        if (_s >= Whole) To(Does.Waits);
    }
    /// <summary>She can wear anybody. She cannot wear a foot.</summary>
    private void Print(ProjectGame w)
    {
        _went += Far(Before, Feet); if (_went <= FoxMotion.Stride) return; _went = 0; var way = Unit(Flat(Feet - Before)); Snowed.Of(w).Paw(w, Feet + Scale(Right(way), _prints++ % 2 == 0 ? -.012f : .012f), way, .088f, .70f);
    }
    /// <summary>Your dog knows it at once.</summary>
    private void Lies(ProjectGame w)
    {
        var d = w.Dog; var h = w.Hunter; if (d.Mood is Dogs.Away or Dogs.Hurt) return; if (_since == 1) { w.Cue("whine", d.Feet, .5f); d.Leave(); } if (_since < 40 || d.Goes != null) return; _lay = Ground.On(h.Feet + Scale(Unit(Flat(Feet - h.Feet)), .55f)); d.Lies = true; d.Visit(_lay, Feet);
    }
    private void Up(ProjectGame w) { if (w.Dog.Lies && w.Dog.Goes is { } at && Far(at, _lay) < .1f) { w.Dog.Lies = false; w.Dog.Leave(); } }

    private void End(ProjectGame w, string how)
    {
        Ends = how; w.Facts["fox.first"] = how; To(Does.Gone); Up(w); if (_calls && how != "ice") w.Dog.Leave(); if (how != "ice") w.Hush(); w.Cue("lamp-out", Feet, .6f); w.Cue("cloth", Feet, .4f);
        // A light that falls into the snow, and something white that is already far away.
        _foxAt = Feet; _flees = Unit(Flat(Feet - w.Hunter.Feet) + Scale(Right(Ahead), .6f)); _foxAhead = _flees; _foxTicks = how == "left" ? -1 : 0;
    }
    private void Fox(ProjectGame w)
    {
        if (_foxTicks < 0) return; if (++_foxTicks > 420) { _foxTicks = -1; return; } if (_foxTicks > 14) { var was = _foxAt; _foxAt = Ground.Walk(_foxAt, Scale(_foxAhead, 7.2f / 60), .16f); if (Far(was, _foxAt) < .05f) _foxAhead = Unit(Mix(_foxAhead, Right(_foxAhead), .3f)); if (_foxTicks % 6 == 0) Snowed.Of(w).Paw(w, _foxAt, _foxAhead, .088f, .70f); }
        _fox.Tick(_foxAt, MathF.Atan2(_foxAhead.X, -_foxAhead.Z), _foxTicks < 14 ? FoxAct.Stands : FoxAct.Goes, _foxTicks, null, 1);
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n.Now is Does.Leads or Does.Waits && n._s > 6) yield return new("fox.ask", n.Feet + new Vector3(0, 1.40f, 0), "Whom do you seek?", g => { var k = Of(g); g.Hush(); k._pace = 0; k.To(Does.Turns); if (k._s < k.Whole) k.Ahead = Unit(Flat(k.Way(k._s + 1).At - k.Feet)); }) { Reach = 6.5f };
    }

    // ---------------------------------------------------------------- the picture

    private static readonly PuffField Breath = new(24, new PuffStyle { Erosion = .5f, Translucency = .8f, Billows = 1.5f });
    public static void Draw(ProjectGame w, Canvas canvas)
    {
        var n = Of(w); float blend = canvas.Blend; if (n._foxTicks >= 0 && canvas.Sees(n._foxAt, 1.2f, 60)) (n._sight ??= new(n._fox)).Draw(canvas.Scene, canvas.Eye, blend);
        if (n.Now == Does.Gone && n._since < 100 && n.Ends != "left")
        {
            // The lantern lies there and burns down.
            float t = n._since + blend, burns = MathF.Max(0, 1 - t / 95) * (.75f + .25f * MathF.Sin(t * .9f)); var at = Ground.On(n.Feet + Scale(n.Ahead, .3f), MathF.Max(.07f, .42f - .0045f * t * t)); Tale.Kawauso.Lamp(canvas, at, true, burns);
            canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, .34f, 0), new Vector3(1, .54f, .22f) * .40f * burns, 9, false) with { Falloff = 1.3f }); canvas.Scene.LocalLights = [.. canvas.Lights];
            // Where she stood the air is full of snow for a moment, as when a branch lets go of it.
            Breath.Clear(); float age = t / 80; if (age < 1) for (int i = 0; i < 40; i++) { float a = i * 2.4f, u = Homes.Maker.Dice(i + 70), slow = 1 - (1 - age) * (1 - age); Breath.Add(new Puff(n.Feet + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * (.10f + .16f * u + .55f * slow * u) + new Vector3(0, .1f + 1.5f * i / 40 * (1 - .75f * age * age), 0), .10f + .30f * slow, new(.62f, .68f, .80f), .26f * Smooth((1 - age) * 1.3f), u, 0, .25f + .7f * age, canvas.Time, .3f)); }
            if (Breath.Count > 0) Breath.Draw(canvas.Scene);
        }
        if (n.Now is Does.Away or Does.Gone) return; var feet = canvas.Between(n.Before, n.Feet); bool sees = n.Now is Does.Stands or Does.Waits or Does.Turns || n._pace < .06f;
        float since = (w.Tick - n._saysAt) / 60f; Folk.People.Draw(canvas, new("kuzuha", feet, n.Ahead, sees ? canvas.Eye : null, Says: w.VoiceTicks > 0 && w.Voice == n._says ? n._says : null, Since: since, Lamp: true, Twist: Mix(n._twistWas, n._twist, blend), Still: n.Now == Does.Turns ? 1 : 0));
        // Breath that stands where the mouth of a fox is.
        Breath.Clear(); float beat = canvas.Time % 2.7f; for (int i = 0; i < 9; i++)
        {
            float age = (beat - i * .05f) / 1.5f; if (age is <= 0 or >= 1) continue; float side = Homes.Maker.Dice(i + 40) - .5f, out_ = 1 - (1 - age) * (1 - age);
            Breath.Add(new Puff(feet + n.Ahead * (.24f + .42f * out_) + Vector3.Normalize(Vector3.Cross(n.Ahead, Vector3.UnitY)) * side * .16f * out_ + new Vector3(0, .47f + .13f * age * age, 0), .04f + .17f * out_, new(.86f, .90f, .96f), .50f * Smooth(age * 6) * Smooth((1 - age) * 1.4f), side + .5f, 0, .2f + .7f * age, canvas.Time - age * 1.5f, .3f));
        }
        if (Breath.Count > 0) Breath.Draw(canvas.Scene);
    }
}

/// <summary>Somebody who meets her: "believes" walks where she walks, "blade" trusts nobody, "reads" looks at the snow and stops at the shore, "asks" asks her, "leaves" goes home.</summary>
internal sealed class KuzuhaGuide(string how)
{
    public static Vector3 Start => Vixen.On(20);
    public static double Yaw { get { var d = Flat(Vixen.On(30) - Vixen.On(20)); return Math.Atan2(-d.X, -d.Z); } }
    /// <summary>How long one was in the water, and how far out on the ice.</summary>
    public int Wet { get; private set; } public float Out { get; private set; } = 99; private bool _held;

    public PlayerCommand Press(ProjectGame w)
    {
        var (h, n, ice) = (w.Hunter, Kuzuha.Of(w), Tarn.Of(w)); float far = Far(n.Feet, h.Feet), shore = Tarn.Shore(h.Feet); Out = Math.Min(Out, shore); if (ice.In >= 0) Wet++;
        bool here = n.Now is not (Kuzuha.Does.Away or Kuzuha.Does.Gone), back = n.Now == Kuzuha.Does.Gone && shore < 4 && ice.In < 0; var to = back ? Tarn.Path[^2] : n.Feet; double y = 0;
        if (n.Now is Kuzuha.Does.Leads or Kuzuha.Does.Waits) y = far > (n.Now == Kuzuha.Does.Waits ? 1.5f : 5.5f) && !(how == "reads" && shore < .6f) ? 1 : 0; if (back) y = 1; if (how == "leaves" && here) y = -1;
        PlayerButtons press = 0; if (how == "blade" && n.Now == Kuzuha.Does.Stands && w.Tick % 40 < 6) press = PlayerButtons.Fire; if (w.Tick % 45 == 0 && w.Offer?.Id is "ice.out" or "fox.ask" && (ice.In > 74 || how == "asks" && n.Along > 40)) press = PlayerButtons.Interact;
        double turn = here || back ? Math.IEEERemainder(Math.Atan2(-(to.X - h.Feet.X), -(to.Z - h.Feet.Z)) - h.Yaw, Math.Tau) : 0; var given = new PlayerCommand(MoveY: y, LookX: -Math.Clamp(turn * .1, -.08, .08), LookY: Math.Clamp((-.05 - h.Pitch) * .1, -.08, .08), Held: press, Pressed: _held ? 0 : press); _held = press != 0; return given;
    }
}
