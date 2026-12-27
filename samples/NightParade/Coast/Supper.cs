using System.Numerics;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// The evening of Amagaura. Before the light goes, Haru and Heita carry the nets in from the pier, on a cane between their shoulders, and lay them down beside the man who mends them. Meanwhile Tome has lit a fire on the beach
/// and hung a pot over it, and when the nets lie there they sit down round it and eat. As long as something knocks at the boats the house of Isa stays shut. Afterwards she comes out as well, with both children.
/// </summary>
internal sealed class Supper
{
    // ---------------------------------------------------------------- the places

    private static Vector3 On(float x, float z) => Ground.On(Amagaura.On(x, 0, z));
    /// <summary>The fire, between the pier and the hall of the boats.</summary>
    public static readonly Vector3 Fire = On(-4.4f, -37.6f);
    private static readonly Vector3 Heap = On(-6.6f, -32.9f);
    /// <summary>A place at the fire: which way from it, seen from who looks out to sea.</summary>
    public static Vector3 Seat(float turn, float far = 1.42f) => On(-4.4f + Sin(turn) * far, -37.6f + Cos(turn) * far);
    /// <summary>From the head of the pier over its boards to the heap.</summary>
    private static readonly Vector3[] Way = [Amagaura.On(0, 0, -11), Amagaura.On(0, 0, -29.2f), On(-1.4f, -31.6f), On(-5.6f, -32.6f)];
    private static readonly float[] Along = [.. Enumerable.Range(0, Way.Length).Select(i => { float s = 0; for (int k = 1; k <= i; k++) s += Far(Way[k], Way[k - 1]); return s; })];
    private static Vector3 At(float s) { int k = 1; while (k < Way.Length - 1 && s > Along[k]) k++; return Mix(Way[k - 1], Way[k], Math.Clamp((s - Along[k - 1]) / (Along[k] - Along[k - 1]), 0, 1)); }

    /// <summary>How far they walk one behind the other, and where they take the cane up.</summary>
    private const float Apart = 2.7f, Pace = .82f;
    public static Vector3 First => At(Apart); public static Vector3 Last => At(0); public static Vector3 Inland => Amagaura.On(0, 0, -30);

    // ---------------------------------------------------------------- the nets

    private float _s, _before; private int _down; private bool _on;
    /// <summary>How many of them lie there already this evening.</summary>
    public int Lie { get; private set; }
    /// <summary>Whether they have a net on their shoulders.</summary>
    public bool Carries => _on;

    /// <summary>One step of the two with a net. The one ahead goes first and the other keeps the distance, because the cane does.</summary>
    public void Haul(Neighbours.One haru, Neighbours.One heita)
    {
        if (!_on) { if (!haru.Settled || !heita.Settled || ++_down < 50) return; (_on, _down, _s, _before) = (true, 0, 0, 0); }
        _before = _s; float left = Along[^1] - Apart - _s; if (left > 0) { _s += MathF.Min(left, Pace / 60); Step(haru, _s + Apart); Step(heita, _s); return; }
        if (++_down < 40) return; (_on, _down) = (false, 0); Lie = Math.Min(3, Lie + 1); foreach (var a in (Neighbours.One[])[haru, heita]) (a.At, a.Goes) = (null, null);
    }
    private static void Step(Neighbours.One a, float s) { var to = At(s); a.Feet = Ground.Walk(a.Feet, Flat(to - a.Feet), .12f); a.Ahead = Turn(a.Ahead, Unit(Flat(At(s + .5f) - At(s - .2f))), .08f); }
    /// <summary>Whatever comes between, a net that is on the way is left where the others lie.</summary>
    public void Rests(bool evening) { if (_on) Lie = Math.Min(3, Lie + 1); (_on, _down) = (false, 0); if (evening) Lie = 3; }
    public void Morning() { Rests(false); Lie = 0; }

    // ---------------------------------------------------------------- what stands there

