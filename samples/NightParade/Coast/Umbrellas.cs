using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using MantisProject.Island;
using MantisProject.Skies;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// The umbrella maker. An umbrella that hangs in the dry for too long gets restless, so on dry days he goes round with a ladle and rains on them himself. In the rain they stand
/// in the yard and are content. His wife's hangs beside the door. She went out one dry day without it.
/// One can take the other ladle: whichever begins to shake on its hook needs water, or it drops, opens and hops away along the road. If enough of them stay he gives one away.
/// Or one puts the ladle down. Then all of them go, except for hers. And with the next rain all of them come home.
/// Beside the door is an empty hook too: it is that of the red umbrella on the road under the maples (Island/Wayside.cs), and once she has her second sandal she hangs there.
/// Facts: umbrellas ("helped", "free"), umbrella ("mine"), umbrellas.met, umbrellas.home once they have come back.
/// </summary>
internal sealed class Umbrellas
{
    private static readonly ConditionalWeakTable<ProjectGame, Umbrellas> Games = [];
    public static Umbrellas Of(ProjectGame w) => Games.GetValue(w, _ => new());
    private static readonly Vector3 Middle = Workshop.On(0, 0, -1); private const float Used = 80, Reach = 380, Late = 60;
    private const int Count = 80, Hers = 79, Yard = 46, Lasts = 60 * 75, Patience = 60 * 8;

    // ---------------------------------------------------------------- where each of them is

    internal enum State : byte { Hangs, Stands, Falls, Hops, Gone }
    private sealed class One { public State Now; public int Since, Shakes = -1; public Vector3 At, Was, Way; public float Turn, Open, OpenWas; public int Hop, Of; }
    private readonly One[] _all = [.. Enumerable.Range(0, Count).Select(_ => new One())]; private bool _here, _wet; private int _helps, _lost, _next, _his, _drain = -1; private long _heard = -60; private readonly List<(Vector3 At, int Since)> _drops = [];
    public Vector3 Man => _feet; public bool Sits => _sits; public (int Yard, int Hung) Where => (_all.Count(a => a.Now == State.Stands), _all.Count(a => a.Now == State.Hangs));
    internal Vector3? Thirsty { get { foreach (var a in _all) if (a.Shakes >= 0 && a.Now == State.Hangs) return a.At - new Vector3(0, .45f, 0); return null; } } internal static bool Wet(ProjectGame w) { var n = Of(w); return n._here ? n._wet : Air.Over(w, Middle).Rain > .12f; } internal Vector3 Keeper => _here ? _feet + new Vector3(0, _sits ? .8f : 1.4f, 0) : Workshop.On(Workshop.Work.X, 1.2f, Workshop.Work.Z);
    public int Shaking => _all.Count(a => a.Shakes >= 0); public int Lost => _lost; public int Helps => _helps; public int Away => _all.Count(a => a.Now is State.Hops or State.Falls or State.Gone);
    private static float Dice(int i, uint k = 0) => Maker.Dice(i, 1080 + k);
    private static Vector3 Hook(int i) => Workshop.On(Workshop.Hooks[i].X, Workshop.Hooks[i].Y, Workshop.Hooks[i].Z);

    /// <summary>Where they stand in the rain: all over the yard with a way kept free to the door, each lying on its rim and the end of its handle.</summary>
    private static readonly Lazy<(Vector3 At, float Turn)[]> Places = new(() =>
    {
        var all = new List<(Vector3 At, float Turn)>(); for (int k = 0; all.Count < Yard && k < 4000; k++)
        {
            float x = -9.5f + 19 * Dice(k, 1), z = -.1f + 8.0f * Dice(k, 2); if (MathF.Abs(x - .25f * z + .6f) < 1.0f || Far(Workshop.On(x, 0, z), Workshop.On(Workshop.Tub.X, 0, Workshop.Tub.Z)) < 1.1f || x < -5 && z < 3.4f || x > 5.3f && z < 2.4f || z < .9f && MathF.Abs(x) < 5.2f) continue; var p = Ground.On(Workshop.On(x, 0, z)); if (all.Any(q => Far(q.At, p) < 1.18f)) continue; all.Add((p, Dice(k, 3) * MathF.Tau));
        }
        return [.. all];
    });
    private static int Spots => Math.Min(Yard, Places.Value.Length);
    private static readonly Vector3[] Tints = [new(.62f, .44f, .22f), new(.46f, .20f, .085f), new(.56f, .44f, .27f), new(.34f, .050f, .032f), new(.085f, .13f, .20f), new(.20f, .21f, .085f), new(.58f, .36f, .14f), new(.30f, .17f, .10f)];
    private static Vector4 Tint(int i) => new(Tints[(int)(Dice(i, 4) * 7.99f)] * (.85f + .35f * Dice(i, 5)), 1); private static bool Ringed(int i) => Dice(i, 6) < .42f;

