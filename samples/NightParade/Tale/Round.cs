using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Blade;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Tale;

using Now = Parade.Now;
using Kind = Parade.Kind;
using Walker = Parade.Walker;
using Bone = MantisProject.Bone;

/// <summary>
/// Whoever leads them and lets the lantern go out has all of them round about, in the dark. They come one after another, and one hears who it is before one sees it: a hop, iron on stone, something wet, paper.
/// Each has one blow and one answer to it. What is hit falls apart into what it was made of. The lantern can be lit once more, and as long as it burns nobody comes nearer, but it does not burn for long.
/// Then nobody comes any more, and there are still some of them. They stand there and wait. Whoever wants the end has to go to each. Whoever lights the lantern now has them behind the light again.
/// Facts: "parade.end" = dark. "round.fell": who does not come again when one has fallen and stands up. Whom one has settled on this island is among those that do not come.
/// </summary>
internal static partial class Round
{
    /// <summary>How far away they stand, how far when a lamp burns, and how long they are heard before they strike.</summary>
    private const float Round_ = 5.6f, Shy = 8.2f; private const int Known = 84, New = 116, Spared = 90, Oil = 260;

    internal enum Moods { Stands, Calls, Strikes, Open, Back, Falls, Lies, Guards, Circles }

    /// <summary>One of them, as far as it fights.</summary>
    internal sealed partial class Shade(ProjectGame w, Ring ring, Walker who, float angle) : Foe(3)
    {
        public readonly Walker Who = who; public float Angle = angle; public Moods Mood { get; private set; } = Moods.Stands; public int Ticks { get; private set; } public int Long = Known;
        /// <summary>It does not want anything from you any more.</summary>
        public bool Still, Gap; public Vector3? Post; private bool _hit; private float _lift; private Vector3 _from, _to;
        public bool Up => Mood is not (Moods.Falls or Moods.Lies); public bool Comes => Mood is Moods.Circles or Moods.Calls or Moods.Strikes;
        public override Vector3 Ink => new(.34f, .20f, .56f); public override bool Here => Up; public override bool Hostile => Up && !Still && !ring.Quiet; public override bool Open => Mood == Moods.Open || Unguarded > 0; public override bool Dry => true; public override bool Treads => false; public override bool Reachable => false;
        public override Vector3 Head => Body[2].B; public override Vector3 Heart => Mix(Body[1].A, Body[1].B, .5f);
        public override string ToString() => $"{Who.Kind}{Who.Seed} {Mood} {Ticks} {Health:0} {Lives}";
        public void Go(Moods mood) { (Mood, Ticks, _hit) = (mood, 0, false); Who.Act = ""; Who.Since = 0; }
        public void Set() { Feet = Who.Feet; Ahead = Who.Ahead; Health = 11; Lives = ring.Thrown >= 3 || w.Fact("round.cut").Split(',').Contains(Who.Seed.ToString()) ? 1 : Tough(Who.Kind); Bones(); Array.Copy(Body, Before, Body.Length); }

        /// <summary>When its blow arrives, from how far, whether a blade can turn it, and what it costs.</summary>
        internal (int At, int Ends, float Far, bool Parry, float Hurts, string How) Blow => Who.Kind switch
        {
            Kind.Kasa => (36, 46, 1.25f, true, 11, "dark-hop"), Kind.Armour => (32, 60, 2.9f, true, 14, "spear"), Kind.Wet => (40, 66, 2.3f, false, 10, "grab"), Kind.Lamp => (52, 74, 1.9f, true, 9, "dark-fire"), Kind.Doll => (24, 40, 1.1f, true, 6, "dark-doll"), Kind.Kappa => (33, 66, 1.5f, true, 12, "kappa-swipe"), _ => (34, 52, 1.5f, true, 9, "dark-basket")
        };
        private float Stop => Who.Kind switch { Kind.Kasa => 2.6f, Kind.Armour => 2.45f, Kind.Wet => 1.9f, Kind.Lamp => 1.7f, Kind.Doll => 1.6f, _ => 1.35f };
        private string Sounds => Who.Kind switch { Kind.Kasa => "comes-kasa", Kind.Kappa => "comes-kappa", Kind.Wet => "comes-wet", Kind.Armour => "comes-iron", Kind.Doll => "comes-doll", Kind.Lamp => "comes-lamp", _ => "comes-straw" };

