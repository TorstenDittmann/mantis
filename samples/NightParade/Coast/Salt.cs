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
/// The salt pans. Suga and Masa are sisters and have not spoken for eleven years, since one of them salted the other's field. They rake at the same time, line for line, up to
/// the row of stones, and turn round there without looking. In the rain and in the evening each stirs her own pan. Late, when she believes that the other sleeps, each puts a
/// covered bowl on the flat stone for the other. Before it gets light each comes for hers. Neither has ever said so.
/// Who comes by can carry a word from one to the other, as it was said or a little softer, and can do something about the bowls.
/// Facts: salt ("one", "two"), salt.word ("suga", "hard", "soft"), salt.back ("hard", "soft"), salt.bowl ("eaten", "together", "door"), salt.taste, salt.met.
/// </summary>
internal sealed class Salt
{
    private static readonly ConditionalWeakTable<ProjectGame, Salt> Games = [];
    public static Salt Of(ProjectGame w) => Games.GetValue(w, _ => new());
    private static readonly Vector3 Middle = SaltYard.On(0, 0, -2); private const float Used = 95;

    // ---------------------------------------------------------------- what the hours do

    /// <summary>Rake between two rains, Stir in the rain and until late, Bowls when they carry supper to the stone, Sleep, and Early when they come for it.</summary>
    internal enum Hours { Rake, Stir, Bowls, Sleep, Early }
    /// <summary>Whoever tells a story here keeps them at one of their hours with this, and gives them free with null.</summary>
    public Hours? Held; public Hours Now { get; private set; } = Hours.Sleep; private bool _here, _wet;
    private const float Sets = 21.4f, Beds = 21.9f, Wakes = 3.6f, Works = 4.8f;
    private Hours At(ProjectGame w)
    {
        if (Held is { } held) return held; float h = w.Hour, rain = Air.Over(w, Middle).Rain; _wet = _wet ? rain > .04f : rain > .12f;
        if (h is >= Beds or < Wakes) return Hours.Sleep; if (h >= Sets) return Hours.Bowls; if (h < Works) return Hours.Early; return _wet || h > 18.6f || h < 6 ? Hours.Stir : Hours.Rake;
    }
    /// <summary>Whether the two are one household again, and whether there is a wall between them.</summary>
    private static bool One(ProjectGame w) => w.Fact("salt") == "one"; private static bool Two(ProjectGame w) => w.Fact("salt") == "two";
    /// <summary>Masa puts nothing there for somebody who said such a thing.</summary>
    private static bool Sore(ProjectGame w) => w.Fact("salt.word") == "hard";
    /// <summary>The bowls that stand on the stone: on the left the one that Suga brought, on the right the one from Masa.</summary>
    public static (bool Suga, bool Masa) Bowls(ProjectGame w) => One(w) || Two(w) ? default : Together(w) && w.Hour is >= 3.6f and < 4.8f ? (true, true) : (w.Fact("salt.bowl") != "door" && w.Hour is > 21.49f or < 3.92f, !Sore(w) && w.Hour is > 21.71f or < 3.70f);
    private static bool Together(ProjectGame w) => w.Fact("salt.bowl") is "together" or "door";

    // ---------------------------------------------------------------- the two of them

    internal sealed class Sister(string id, int side)
    {
        public readonly int Side = side; public Vector3 Feet, Before, Ahead = new(0, 0, 1); internal Vector3 Goal, Toward; internal bool Here, Sits, Settled; internal float Beat; internal readonly Queue<Vector3> Road = [];
        public readonly string Id = id;
    }
    public readonly Sister Suga = new("suga", -1), Masa = new("masa", 1); private Sister[] Both => [Suga, Masa];