    private static bool Free(ProjectGame w) => w.Fact("umbrellas") == "free"; private static bool Mine(ProjectGame w) => w.Fact("umbrella") == "mine";
    /// <summary>The one that somebody has is not here any more: the last hook of the first pole stays empty.</summary>
    private static bool Given(ProjectGame w, int i) => i == 19 && Mine(w);
    private State Rests(ProjectGame w, int i) => i == Hers ? State.Hangs : Given(w, i) ? State.Gone : _wet && i < Spots ? State.Stands : Free(w) && !_wet ? State.Gone : State.Hangs;

    // ---------------------------------------------------------------- the day of the umbrellas

    public void Tick(ProjectGame w)
    {
        var h = w.Hunter; if (w.Chapter != Chapter.Free || Far(h.Feet, Middle) > Used) { if (_here && _helps > 0 && w.Fact("umbrellas") == "") w.Facts["umbrellas"] = "free"; Reset(); return; }
        float rain = Air.Over(w, Middle).Rain; _wet = _wet ? rain > .03f : rain > .12f; if (!_here) { _here = true; for (int i = 0; i < Count; i++) Rest(i, Rests(w, i)); if (w.Fact("umbrellas.stage") is { Length: > 0 } how) { w.Facts.Remove("umbrellas.stage"); Staged(w, how); } }
        if (_wet && _helps > 0) { _helps = 0; Calm(); if (w.Fact("umbrellas") == "") { w.Facts["umbrellas"] = "helped"; w.Speak("“There,” says the umbrella maker, and holds his hand out into the rain. “There it is.”", 340); } }
        if (_wet && Free(w) && !Tale.Quiet.Here(w) && w.Fact("umbrellas.home") == "" && Far(h.Feet, Middle) < 20 && _all.Take(Spots).Count(a => a.Now == State.Stands) > Spots * .8f) { w.Facts["umbrellas.home"] = "1"; w.Speak("The umbrella maker counts them. He counts them twice. “They have come back,” he says. “It rained, and they came back.”", 460); }
        Helping(w);
        for (int i = 0; i < Count; i++)
        {
            var a = _all[i]; a.Since++; a.Was = a.At; a.OpenWas = a.Open;
            if (a.Now == State.Falls) { float low = Ground.Height(a.At.X, a.At.Z); a.At.Y = MathF.Max(low, a.At.Y - .0026f * a.Since); a.Open = Math.Clamp((a.Since - 14) / 12f, 0, 1); if (a.Since == 14) w.Cue("cloth", a.At, .4f); if (a.Since > 26 && a.At.Y <= low) { (a.Now, a.Since, a.Hop, a.Of) = (State.Hops, 0, 0, 24 + (int)(9 * Dice(i, 7))); w.Cue("geta", a.At, .5f); } continue; }
            if (a.Now == State.Hops) { Hops(w, a, i); continue; }
            // Nobody sees it when they change their places. One looks away, and there is one more of them in the yard.
            var to = Rests(w, i); bool shut = Tarry.Shut(w); if (to == a.Now || _helps > 0 || _drain >= 0 || !shut && a.Since < 30 + 700 * Dice(i, 8)) continue; var there = to == State.Stands ? Places.Value[i].At : a.Now == State.Stands ? a.At : Hook(i); if (!shut && (Seen(h, there) || Seen(h, Hook(i)))) continue; Rest(i, to); if (Dice(i, 9) < .3f) w.Cue("geta", there, .35f);
        }
        for (int i = _drops.Count - 1; i >= 0; i--) { var d = _drops[i]; if (d.Since > 34) _drops.RemoveAt(i); else _drops[i] = (d.At, d.Since + 1); }
        Goes(w);
    }
    private static bool Seen(Blade.Hunter h, Vector3 at) { var to = at + new Vector3(0, .5f, 0) - h.Eyes; return Length(to) < 1.2f || Dot(Unit(to), h.Sight) > .42f; }
    private void Rest(int i, State to) { var a = _all[i]; (a.Now, a.Since, a.Shakes) = (to, 0, -1); (a.At, a.Turn, a.Open) = to == State.Stands ? (Places.Value[i].At, Places.Value[i].Turn, 1) : (Hook(i), Dice(i, 10) * 6.28f, 0); (a.Was, a.OpenWas) = (a.At, a.Open); }
    private void Calm() { foreach (var a in _all) a.Shakes = -1; }

