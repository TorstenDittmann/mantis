using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Great;
using MantisProject.Yokai;
using static MantisProject.Exact;

namespace MantisProject.Tale;

using Kind = Parade.Kind;

/// <summary>
/// The order of the fight in the dark (briefs/last-fight.md). It is not a row of twenty: first they come alone, then two that belong together, and at last three. Between these they stand, one can breathe, and the lantern has oil for one look at who is still there.
/// Two blows never arrive together, and nobody strikes whoever has just been struck. Most of them come twice: the first cut sends them back into the dark, the second takes them apart.
/// After the second pause the kappa and the abbot step out of the dark, each with one question from its own fight, and when nobody else is left, the ape. Only whom one knows, has not killed and has not settled with. They go back when they have their answer.
/// Once, when the next blow would throw one down, somebody steps in front who does not want to fight. Nobody says anything about it.
/// Facts: "round.all" how many there were, "round.part" how far it is, "round.thrown" how often one has fallen, "round.cut" who has been cut once, "round.owed" when somebody has stepped in front, "round.asks" which large one is there, "round.lost" by which one has been thrown down.
/// </summary>
internal static partial class Round
{
    /// <summary>Whether a large one comes itself: whoever knows it, and has neither killed it nor settled with it.</summary>
    internal static bool Comes(ProjectGame w, string hunt) => w.Fact("hunt." + hunt) is not ("" or "killed" or "settled");
    internal enum Part { One, Breath, Two, Rest, Large, Three, Last }

    private const int Figure = 1 << 7;
    /// <summary>The moon stands behind whoever comes: it draws a thin cold edge along hat, fur and shoulders, so that one sees in the dark who is there and what it does.</summary>
    internal static void Moon(Canvas canvas, ProjectGame w, int first)
    {
        if (w.Running is not Parade || Parade.Of(w) is not { Row: 7 } n || !Games.TryGetValue(n, out var r)) return; int lights = 0;
        // It is for them alone. On the trees behind them it would look like a lamp.
        var all = canvas.Scene.Batches; for (int i = first; i < all.Count; i++) all[i] = all[i] with { Layers = all[i].Layers | Figure }; void Edge(Vector3 head, float size, float much)
        {
            var away = Vector3.Normalize((head - canvas.Eye) with { Y = 0 }); float far = Vector3.Distance(head, canvas.Eye); much *= Math.Clamp((15 - far) / 5, 0, 1); if (much <= .02f || lights >= 6) return; lights++;
            foreach (float side in (float[])[-1, 1]) canvas.Lights.Add(LocalLight.Point(head + away * (.75f * size) + new Vector3(-away.Z, 0, away.X) * (side * .85f * size) + new Vector3(0, .50f * size, 0), new Vector3(.44f, .62f, 1) * (much * size * size * (side < 0 ? 2.6f : 1.3f)), 3.4f * size) with { Scatter = 0, Specular = .5f, Layers = Figure, ShadowLayers = 0 });
        }
        if (r.Guest is { Here: true } g) Edge(g.Head, 1.7f, 1.2f); if (w.Ape is { Visits: true } ape) Edge(ape.Head, 1.7f, 1.2f);
        // The fifth comes into the light only when one of the four has gone out of it.
        float fifth = r.All.Where(s => s.Up).Select(s => Far(s.Feet, w.Hunter.Feet)).Order().Skip(4).FirstOrDefault(99);
        foreach (var s in r.All.Where(s => s.Up).OrderBy(s => Far(s.Feet, w.Hunter.Feet)).Take(4)) Edge(canvas.Between(s.Who.Before, s.Who.Feet) + (s.Head - s.Feet), 1, Math.Clamp((fifth - Far(s.Feet, w.Hunter.Feet)) / .8f, 0, 1));
    }

    internal sealed partial class Shade
    {
        /// <summary>How often it still has to be cut, and when it was last called.</summary>
        public int Lives = 1; public int Called = -1; public Shade? Guards;
        /// <summary>In how many ticks its blow arrives.</summary>
        public int Arrives => Mood == Moods.Circles ? Prowl - Ticks + Long + Blow.At : Mood == Moods.Calls ? Long - Ticks + Blow.At : Mood == Moods.Strikes ? Blow.At - Ticks : 9999;
        private static int Tough(Kind k) => k is Kind.Doll or Kind.Lamp ? 1 : 2;