        public override void Tick()
        {
            Array.Copy(Body, Before, Body.Length); Ticks++; var a = Who; var h = w.Hunter; var to = Flat(h.Feet - a.Feet); float far = Length(to); var toward = far > .05f ? Unit(to) : a.Ahead; a.Since++; var old = a.Feet; float bows = 0;
            if (Mood is not (Moods.Falls or Moods.Lies or Moods.Strikes)) a.Ahead = Turn(a.Ahead, toward, .07f); if (Mood is not Moods.Strikes) _lift = Mix(_lift, 0, .2f);
            switch (Mood)
            {
                case Moods.Stands: { var place = ring.Place(this); float off = Far(place, a.Feet); if (off > .12f) Walk(place, Math.Min(4.6f, .5f + off * 1.1f)); if (a.Kind == Kind.Kasa && off > .4f) _lift = Hop(Ticks, 26, .22f); bows = Still && ring.Quiet && far < 2.6f ? .75f : 0; break; }
                case Moods.Calls:
                {
                    // Three sounds, each nearer than the last. With the light in its face it does not come on.
                    int beat = Long / 3, step = Math.Min(2, (Ticks - 1) / beat), since = Ticks - 1 - step * beat; float t = Ticks / (float)Long; bool shy = h.Lamp.Lit; if (since == 0) { _from = a.Feet; float left = Math.Max(Stop, Far(a.Feet, h.Feet) - (Far(a.Feet, h.Feet) - Stop) / (3 - step)); _to = h.Feet - Scale(toward, shy ? 5 : left); w.Cue(Sounds, a.Feet + new Vector3(0, .3f, 0), .75f + .25f * t); }
                    float k = Math.Min(1, since / (float)beat); if (a.Kind == Kind.Kasa) { float go = Math.Clamp((k - .30f) / .55f, 0, 1); a.Feet = Ground.On(Mix(_from, _to, go)); _lift = 4 * go * (1 - go) * .42f; if (since == (int)(beat * .86f)) w.Cue("geta", a.Feet, 1); } else Walk(_to, 2.6f); a.Act = a.Kind == Kind.Kappa ? "stalk" : a.Kind == Kind.Lamp ? "dark" : "";
                    if (a.Kind == Kind.Kappa && h.Crouched && far < 4.2f) { Bows(); break; } if (Ticks >= Long) { if (shy || far > Stop + 1.6f) { Go(Moods.Back); break; } Go(Moods.Strikes); a.Ahead = toward; _from = a.Feet; _to = Ground.On(h.Feet - Scale(toward, .75f)); Begins(); } break;
                }
                case Moods.Guards: Guarding(); break;
                case Moods.Circles: Circles(far); break;
                case Moods.Strikes: Strike(ref bows, toward, far); if (Ticks > Blow.Ends) Go(Moods.Open); break;
                case Moods.Open: if (a.Act == "bow") { if (Ticks > 215) Go(Moods.Back); break; } if (a.Kind == Kind.Kasa) bows = .25f; if (far < 1.0f) Walk(a.Feet - Scale(toward, 1), 1.2f); if (Ticks > ring.Rests) Go(Moods.Back); break;
                case Moods.Back: if (Walk(ring.Place(this), 3.1f)) Go(Moods.Stands); if (a.Kind == Kind.Kasa) _lift = Hop(Ticks, 24, .28f); break;
                case Moods.Falls:
                    a.Fell = Easing.InQuad(Math.Min(1, Ticks / 34f)); if (a.Kind == Kind.Kappa) { a.Fell = 0; a.Act = Ticks < 40 ? "hurt" : ""; if (Ticks > 40) { var away = Unit(Flat(a.Feet - ring.Middle)); a.Ahead = Turn(a.Ahead, away, .12f); a.Feet = Ground.On(a.Feet + Scale(a.Ahead, 3.4f / 60)); if (Ticks % 18 == 0) w.Cue("kappa-step", a.Feet, .7f); } if (Ticks > 330) { a.Fell = 1; Go(Moods.Lies); } break; }
                    if (RoundEnds.Own(a.Kind)) { a.Fell = Math.Min(1, Ticks / (float)RoundEnds.Takes); if (RoundEnds.Heard(a.Kind, Ticks) is (not "", _) and var (cue, loud)) w.Cue(cue, a.Feet, loud); if (Ticks > RoundEnds.Takes) { a.Fell = 1; Go(Moods.Lies); } break; }
                    if (Ticks == 30) w.Cue(a.Kind switch { Kind.Armour => "bar-knock", Kind.Lamp => "paper", _ => "wood" }, a.Feet, 1); if (Ticks > 40) { a.Fell = 1; Go(Moods.Lies); a.Act = a.Kind == Kind.Lamp ? "dark" : ""; } break;
            }
            a.Lifts = a.Kind == Kind.Lamp ? 0 : _lift; a.Wide = Mix(a.Wide, a.Act == "wide" ? 1 : 0, .28f); a.Bows = Mix(a.Bows, bows, Mood == Moods.Strikes ? .35f : .08f); a.Looks = Mix(a.Looks, 0, .1f); a.Went += Far(old, a.Feet); a.Stares = false; Feet = a.Feet; Ahead = a.Ahead; Bones(); if (Mood != Moods.Strikes || a.Kind != Kind.Wet) a.Took = Math.Max(0, a.Took - 1 / 24f);
        }
        private void Begins() { var a = Who; if (a.Kind == Kind.Kasa) w.Cue("silk-tightens", a.Feet, .4f); if (a.Kind == Kind.Lamp) { a.Act = "spring"; w.Cue("paper", a.Feet, 1.1f); } if (a.Kind == Kind.Kappa) a.Act = "push"; if (a.Kind == Kind.Wet) w.Cue("wade", a.Feet, 1.1f); a.Since = 0; }
        /// <summary>Whoever bows to it is bowed to. It must, and it knows what that costs.</summary>
        private void Bows() { Go(Moods.Open); Who.Act = "bow"; w.Cue("kappa-step", Feet, .5f); }