    /// <summary>The shaking begins slowly, comes faster, and is at its worst just before the end.</summary>
    private void Helping(ProjectGame w)
    {
        if (_drain >= 0)
        {
            // All of them go, those at the edge of the roof first.
            if (_drain % 7 == 0 && _all.Take(Hers).Select((a, i) => (a, i)).Where(p => p.a.Now == State.Hangs && !Given(w, p.i)).OrderBy(p => -Workshop.Hooks[p.i].Z + 1.6f * Dice(p.i, 11)).FirstOrDefault() is { a: { } next }) Drops(w, next); _drain++;
            if (_drain == 320) w.Speak("He stands there with the ladle in his hand and watches them go down the road. “It is going to rain,” says the umbrella maker. “It must rain some day.”", 460); if (_drain > 600 && _all.Take(Hers).All(a => a.Now is State.Gone)) _drain = -1; return;
        }
        if (_helps == 0) return; _helps++; float u = _helps / (float)Lasts;
        if (u >= 1) { _helps = 0; Calm(); w.Facts["umbrellas"] = "helped"; w.Speak(_lost == 0 ? "They hang still. “All of them,” says the umbrella maker. He looks at your hands and not at you. “I never had all of them at evening.”" : "They hang still. “Those that went will be wet some day,” says the umbrella maker. “It is not your fault. It is the weather.”", 460); return; }
        if (_lost > 9) { _helps = 0; Calm(); w.Facts["umbrellas"] = "free"; _drain = 0; w.Speak("They do not listen to water any more.", 260); return; }
        if (--_next <= 0) { _next = (int)Mix(170, 74, u); int k = (int)(w.Tick * 37 % 60); for (int n = 0; n < 60; n++, k = (k + 17) % 60) if (_all[k] is { Now: State.Hangs, Shakes: < 0 } one && !Given(w, k)) { one.Shakes = 0; w.Cue("rub", Hook(k), .5f); break; } }
        foreach (var a in _all) { if (a.Shakes < 0 || a.Now != State.Hangs) continue; a.Shakes++; if (a.Shakes % 40 == 20) w.Cue("paper", a.At, .25f + .5f * a.Shakes / Patience); if (a.Shakes > Patience) { Drops(w, a); _lost++; } }
        // He does what he can, but he is one man and slow.
        if (++_his > 260 && Oldest() is { } worst && worst.Shakes > 90) { _his = 0; Waters(w, worst); }
    }
    private One? Oldest() => _all.Where(a => a.Shakes >= 0 && a.Now == State.Hangs).MaxBy(a => a.Shakes);
    private void Waters(ProjectGame w, One a) { a.Shakes = -1; _drops.Add((a.At - new Vector3(0, .5f, 0), 0)); w.Cue("splash", a.At, .30f); }
    private static void Drops(ProjectGame w, One a) { (a.Now, a.Since, a.Shakes) = (State.Falls, 0, -1); a.At -= new Vector3(0, Workshop.Long, 0); a.Was = a.At; w.Cue("wood", a.At, .35f); }

    /// <summary>Out between the posts, over the yard, and then along the road, half of them to the village and half to the temple.</summary>
    private void Hops(ProjectGame w, One a, int i)
    {
        var d = a.At - Workshop.On(0, 0, 0); if (a.Hop == 0)
        {
            int way = Dice(i, 12) < .5f ? -1 : 1; Vector3 goal = d.Z < Workshop.Porch + .7f ? Workshop.On(MathF.Round((d.X + 4.6f) / 3.07f - .5f) * 3.07f - 3.07f, 0, d.Z + 1.2f) : d.Z < 9.5f ? Workshop.On(d.X + way * (d.Z + 1), 0, 11.5f) : a.At + Road(a.At, way);
            var by = Unit(Flat(goal - a.At)); float far = d.Z < Workshop.Porch + .7f ? .62f : .85f + .40f * Dice(i + a.Of * 7 + a.Since, 13); a.Way = Scale(by, far); a.Turn = MathF.Atan2(by.X, by.Z);
        }
        a.Hop++; float u = Math.Clamp(a.Hop / (float)a.Of, 0, 1), air = Math.Clamp((u - .28f) / .72f, 0, 1); if (air > 0 && u < 1) { var p = a.At + Scale(a.Way, 1 / (a.Of * .72f)); a.At = p with { Y = Ground.Height(p.X, p.Z) + 1.5f * air * (1 - air) }; }
        // It gathers itself, and the paper opens wide on the way down.
        a.Open = u < .28f ? 1 - .45f * u / .28f : .55f + .45f * Easing.Smooth(air * 1.6f); if (u < 1) return; a.At.Y = Ground.Height(a.At.X, a.At.Z); a.Hop = 0; float ear = Far(a.At, w.Hunter.Feet); // Forty of them are not forty sounds: one hears the nearest, and at most one in a second.
        if (ear < 26 && w.Tick - _heard is < 0 or >= 60 && !_all.Any(b => b != a && b.Now == State.Hops && Far(b.At, w.Hunter.Feet) < ear)) { _heard = w.Tick; w.Cue("geta", a.At, .55f); }
        if (Far(a.At, Middle) > 46 || a.Since > 60 * 50 && !Seen(w.Hunter, a.At)) { a.Now = State.Gone; a.Since = 0; }
    }
    private static Vector3 Road(Vector3 at, int way) { float best = 99; Vector3 go = new(way * 4, 0, 0); for (int k = -4; k <= 4; k++) { var (s, c) = SinCos(k * .22); var p = new Vector3((float)c * way * 4, 0, (float)s * 4); float off = Isle.RoadOff(at.X + p.X, at.Z + p.Z) + .12f * Math.Abs(k); if (off < best) (best, go) = (off, p); } return go; }