    private static readonly Look Clay = new("stoneware", new Wear(.4f, .3f) { Tint = new(.34f, .25f, .22f, 1) });
    private static readonly House Hearth = new("supper-hearth", (m, fine, _) =>
    {
        for (int i = 0; i < 9; i++) { float a = i * Tau / 9; m.Stone(Looks.Field, new(Cos(a) * .43f, .05f, Sin(a) * .43f), new Vector3(.24f, .19f, .20f) * (.8f + .45f * Maker.Dice(i, 5201)), a, .6f, new(.62f, .60f, .62f), 9); }
        for (int i = 0; i < 6; i++) { float a = i * 1.05f; var o = new Vector3(Cos(a), 0, Sin(a)); m.Log(Looks.Smoked, o * .37f + new Vector3(0, .06f, 0), o * -.06f + new Vector3(0, .19f, 0), .042f, .034f, default, new(.42f, .33f, .28f), .1f, 6); }
        // Three canes, tied where they cross, and the pot on a cord.
        for (int i = 0; i < 3; i++) { float a = i * Tau / 3 + .5f; var o = new Vector3(Cos(a), 0, Sin(a)); m.Log(Looks.Damp, o * .70f - new Vector3(0, .15f, 0), o * -.10f + new Vector3(0, 1.62f, 0), .034f, .026f, default, new(.85f, .72f, .58f), .05f, 7); }
        m.Lash(Looks.Rope, new(0, 1.44f, 0), Vector3.UnitY, .062f, .014f, 3); m.Tube(Looks.Smoked, [new(0, 1.44f, 0), new(0, .80f, 0)], _ => .011f, null, 5);
        m.Tube(Looks.Iron, [.. Enumerable.Range(0, 13).Select(i => { float a = i * PI / 12; return new Vector3(Cos(a) * .235f, .60f + Sin(a) * .22f, 0); })], _ => .010f, null, 5);
        m.Turned(Clay, new(0, .33f, 0), [new(0, 0), new(.13f, .005f), new(.225f, .08f), new(.262f, .18f), new(.245f, .27f), new(.262f, .295f), new(.232f, .295f), new(.222f, .262f), new(0, .262f)], null, 22);
        m.Turned(Looks.Straw, new(0, .580f, 0), [new(0, .016f), new(.12f, .014f), new(.222f, .010f)], new(1.25f, .82f, .36f), 18); for (int i = 0; i < 7; i++) { float a = i * 2.4f, r = .05f + .022f * i; m.Box(Looks.Hinoki, new(.055f, .022f, .035f), Matrix4x4.CreateRotationY(a * 1.7f) * Matrix4x4.CreateTranslation(Cos(a) * r, .598f, Sin(a) * r), i % 3 == 0 ? new(.95f, .36f, .10f) : i % 3 == 1 ? new(1.3f, 1.25f, 1.1f) : new(.28f, .48f, .16f), .006f); }
    }, 1.8f) { Plain = 26 };
    private static readonly House Mats = new("supper-mat", (m, _, _) => { m.Box(Looks.Straw, new(.68f, .024f, .62f), Matrix4x4.CreateTranslation(0, .016f, .05f), new(1.25f, 1.08f, .74f), .006f); foreach (int s in (int[])[-1, 1]) m.Box(Looks.Hemp, new(.05f, .028f, .64f), Matrix4x4.CreateTranslation(s * .33f, .017f, .05f), new(.13f, .17f, .30f), .006f); }, .6f) { Plain = 14 };
    private static readonly House Net = new("supper-net", (m, _, _) => { Pier.Net(m, 0, .02f, -.80f, .80f, .78f, -1, 240, 2.1f); Pier.Net(m, 0, .02f, -.72f, .74f, .66f, 1, 290, 2.1f); }, 1.4f) { Plain = 30 };
    private static readonly House Cane = new("supper-cane", (m, _, _) => m.Bamboo(Looks.Bamboo, new(0, 0, -Apart / 2 - .34f), new(0, 0, Apart / 2 + .34f), .030f, new(.95f, .86f, .62f)), 1.8f);
    private static readonly House Bundle = new("supper-bundle", (m, fine, _) => { var was = m.At; m.At = fine.At = Matrix4x4.CreateTranslation(-1.72f, 0, 2.15f) * was; Pier.Bundle(m, fine); m.At = fine.At = was; }, 1.2f) { Plain = 24 };
    private static readonly House Scoop = new("supper-ladle", (m, _, _) => { m.Log(Looks.Bamboo, new(0, 0, .12f), new(0, 0, -.40f), .011f, .011f, default, new(1.1f, .95f, .65f), 0, 6); m.Turned(Looks.Bamboo, new(0, -.02f, -.43f), [new(0, 0), new(.040f, .004f), new(.048f, .05f), new(.042f, .05f), new(0, .014f)], new(1.05f, .85f, .55f), 10); }, .6f);
    public static IEnumerable<Action> Parts() { foreach (var h in (House[])[Hearth, Mats, Net, Cane, Bundle, Scoop, Boards, Mallet]) yield return () => { while (h.Ahead()) { } }; }