    /// <summary>One line of the rake takes this many ticks, there and then back, one line further on. Both begin at the outer edge.</summary>
    private const int Row = 1500, Rows = 7; private int _t;
    private (Vector3 At, Vector3 Toward) Raking(int side, bool one)
    {
        int row = _t / Row, part = _t % Row; float u = part / (float)Row, go = Easing.Smooth(Math.Clamp(u / .94f, 0, 1)), z = 3.9f - row % Rows * 1.15f, x = row % 2 == 0 ? Mix(7.3f, .75f, go) : Mix(.75f, 7.3f, go);
        // She draws the rake after her, so she goes backwards and looks at what it leaves. As one household they follow each other over both fields.
        float from = row % 2 == 0 ? 1 : -1; if (one && side < 0) z -= .62f; return (SaltYard.Feet(side * x, z), SaltYard.On(side * (x + from * 4), SaltYard.Top, z));
    }
    private void Post(ProjectGame w, Sister s)
    {
        bool one = One(w); s.Sits = false; Vector3 H(float x, float z) { var p = SaltYard.Hut(s.Side, new(x, 0, z)); return SaltYard.Feet(p.X, p.Z); } Vector3 T(float x, float z) { var p = SaltYard.Hut(s.Side, new(x, 0, z)); return SaltYard.On(p.X, .8f, p.Z); }
        switch (Now)
        {
            case Hours.Rake: (s.Goal, s.Toward) = Raking(s.Side, one); break;
            // As one household they stand on both sides of one pan.
            case Hours.Stir: if (one) { var pan = SaltYard.Hut(-1, new(0, 0, -.1f)); s.Goal = SaltYard.Feet(pan.X + s.Side * SaltYard.Beside, SaltYard.HutZ); s.Toward = SaltYard.On(pan.X, .8f, pan.Z); } else (s.Goal, s.Toward) = (H(SaltYard.Beside, 0), T(0, -.1f)); break;
            case Hours.Bowls or Hours.Early when !Two(w):
                bool together = Now == Hours.Early && (one || Together(w)); if (together || one) { s.Sits = true; s.Goal = SaltYard.Feet(s.Side * .95f, SaltYard.Stone.Z); s.Toward = SaltYard.On(0, .6f, SaltYard.Stone.Z); break; }
                // Suga goes first. Masa waits until she is gone.
                float h = w.Hour, first = Now == Hours.Bowls ? Sets : Wakes, begin = first + (s.Side < 0 ? 0 : .22f); bool goes = h > begin && h < begin + .17f && (s.Side < 0 || Now == Hours.Early || !Sore(w));
                (s.Goal, s.Toward) = goes ? (SaltYard.Feet(s.Side * .78f, SaltYard.Stone.Z + .42f), SaltYard.On(0, .5f, SaltYard.Stone.Z)) : (H(SaltYard.Beside, 0), T(0, -.1f)); break;
            default: (s.Goal, s.Toward) = (H(1.7f, -1.0f), T(.2f, 3)); s.Sits = true; break;
        }
    }