    // ---------------------------------------------------------------- the one that goes with you

    private float _over, _overWas;
    /// <summary>How far your umbrella is open above you, from 0 to 1. Nobody under it is wet.</summary>
    public static float Shelter(ProjectGame w) => MathF.Max(Mine(w) || Hounds.Forgot.Over(w) ? Of(w)._over : 0, Hounds.Forgot.Covers(w));
    /// <summary>It opens by itself when it rains, everywhere, as long as one is not under a roof and nobody wants to fight.</summary>
    public void Carried(ProjectGame w) { _overWas = _over; bool strays = Hounds.Forgot.Over(w); if (!Mine(w) && !strays) { _over = 0; return; } bool wants = w.Rival == null && w.Chapter == Chapter.Free && (strays || Air.Over(w, w.Hunter.Feet) is { Rain: > .10f, White: < .5f }) && !Blade.Slick.Covered(w, w.Hunter.Feet) && w.Hunter.Deck == null; if (wants && _over == 0) w.Cue("cloth", w.Hunter.Eyes, .5f); _over = Math.Clamp(_over + (wants ? 1 / 40f : -1 / 24f), 0, 1); }
    public void Above(Canvas canvas, ProjectGame w)
    {
        float open = float.Lerp(_overWas, _over, canvas.Blend); if (open <= .02f) return; var h = w.Hunter; float t = canvas.Time, wide = Easing.Smooth(open); var (s, c) = SinCos(h.Yaw); var back = new Vector3((float)s, 0, (float)c); var side = new Vector3((float)c, 0, -(float)s);
        // It leans over the shoulder, a little to the side from which the rain comes.
        var at = canvas.Eye + back * .20f + side * .16f + new Vector3(0, .415f - Workshop.Long, 0); var place = Matrix4x4.CreateScale(1.25f * (.08f + .92f * wide), 1, 1.25f * (.08f + .92f * wide)) * Matrix4x4.CreateTranslation(0, -Workshop.Long, 0) * Matrix4x4.CreateFromAxisAngle(side, .16f + .012f * MathF.Sin(t * 1.7f)) * Matrix4x4.CreateFromAxisAngle(back, .05f + .010f * MathF.Sin(t * 1.1f)) * Matrix4x4.CreateTranslation(at + new Vector3(0, Workshop.Long, 0));
        Instance[] one = [new(place, Hounds.Forgot.Over(w) ? Hounds.Forgot.Tint : Tint(19))]; Workshop.Open[1].Many(canvas, one, "above", RenderPass.Both); Workshop.Under.Many(canvas, [new(place, Vector4.One)], "above");
    }

    // ---------------------------------------------------------------- the man

