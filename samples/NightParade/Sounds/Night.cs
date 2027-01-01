using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// The place that goes on without anybody: wind in the cedars, the insects of autumn, a trunk that rubs on another, an owl, a stag far off. All of
/// it knows when something is near. The insects next to it stop first, and what is left when they are all silent is its breath, and yours.
/// </summary>
internal sealed class Night
{
    public readonly List<(string Cue, Vector3 At, float Strength)> Now = [];
    private SeededRandom _dice = new(11, 5); private int _tick, _owl, _tree, _twig, _stag, _creak, _house; private float _insects = 1, _bells = 1, _air, _self, _dark;

    private float _street, _thaw; private readonly Wilds _wilds = new(); private readonly Narrows _narrows = new(); private readonly Shores _shores = new(); private readonly Nine _nine = new(); private readonly Resting _signs = new(); private readonly Hands _hands = new(); private readonly Streets _streets = new(); private readonly Roads _roads = new(); private readonly Wheel _wheel = new(); private readonly Day _day = new(); private readonly Bearers _bearers = new(); private readonly Coast.Calm _coast = new();

    /// <summary>At the marsh the rain stops, and nothing takes its place: no wind, no bird, no water. One hears oneself, and what knocks.</summary>
    private float _marsh;
    /// <summary>How far one is under the hill, in the hall of roots, where the ground beats.</summary>
    private float _hill; private double _beat;

    public void Reset() { (_marsh, _hill, _beat, _street, _thaw) = (0, 0, 0, 0, 0); _wilds.Reset(); _narrows.Reset(); _shores.Reset(); _nine.Reset(); _signs.Reset(); _hands.Reset(); _streets.Reset(); _roads.Reset(); _wheel.Reset(); _day.Reset(); _bearers.Reset(); _coast.Reset(); Now.Clear(); _dice = new(11, 5); (_tick, _owl, _tree, _twig, _stag, _creak, _house) = (0, 300, 700, 420, 1500, 100, 500); (_insects, _bells, _air, _self, _dark) = (1, 1, 1, .3f, -1); }

    /// <summary>A point around the player that is no closer than this. The angle is free.</summary>
    private Vector3 Around(ProjectGame w, float from, float to, float up)
    {
        var (s, c) = SinCos(_dice.Range(0, 6.283f)); float far = _dice.Range(from, to); return w.Hunter.Eyes + new Vector3(s * far, up, c * far);
    }