    public void Tick(ProjectGame w)
    {
        // What was done at night shows when it gets light, and never while somebody watches.
        string bowl = w.Fact("salt.bowl"); if (bowl != "" && w.Fact("salt") == "" && w.Hour is > 4.8f and < 21) { if (bowl != "eaten") w.Facts["salt"] = "one"; else if (Far(w.Hunter.Feet, Middle) > 45 || Tarry.Shut(w)) w.Facts["salt"] = "two"; }
        bool near = w.Chapter == Chapter.Free && Far(w.Hunter.Feet, Middle) < Used; if (!near) { _here = false; return; }
        var now = At(w); bool jump = !_here; if (now != Now) { Now = now; if (now == Hours.Rake) _t = 0; } _here = true; if (jump) _t = (int)(w.Hour * 9000) % (Row * Rows * 2); else if (Suga.Settled && Masa.Settled) _t++;
        foreach (var s in Both)
        {
            s.Before = s.Feet; var was = s.Goal; Post(w, s); if (!jump && Far(was, s.Goal) > .5f) Plan(s); s.Here = Now != Hours.Sleep || One(w) == false && Held != null; if (jump) { s.Road.Clear(); (s.Feet, s.Before, s.Ahead, s.Settled) = (s.Goal, s.Goal, Unit(Flat(s.Toward - s.Goal)), true); continue; }
            var way = Flat(s.Goal - s.Feet); float left = Length(way); bool rakes = Now == Hours.Rake && s.Settled; if (rakes && left < 1.5f) { s.Feet = Stand(s.Feet + Scale(Unit(way), MathF.Min(left, .022f))); s.Ahead = Turned(s.Ahead, Unit(Flat(s.Toward - s.Goal)), .06f); if (_t % 100 == 40 + s.Side * 7) w.Cue("brush", s.Feet, .16f); s.Beat = _t / 100f; continue; }
            s.Settled = left < .06f && s.Road.Count == 0; if (s.Settled) { s.Ahead = Turned(s.Ahead, Unit(Flat(s.Toward - s.Goal)), .06f); s.Beat = (w.Tick + s.Side * 41) / 170f; if (Now == Hours.Stir && (w.Tick + s.Side * 41) % 170 == 0) w.Cue("lap", SaltYard.On(SaltYard.Hut(s.Side, SaltYard.Pan).X, SaltYard.Rim, SaltYard.HutZ), .14f); continue; }
            if (s.Road.TryPeek(out var next) && Far(next, s.Feet) < .12f) s.Road.Dequeue(); var to = s.Road.Count > 0 ? s.Road.Peek() : s.Goal; way = Flat(to - s.Feet); float pace = MathF.Min(1.05f / 60, Length(way)); s.Ahead = Turned(s.Ahead, Unit(way), .10f); var step = s.Feet + Scale(Unit(way), pace); s.Feet = Stand(step);
        }
        if (One(w) && !jump && Now == Hours.Stir && w.Tick % 2400 == 600 && Far(w.Hunter.Feet, Middle) < 14 && w.VoiceTicks <= 0) { string[] all = ["“More wood,” says Masa. “I see it,” says Suga.", "“You salted it,” says Masa. “You had it coming,” says Suga. Neither of them stops stirring.", "“It was too thin yesterday,” says Suga. “It was your water,” says Masa."]; w.Speak(all[(int)(w.Tick / 2400 % all.Length)], 300); }
    }
    private static (float X, float Z) In(Vector3 p) { var d = p - SaltYard.On(0, 0, 0); var a = SaltYard.Ahead; return (d.X * a.Z - d.Z * a.X, d.X * a.X + d.Z * a.Z); }
    private static Vector3 Stand(Vector3 p) { var (x, z) = In(p); return SaltYard.Feet(x, z); }
    /// <summary>Between the huts and the sand there is a lane. One goes into a hut beside the furnace, on the side where one wants to stand, and never over the stone.</summary>
    private static void Plan(Sister s)
    {
        s.Road.Clear(); var (x, z) = In(s.Feet); var (gx, gz) = In(s.Goal); const float lane = -5.6f; static bool Within(float x, float z) => z < -6.6f && MathF.Abs(x) > 2; static float Gate(float x) => MathF.Sign(x) * (SaltYard.HutX + (MathF.Abs(x) > SaltYard.HutX ? 1.55f : -1.55f));
        bool from = Within(x, z), to = Within(gx, gz); if (from && to && MathF.Abs(Gate(x) - Gate(gx)) < .1f) return; if (from) { s.Road.Enqueue(SaltYard.On(Gate(x), 0, MathF.Max(z, -7.6f))); s.Road.Enqueue(SaltYard.On(Gate(x), 0, lane)); } else if (to) s.Road.Enqueue(SaltYard.On(x, 0, lane));
        if (to) { s.Road.Enqueue(SaltYard.On(Gate(gx), 0, lane)); s.Road.Enqueue(SaltYard.On(Gate(gx), 0, -7.6f)); } else if (from && gz > lane && MathF.Abs(gz - lane) > .8f && MathF.Abs(gx) < 1.2f) s.Road.Enqueue(SaltYard.On(gx, 0, lane));
    }
    private static Vector3 Turned(Vector3 from, Vector3 to, float by) { double a = Math.Atan2(from.X, from.Z), b = Math.Atan2(to.X, to.Z), d = Math.IEEERemainder(b - a, 2 * Math.PI); a += Math.Clamp(d, -by, by); var (s, c) = SinCos(a); return new((float)s, 0, (float)c); }

    // ---------------------------------------------------------------- what the hands can do

