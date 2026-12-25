using System.Globalization;
using System.Numerics;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

internal enum MikoshiMood { None, Waits, Faces, Small, Smoke, After }

/// <summary>
/// The monk who grows. Toriyama Sekien drew him in 1776, bending over from behind a tree. By day he stands at the road below the ridge, no higher than your belt.
/// He is as tall as you look up at him. Who looks him up and up falls over backwards. Who lets the eyes go down over the robe to the feet has looked over him, and he is a hand high.
/// He never harms anybody, and whoever looks at the road can go by.
/// </summary>
internal sealed class Mikoshi
{
    /// <summary>How high he stands when nobody looks, how high he can become, and when he is so small that he has lost.</summary>
    public const float Child = .95f, Most = 11.5f, Lost = .34f, Tiny = .19f;
    public MikoshiMood Mood { get; private set; } public int Ticks { get; private set; }
    public float High { get; private set; } = Child; public float Was { get; private set; } = Child;
    /// <summary>The highest that he has been since he began.</summary>
    public float Peak { get; private set; }
    /// <summary>Where he stands, where he looks, and how far he bends over, from 0 to 1.</summary>
    public Vector3 Feet, Before, Ahead, AheadBefore; public float Bends, BendsBefore;
    /// <summary>How high on him your eyes rest, as a part of his height, or below 0 when you do not look at him.</summary>
    public float Gaze { get; private set; } = -1;
    public bool Here => Mood is not (MikoshiMood.None or MikoshiMood.Smoke);
    private int _seen, _away, _over, _rest; private float _step; private bool _near;

    private static readonly Lazy<(Vector3 At, Vector3 On, Vector3 Stone)> Spot = new(() =>
    {
        var bed = Isle.Beds.First(); int i = Enumerable.Range(1, bed.Count - 2).MinBy(k => Far(bed[k], new(-139, 0, -289)));
        var on = Unit(Flat(bed[i + 1] - bed[i - 1])); if (on.X > 0) on = Scale(on, -1); var side = Right(on); var at = Mix(bed[i - 1], bed[i + 1], .5f);
        return (Ground.On(at + Scale(side, 1.5f)), on, Ground.On(at + Scale(side, 2.7f) + Scale(on, 1.3f)));
    });
    /// <summary>His place beside the road, the way from the ridge to the town there, and the stone that stands behind him.</summary>
    public static Vector3 At => Spot.Value.At; public static Vector3 On => Spot.Value.On; public static Vector3 Stone => Spot.Value.Stone;
    /// <summary>The flat top of the stone.</summary>
    public const float Top = .46f;
    public static bool Met(ProjectGame w) => w.Fact("mikoshi") == "over";

    /// <summary>A game that begins beside him finds him there. Later nobody sees him come.</summary>
    public void Reset() { Leave(); _begins = 3; }
    private int _begins;
    private void Leave() { Go(MikoshiMood.None); (High, Was, Peak, Bends, BendsBefore, Gaze, _seen, _away, _over, _rest, _near, _step) = (Child, Child, 0, 0, 0, -1, 0, 0, 0, 0, false, 0); }
    private void Go(MikoshiMood mood) => (Mood, Ticks) = (mood, 0);

    public void Tick(ProjectGame w)
    {
        var h = w.Hunter; (Was, Before, AheadBefore, BendsBefore) = (High, Feet, Ahead, Bends); Ticks++; if (_rest > 0) _rest--; _begins--;
        float far = Far(h.Feet, At); bool day = !Air.Dark(w) && w.Running == null && w.Rival == null; string fact = w.Fact("mikoshi");
        if (Mood == MikoshiMood.None)
        {
            if (!day || fact == "cut" || far > 130 || _rest > 0 || far < 34 && _begins <= 0) return;
            // Whoever has looked over him finds him on the stone, every day.
            if (fact == "over") { Stand(Stone + new Vector3(0, Top, 0), Scale(On, -1), Tiny); Go(MikoshiMood.After); }
            else { Stand(At, On, Child); Peak = Child; Go(MikoshiMood.Waits); }
            (Was, Before, AheadBefore, BendsBefore) = (High, Feet, Ahead, Bends);
        }
        if (Mood is MikoshiMood.Waits or MikoshiMood.After && (!day || far > 140)) { Leave(); return; }
        if (Mood == MikoshiMood.Faces && !day) Puff(w, .5f);
        var to = Flat(h.Feet - Feet); Look(h);
        switch (Mood)
        {
            case MikoshiMood.Waits:
                // His back is turned. He hears you, and does nothing yet.
                if (far < 9.5f && Gaze >= 0 || far < 4) _seen++; if (_seen > 24) { Go(MikoshiMood.Faces); w.Cue("cloth", Feet + new Vector3(0, .6f, 0), .8f); _away = 0; }
                break;
            case MikoshiMood.Faces:
                Ahead = Turn(Ahead, Unit(to), .045f); if (Struck(w)) { Cut(w); return; }
                if (Ticks < 50) break;
                Grow(w, far); break;
            case MikoshiMood.Small: Hop(w); break;
            case MikoshiMood.Smoke: if (Ticks > 150) { bool again = w.Fact("mikoshi") == ""; Leave(); _rest = again ? 60 * 100 : 0; } break;
            case MikoshiMood.After:
                Ahead = Turn(Ahead, Unit(to), .05f); if (Struck(w)) { Cut(w); return; }
                if (far < 6 && !_near) { _near = true; Tips = 0; w.Cue("cloth", Feet, .25f); } if (far > 14) _near = false; if (_near) Tips++;
                break;
        }
    }
    /// <summary>For how long he has been lifting his hat.</summary>
    public int Tips { get; private set; } = 999;
    private void Stand(Vector3 at, Vector3 ahead, float high) => (Feet, Ahead, High, Bends, Tips) = (at, ahead, high, 0, 999);