        private void Strike(ref float bows, Vector3 toward, float far)
        {
            var a = Who; var (at, _, _, _, _, _) = Blow; float t = Ticks / (float)at;
            switch (a.Kind)
            {
                // High up, and down on whoever still stands there.
                case Kind.Kasa: { float air = Math.Clamp((t - .22f) / .78f, 0, 1); a.Feet = Ground.On(Mix(_from, _to, air)); _lift = 1.5f * 4 * air * (1 - air); if (Ticks == 8) w.Cue("whoosh", a.Feet, .7f); if (Ticks == at) w.Cue("geta", a.Feet, 1.3f); break; }
                case Kind.Armour: if (Ticks == at - 7) w.Cue("whoosh", a.Feet, .6f); break;
                case Kind.Wet: { a.Takes = Mix(w.Hunter.Eyes, w.Hunter.Feet, .28f); a.Took = Math.Clamp(Ticks < 16 ? 0 : (Ticks - 16) / (float)(at - 16) * .95f, 0, .95f); if (Ticks > at + 8) a.Took = Math.Max(0, .95f - (Ticks - at - 8) / 18f); if (Ticks == 16) w.Cue("silk-tightens", a.Feet, .7f); break; }
                case Kind.Doll: { float air = Math.Clamp((t - .15f) / .85f, 0, 1); a.Feet = Ground.On(Mix(_from, _to, air)); _lift = .32f * 4 * air * (1 - air); break; }
                case Kind.Person: bows = Ticks < at - 10 ? -.35f : Ticks < at + 12 ? 1 : .2f; if (Ticks == at - 10) w.Cue("whoosh", a.Feet, .4f); if (Ticks > at - 12 && Ticks < at) Walk(_to, 2.4f); break;
                case Kind.Kappa: if (w.Hunter.Crouched && Ticks < 18) { Bows(); return; } if (Ticks is > 26 and < 40) Walk(_to, 3); break;
            }
        }
        /// <summary>For those with a spear: how the point stands.</summary>
        public (float Level, float Reach) Point { get { int at = Blow.At; return Mood switch { Moods.Calls => (Easing.Smooth(Math.Clamp(Ticks / (float)Long * 1.3f - .2f, 0, 1)), 0), Moods.Strikes => (1, Ticks < at - 7 ? -.32f * Easing.Smooth(Math.Min(1, Ticks / 20f)) : Ticks < at ? Mix(-.32f, .80f, Easing.OutQuad((Ticks - at + 7) / 7f)) : .80f * (1 - Easing.Smooth(Math.Clamp((Ticks - at - 6) / 18f, 0, 1)))), Moods.Open => (.3f, 0), _ => (0, 0) }; } }