        /// <summary>How long it goes round you before it comes, and which way. One hears it wander, and turns with it.</summary>
        public int Prowl; public float Round_;
        private void Circles(float far)
        {
            var h = w.Hunter; var out_ = Unit(Flat(Who.Feet - h.Feet)); var side = Scale(Right(out_), Round_ > 0 ? 1 : -1); if (Who.Kind == Kind.Kasa) _lift = Hop(Ticks, 28, .26f);
            Walk(h.Feet + Scale(Unit(out_ + Scale(side, .8f)), 4.3f), 2.5f); if (Ticks % (Who.Kind == Kind.Kasa ? 28 : 38) == 14) w.Cue(Sounds, Who.Feet + new Vector3(0, .3f, 0), .6f);
            if (Ticks >= Prowl) { if (h.Lamp.Lit) Go(Moods.Back); else Go(Moods.Calls); }
        }

        /// <summary>It goes between you and whoever comes, and stands there.</summary>
        private void Guarding()
        {
            var h = w.Hunter; if (Guards is not { Comes: true } foe) { Guards = null; Go(Moods.Back); return; }
            var way = Flat(foe.Feet - h.Feet); if (Length(way) > .05f) { Walk(h.Feet + Scale(Unit(way), Math.Min(.95f, Length(way) * .6f)), 5.2f); Who.Ahead = Turn(Who.Ahead, Unit(way), .16f); }
        }
        /// <summary>The blow meets somebody else, who does not say a word.</summary>
        private bool Meets()
        {
            var friend = Array.Find(ring.All, s => s.Guards == this); if (friend == null || Far(friend.Feet, w.Hunter.Feet) > 1.7f) return false;
            friend.Guards = null; friend.Go(Moods.Back); friend.Who.Bows = .8f; Go(Moods.Open); Ticks = -70; w.Facts["round.owed"] = friend.Who.Seed.ToString(); w.Cue(friend.Sounds, friend.Heart, 1.2f); w.Cue("wood", friend.Heart, 1); ring.Spare(); return true;
        }
        /// <summary>A cut that would take it apart sends it back into the dark, the first time.</summary>
        private bool Breaks(Vector3 at) { if (Lives <= 1) return false; Lives--; Health = 11; w.Facts["round.cut"] = w.Fact("round.cut") + "," + Who.Seed; w.Cue("sigh", at, .7f); Go(Moods.Back); return true; }
    }

    internal sealed partial class Ring
    {
        public Part Now; public int All_, Pause, Left, Quietly, Last = -999, Thrown; private int _turn;
        private const int First = 1200, Second = 1500, After_ = 600;
        public bool Pauses => Now is Part.Breath or Part.Rest;
        /// <summary>How many may be on their way at once.</summary>
        public int Most => Thrown >= 3 ? 1 : Now switch { Part.One => 1, Part.Two => 2, _ => 3 };
        /// <summary>How long nobody comes between one group and the next, and how far two blows of one group are from each other.</summary>
        private int Between => Now switch { Part.One => 130, Part.Two => 110, _ => 80 }; private int Next_ => Now == Part.Two ? 64 : 48;

        public void Begin()
        {
            int fight = All.Count(s => !s.Still && !s.Gap); if (!int.TryParse(w.Fact("round.all"), out All_)) { All_ = fight; w.Facts["round.all"] = fight.ToString(); }
            if (int.TryParse(w.Fact("round.part"), out int part)) Now = (Part)part; int.TryParse(w.Fact("round.thrown"), out Thrown); if (Pauses) Now++; Quietly = 60; if (w.Fact("studio.owed") != "") w.Hunter.Health = 15;
        }
        /// <summary>Whoever would strike in the next moment goes back instead.</summary>
        public void Spare() { Struck = Spared; foreach (var s in All) if (s.Comes && s.Arrives is > 0 and < Spared) { s.Go(Moods.Back); Left++; } }

