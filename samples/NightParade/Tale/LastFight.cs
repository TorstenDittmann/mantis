using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Blade;
using static MantisProject.Exact;

namespace MantisProject.Tale;

using Kind = Parade.Kind;

/// <summary>
/// The order of the fight in the dark (briefs/last-fight.md). It is not a row of twenty: first they come alone, then two that belong together, and at last three. Between these they stand, one can breathe, and the lantern has oil for one look at who is still there.
/// Two blows never arrive together, and nobody strikes whoever has just been struck. Most of them come twice: the first cut sends them back into the dark, the second takes them apart.
/// Once, when the next blow would throw one down, somebody steps in front who does not want to fight. Nobody says anything about it.
/// Facts: "round.all" how many there were, "round.part" how far it is, "round.thrown" how often one has fallen, "round.cut" who has been cut once, "round.owed" when somebody has stepped in front.
/// </summary>
internal static partial class Round
{
    internal enum Part { One, Breath, Two, Rest, Three }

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
        private bool Breaks(Vector3 at) { if (Lives <= 1) return false; Lives--; Health = 11; w.Facts["round.cut"] = w.Fact("round.cut") + "," + Who.Seed; w.Cue("breath", at, .7f); Go(Moods.Back); return true; }
    }

    internal sealed partial class Ring
    {
        public Part Now; public int All_, Pause, Left, Quietly, Last = -999, Thrown; private int _turn;
        private const int First = 1200, Second = 1500;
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
            var h = w.Hunter; int fight = up.Count(s => !s.Still); Fell = All_ - fight; bool busy = All.Any(s => s.Comes || s.Mood is Moods.Open or Moods.Falls);
            if (Pauses)
            {
                // One gets one's breath back, and the lantern has oil for one look.
                h.Health = Math.Min(100, h.Health + .028f); if (Cuts.Count > 0 && Pause > 120) Pause = 120; if (--Pause <= 0 && !lit) Turns(Now + 1); return;
            }
            if (!busy && (Now == Part.One && Fell * 100 >= All_ * 22 || Now == Part.Two && Fell * 100 >= All_ * 58)) { Turns(Now + 1); Pause = Now == Part.Breath ? First : Second; Glow = 1; w.Cue("silk-tightens", h.Eyes, .35f); return; }
            if (lit || Struck > 0 || h.Act is Act.Down) return;
            if (Left <= 0) { if (busy) { Quietly = Between; return; } if (Quietly-- > 0) return; Left = Math.Min(Most, fight); }
            if (All.Count(s => s.Comes) < Most && Pick(up) is { } one) Call(one);
        }
        private void Turns(Part to) { Now = to; w.Facts["round.part"] = ((int)to).ToString(); Left = 0; Quietly = 90; }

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