        /// <summary>Ticks until the blow is there.</summary>
        public override int Soon => Mood == Moods.Strikes && !_hit && Ticks <= Blow.At ? Blow.At - Ticks : -1;
        public override void Touch()
        {
            if (Mood != Moods.Strikes || _hit) return; var h = w.Hunter; var (at, _, reach, parry, hurts, how) = Blow; if (Ticks < at || Ticks > at + 4 || h.Act is Act.Down or Act.Held) return; var to = Flat(h.Feet - Feet); if (Length(to) > reach || Length(to) > .5f && Dot(Unit(to), Ahead) < .5f) return;
            _hit = true; if (Meets()) return; var answer = h.Struck(hurts, Feet, parry, how); var on = h.Eyes + Scale(h.Ahead, .6f); if (answer == Answer.Parried) { Go(Moods.Open); Ticks = -30; if (Who.Kind == Kind.Kasa) { Who.Act = "wide"; w.Cue("silk-tightens", on, 1); w.Cue("paper", on, 1.2f); } w.Cue(Sounds, on, 1); } else if (answer == Answer.Hit) { ring.Hurt(); w.Cue(Who.Kind == Kind.Lamp ? "breath" : Sounds, on, 1); }
        }
        public override Blade.Coat Wears(int part) => Who.Kind switch { Kind.Kasa or Kind.Lamp => Blade.Coat.Paper, Kind.Doll => Blade.Coat.Straw, Kind.Armour => Blade.Coat.Plate, _ => Blade.Coat.Cloth };
        public override float Wound(int part, float force, Vector3 at, string how)
        {
            if (!Up) return 0; var a = Who;
            // An umbrella whose blow was turned away opens itself wide. A quick cut slides off the oiled paper. A heavy one goes through paper and ribs.
            if (a.Act == "wide" && !ring.Quiet) { if (force <= 9) { w.Cue("paper", at, .7f); w.Cue("bar-knock", at, .4f); Blade.Lessons.Of(w).Slid(w, "wide", 1); return 0; } if (Lives > 1) Lives = 1; w.Cue("paper", at, 1.4f); w.Cue("wood", at, .8f); }
            ring.Cuts.Add((w.Tick, at)); if (Still) { if (!ring.Quiet) { Go(Moods.Back); return 0; } Health = 0; } else Health -= force * (Open ? 1.45f : 1) * (part == 2 ? 1.2f : 1);
            w.Cue(a.Kind is Kind.Kasa or Kind.Lamp ? "paper" : a.Kind == Kind.Armour ? "bar-knock" : a.Kind == Kind.Wet ? "wade" : "cloth", at, .9f); w.Cue("cut", at, .5f); if (Health <= 0 && !Still && Breaks(at)) return force; if (Health <= 0) { Health = 0; w.Facts["round.fell"] = w.Fact("round.fell") + "," + a.Seed; Go(Moods.Falls); w.Cue("sigh", at, ring.Quiet ? .4f : .8f); if (a.Kind == Kind.Lamp) a.Act = "hurt"; return force; }
            Go(Moods.Open); if (a.Kind is Kind.Lamp or Kind.Kappa) a.Act = "hurt"; return force;
        }
        public override void Named(bool right) { if (Up && Comes) Go(Moods.Back); }

        private bool Walk(Vector3 to, float pace) { var way = Flat(to - Who.Feet); float left = Length(way); if (left < .1f) return true; Who.Feet = Ground.On(Who.Feet + Scale(way, Math.Min(left, pace / 60) / left)); return false; }
        private static float Hop(int t, int beat, float high) { float u = t % beat / (float)beat; return high * 4 * u * (1 - u); }
        private void Bones()
        {
            var a = Who; var feet = a.Feet + new Vector3(0, a.Kind == Kind.Lamp ? .0f : _lift, 0); Vector3 P(float y, float z = 0) => feet + new Vector3(0, y, 0) + Scale(a.Ahead, z); float b = Math.Max(0, a.Bows);
            (Bone, Bone, Bone) bones = a.Kind switch
            {
                Kind.Doll => (new(P(.10f), P(.25f), .22f), new(P(.3f), P(.55f), .20f), new(P(.62f), P(.80f), .17f)), Kind.Lamp => (new(P(.75f), P(.9f), .20f), new(P(.95f), P(1.15f), .24f), new(P(1.2f), P(1.35f), .22f)), Kind.Kasa => (new(P(.1f), P(.45f), .10f), new(P(.55f), P(.95f), .30f), new(P(1.05f), P(1.45f), .20f)),
                Kind.Kappa => (new(P(.1f), P(.4f), .17f), new(P(.5f), P(.75f, .1f), .22f), new(P(.85f, .15f), P(1.0f, .15f), .16f)), _ => (new(P(.15f), P(.6f), .17f), new(P(.8f, .1f * b), P(1.2f - .2f * b, .3f * b), .20f), new(P(1.4f - .35f * b, .4f * b), P(1.6f - .4f * b, .5f * b), .16f))
            }; (Body[0], Body[1], Body[2]) = bones;
        }
    }