    private Vector3 _feet, _feetWas, _ahead = new(0, 0, 1); private bool _sits; private bool _stood; private int _station; /// <summary>He dips and throws once in Throw ticks, and begins only at the start of a turn. While he walks he just carries the bucket.</summary>
    private const int Throw = 198; private bool _carries, _throws; private static bool Own => People.Has("kasaji"); private static string Who => People.Has("kasaji") ? "kasaji" : "tokuji";
    private void Goes(ProjectGame w)
    {
        bool dry = !_wet && w.Hour is > 5.5f and < 20 && !Free(w), looks = !_wet && Free(w); _feetWas = _feet; if (w.Tick % (4 * Throw) == 0) _station = (_station + 1) % 4;
        // He never waters hers. When he passes it he touches the handle.
        Vector3 goal, toward; bool sits = false; if (dry) { float x = _station switch { 0 => -3.4f, 1 => -1.2f, 2 => 2.0f, _ => 4.0f }; goal = Workshop.Feet(x, -3.15f); toward = _station == 2 ? Workshop.On(2.18f, 1.5f, Workshop.Front) : Workshop.On(x, 2, -3.7f); } else if (looks || _drain >= 0) { goal = Workshop.Feet(-1.4f, -.2f); toward = Workshop.On(3, 2, 12); } else { goal = Workshop.On(Workshop.Kneels.X, Workshop.Kneels.Y, Workshop.Kneels.Z); toward = Workshop.On(Workshop.Work.X, 0, Workshop.Work.Z); sits = true; }
        bool inside = _feet.Z < Workshop.On(0, 0, Workshop.Front).Z; bool within = goal.Z < Workshop.On(0, 0, Workshop.Front).Z; if (!_stood) { _stood = true; _feet = _feetWas = goal; _sits = sits; _ahead = Unit(Flat(toward - goal)); return; }
        if (_sits && !sits) _sits = false; var step = inside != within ? Workshop.On(-1.4f, 0, inside ? Workshop.Front + .6f : Workshop.Front - .25f) : goal; if (inside == within && within && Far(_feet, goal) > .9f) step = goal; if (inside != within && !inside && MathF.Abs(_feet.X - Workshop.On(-1.4f, 0, 0).X) > .2f) step = Workshop.On(-1.4f, 0, Workshop.Front + .75f);
        var way = Flat(step - _feet); float left = Length(way); if (left > .05f) { var p = _feet + Scale(Unit(way), MathF.Min(left, .95f / 60)); var d = p - Workshop.On(0, 0, 0); _feet = Workshop.Feet(d.X, d.Z); _ahead = Turned(_ahead, Unit(way)); } else { _ahead = Turned(_ahead, Unit(Flat(toward - _feet))); if (inside == within) { _sits = sits; if (sits) _feet = goal; } }
        _carries = Own && dry && !_sits; _throws = _carries && left <= .05f && _station != 2 && (_throws || w.Tick % Throw == 0); if (_throws && w.Tick % Throw == (int)(.54f * Throw)) w.Cue("splash", _feet + new Vector3(0, 1.8f, 0), .16f);
        if (!Own && dry && left <= .05f && _station != 2 && w.Tick % 170 == 60 && w.Fact("umbrellas") != "free") { w.Cue("splash", _feet + new Vector3(0, 1.8f, 0), .16f); _drops.Add((_feet + Scale(_ahead, .8f) + new Vector3(0, 1.7f, 0), 0)); }
    }
    private static Vector3 Turned(Vector3 from, Vector3 to) { double a = Math.Atan2(from.X, from.Z), d = Math.IEEERemainder(Math.Atan2(to.X, to.Z) - a, 2 * Math.PI); var (s, c) = SinCos(a + Math.Clamp(d, -.08, .08)); return new((float)s, 0, (float)c); }