    private void Look(Hunter h)
    {
        var to = Flat(Feet - h.Feet); float far = Length(to), flat = Length(Flat(h.Sight)); if (far < .05f || flat < .02f) { Gaze = -1; return; }
        float side = Dot(Scale(Flat(h.Sight), 1 / flat), Scale(to, 1 / far)), wide = .22f + .10f * High; Gaze = side <= 0 || MathF.Sqrt(MathF.Max(0, 1 - side * side)) * far > wide + .10f * far ? -1 : MathF.Max(0, (h.Eyes.Y + far * h.Sight.Y / flat - Feet.Y) / High);
    }

    private void Grow(ProjectGame w, float far)
    {
        var h = w.Hunter; float by = 0; _away = Gaze < 0 ? _away + 1 : 0;
        // He grows where the eyes go, stays where they rest on his breast, and has nothing to hold on to when they are at his feet.
        if (Gaze > .55f) by = .0078f * MathF.Min(1, (Gaze - .5f) * 3.2f); else if (Gaze is >= 0 and < .34f) by = -.0135f; else if (_away > 50) by = High > Child * 1.02f ? -.006f : 0;
        float high = High; High = Math.Clamp(High * (1 + by), .2f, Most); if (High > Peak) Peak = High; Bends = Mix(Bends, Math.Clamp((High - 3.2f) / 5.5f, 0, 1), .05f);
        // The cloth is heard whenever he is a quarter taller.
        _step += MathF.Abs(High - high) / High; if (_step > .25f) { _step = 0; w.Cue(by > 0 ? "monk-grows" : "cloth", Feet + new Vector3(0, High * .6f, 0), MathF.Min(1.3f, .45f + High * .09f)); if (High > 4 && by > 0) w.Cue("trunk", Feet + new Vector3(0, High * .5f, 0), .25f + High * .04f); }
        if (High < Lost) { Go(MikoshiMood.Small); w.Facts["mikoshi"] = "over"; return; }
        // So high that the eyes tip over backwards, and you with them.
        _over = High > Most * .93f && Gaze > .5f && far < 10 ? _over + 1 : Math.Max(0, _over - 1);
        if (_over > 36) { Topple(w); return; }
        if (far > 17 && _away > 90 || far > 30) { Puff(w, .5f); w.Facts["mikoshi.passed"] = "1"; }
    }
    private void Topple(ProjectGame w)
    {
        var h = w.Hunter; h.Throw(Scale(Unit(Flat(h.Feet - Feet)), 2.6f), .30f, 0); w.Cue("monk-laugh", Feet + new Vector3(0, High, 0), 1.2f); Puff(w, 1); w.Facts["mikoshi.falls"] = (Falls(w) + 1).ToString(CultureInfo.InvariantCulture);
        w.Tell("He was as tall as you looked.", 260);
    }
    private static int Falls(ProjectGame w) => int.TryParse(w.Fact("mikoshi.falls"), out int n) ? n : 0;
    private bool Struck(ProjectGame w) { var h = w.Hunter; return h.JustSwung && Far(h.Feet, Feet) < 3 + High * .1f && Dot(h.Ahead, Unit(Flat(Feet - h.Feet))) > .5f; }
    private void Cut(ProjectGame w) { w.Facts["mikoshi"] = "cut"; w.Cue("walker-gasp", Feet + new Vector3(0, High * .8f, 0), .9f); Puff(w, 1); }
    private void Puff(ProjectGame w, float loud) { w.Cue("whoosh-big", Feet + new Vector3(0, High * .5f, 0), loud); Go(MikoshiMood.Smoke); }