    internal sealed partial class Ring(ProjectGame w)
    {
        public Shade[] All = []; public Vector3 Middle; public float Wide = 4.6f, Turned; public int Ticks, Struck, Fell, Light; public float Glow = 1; public bool Quiet; public int Calm, Since; public readonly HashSet<Kind> Known = []; public readonly List<(long Tick, Vector3 At)> Cuts = [];
        /// <summary>They come faster toward the end.</summary>
        public int Rests => Fell < 6 ? 84 : 64;
        public Vector3 Place(Shade s) { var (y, x) = SinCos(s.Angle + Turned); float r = Wide + .5f * MathF.Sin(s.Who.Seed * 1.7f) + (s.Who.Kind == Kind.Doll ? -.5f : 0); if (Quiet && s.Post is { } post) return Ground.On(Middle + Scale(post, 1)); return Ground.On(Middle + new Vector3(x * r, 0, y * r)); }
        /// <summary>How far one can go from the middle to there before a trunk or a wall is in the way.</summary>
        private Vector3 Free(Vector3 to) => Open(Middle, Flat(to - Middle));
        private static Vector3 Open(Vector3 at, Vector3 way) { int steps = (int)(Length(way) / .3f); for (int i = 0; i < steps; i++) { var next = Ground.Walk(at, Scale(way, 1f / steps), .34f); if (Far(next, at) < .2f) break; at = next; } return at; }
        /// <summary>Whoever is still there at the end stands where one can get to them.</summary>
        private void Posts() { foreach (var s in All.Where(s => s.Up)) for (int i = 0; i < 24; i++) { var (y, x) = SinCos(s.Angle + Turned + (i % 2 == 0 ? 1 : -1) * i * .13f); var to = Middle + new Vector3(x * 4.6f, 0, y * 4.6f); if (Far(Free(to), to) > .4f || All.Any(o => o != s && o.Up && o.Post is { } p && Far(Middle + p, to) < 1.2f)) continue; s.Post = Flat(to - Middle); break; } }
        public void Hurt() => Spare();
        public void Tick()
        {
            Ticks++; var h = w.Hunter; var y = h.Lamp; Middle = Ticks == 1 ? h.Feet : !Quiet ? Mix(Middle, h.Feet, .035f) : Far(Middle, h.Feet) > 11 ? Mix(Middle, h.Feet, .012f) : Middle; // at the end they keep their places, but nobody gets away from them
             if (Struck > 0) Struck--; bool lit = y.Lit && y.Yours;
            Wide += Math.Clamp((Quiet ? 4.6f : Now is Part.Large or Part.Last ? 7f : Pauses ? lit ? 5.2f : 6.4f : lit ? Shy : Now == Part.Three ? 4.8f : Round_) - Wide, -.02f, .05f); if (!Quiet) Turned += .0007f; Cuts.RemoveAll(c => w.Tick - c.Tick > 40);
            // Whoever is missing leaves a gap, and the others close it slowly.
            var up = All.Where(s => s.Up || s.Gap).OrderBy(s => s.Angle).ToArray(); if (up.Length > 1 && !Quiet) for (int i = 0; i < up.Length; i++) { if (up[i].Gap) continue; float before = i == 0 ? up[^1].Angle - MathF.Tau : up[i - 1].Angle, after = i == up.Length - 1 ? up[0].Angle + MathF.Tau : up[i + 1].Angle; up[i].Angle += Math.Clamp((before + after) / 2 - up[i].Angle, -.004f, .004f); }
            Glow = Quiet ? Math.Min(1, Glow + .01f) : Math.Clamp(Glow + (lit ? -1f / Oil : 0), 0, 1); if (lit && Glow <= 0) { y.Lit = false; w.Cue("breath", y.Flame, .8f); }
            if (Quiet) { Calm++; Since = lit ? Since + 1 : 0; return; } up = [.. up.Where(s => !s.Gap)]; if (!up.Any(s => !s.Still) && Now != Part.Last && All.All(s => s.Up || s.Mood == Moods.Lies) && !Over && Comes(w, "ape")) Turns(Part.Last); if (!up.Any(s => !s.Still) && (Over || !Comes(w, "ape"))) { Quiet = true; Calm = 0; Middle = h.Feet; Posts(); y.Lit = false; w.Hush(); return; }
            if (Ticks >= 170) Leads(up, lit);
        }
        private static int Order(Kind k) => k switch { Kind.Kasa => 0, Kind.Armour => 1, Kind.Person => 2, Kind.Lamp => 3, Kind.Doll => 4, Kind.Kappa => 5, _ => 6 };
    }
    private static readonly ConditionalWeakTable<Now, Ring> Games = []; private static readonly ConditionalWeakTable<ProjectGame, Walker[]> Handed = [];