    /// <summary>Whoever speaks first in a line speaks from where they stand.</summary>
    public static Vector3? Mouth(ProjectGame w, string text)
    {
        int suga = text.IndexOf("says Suga", StringComparison.Ordinal), masa = text.IndexOf("says Masa", StringComparison.Ordinal); if (suga < 0 && masa < 0) return null; var n = Of(w); var s = masa < 0 || suga >= 0 && suga < masa ? n.Suga : n.Masa; return s.Here ? s.Feet + new Vector3(0, s.Sits ? .9f : 1.35f, 0) : null;
    }
    /// <summary>Where the bowl of the salt carrier lies while she is on the road: on the front edge of the left stove, at the corner.</summary>
    private static Vector3 Upside(float up) { var p = SaltYard.Hut(-1, new(1.0f, SaltYard.Rim + .005f + up, .872f)); return SaltYard.On(p.X, p.Y, p.Z); }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (!n._here) yield break; string word = w.Fact("salt.word"), back = w.Fact("salt.back"); bool one = One(w), two = Two(w);
        foreach (int side in (int[])[-1, 1]) if (!(one && side > 0)) { var p = SaltYard.Hut(side, SaltYard.Heap); yield return new("salt.taste" + side, SaltYard.On(p.X, SaltYard.Low(p.X, p.Z) + .5f, p.Z), "Taste the salt", g => Tastes(g, side)) { Reach = 2.2f }; }
        if (Travellers.Away(w, "tazu")) yield return new("salt.tazu", Upside(.05f), "Look at the bowl", g => g.Tell("A bowl, upside down on the edge of the stove. It is the only one that has no dust.", 360)) { Reach = 2.2f };
        // By day one can speak with them. They answer, but only whoever stands there.
        if (n.Now is Hours.Rake or Hours.Stir)
        {
            Vector3 Head(Sister s) => s.Feet + new Vector3(0, 1.4f, 0); void Met(ProjectGame g) => g.Facts["salt.met"] = "1";
            if (one) { foreach (var s in n.Both) yield return new("salt.talk", Head(s), s.Side < 0 ? "Talk to Suga" : "Talk to Masa", g => g.Speak(s.Side < 0 ? "“One pan is less wood,” says Suga. “That is all.”" : "“She never could cook,” says Masa. “I ate it for eleven years.”", 340)) { Reach = 3.2f }; yield break; }
            if (two) { foreach (var s in n.Both) yield return new("salt.talk", Head(s), s.Side < 0 ? "Talk to Suga" : "Talk to Masa", g => g.Speak(s.Side < 0 ? "“I hear nothing from over there,” says Suga. “It is good to hear nothing.”" : "“It keeps the wind off,” says Masa, and pats the sacks.", 340)) { Reach = 3.2f }; yield break; }
            if (word is "") yield return new("salt.suga", Head(n.Suga), "Talk to Suga", g => { Met(g); g.Facts["salt.word"] = "suga"; g.Speak("“Tell the one over there that her smoke comes into my hut,” says Suga. “Tell her it stinks like her cooking.”", 460); }) { Reach = 3.2f };
            else if (word is "suga")
            {
                yield return new("salt.hard", Head(n.Masa) + new Vector3(0, .16f, 0), "Tell Masa what her sister said", g => { g.Facts["salt.word"] = "hard"; g.Speak("Masa’s hands stop. “My cooking,” she says. “Then she needs nothing from me.” She does not say anything more, and the hands go on.", 480); }) { Reach = 3.2f };
                yield return new("salt.soft", Head(n.Masa) - new Vector3(0, .22f, 0), "Say only that the smoke bothers her", g => { g.Facts["salt.word"] = "soft"; g.Speak("“She said that? She asked?” says Masa. “Tell her I will hang the mat lower. Tell her that her fire is too hot. It always was.”", 480); }) { Reach = 3.2f };
            }
            else if (back == "")
            {
                if (word == "soft") { yield return new("salt.back.soft", Head(n.Suga) + new Vector3(0, .16f, 0), "Say that Masa hangs the mat lower", g => { g.Facts["salt.back"] = "soft"; g.Speak("“Lower,” says Suga. She looks at her own fire for a while. Then she takes a piece of wood out of it.", 420); }) { Reach = 3.2f }; yield return new("salt.back.hard", Head(n.Suga) - new Vector3(0, .22f, 0), "Say that Masa calls her fire too hot", g => { g.Facts["salt.back"] = "hard"; g.Speak("“She was burned at my fire once,” says Suga. “She was six.” And after a while: “I carried her home.”", 420); }) { Reach = 3.2f }; }
                else yield return new("salt.back.none", Head(n.Suga), "Tell Suga that Masa said nothing", g => { g.Facts["salt.back"] = "hard"; g.Speak("“Nothing,” says Suga. “She said that yesterday too.”", 340); }) { Reach = 3.2f };
            }
            else { yield return new("salt.talk", Head(n.Suga), "Talk to Suga", g => g.Speak("“We rake when it is dry,” says Suga. “She rakes when I rake. She thinks I do not see it.”", 380)) { Reach = 3.2f }; }
            if (word is not "suga") yield return new("salt.masa", Head(n.Masa), "Talk to Masa", g => { Met(g); g.Speak(g.Fact("salt.taste") == "2" ? "“Mine is better,” says Masa. “Everybody tastes that.”" : "“That was a good field,” says Masa. “Ask her what she did with it. No. Do not ask her.”", 380); }) { Reach = 3.2f };
            yield break;
        }
        var (suga, masa) = Bowls(w); var stone = SaltYard.On(0, SaltYard.Stone.Y + .06f, SaltYard.Stone.Z); if (!(suga || masa) || w.Fact("salt.bowl") != "" || n.Both.Any(s => s.Here && Far(s.Feet, stone) < 1.6f)) yield break;
        if (suga && masa)
        {
            yield return new("salt.push", stone, "Push the two bowls together", g => { g.Facts["salt.bowl"] = "together"; g.Cue("cup", SaltYard.On(0, .5f, SaltYard.Stone.Z), .5f); g.Tell("They touch. Under one cloth there are now two suppers, and whoever comes first will have to wait.", 380); }) { Reach = 2.0f };
            yield return new("salt.eat", SaltYard.On(-.24f, SaltYard.Stone.Y - .02f, SaltYard.Stone.Z), "Eat what is in the bowl", Eats) { Reach = 2.0f };
        }
        else
        {
            yield return new("salt.door", stone, "Carry the bowl to Masa’s hut", g => { g.Facts["salt.bowl"] = "door"; g.Cue("cup", g.Hunter.Feet, .4f); g.Tell("You put it down beside her sandals. It is still warm.", 320); }) { Reach = 2.0f };
            yield return new("salt.eat", SaltYard.On(-.24f, SaltYard.Stone.Y - .02f, SaltYard.Stone.Z), "Eat what is in the bowl", Eats) { Reach = 2.0f };
        }
    }
    private static void Eats(ProjectGame g) { g.Facts["salt.bowl"] = "eaten"; g.Cue("chew", g.Hunter.Eyes, .5f); g.Tell("Rice, radish, a piece of fish without bones. Somebody has taken the bones out, one by one.", 400); }
    private static void Tastes(ProjectGame g, int side)
    {
        string was = g.Fact("salt.taste"), own = side < 0 ? "suga" : "masa"; g.Cue("chew", g.Hunter.Eyes, .15f); if (was == "" || was == own) { g.Facts["salt.taste"] = own; g.Tell("Coarse, a little damp, and sweet at the end.", 240); return; } g.Facts["salt.taste"] = "2"; g.Tell("Coarse, a little damp, and sweet at the end. It is the same salt.", 300);
    }

    // ---------------------------------------------------------------- the picture

    private const float Reach = 430, Late = 60; private static bool _made; private ParticleEmitter[]? _steam, _smoke; private readonly ParticleEmitter[]?[] _fire = new ParticleEmitter[2][];
    /// <summary>What one sees of the pans from the water: a white column over each roof that leans inland. Masa's is thin, until the two of them speak.</summary>
    private static ParticleEffect Column(float size) => EffectLibrary.Smoke(size, .92f).Layers[0].Effect with { Capacity = 96, Rate = 2.6f, Lifetime = new(24, 30), ShapeSize = new(.35f * size), Spread = .07f, Speed = new(1.5f, 1.8f), Gravity = new(0, .03f, 0), Drag = .05f, Size = new(1.5f * size, 2.1f * size), SizeCurve = new(.6f, 1.3f, 2.1f, 3.0f), Opacity = new(.35f, .95f, .75f, 0) };
    private readonly List<Instance> _lit = []; private readonly ParticleEmitter?[] _column = new ParticleEmitter?[3];
    private static void Come() { if (_made || OperatingSystem.IsBrowser()) return; _made = true; Backstage.Run(() => { foreach (var piece in People.Ahead(("suga", Likeness.Kind.Out, false), ("masa", Likeness.Kind.Out, false), ("suga", Likeness.Kind.Out, true), ("masa", Likeness.Kind.Out, true))) piece(); }); }
    public void Draw(Canvas canvas, ProjectGame w)
    {
        float away = Vector3.Distance(canvas.Eye, Middle), t = canvas.Time, hour = w.Hour; if (away > Reach) return; if (away < 190) Come(); bool one = One(w), two = Two(w); bool ready = !SaltYard.Fields.Beside() & !SaltYard.Huts[0].Beside() & !SaltYard.Huts[1].Beside() & !SaltYard.Boils.Beside() & (!one || !SaltYard.Cold.Beside()) & (!two || !SaltYard.Sacks.Beside()); if (!ready && Show.Stage != null) foreach (var piece in SaltYard.Parts()) piece(); else if (!ready && away > Late) return;
        if (!canvas.Sees(Middle, 22, Reach)) return; SaltYard.Fields.Draw(canvas, SaltYard.Place(default)); if (two) SaltYard.Sacks.Draw(canvas, SaltYard.Place(default));
        for (int i = 0; i < 2; i++)
        {
            int side = i * 2 - 1; Vector3 foot = new(side * SaltYard.HutX, 0, SaltYard.HutZ); var at = SaltYard.Place(foot); if (canvas.Sees(at.Translation + new Vector3(0, 2, 0), 5, Reach)) SaltYard.Huts[i].Draw(canvas, at);
            if (one && side > 0) { SaltYard.Cold.Draw(canvas, at); continue; } SaltYard.Boils.Draw(canvas, at); if (!Burns(w)) continue;
            // Two fires on the dark shore: one sees them from the pier. The steam goes out under the ridge at both ends.
            var pan = Vector3.Transform(SaltYard.Pan, at); if (away < 260) { var steam = (_steam ??= [.. new[] { -1, 1 }.Select(s => new ParticleEmitter(EffectLibrary.Smoke(.80f, .80f).Layers[0].Effect, 61 + (uint)s, SaltYard.On(s * SaltYard.HutX, SaltYard.Rim + .15f, SaltYard.HutZ - .1f), 0))])[i]; steam.Advance(t); steam.Draw(canvas.Scene); var smoke = (_smoke ??= [.. new[] { -1, 1 }.Select(s => new ParticleEmitter(EffectLibrary.Smoke(.34f, .50f).Layers[0].Effect, 71 + (uint)s, SaltYard.On(s * SaltYard.HutX, 3.75f, SaltYard.HutZ), 0))])[i]; smoke.Advance(t); smoke.Draw(canvas.Scene); }
            if (away is > 34 and < Reach)
            {
                int which = side < 0 ? 0 : two ? 2 : 1; var column = _column[which] ??= new(Column(which == 1 ? .62f : 1.25f), 91 + (uint)which, SaltYard.On(side * SaltYard.HutX, 4.6f, SaltYard.HutZ), t - 32) { Wind = new(.42f, 0, -.62f) }; column.Advance(t); column.Draw(canvas.Scene);
            }
            // Masa's fire is the lower one, until the two of them speak. From the pier one sees that they are not one house.
            float strong = side > 0 && !two ? .42f : 1, low = SaltYard.Low(foot.X, foot.Z + .6f); var mouth = Vector3.Transform(new Vector3(0, low + .10f, .42f), at); if (away < 34) foreach (var fire in _fire[i] ??= [new(EffectLibrary.Flames(i == 0 ? .17f : .12f), 81 + (uint)i, mouth, 0), new(EffectLibrary.Embers(.18f), 83 + (uint)i, mouth, 0)]) { fire.Advance(t); fire.Draw(canvas.Scene); }
            float dark = MathF.Max(Easing.Smooth((hour - 17) / 1.4f), Easing.Smooth((6.4f - hour) / 1.2f)), f = t + i * 5.3f, flicker = 1 + .16f * (.5f * MathF.Sin(f * 8.3f) + .3f * MathF.Sin(f * 21.7f) + .4f * MathF.Sin(f * 2.9f)); float near = Vector3.Distance(canvas.Eye, mouth);
            // At night two fires on the shore.
            if (dark > .02f && near > 24) { var flame = Vector3.Transform(new Vector3(0, low + 1.25f, 2.3f), at); if (Island.Wayside.Burning(canvas, flame, 1.5f, .016f, 1.5f * dark * strong * flicker, 50 + i) is { } one_) _lit.Add(one_);
                // The land hides the fires from the water, so one sees what they light: the steam where it leaves the roof.
                var glow = SaltYard.On(side * SaltYard.HutX, 5.0f, SaltYard.HutZ); if (away > 40 && Island.Wayside.Burning(canvas, glow, 3.0f, .030f, 1.1f * dark * strong * flicker, 54 + i) is { } over) _lit.Add(over); }
            canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new Vector3(.03f * MathF.Sin(f * 5.1f), low + .32f, 1.10f), at), new Vector3(1, .42f, .14f) * (.16f + .40f * dark) * strong * flicker, 9, near < 22) with { Scatter = .3f, Falloff = 1.4f });
        }
        Island.Wayside.Flames(canvas, _lit, "salt-flames"); _lit.Clear();
        var (suga, masa) = Bowls(w); string bowl = w.Fact("salt.bowl"); if (away < 40)
        {
            float gap = bowl is "together" ? .085f : .23f; void Set(int side, bool eaten) => (eaten ? SaltYard.Eaten : SaltYard.Full).Draw(canvas, SaltYard.Place(new(side * gap, SaltYard.Stone.Y, SaltYard.Stone.Z), side < 0 ? .12f : -.2f), copy: side + 1);
            bool meal = Together(w) && hour is >= 3.6f and < 4.8f; if (suga) Set(-1, bowl == "eaten" || meal); if (masa) Set(1, meal); if (bowl == "door" && !one && hour is > 20 or < 3.6f) { var p = SaltYard.Hut(1, new(1.6f, 0, 1.7f)); SaltYard.Full.Draw(canvas, SaltYard.Place(new(p.X, SaltYard.Low(p.X, p.Z) + .01f, p.Z)), copy: 5); }
            if (one) { SaltYard.Seats.Draw(canvas, SaltYard.Place(new(0, SaltYard.Low(0, SaltYard.Stone.Z), SaltYard.Stone.Z))); Set(-1, true); Set(1, true);
                // Now that they need not hide it there is a lamp between them.
                var lamp = SaltYard.On(0, SaltYard.Stone.Y + .13f, SaltYard.Stone.Z - .16f); bool lit = hour is > 17.6f and < 23 or > 3.5f and < 5.6f; Shed.Paper.Draw(canvas, Matrix4x4.CreateScale(.8f) * Matrix4x4.CreateRotationY(SaltYard.Turn + .3f) * Matrix4x4.CreateTranslation(lamp), RenderPass.Color, light: lit ? Homestead.Glow(canvas) : .03f);
                if (lit) canvas.Lights.Add(LocalLight.Point(lamp + new Vector3(0, .22f, 0), new Vector3(1, .56f, .24f) * .16f * (1 + .05f * MathF.Sin(t * 6.3f)), 7, true) with { Scatter = .3f, Falloff = 1.0f, Specular = .3f }); }
        }
        if (Travellers.Away(w, "tazu") && Vector3.Distance(canvas.Eye, Upside(0)) < 30) Travellers.Upside.Draw(canvas, Matrix4x4.CreateTranslation(Upside(0)));
        foreach (var s in Both)
        {
            if (!s.Here) continue; var feet = canvas.Between(s.Before, s.Feet); if (!canvas.Sees(feet, 2, 130)) continue; float far = Vector3.Distance(feet, canvas.Eye), speed = Far(s.Before, s.Feet) * 60; bool works = (s.Settled || Now == Hours.Rake && s.Road.Count == 0 && speed < 1.4f) && Now is Hours.Rake or Hours.Stir && s.Road.Count == 0;
            // Each looks at whoever comes. At the row of stones both look away.
            var other = s == Suga ? Masa : Suga; Vector3? look = far < 6 && (t + s.Side * 2) % 8 < 3.5f ? canvas.Eye : one ? canvas.Between(other.Before, other.Feet) + new Vector3(0, other.Sits && other.Settled ? .8f : 1.35f, 0) : null;
            People.Draw(canvas, new(s.Id, feet, s.Ahead, look, s.Sits && s.Settled, Barefoot: true, Speed: speed, Does: works ? Doing(Now) : Work.None, Beat: works ? s.Beat : null));
        }
    }
    private bool Burns(ProjectGame w) => Now != Hours.Sleep || w.Hour is > 21.8f and < 23.2f || !_here;
    private static Work Doing(Hours now) => now == Hours.Rake ? Work.Rakes : Work.Stirs;
    public void Reset() => _here = false;
}