    /// <summary>The right hand lies on the cane that lies on the shoulder, and the back gives way a little below it.</summary>
    public static void Bears(Stance s) => s.Bend("spine", 0, .10f, -.05f).Bend("chest", 0, .05f, -.04f).Bend("neck", 0, -.08f, .06f).Hold(false, new(-.155f, 1.262f, .175f), new(0, 0, 1), new(-.2f, 1, 0), .9f, new(-1, -.5f, .5f));
    /// <summary>She stirs, slowly, and looks into the steam.</summary>
    public static Action<Stance> Stirs(float time) => s =>
    {
        float a = time * 1.25f; s.Bend("spine", 0, .16f).Bend("chest", -.10f, .12f).Hold(false, new(-.10f + .035f * Cos(a), .60f, .42f + .035f * Sin(a)), new(-.05f + .10f * Cos(a), 1, -.42f), new(.3f, .1f, 1), 1, new(-1, -.4f, -.3f));
    };

    // ---------------------------------------------------------------- the pier

    /// <summary>A place on the boards of the pier where they work: how far to its side, and how far from the new boards toward the sea.</summary>
    public static Vector3 Works(float x, float z) => Amagaura.On(x, .012f, -18.4f + z);
    /// <summary>He kneels before the new boards with a mallet. It goes up slowly, comes down three times, and then his hand feels whether it is even.</summary>
    public static Action<Stance> Nails(float time) => s =>
    {
        float t = time % 6.4f, hit = t < 4.5f ? t / 1.5f % 1 : 0, up = t < 4.5f ? Sin(PI * MathF.Min(1, hit / .72f) * .5f) * (hit < .72f ? 1 : MathF.Max(0, 1 - (hit - .72f) / .10f)) : 0, feels = t < 4.5f ? 0 : Sin(PI * (t - 4.5f) / 1.9f); s.Bend("spine", 0, .30f - .12f * up).Bend("chest", -.12f + .10f * up, .20f - .10f * up).Bend("neck", 0, .10f);
        s.Hold(false, new(-.10f, .30f + .42f * up, .46f - .10f * up), new(.35f, .12f, 0), new(0, -.25f + .9f * up, 1), 1, new(-1, .1f, -.3f)); s.Arm(true, new(.13f + .05f * feels, .115f + .02f * feels, .44f + .07f * feels), new(-.25f, -.12f, 1), new(0, -1, 0), .1f);
    };
    private static readonly House Boards = new("supper-boards", (m, _, _) =>
    {
        // Three that are still yellow, between those that the sea has made grey, and three more that wait.
        for (int i = 0; i < 3; i++) m.Timber(Looks.Hinoki, new(-Pier.Half - .03f, .012f, (i - 1) * .245f), new(Pier.Half + .03f, .012f, (i - 1) * .245f), .232f, .034f, Vector3.UnitZ, new Vector3(1.28f, 1.02f, .68f) * (.93f + .06f * (i % 2)), .004f);
        for (int i = 0; i < 3; i++) m.Timber(Looks.Hinoki, new(-.62f + .05f * i, .045f + .04f * i, -1.9f), new(-.66f + .02f * i, .045f + .04f * i, -3.6f), .20f, .034f, Vector3.UnitX, new Vector3(1.25f, 1.0f, .68f) * (.9f + .05f * i), .004f);
        for (int i = 0; i < 5; i++) m.Log(Looks.Clean, new(.62f + .05f * i, .035f, -.55f - .03f * i), new(.60f + .05f * i, .035f, -.36f - .03f * i), .012f, .008f, default, new(1.2f, .98f, .7f), 0, 5);
    }, 2.6f) { Plain = 14 }, Mallet = new("supper-mallet", (m, _, _) => { m.Log(Looks.Smoked, new(0, 0, -.10f), new(0, 0, .22f), .013f, .013f, default, new(1.1f, .9f, .7f), 0, 6); m.Log(Looks.Damp, new(0, -.085f, .24f), new(0, .085f, .24f), .042f, .042f, default, new(1.3f, 1.02f, .72f), 0, 9); }, .5f);
    private static void Pier_(Canvas canvas, ProjectGame w, Neighbours all)
    {
        if (Answers.How(w, "ladle") == "") return; var at = Works(0, 0); if (!canvas.Sees(at, 4, 140)) return; Boards.Draw(canvas, Matrix4x4.CreateRotationY(Atan2(Bay.Out.X, Bay.Out.Z)) * Matrix4x4.CreateTranslation(at));
        if (all["heita"] is { Settled: true } heita && heita.At is { Sits: true, Does: Work.None } && Far(heita.Feet, at) < 2 && canvas.Sees(heita.Feet, 1, 50)) Mallet.Draw(canvas, People.Tools("heita").Right, moves: true);
    }