    public void Tick(ProjectGame w, Rooms rooms)
    {
        _marsh = Tale.Parting.Hushed(w); Now.Clear(); _tick++; bool dark = Air.Dark(w); _dark = _dark < 0 ? dark ? 1 : 0 : Math.Clamp(_dark + (dark ? .0006f : -.0006f), 0, 1);
        var foe = w.Ape.Mood is not (Mood.Gone or Mood.Rest or Mood.Dead or Mood.Kneel) ? w.Ape : null; if (w.Rival is { } rival && w.Rival != w.Ape) foe = null;
        float far = foe != null ? Far(foe.Feet, w.Hunter.Feet) : w.Rival is { } other ? Far(other.Feet, w.Hunter.Feet) : 99;
        // They stop at once and begin again one after another, much later.
        void To(ref float now, float want) => now += (want - now) * (want < now ? .03f : .0022f);
        // Whoever cannot be seen on the mill road is noticed by the crickets.
        if (w.Walker.Here) far = MathF.Min(far, 11);
        // Nor does anybody sing within a hundred metres of the great ones, by day or by night.
        float dread = Great.Dread.Of(w); if (dread > 0) far = MathF.Min(far, 30 - 28 * dread);
        // They know before you do that it has not gone. A second and a half before the roof takes its weight they stop.
        if (w.Hunter.Seated && w.Smell == ProjectGame.Nose.Leaves && w.SmellTicks > 915) far = 0;
        // In the litter they come back sooner and closer than anywhere else, so that one believes them.
        bool gone = w.Hunter.Seated && w.Smell == ProjectGame.Nose.Leaves && far > 9; if (gone) { _insects += (2.4f - _insects) * .006f; _bells += (2.2f - _bells) * .005f; }
        else { To(ref _insects, Math.Clamp((far - 6) / 16, 0, 1)); To(ref _bells, Math.Clamp((far - 12) / 12, 0, 1)); } To(ref _air, (w.Walker.Here ? .6f : 1) * (1 - .75f * w.Hushed));
        _coast.Tick(w); Now.AddRange(_coast.Now); _narrows.Tick(w); Now.AddRange(_narrows.Now); _shores.Tick(w); Now.AddRange(_shores.Now); _nine.Tick(w); Now.AddRange(_nine.Now); _hands.Tick(w); Now.AddRange(_hands.Now); _wilds.Quiet = _coast.Still; _wilds.Tick(w, MathF.Min(1, _insects) * (1 - .9f * _coast.Still)); Now.AddRange(_wilds.Now); if (_marsh < .5f) { _signs.Tick(w, _wilds.Sea); Now.AddRange(_signs.Now); } _streets.Tick(w); Now.AddRange(_streets.Now); _roads.Tick(w); Now.AddRange(_roads.Now); _wheel.Tick(w); Now.AddRange(_wheel.Now); _day.Tick(w, Math.Clamp((far - 12) / 12, 0, 1)); Now.AddRange(_day.Now); _bearers.Tick(w); Now.AddRange(_bearers.Now); bool autumn = Skies.Year.At(w, Isle.At(w.Hunter.Feet)) == Region.Red; bool calm = far > 24, wild = w.Here?.Kind is not ("town" or "village");
        if (_narrows.Cave > .3f || Hounds.Whiteout.Blows(w) > .3f || Blade.Saddle.Blows(w) > .2f || Pass.ColdWater.Calm(w) > .3f || Stands(w) > .3f || dread > .4f) calm = wild = false;
        if (dark && calm && --_owl <= 0) { _owl = _dice.Next(2200, 6600); Now.Add(("owl", Around(w, 40, 90, 14), 1)); }
        if (calm && wild && --_tree <= 0) { _tree = _dice.Next(900, 2100); Now.Add(("trunk", Around(w, 14, 34, 9), _dice.Range(.5f, 1))); }
        if (wild && --_twig <= 0) { _twig = _dice.Next(500, 1300); if (calm || w.Hunter.Seated) Now.Add(("twig", Around(w, 7, 18, 0), _dice.Range(.4f, 1))); }
        // Where people sleep it is never quite still: a beam gives in the cold, somebody snores behind a wall, snow goes from a roof, and two dogs talk about it.
        if (dark && calm && !wild && w.Rival == null && w.Chapter == Chapter.Free && w.Hour is > 20 or < 4.5f && w.Fact("hunt.wake") != "wake" && !Tale.Evening.Talks(w) && --_house <= 0)
        {
            _house = _dice.Next(420, 1150); int which = _dice.Next(0, 100); var by = Around(w, 9, 24, 1.4f); bool old = w.Here?.Id == "tokowa";
            if (Skies.Year.At(w, Isle.At(w.Hunter.Feet)) == Region.Shut && which < 20) { by.Y += 2.5f; Now.Add(("night-snow", by, _dice.Range(.4f, .8f))); }
            else if (which < 60 || old) Now.Add(("night-beam", by, _dice.Range(.5f, 1))); else if (which < 80) Now.Add(("night-snore", by, _dice.Range(.6f, 1))); else Now.Add(("night-dog", Around(w, 70, 150, 2), _dice.Range(.6f, 1)));
        }
        if (dark && calm && autumn && --_stag <= 0) { _stag = _dice.Next(3000, 6000); Now.Add(("stag", Around(w, 120, 190, 10), 1)); }
        // In the litter: the boards answer to every breath one takes, and one hears oneself.
        if (w.Hunter.Seated && w.Chapter == Chapter.Litter && --_creak <= 0) { _creak = _dice.Next(170, 420); if (w.Smell != ProjectGame.Nose.Looks) Now.Add(("litter-creak", Around(w, .7f, 1, _dice.Range(-.6f, .4f)), _dice.Range(.3f, .8f))); }
        bool held = w.Hunter.Seated && (w.Smell == ProjectGame.Nose.Looks || w.Dog.Holds);
        To2(ref _self, !w.Hunter.Seated ? 0 : w.Chapter != Chapter.Litter ? .18f : held ? 0 : w.Smell is ProjectGame.Nose.Comes or ProjectGame.Nose.Leaves ? .4f + .3f * Math.Clamp((20 - far) / 14, 0, 1) : .85f);
        static void To2(ref float now, float want) => now += Math.Clamp(want - now, -.05f, .02f);
        // Two beats, the second one softer, in the same moment as the veins grow bright. See Pass/Roots.cs.
        _hill += Math.Clamp((Pass.Roots.Warm(w, w.Hunter.Feet) ? 1 : 0) - _hill, -.02f, .02f); double beat = Pass.Roots.Of(w).Phase % 1; if (_hill > .1f && w.Aloud > .5f && Pass.Roots.Of(w).Light > .1f) foreach (var (at, loud) in new[] { (.14, 1f), (.38, .55f) }) if (beat >= at && (_beat < at || _beat > beat)) Now.Add(("roots-beat", w.Hunter.Feet - new Vector3(0, .5f, 0), loud * _hill)); _beat = beat;
        // After the second ending nothing is awake in a street at night but the air in it.
        bool stillStreet = dark && Tale.After.How(w) == "dark" && w.Running is not Tale.Parade && Island.Isle.Places.Any(p => p.Kind is not ("hunt" or "view" or "great") && Far(p.At, w.Hunter.Feet) < p.Radius + 8); _street += Math.Clamp((stillStreet ? 1 : 0) - _street, -.004f, .002f);
        if (_marsh > .04f || w.Life < .3f) Now.Clear();
    }