    /// <summary>Those who have walked behind the lantern are the same ones who stand round about now.</summary>
    internal static void Enter(ProjectGame w, Walker[] all) { Handed.AddOrUpdate(w, all); w.Open("dark"); }

    /// <summary>Whom one has let go does not come. The old ones do not come either: they are only tired.</summary>
    private static bool Tired(ProjectGame w, Walker a) => a.Id is "umeno/row" or "suma/row" or "aged/row" || a.Kind switch { Kind.Lamp => w.Fact("hunt.lantern") == "settled", Kind.Armour => w.Fact("marsh.end") == "called", Kind.Kasa => w.Fact("kasa.sandal") != "", Kind.Kappa => w.Fact("hunt.mill") == "settled", _ => false };

    /// <summary>Whom one has killed does not come either. That place stays empty, and nobody closes it.</summary>
    private static bool Dead(ProjectGame w, Walker a) => a.Kind == Kind.Kappa && (w.Fact("hunt.mill") == "killed" || Comes(w, "mill")) || a is { Kind: Kind.Lamp, Seed: 11 } && w.Fact("hunt.lantern") == "killed";

    internal static IEnumerable<Func<bool>> Step(ProjectGame w)
    {
        Walker[]? all = Handed.TryGetValue(w, out var from) ? from : null; Handed.Remove(w); Parade.Forget(w); var n = Parade.Of(w); n.Row = 7; n.Ticks = 90; w.Facts.Remove("parade.end"); if (w.Hour is < 3 or > 5) w.Hour = 4.1f; var h = w.Hunter; if (!h.Lamp.Yours) h.Lamp.Find(); h.Lamp.Lit = false;
        if (all != null) foreach (string f in (string[])["round.fell", "round.all", "round.part", "round.thrown", "round.owed", "round.cut", "round.came", "round.asks", "round.lost"]) w.Facts.Remove(f); else { if (w.Fact("round.all") != "") w.Facts["round.thrown"] = (int.TryParse(w.Fact("round.thrown"), out int was) ? was + 1 : 1).ToString(); if (w.Fact("round.asks") is { Length: > 0 } asked) { w.Facts["round.lost"] = w.Fact("round.lost") + "," + asked; w.Facts.Remove("round.asks"); } var gone = w.Fact("round.fell").Split(","); all = [.. Reading.Members(w)]; all = [.. all[..^1].Where(a => !gone.Contains(a.Seed.ToString()) && (w.Fact("studio.quiet") == "" || Tired(w, a)))]; int k = 0; foreach (var a in all) { var (s, c) = SinCos(k++ * MathF.Tau / all.Length); a.Feet = a.Before = Ground.On(h.Feet + new Vector3(c * 5, 0, s * 5)); a.Ahead = Unit(Flat(h.Feet - a.Feet)); } }
        // Whoever is dead has not walked along, and still has a place here, which stays empty.
        foreach (var a in Reading.Everybody()) if (Dead(w, a) && w.Fact("studio.quiet") == "" && all.All(b => b.Seed != a.Seed)) { var (s, c) = SinCos(a.Seed * 2.4f); a.Feet = a.Before = Ground.On(h.Feet + new Vector3(c * 5, 0, s * 5)); a.Ahead = Unit(Flat(h.Feet - a.Feet)); all = [.. all, a]; }
        var ring = new Ring(w); Games.AddOrUpdate(n, ring); n.All = [.. all.Where(a => !Dead(w, a))]; ring.Middle = h.Feet;
        // Whoever stands nearest to a place in the ring takes it.
        var sorted = all.OrderBy(a => MathF.Atan2(a.Feet.Z - h.Feet.Z, a.Feet.X - h.Feet.X)).ToArray(); ring.All = [.. sorted.Select((a, i) => { a.Lifts = 0; a.Fell = 0; a.Stares = false; return new Shade(w, ring, a, i * MathF.Tau / sorted.Length) { Still = Tired(w, a), Gap = Dead(w, a) }; })]; ring.Begin(); foreach (var s in ring.All) if (s.Gap) s.Go(Moods.Lies); else s.Set(); w.Foes.AddRange(ring.All); w.Cue("silk-tightens", h.Eyes, .8f);
        yield return () => ring.Quiet && (ring.Since > 80 || ring.All.All(s => !s.Up));
        if (ring.All.Any(s => s.Up)) { Front.Again(w, [.. ring.All.Where(s => s.Up).Select(s => s.Who)]); yield return () => true; yield break; }
        // Nobody is there any more. It is only a road, and it is still night.
        int t = 0, long_ = Beheld.Of(n).At.Length > 0 ? 840 : 420; yield return () => ++t > long_; n.Shuts = true; yield return () => ++t > long_ + 60; w.Facts["parade.end"] = "dark"; After.Gone(w); Tale.Quiet.Falls(w); foreach (string f in (string[])["round.fell", "round.all", "round.part", "round.thrown", "round.owed", "round.cut", "round.came", "round.asks", "round.lost"]) w.Facts.Remove(f); w.Finish(Verdict.None);
    }