        private void Leads(Shade[] up, bool lit)
        {
            var h = w.Hunter; int fight = up.Count(s => !s.Still); Fell = All_ - fight; bool busy = All.Any(s => s.Comes || s.Mood == Moods.Open || s.Mood == Moods.Falls && s.Ticks <= 40);
            if (Pauses)
            {
                // One gets one's breath back, and the lantern has oil for one look.
                h.Health = Math.Min(100, h.Health + .028f); if (Cuts.Count > 0 && Pause > 120) Pause = 120; if (--Pause <= 0 && !lit) Turns(Now + 1); return;
            }
            if (Now is Part.Large or Part.Last) { Asks(h, busy); return; }
            if (!busy && (Now == Part.One && Fell * 100 >= All_ * 22 || Now == Part.Two && Fell * 100 >= All_ * 58)) { Turns(Now + 1); Pause = Now == Part.Breath ? First : Second; Glow = 1; w.Cue("silk-tightens", h.Eyes, .35f); return; }
            // Whoever has just answered a large one gets a few breaths before the others come.
            if (Now == Part.Three && Pause > 0) { Pause--; h.Health = Math.Min(100, h.Health + .028f); return; }
            if (lit || Struck > 0 || h.Act is Act.Down) return;
            if (Left <= 0) { if (busy) { Quietly = Between; return; } if (Quietly-- > 0) return; Left = Math.Min(Most, fight); }
            if (All.Count(s => s.Comes) < Most && Pick(up) is { } one) Call(one);
        }
        /// <summary>The one that has come to ask: the one from the pond, the abbot of the long wind, or the ape.</summary>
        public Foe? Guest; private int _leaves, _stuck, _met, _done, _parry, _empty; private Vector3 _tried;
        private void Leaves() { w.Ape.Visits = false; w.Facts.Remove("round.asks"); if (Guest is { } g && g != w.Ape) w.Foes.Remove(g); Guest = null; (_stuck, _met, _done, _empty) = (0, 0, 0, 0); }
        /// <summary>From where the road is open, and rather from where one looks.</summary>
        private (Vector3 Way, Vector3 From) Road(Hunter h, float most)
        {
            var (way, from, best) = (h.Ahead, h.Feet, -1f); for (int i = 0; i < 16; i++) { var (y, x) = SinCos(i * MathF.Tau / 16); var out_ = new Vector3(x, 0, y); var to = Open(h.Feet, Scale(out_, most)); float good = Far(to, h.Feet) + 1.5f * Dot(out_, Unit(Flat(h.Ahead))) - 6 * Math.Max(0, Dot(out_, _tried)); if (good > best) (best, way, from) = (good, out_, to); } return (way, from);
        }
        /// <summary>Whoever has twice been thrown down by it has given it an answer too, and it does not ask a third time.</summary>
        private bool Wants(string hunt) => Comes(w, hunt) && w.Fact("round.lost").Split(',').Count(l => l == hunt) < 2;
        private void Asks(Hunter h, bool busy)
        {
            if (Guest == null)
            {
                // Before the last one it is quiet once more.
                if (Now == Part.Last && Pause > 0) { Pause--; h.Health = Math.Min(100, h.Health + .028f); return; }
                bool came = w.Fact("round.came") != ""; string next = Now == Part.Last ? Wants("ape") ? "ape" : "" : !came && Wants("mill") ? "mill" : Wants("tengu") ? "tengu" : "";
                if (next == "") { if (Now == Part.Last) Over = true; else { w.Facts.Remove("round.came"); Turns(Part.Three); if (came) Pause = After_; } return; } if (busy || Struck > 0 || h.Act is Act.Down) return; var (way, from) = Road(h, next == "ape" ? 7.5f : 9); _tried = way;
                if (next == "mill") { var k = new Kappa(w, 6); Guest = k; w.Foes.Add(k); k.Visits(from, h.Feet + Scale(way, 3.4f)); w.Cue("kappa-step", from, 1.2f); }
                else if (next == "tengu") { var it = new Abbot(w, 47); Guest = it; it.Ask(from, Scale(way, -1)); w.Foes.Add(it); w.Cue("abbot-beat", from, .8f); }
                else { var ape = w.Ape; Guest = ape; if (!w.Foes.Contains(ape)) w.Foes.Add(ape); ape.Calm(); ape.Place(from, Scale(way, -1), Mood.Stalk); ape.Health = Ape.Last; ape.Visits = true; ape.Cornered(3); }
                w.Facts["round.asks"] = next; _leaves = 60; return;
            }
            bool gone = false, asks = true;
            switch (Guest)
            {
                case Kappa k: gone = k.Left; asks = k.Strikes || k.Waits; if (k.Reply == false && k.Strikes) _leaves = 110; if (k.Waits && k.Reply != true && --_leaves <= 0 && k.Ask("push")) _leaves = 60; if (_stuck > 900 && k.Reply == true) gone = true; break;
                case Abbot it: gone = it.Mood == Sermon.Gone; asks = it.Mood is Sermon.Pecks or Sermon.Stuck or Sermon.Bows; break;
                case Ape ape:
                    // Turned away and gone round is the whole answer. Whoever turns it away three times has answered as well.
                    gone = ape.Mood == Mood.Gone; asks = ape.Mood is Mood.Attack or Mood.Fall or Mood.Kneel or Mood.Flee; if (h.SinceParry < _parry && !ape.Finished) _met++; _parry = h.SinceParry;
                    // Something stands between the two of you, and its arms do not reach round it. It comes from somewhere else.
                    if (ape.Mood == Mood.Attack && ape.Ticks == 1) _empty++; if (h.SinceParry < 90 || h.SinceHurt < 90) _empty = 0; if (_empty > 4 && _done == 0) _stuck = 9999; if (_done > 0) _done++;
                    if (_done == 0 && (ape.Finished && ape.Mood == Mood.Fall && ape.Ticks > Ape.Sways + 110 && h.Round == 0 || _met >= 3 && !ape.Finished && ape.Mood == Mood.Stalk)) { _done = 1; ape.Feet = Ground.On(ape.Feet); ape.Health = Ape.Last; ape.Go(Mood.Kneel); w.Cue("breath", ape.Head, 1.3f); }
                    // It gets up again and goes, and it is in no hurry to be seen.
                    if (_done == 240) { var (_, to) = Road(h, 12); ape.Goal = to; ape.Go(Mood.Flee); } if (_done > 240 && Far(ape.Feet, h.Feet) > 13) { ape.Go(Mood.Gone); gone = true; } break;
            }
            // Whoever cannot get on behind a tree is gone in the dark, or comes another way.
            _stuck = _stuck >= 9999 ? _stuck : asks ? 0 : _stuck + 1; if (_stuck > 1500) { if (Guest == w.Ape) w.Ape.Go(Mood.Gone); Leaves(); return; }
            if (!gone) return; bool last = Now == Part.Last, mill = Guest is Kappa; Leaves(); Struck = 90; _tried = default; if (last) Over = true; else if (mill) w.Facts["round.came"] = "mill"; else { w.Facts.Remove("round.came"); Turns(Part.Three); Pause = After_; }
        }
        /// <summary>The last of the large ones has gone.</summary>
        public bool Over;
        private void Turns(Part to) { Now = to; if (to == Part.Last) (Pause, Glow) = (1080, 1); w.Facts["round.part"] = ((int)to).ToString(); Left = 0; Quietly = 90; }