    /// <summary>Ticks after which the little one lifts his hat, speaks, and runs to his stone.</summary>
    public const int Lifts = 50, Speaks = 95, Runs = 330, Arrives = 420;
    private void Hop(ProjectGame w)
    {
        High = Mix(High, Tiny, .06f); Bends = 0; if (Ticks < Runs) Ahead = Turn(Ahead, Unit(Flat(w.Hunter.Feet - Feet)), .06f);
        if (Ticks == Lifts) { Tips = 0; w.Cue("cloth", Feet, .3f); } if (Ticks > Lifts && Ticks < Runs) Tips++;
        if (Ticks == Speaks) w.Speak(Peak > 3 ? "“Looked over! And I was so tall,” says a voice beside your foot. “Do it to all of them. Head first, then down.”" : "“Looked over,” says a voice beside your foot. “You did not even let me begin.”", 260);
        if (Ticks == Runs - 40) { Tale.Town.Pay(w, 6); w.Tell("Six mon lie where he stood.", 200); }
        if (Ticks >= Runs)
        {
            // A few hops over the grass, and the last one goes up.
            float t = Math.Min(1, (Ticks - Runs) / (float)(Arrives - Runs)); var top = Stone + new Vector3(0, Top, 0); int hop = (int)(t * 6); float s = t * 6 - hop; var from = On_(hop); var next = On_(hop + 1); Feet = Mix(from, next, s) + new Vector3(0, (hop == 5 ? .30f : .13f) * 4 * s * (1 - s), 0);
            Ahead = Turn(Ahead, Unit(Flat(Stone - At)), .2f); if (Ticks > Runs && (Ticks - Runs) % 15 == 0) w.Cue("sandal", Feet, .35f);
            Vector3 On_(int k) => k >= 6 ? top : Ground.On(Mix(At, Stone, k / 6.4f)); if (t >= 1) { Feet = top; Tips = 999; _near = true; Go(MikoshiMood.After); }
        }
    }
}

/// <summary>Somebody who goes down the road from the ridge and looks at him: up and up ("up"), up and then down to the feet ("over"), strikes at him ("cut") or looks only at the road ("by"). It sees only where his head and his feet are.</summary>
internal sealed class MikoshiGuide(string how)
{
    public static Vector3 Start => Ground.On(Mikoshi.At - Scale(Mikoshi.On, 26)); public static double Yaw => Math.Atan2(-Mikoshi.On.X, -Mikoshi.On.Z);
    public float Peak { get; private set; } public int Took { get; private set; } public bool Fell { get; private set; }
    private int _looks;
    public PlayerCommand Press(ProjectGame w)
    {
        var h = w.Hunter; var m = w.Mikoshi; if (m.Here) { Peak = MathF.Max(Peak, m.High); Took++; } Fell |= h.Act == Act.Thrown;
        float d = Far(h.Feet, m.Feet), along = Dot(Flat(h.Feet - Mikoshi.At), Mikoshi.On); bool meets = m.Mood is MikoshiMood.Waits or MikoshiMood.Faces && how != "by", stop = meets && d < (how == "cut" ? 2.2f : 5.5f) || m.Mood is MikoshiMood.Small || h.Act == Act.Thrown;
        var road = Ground.On(Mikoshi.At + Scale(Mikoshi.On, along + 6) - Scale(Right(Mikoshi.On), 1.5f)); var at = road; PlayerButtons held = 0, pressed = 0; double y = stop ? 0 : 1;
        if (meets && d < 14) { if (m.High > 6) _looks++; at = m.Feet + new Vector3(0, how == "over" && _looks > 40 ? 0 : m.High * .92f, 0); if (how == "cut" && stop && w.Tick % 50 == 0) held = pressed = PlayerButtons.Fire; } else if (m.Mood == MikoshiMood.Small || m.Mood == MikoshiMood.After && d < 5 && Took < 1500) at = m.Feet;
        var to = at - h.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - h.Yaw, Math.Tau), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)) - h.Pitch;
        return new(MoveY: y, LookX: -Math.Clamp(yaw * .12, -.06, .06), LookY: Math.Clamp(pitch * .09, -.035, .035), Held: held, Pressed: pressed);
    }
}