    internal static void Tick(ProjectGame w, Now n) { if (!Games.TryGetValue(n, out var ring)) return; foreach (var a in n.All) (a.Before, a.WentBefore, a.LooksBefore, a.LiftsBefore, a.BowsBefore, a.FellBefore) = (a.Feet, a.Went, a.Looks, a.Lifts, a.Bows, a.Fell); n.V = Parade.Pace; ring.Tick(); Beheld.Tick(w, n, ring.Quiet, ring.All.Count(s => s.Up)); }
    internal static Shade? Of(Now n, Walker a) => Games.TryGetValue(n, out var ring) ? Array.Find(ring.All, s => s.Who == a) : null;
    internal static bool Quiet(ProjectGame w) => w.Running is Parade && Parade.Of(w) is { Row: 7 } n && Games.TryGetValue(n, out var ring) && ring.Quiet;
    internal static string Tell(ProjectGame w) => Games.TryGetValue(Parade.Of(w), out var r) ? $"{(r.Quiet ? "quiet " + r.Calm : r.Now + (r.Pauses ? " " + r.Pause : ""))} up {r.All.Count(s => s.Up)} left {r.Left} quietly {r.Quietly} struck {r.Struck} last {r.Last - r.Ticks} guest {r.Guest} {(r.Guest as MantisProject.Great.Ape)?.Mood}{(r.Guest as MantisProject.Great.Abbot)?.Mood} off {(r.Guest is { } g ? Far(g.Feet, w.Hunter.Feet) : 0):0.0} fighting {string.Join(" ", r.All.Where(s => s.Up && !s.Still))} glow {r.Glow:0.0} near {(r.All.Where(s => s.Up).MinBy(s => Far(s.Feet, w.Hunter.Feet)) is { } o ? $"{Far(o.Feet, w.Hunter.Feet):0.00} {o.Feet - w.Hunter.Feet:0.0} act {w.Hunter.Act} {o.Mood}" : "")} {string.Join(", ", r.All.Where(s => s.Up && s.Mood != Moods.Stands))}" : "";
    internal static (int Up, int Fell, bool Quiet) Count(ProjectGame w) => Games.TryGetValue(Parade.Of(w), out var r) ? (r.All.Count(s => s.Up), r.All.Count(s => !s.Up), r.Quiet) : default;

    // ---------------------------------------------------------------- the pilot