    // ---------------------------------------------------------------- what the hands can do

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (!n._here) yield break; string end = w.Fact("umbrellas"); bool day = w.Hour is > 5.5f and < 20, dry = !n._wet; var tub = Workshop.On(Workshop.Tub.X, Workshop.Tub.Y, Workshop.Tub.Z); var man = n._feet + new Vector3(0, n._sits ? .8f : 1.4f, 0);
        if (n._helps > 0)
        {
            foreach (var a in n._all) if (a.Shakes >= 0 && a.Now == State.Hangs) { var one = a; yield return new("umbrellas.wet", a.At - new Vector3(0, .45f, 0), "Give it water", g => Of(g).Waters(g, one)) { Reach = 2.7f }; }
            yield return new("umbrellas.down", tub, "Put the ladle down", g => { var u = Of(g); u._helps = 0; u.Calm(); u._drain = 0; g.Facts["umbrellas"] = "free"; g.Cue("wood", tub, .6f); g.Tell("One of them opens. Then all the others hear it.", 280); }) { Reach = 2.2f }; yield break;
        }
        if (n._drain >= 0) yield break;
        yield return new("umbrellas.hers", Workshop.On(Workshop.Hers.X, 1.65f, Workshop.Hers.Z), "Look at the one beside the door", g => g.Tell("Somebody has closed a hole in it with a round piece of paper and very small stitches. The handle is worn by a smaller hand than his.", 420)) { Reach = 2.4f };
        bool back = w.Fact("kasa") == "home"; yield return new("umbrellas.lost", Workshop.On(Workshop.Lost.X, 1.65f, Workshop.Lost.Z), back ? "Look at the red one" : "Look at the empty hook", g => { g.Facts["umbrellas.lost"] = back ? "back" : "seen"; g.Tell(back ? "It hangs very still, like somebody who only pretends to sleep. Both sandals are wet." : "The wood is pale where an umbrella has hung for years. “She went to look for my wife,” says the umbrella maker. “The red one. She had two sandals then.”", 440); }) { Reach = 2.4f };
        if (end == "" && dry && day) yield return new("umbrellas.take", tub, "Take the ladle", g => { var u = Of(g); u._helps = 1; (u._lost, u._next, u._his) = (0, 100, 0); g.Cue("wood", tub, .5f); g.Facts["umbrellas.met"] = "1"; g.Speak("“When one of them shakes, give it water,” says the umbrella maker. “Quickly. They cannot stand it when it is dry.”", 400); }) { Reach = 2.2f };
        if (end != "" && w.Fact("umbrella") == "" && (end == "helped" || w.Fact("umbrellas.home") != "")) { yield return new("umbrellas.give", man, "Talk to the umbrella maker", g => { g.Facts["umbrella"] = "mine"; g.Cue("cloth", man, .6f); g.Speak(g.Fact("umbrellas") == "free" ? "He takes one down and holds it out to you. “It comes home by itself,” says the umbrella maker. “So I can lend it.”" : "He takes one down and holds it out to you. “It is the quietest,” says the umbrella maker. “Do not leave it where it is dry.”", 440); }) { Reach = 3.2f }; yield break; }
        yield return new("umbrellas.talk", man, "Talk to the umbrella maker", g =>
        {
            g.Facts["umbrellas.met"] = "1"; g.Speak(end == "free" ? dry ? "“They are out,” says the umbrella maker. He does not say it like somebody who has lost something." : "“She would have laughed,” says the umbrella maker. He nods toward the door, and the umbrella that hangs there." : dry ? end == "helped" ? "“No clouds,” says the umbrella maker, and dips the ladle. “Look at that. No clouds at all.”" : "“It has been dry since the morning,” says the umbrella maker, very quietly. “They have noticed. There is a second ladle.”" : "“Listen,” says the umbrella maker. It rains on eighty umbrellas. “In this weather nobody leaves.”", 400);
        }) { Reach = 3.2f };
    }

    // ---------------------------------------------------------------- the picture

    private static bool _made; private static void Come() { if (_made || OperatingSystem.IsBrowser()) return; _made = true; Backstage.Run(() => { foreach (var piece in People.Ahead((Who, Likeness.Kind.Out, false), (Who, Likeness.Kind.Out, true))) piece(); }); }
    /// <summary>How an umbrella lies that stands on its rim and the end of its handle.</summary>
    private static readonly float Leans = MathF.Atan2(Workshop.Long - .214f, Workshop.Wide);
    public void Draw(Canvas canvas, ProjectGame w)
    {
        float away = Vector3.Distance(canvas.Eye, Middle), t = canvas.Time; if (Mine(w) || Hounds.Forgot.Over(w)) { if (!Workshop.Open[1].Beside() & !Workshop.Under.Beside() | Show.Stage != null) Above(canvas, w); } if (away > Reach) return; if (away < 170) Come();
        bool ready = !Workshop.Built.Beside() & !Workshop.Yard.Beside() & !Workshop.Vast.Beside() & !Workshop.Paper.Beside() & !Workshop.Open[0].Beside() & !Workshop.Open[1].Beside() & !Workshop.Closed[0].Beside() & !Workshop.Closed[1].Beside() & !Workshop.Under.Beside() & !Workshop.Handle.Beside() & !Workshop.Mended[0].Beside() & !Workshop.Mended[1].Beside() & !Workshop.Begun.Beside(); if (!ready && away > Late || !canvas.Sees(Middle, 18, Reach)) return;
        Workshop.Built.Draw(canvas, Workshop.Place(default)); Workshop.Yard.Draw(canvas, Workshop.Place(default)); Workshop.Vast.Draw(canvas, Workshop.Place(default)); if (!_wet) Workshop.Paper.Draw(canvas, Workshop.Place(default)); if (_sits || !_here) Workshop.Begun.Draw(canvas, Matrix4x4.CreateRotationX(Leans) * Matrix4x4.CreateRotationY(.5f + .02f * MathF.Sin(t * .4f)) * Workshop.Place(Workshop.Work + new Vector3(.12f, .02f, -.20f)));
        List<Instance>[] open = [[], []], shut = [[], []]; List<Instance> under = [], stick = [];
        for (int i = 0; i < Count; i++)
        {
            var a = _all[i]; State now = _here ? a.Now : Rests(w, i); if (now == State.Gone || i == Hers) continue; int ring = Ringed(i) ? 1 : 0; var tint = Tint(i); Vector3 at = _here ? canvas.Between(a.Was, a.At) : now == State.Stands ? Places.Value[i].At : Hook(i);
            if (now == State.Hangs) { float shake = a.Shakes < 0 ? 0 : MathF.Min(1, .35f + a.Shakes / (float)Patience), sway = .018f * MathF.Sin(t * .8f + i * 1.7f) + shake * .10f * MathF.Sin(t * (23 + 5 * Dice(i, 15)) + i); var hung = Matrix4x4.CreateTranslation(0, -Workshop.Long - .055f, 0) * Matrix4x4.CreateRotationY(Dice(i, 10) * 6.28f) * Matrix4x4.CreateRotationZ(sway) * Matrix4x4.CreateRotationX(.6f * sway + .02f * MathF.Sin(t * .6f + i)) * Matrix4x4.CreateTranslation(at); shut[ring].Add(new(hung, tint)); if (away < 40) stick.Add(new(hung, Vector4.One)); continue; }
            Matrix4x4 place; float wide = _here ? float.Lerp(a.OpenWas, a.Open, canvas.Blend) : 1; if (now == State.Stands) place = Matrix4x4.CreateRotationX(Leans) * Matrix4x4.CreateRotationY(_here ? a.Turn : Places.Value[i].Turn) * Matrix4x4.CreateTranslation(at + new Vector3(0, .012f, 0));
            else { float u = a.Now == State.Hops ? a.Hop / (float)Math.Max(1, a.Of) : 0; place = Matrix4x4.CreateRotationX(.22f * MathF.Sin(u * MathF.PI)) * Matrix4x4.CreateRotationY(a.Turn) * Matrix4x4.CreateTranslation(at); if (wide < .06f) { shut[ring].Add(new(place, tint)); stick.Add(new(place, Vector4.One)); continue; } float r = .10f + .90f * Easing.Smooth(wide); place = Matrix4x4.CreateScale(r, 1 + .10f * (1 - r), r) * place; }
            open[ring].Add(new(place, tint)); if (away < 45) under.Add(new(place, Vector4.One));
        }
        for (int k = 0; k < 2; k++) { Workshop.Open[k].Many(canvas, [.. open[k]], "all", away < 60 ? RenderPass.Both : RenderPass.Color); Workshop.Closed[k].Many(canvas, [.. shut[k]], "all", away < 25 ? RenderPass.Both : RenderPass.Color); } Workshop.Under.Many(canvas, [.. under], "all"); Workshop.Handle.Many(canvas, [.. stick], "all");
        // Hers looks at whoever looks past it.
        var hers = Hook(Hers); var eye = hers + new Vector3(0, -.36f, .06f) - canvas.Eye; float far = eye.Length(), straight = Vector3.Dot(eye / far, canvas.Front); bool sees = far < 7 && straight is > .55f and < .93f; Workshop.Mended[sees ? 1 : 0].Draw(canvas, Matrix4x4.CreateTranslation(0, -Workshop.Long - .055f, 0) * Matrix4x4.CreateRotationX(-.05f) * Matrix4x4.CreateRotationZ(.012f * MathF.Sin(t * .7f)) * Matrix4x4.CreateTranslation(hers + new Vector3(0, .055f, .035f)), moves: true);
        if (w.Fact("kasa") == "home" && away < 60) { Workshop.Closed[0].Many(canvas, [new(Matrix4x4.CreateTranslation(0, -Workshop.Long - .055f, 0) * Matrix4x4.CreateRotationX(-.05f) * Matrix4x4.CreateTranslation(Workshop.On(Workshop.Lost.X, Workshop.Lost.Y + .055f, Workshop.Lost.Z + .035f)), new(.40f, .030f, .020f, 1))], "back", RenderPass.Both); if (!Workshop.Pair.Beside() | Show.Stage != null) Workshop.Pair.Draw(canvas, Workshop.Place(default)); }
        Lights(canvas, w, away);
        foreach (var (at, since) in _drops) { float s = (since + canvas.Blend) / 60; Instance[] all = [.. Enumerable.Range(0, 14).Select(k => { var by = new Vector3(Dice(k, 16) - .5f, .5f + .6f * Dice(k, 17), Dice(k, 18) - .5f) * 2.2f; return new Instance(Matrix4x4.CreateScale(.010f + .010f * Dice(k, 19)) * Matrix4x4.CreateTranslation(at + by * s - new Vector3(0, 4.9f * s * s, 0)), Vector4.One); })]; canvas.Scene.Batches.Add(new(Drop, all) { Passes = RenderPass.Color, Id = "umbrella-drops" }); }
        if (!_here) return; var feet = canvas.Between(_feetWas, _feet); if (!canvas.Sees(feet, 2, 130)) return; float speed = Far(_feet, _feetWas) * 60; bool still = speed < .05f; Vector3? look = _drain >= 0 ? Workshop.On(4, 1, 13) : !_wet && !_sits && still && Free(w) ? Workshop.On(3, 30, 30) : !_sits && (t % 11) < 3 ? Workshop.On(0, 22, 26) : Vector3.Distance(feet, canvas.Eye) < 5 && t % 9 < 3.5f ? canvas.Eye : null;
        People.Draw(canvas, new(Who, feet, _ahead, look, _sits, Speed: speed, Does: _sits ? Own ? Work.Pastes : Work.Sews : _carries ? Work.Wets : Work.None, Beat: _sits ? t * .28f : _throws ? (w.Tick % Throw + canvas.Blend) / Throw : _carries ? 0 : null));
    }
    private static readonly Mesh Drop = Solid.Sphere(1, 7, 4).With(new PbrMaterial(new(.55f, .62f, .66f, 1), 0, .08f));
    private static readonly Vector3[] Lanterns = [new(-3.4f, 1.62f, -2.15f), new(1.1f, 1.62f, -2.15f), Vector3.Lerp(Workshop.Mast, Workshop.Hub, .30f) + new Vector3(0, -.45f, .62f)];
    private void Lights(Canvas canvas, ProjectGame w, float away)
    {
        float hour = w.Hour, t = canvas.Time; if (hour is > 5.8f and < 17.6f) { foreach (var (at, k) in Lanterns.Select((l, k) => (l, k))) Shed.Paper.Draw(canvas, Workshop.Place(at), RenderPass.Color, copy: k + 1, light: .03f); Shed.Paper.Draw(canvas, Workshop.Place(Workshop.Lamp), RenderPass.Color, light: .03f); Workshop.Pane.Draw(canvas, Workshop.Place(default), RenderPass.Color, light: .06f); return; }
        // Two lanterns hang between them under the roof, one under the great umbrella, and in a wet night he sets a light under some of those in the yard.
        float glow = Homestead.Glow(canvas), flicker = 1 + .05f * MathF.Sin(t * 6.9f) + .04f * MathF.Sin(t * 16.1f); Shed.Paper.Draw(canvas, Workshop.Place(Workshop.Lamp), RenderPass.Color, light: glow * flicker); Workshop.Pane.Draw(canvas, Workshop.Place(default), RenderPass.Color, light: .55f * glow * (1 + .03f * MathF.Sin(t * 3.1f))); foreach (var (at, k) in Lanterns.Select((l, k) => (l, k))) Shed.Paper.Draw(canvas, Workshop.Place(at), RenderPass.Color, copy: k + 1, light: glow * (1 + .06f * MathF.Sin(t * (6 + k) + k)));
        if (away > 200) return; foreach (var at in Lanterns) canvas.Lights.Add(LocalLight.Point(Workshop.On(at.X, at.Y, at.Z), new Vector3(1, .55f, .24f) * (at.Y > 1.9f ? .34f : .40f), at.Y > 1.9f ? 7 : 8, false) with { Falloff = 1, Specular = .1f, Scatter = .2f });
        if (_wet) for (int i = 0; i < Math.Min(Spots, 42); i += 6)
        {
            if (_all[i].Now != State.Stands) continue; var (sin, cos) = SinCos(Places.Value[i].Turn); var at = Places.Value[i].At + new Vector3((float)sin * -.10f, .13f, (float)cos * -.10f); float low = 1 + .07f * MathF.Sin(t * (5 + i * .1f) + i); Shed.Paper.Draw(canvas, Matrix4x4.CreateScale(.72f) * Matrix4x4.CreateRotationY(i) * Matrix4x4.CreateTranslation(at), RenderPass.Color, copy: i + 10, light: glow * low);
            canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, .10f, 0), new Vector3(1, .56f, .25f) * .34f * low, 3.2f, false) with { Falloff = 1.4f, Specular = 0 });
        }
        canvas.Lights.Add(LocalLight.Point(Workshop.On(Workshop.Lamp.X, Workshop.Lamp.Y - .05f, Workshop.Lamp.Z), new Vector3(1, .56f, .24f) * .42f * flicker, 11, away < 24) with { Scatter = .3f, Falloff = 1.0f, Specular = .4f }); canvas.Lights.Add(LocalLight.Point(Workshop.On(Workshop.Door.X, 1.35f, Workshop.Front + .5f), new Vector3(1, .58f, .28f) * .12f, 5, false) with { Falloff = 1, Specular = .1f });
    }
    public void Reset() { _here = _stood = false; (_helps, _lost, _drain) = (0, 0, -1); _drops.Clear(); foreach (var a in _all) (a.Now, a.Shakes) = (State.Hangs, -1); }
    /// <summary>umbrellas:dry, umbrellas:rain (the hour decides which it is), umbrellas:shake in the middle of the work, umbrellas:go when they leave, umbrellas:mine with one over your head, umbrellas:free afterwards.</summary>
    private void Staged(ProjectGame w, string how) { switch (how) { case "shake": _helps = 60 * 45; _next = 1; foreach (int k in (int[])[4, 8, 27, 31, 46]) _all[k].Shakes = 200; break; case "go": _drain = 0; w.Facts["umbrellas"] = "free"; break; } }
}