    /// <summary>In the court of the castle the night has stood still, and the air with it. One hears one's own feet, and every forty seconds all the others. Once the ice has gone, there is wind again.</summary>
    private static float Stands(ProjectGame w) => Pass.Castle.Thawed(w) ? 0 : Pass.Castle.Still(w.Hunter.Feet);

    public void Loops(ProjectGame w, AudioLoops loops, Rooms rooms)
    {
        float open = 1 - rooms.Shelter, frozen = (1 - .85f * Pass.ColdWater.Calm(w)) * (1 - .88f * Stands(w)) * (1 - .92f * _hill) * (1 - _narrows.Cave), quiet = (1 - .85f * w.Hushed) * frozen * w.Life; bool dark = Air.Dark(w); float cut = 20000 - 17600 * MathF.Sqrt(rooms.Shelter);
        float world = w.Aloud * w.Aloud * (1 - w.Table.Held) * (1 - _marsh);
        void Bed(string name, float volume, float low = 20000) { volume *= world; if (volume > .002f && Takes.Get(name) is { } clip) loops.Add(name, new(clip, null, Math.Min(1, volume), Group: AudioGroup.Ambience) { LowPass = low }); }
        void At(string name, Vector3 at, float volume, float near, float range) { volume *= world; if (volume > .002f && Takes.Named(name) is { } clip) loops.Add(name, new(clip, at, Math.Min(1, volume), near, range, AudioGroup.Ambience) { DistanceLowPass = 2500, Occlusion = .5f * rooms.Shelter }); }
        float gust = .75f + .25f * SeededNoise.Value(new Vector2(_tick / 340f, 2), 9);
        Bed("bed_wind", (dark ? .55f : .42f) * (1 + .5f * _signs.Wind) * gust * _air * frozen * (1 - .5f * _street) * (1 - .75f * _coast.Still) * (.35f + .65f * open), cut);
        if (MathF.Max(Hounds.Whiteout.Blows(w), Blade.Saddle.Blows(w)) is > 0 and var blows) Bed("bed_blizzard", .75f * blows * (.82f + .18f * gust) * (.35f + .65f * open), MathF.Min(cut, 2500 + 17500 * blows));
        bool autumn = Skies.Year.At(w, Isle.At(w.Hunter.Feet)) == Region.Red;
        _wilds.Loops(w, rooms, (name, volume) => Bed(name, volume * quiet, cut), (name, at, volume, near, range) => At(name, at, volume * (1 - .8f * _narrows.Cave), near, range)); _streets.Loops(w, (name, at, volume, near, range) => At(name, at, volume, near, range)); _roads.Loops(w, (name, at, volume, near, range) => At(name, at, volume, near, range)); Pass.ColdWater.Loops(w, (name, at, volume, near, range) => At(name, at, volume, near, range)); _wheel.Loops(w, (name, at, volume, near, range) => At(name, at, volume, near, range)); _day.Loops((name, volume) => Bed(name, volume * (.35f + .65f * open), cut), (name, at, volume, near, range) => At(name, at, volume * open, near, range), w);
        if (_street > .01f) Bed("bed_still_street", .5f * _street * (.4f + .6f * open), cut);
        _hands.Loops(w, At); _signs.Loops(w, _wilds.Sea, At); _narrows.Loops(w, (name, volume) => Bed(name, volume), At); _shores.Loops(w, At); _nine.Loops(At);
        // Under the boards of the boat goes the sea. What stands on them goes from side to side, and it is louder the less time one has.
        if (Coast.Skiff.Of(w) is { Aboard: true } skiff) { At("bed_hull", w.Hunter.Feet, .4f, 2.5f, 20); if (skiff.Full > .02f) At("bed_bilge", w.Hunter.Feet, .10f + .70f * MathF.Sqrt(Math.Min(1, skiff.Full / .8f)), 2.5f, 20); }
        // The ice has gone, and every roof of the castle says so.
        _thaw += Math.Clamp((Pass.Castle.Thawed(w) ? 1 : 0) - _thaw, -.02f, .004f); if (_thaw > .01f) At("bed_thaw", Pass.Castle.Hall + new Vector3(0, 3, 6), .42f * _thaw, 14, 75);
        // Hot water out of the rock, where the monkeys sit.
        if (Far(w.Hunter.Feet, Hounds.Monkeys.Pool) < 60) At("bed_pool", Hounds.Monkeys.Pool, .32f, 4, 50);
        // In the village of the bath keepers the snow goes slowly, drop after drop, from the eave that is nearest.
        if (Skies.Thaw.Drips(w)) { var house = Pass.Yunomori.Houses.MinBy(h => Far(w.Hunter.Feet, h.At.On(0, 0, 0)))!; At("bed_snowmelt", w.Hunter.Feet + Vector3.Normalize(house.At.On(0, 2, 0) - w.Hunter.Feet + new Vector3(0, .01f, 0)) * MathF.Min(9, Vector3.Distance(house.At.On(0, 2, 0), w.Hunter.Feet)), .5f, 5, 60); }
        float awake = (1 - .75f * _street) * (1 - .6f * _signs.Wind) * (1 - .55f * _signs.Surf);
        if (_dark > 0 && autumn) { Bed("bed_insects", .5f * _dark * _insects * quiet * awake * (.4f + .6f * open), cut + 2500); Bed("bed_bells", .42f * _dark * _bells * quiet * awake * (.4f + .6f * open), cut + 2500); }
        if (White.Brook.Edge(w.Hunter.Feet.X, w.Hunter.Feet.Z) < 40) At("stream", White.Brook.Nearest(w.Hunter.Feet), .7f, 3, 40);
        if (Far(w.Hunter.Feet, Valley.Camp) < 200) At("stream", Ground.On(new(Math.Clamp(w.Hunter.Feet.X, -30, 40), 0, Valley.StreamZ)), .8f, 3, 40);
        if (w.Fire) At("camp", Ground.On(Valley.Den, .5f), .9f, 2, 26);
        if (w.Ape.Mood == Mood.Rest) At("asleep", w.Ape.Head, 1, 3, 30);
        if (Pass.Watch.Blaze(w) is { } blaze && Far(w.Hunter.Feet, blaze) < 110) At("bed_bonfire", blaze, .95f, 3.5f, 95);
        // The drowned temple. The choir has no mouths, it comes out of the middle of the hall, and the water goes out or in where the wall is broken.
        if (Far(w.Hunter.Feet, Coast.Choir.Heart) < 170)
        {
            At("bed_temple_choir", Coast.Choir.Heart, Coast.Choir.Loud(w), 26, 220); float flow = Coast.Choir.Flow(w); if (flow != 0) At(flow < 0 ? "bed_temple_pours" : "bed_temple_fills", Coast.Choir.Gap, MathF.Abs(flow), 8, 120);
        }
        // Rain that falls on hair and not on the ground: that is how one hears that somebody stands there.
        if (Yokai.WetWoman.Of(w) is var she && she.Mood is not (Yokai.Wets.Away or Yokai.Wets.Gone) && she.Sunk < .9f && Far(she.Head, w.Hunter.Feet) < 30) At("bed_wet_hair", she.Head, (1 - she.Sunk) * Yokai.WetWoman.Rain(w, she.Head).Falls, 3, 26);
        if (_hill > 0) Bed("bed_roots", .35f * _hill);
        // The burning wheel on the pass road. It is one sound from the first bend to one's feet, and it runs faster and higher as the wheel does.
        if (Blade.Nights.Of(w).Wheel is { Stands: true } wheel && wheel.Speed > .3f && Takes.Named("bed_firewheel") is { } rolls) loops.Add("bed_firewheel", new(rolls, wheel.Pose.Hub, Math.Clamp(.25f + wheel.Speed / 11, 0, 1) * world, 17, 300, AudioGroup.Ambience, Math.Clamp(wheel.Speed / 9.5f, .4f, 1.5f)) { DistanceLowPass = 1800, Occlusion = .5f * rooms.Shelter });
        // Its flame is quieter when it burns low. One hears how much it still has.
        if (Yokai.Teahouse.Living(w) is { Mood: not (Yokai.SpiritMood.Out or Yokai.SpiritMood.Gone or Yokai.SpiritMood.Fallen) } spirit) At("bed_flame", spirit.Heart, .15f + .8f * spirit.Glow, 1.8f, 30);
        // The bearers' lantern on the ground, a small flame that one hears only because nothing else is there.
        if (_marsh > .04f && Takes.Get("self_breath") is { } own) loops.Add("self_breath", new(own, null, .2f * _marsh, Group: AudioGroup.Ambience)); else Bed("self_breath", .5f * _self);
        bool eye = w.Hunter.Seated && w.Smell >= ProjectGame.Nose.Turns; if (w.Hunter.Seated && w.Chapter == Chapter.Litter) Bed("self_heart", eye ? .55f : w.Smell == ProjectGame.Nose.Tries ? .3f : 0);
        if (w.Hunter.Under && Takes.Get("bed_below") is { } below) loops.Add("bed_below", new(below, null, .8f, Group: AudioGroup.Effects));
        if (w.Hunter.Health < 40 && w.Hunter.Act != Act.Down) Bed("self_hurt", .5f);
    }
}