    private sealed class Mind { public int Key = -1, Cut, Side, Turns; public bool Answers, Held; }
    private static readonly ConditionalWeakTable<Ring, Mind> Minds = [];
    /// <summary>Skill is how often a blow is answered in time. With "light" one lights the lantern as soon as nobody comes any more.</summary>
    internal static PlayerCommand Guide(ProjectGame w, Now n, SeededRandom dice, float skill)
    {
        if (!Games.TryGetValue(n, out var r)) return default; var h = w.Hunter; if (h.Act == Act.Down) return default; var m = Minds.GetValue(r, _ => new()); if (m.Cut > 0) m.Cut--; bool light = Environment.GetEnvironmentVariable("NIGHT_LIGHT") != null || w.Fact("studio.light") != "";
        double lx = 0, ly = 0, x = 0, y = 0; PlayerButtons press = 0, hold = 0; void Aim(Vector3 at, double most) { var to = at - h.Eyes; lx = -Math.Clamp(Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - h.Yaw, Math.Tau) * .16, -most, most); ly = Math.Clamp((Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)) - h.Pitch) * .16, -most, most); }
        if (r.Quiet)
        {
            if (light) { if (!h.Lamp.Lit && r.Calm > 200 && !m.Held && r.Calm % 60 == 0) { m.Held = true; return new(Held: HandLamp.Key, Pressed: HandLamp.Key); } m.Held = false; return default; }
            if (r.Calm < 180 || r.All.Where(s => s.Up).MinBy(s => Far(s.Feet, h.Feet)) is not { } last) return default; float off = Far(last.Feet, h.Feet); Aim(last.Heart, .05); if (m.Side > 0) m.Side--; else if (off > 1.5f && r.Calm > 220 && Far(h.Feet, h.FeetBefore) < .004f && h.Act == Act.Ready) { m.Side = 110; m.Turns++; } if (m.Side > 0) { x = m.Turns % 2 == 0 ? .8 : -.8; y = m.Side < 30 ? .6 : m.Side > 85 ? -.6 : 0; } else if (off > 1.5f) y = .6; else if (m.Cut == 0) { press = Fire; m.Cut = 90; }
        }
        else if (r.Pauses)
        {
            // One look round by the light of the lantern.
            if (!h.Lamp.Lit && r.Glow > .95f && r.Pause % 60 == 0 && r.Pause < 1000 && skill > .3f) return new(LookX: .02, Held: HandLamp.Key, Pressed: HandLamp.Key); return new(LookX: h.Lamp.Lit ? .024 : 0, LookY: Math.Clamp(-.02 - h.Pitch, -.02, .02));
        }
        else if (r.Now is Part.Large or Part.Last)
        {
            if (r.Guest is not { } g) return default; Aim(Mix(g.Heart, g.Head, .3f), .09); bool Knows(int ticks) { int key = (int)w.Tick - ticks; if (key != m.Key) { m.Key = key; m.Answers = dice.Chance(skill); } return m.Answers; }
            if (g is MantisProject.Yokai.Kappa { Mood: MantisProject.Yokai.KappaMood.Push } k && Knows(k.Ticks) && k.Ticks == 24) { press = Jump; x = 1; }
            if (g is MantisProject.Great.Abbot { Mood: MantisProject.Great.Sermon.Pecks } it && Knows(it.Ticks) && it.Ticks is > 28 and < 44) hold = Aim_;
            if (g is MantisProject.Great.Ape { Mood: MantisProject.Great.Mood.Attack, Blow: { } b } ape && Knows(ape.Ticks) && ape.Ticks - ape.Wind(b) is > -1 and < 11) hold = Aim_; if (g is MantisProject.Great.Ape && h.SinceParry is > 0 and < 10 && dice.Chance(skill)) press = Fire;
        }
        else if (r.All.Where(s => s.Mood is Moods.Circles or Moods.Calls or Moods.Strikes or Moods.Open).OrderBy(s => s.Mood == Moods.Open ? 45 : s.Arrives).FirstOrDefault() is { } foe)
        {
            float off = Far(foe.Feet, h.Feet); Aim(foe.Heart, skill < .1f ? .03 : .09); if (foe.Mood == Moods.Strikes)
            {
                int left = foe.Blow.At - foe.Ticks, key = foe.Who.Seed * 100000 + r.Ticks - foe.Ticks; if (key != m.Key) { m.Key = key; m.Answers = dice.Chance(skill); }
                if (m.Answers) { if (foe.Blow.Parry) { if (left is <= 5 and > -6) hold = Aim_; } else if (left == 9) { press = Jump; y = -1; } }
            }
            else if (foe.Mood == Moods.Open) { if (foe.Who.Act == "wide" && skill > .5f) { if (off > 1.5f) y = .9; if (off < 2.1f && h.Act == Act.Ready) { press = Fire; hold = Fire; } else if (h.Act == Act.Draw && !h.Heavy) hold = Fire; return new(MoveX: x, MoveY: y, LookX: lx, LookY: ly, Held: press | hold, Pressed: press); } if (off > 1.6f) y = .9; if (off < 2.1f && m.Cut == 0 && dice.Chance(.2f + .8f * skill)) { press = Fire; m.Cut = 32; } else if (m.Cut == 0) m.Cut = 10; }
        }
        return new(MoveX: x, MoveY: y, LookX: lx, LookY: ly, Held: press | hold, Pressed: press);
    }
    private const PlayerButtons Aim_ = PlayerButtons.Aim;
}