        private Shade? Pick(Shade[] up)
        {
            var may = up.Where(s => !s.Still && s.Mood == Moods.Stands).ToArray(); if (may.Length == 0) { if (!All.Any(s => s.Comes)) Left = 0; return null; }
            if (may.Where(s => Far(Free(s.Feet), s.Feet) < .6f).ToArray() is { Length: > 0 } clear) may = clear;
            var h = w.Hunter; var with = All.FirstOrDefault(s => s.Comes); float Ahead(Shade s) => Dot(Unit(Flat(s.Feet - h.Feet)), h.Ahead);
            // Who has not been met yet comes first, and from where one looks. Two that come together are of two kinds, and the second is not behind one's back when the first is before one's face.
            return may.OrderBy(s => (Known.Contains(s.Who.Kind) ? 4 : 0) + (s.Called < 0 ? 0 : 1.5f * Math.Clamp(1 - (Ticks - s.Called) / 1500f, 0, 1)) + (with != null && with.Who.Kind == s.Who.Kind ? 3 : 0) - (Now == Part.Three ? .2f : Now == Part.Two ? 1 : .6f) * Ahead(s) + Order(s.Who.Kind) * (Known.Contains(s.Who.Kind) ? 0 : .5f) + (int)((uint)(s.Who.Seed * 7919 + _turn * 31) % 97u) / 97f).First();
        }
        private void Call(Shade one)
        {
            var h = w.Hunter; bool fresh = !Known.Contains(one.Who.Kind); int long_ = fresh || Thrown >= 3 ? New : Round.Known, prowl = one.Who.Kind == Kind.Doll || Now == Part.Three || All.Any(s => s.Comes) ? 0 : Now == Part.One ? 150 : 110, arrives = Ticks + prowl + long_ + one.Blow.At; if (arrives < Last + Next_) return;
            // Somebody has seen that this one would throw you down.
            if (h.Health <= 17 && w.Fact("round.owed") == "" && !All.Any(s => s.Guards != null) && All.Where(s => s.Still && s.Up).OrderBy(s => s.Who.Kind == Kind.Person ? 1 : 0).ThenBy(s => Far(s.Feet, h.Feet)).FirstOrDefault() is { } friend) { long_ = New; arrives = Ticks + prowl + long_ + one.Blow.At; friend.Go(Moods.Guards); friend.Guards = one; }
            Known.Add(one.Who.Kind); one.Long = long_; one.Called = Ticks; one.Prowl = prowl; one.Round_ = _turn % 2 == 0 ? 1 : -1; one.Go(prowl > 0 ? Moods.Circles : Moods.Calls); Last = arrives; Left--; _turn++;
        }
    }
}