    /// <summary>The seconds of that, counted from the ticks, and which of the three strokes lands in this one: 0, 1, 2, or -1. See Sounds/Hands.cs.</summary>
    public static float Nailed(long tick, float blend) => (tick % 96000 + blend) / 60;
    public static int Strikes(long tick) => tick % 384 is 74 or 164 or 254 ? (int)(tick % 384 / 90) : -1;
    /// <summary>It burns while somebody sits there, and glows for a while when they have gone.</summary>
    public static float Burns(ProjectGame w, Neighbours all) { float hour = w.Hour < 12 ? w.Hour + 24 : w.Hour; return all.Now is Neighbours.Hours.Nets or Neighbours.Hours.Supper && all["tome"].Here ? 1 : Math.Clamp((22.5f - hour) / 2, 0, .4f) * (hour > 17 ? 1 : 0); }

    private ParticleEmitter[]? _fire;
    public void Draw(Canvas canvas, ProjectGame w, Neighbours all)
    {
        if (Vector3.Distance(canvas.Eye, Fire) > 220) return; float hour = w.Hour < 12 ? w.Hour + 24 : w.Hour, t = canvas.Time; Pier_(canvas, w, all); bool cooks = all.Now is Neighbours.Hours.Nets or Neighbours.Hours.Supper;
        for (int i = 0; i < Lie; i++) { var at = Heap + Amagaura.On(i == 1 ? -1.15f : i == 2 ? -.35f : 0, 0, i == 2 ? 1.0f : i * .2f) - Amagaura.On(0, 0, 0); if (canvas.Sees(at, 2, 90)) Bundle.Draw(canvas, Matrix4x4.CreateScale(1 - .12f * i) * Matrix4x4.CreateRotationY(i * 2.1f) * Matrix4x4.CreateTranslation(Ground.On(at)), copy: i); }
        if (_on && all["haru"].Here && all["heita"].Here && canvas.Sees(all["haru"].Feet, 3, 110))
        {
            // The cane lies where their shoulders are, and what hangs on it swings after them.
            Vector3 a = Shoulder("heita"), b = Shoulder("haru"); if (a.Y > -500 && b.Y > -500) { var on = Vector3.Normalize(b - a); var at = Matrix4x4.CreateWorld((a + b) / 2, -on, Vector3.UnitY); Cane.Draw(canvas, at, moves: true); Net.Draw(canvas, Matrix4x4.CreateRotationZ(.07f * Sin(t * 5.2f) + .03f * Sin(t * 2.3f)) * at, moves: true); }
        }
        if (canvas.Sees(Fire, 2, 140)) Hearth.Draw(canvas, Matrix4x4.CreateTranslation(Fire)); foreach (var a in all.All) if (a.Settled && a.At is { Sits: true, Face: "fire" } && canvas.Sees(a.Feet, 1, 60)) Mats.Draw(canvas, Matrix4x4.CreateRotationY(Atan2(a.Ahead.X, a.Ahead.Z)) * Matrix4x4.CreateTranslation(a.Feet), copy: a.Id[0]);
        if (cooks && all["tome"] is { Settled: true } tome && canvas.Sees(tome.Feet, 2, 40)) Scoop.Draw(canvas, Matrix4x4.CreateRotationY(PI) * People.Tools("tome").Right, moves: true);
        float burns = Burns(w, all); if (burns <= .02f) return; var fire = Fire + new Vector3(0, .17f, 0);
        if (burns > .5f && canvas.Sees(fire, 2, 200)) foreach (var one in _fire ??= [new(EffectLibrary.Flames(.27f), 5210, fire, 0), new(EffectLibrary.Embers(.20f), 5211, fire, 0)]) { one.Advance(t); one.Draw(canvas.Scene); }
        float flicker = 1 + .08f * Sin(t * 8.7f) + .06f * Sin(t * 18.3f), late = .35f + .65f * Math.Clamp((hour - 17.2f) / .9f, 0, 1); canvas.Lights.Add(LocalLight.Point(Fire + new Vector3(.03f * Sin(t * 6), .62f, .03f * Cos(t * 5)), new Vector3(1, .48f, .18f) * 1.05f * burns * late * flicker, 11, Vector3.Distance(canvas.Eye, Fire) < 18) with { Scatter = .16f, Falloff = 1.3f });
    }
    private static Vector3 Shoulder(string id) => Vector3.Transform(new Vector3(-.155f, 1.262f, 0), People.Place(id));
}
