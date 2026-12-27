using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Skies;

/// <summary>The sky over the game: it tells <see cref="Heaven"/> the hour and the weather, and who walks through the mist.</summary>
internal sealed class Air
{
    /// <summary>How far one sees at most.</summary>
    public const float Far = 3200;
    // The whole island, a point for each five metres.
    private const float Spacing = 5; private const int Side = 544;
    private static readonly Lazy<Heaven> Made = new(() => new(Heaven.Lay(Heights(), new(Isle.Middle.X - Spacing * Side / 2, Isle.Middle.Z - Spacing * Side / 2), Spacing, Side, Isle.Sea)));

    /// <summary>Whether one lights a lantern now.</summary>
    public static bool Dark(ProjectGame w) => w.Hour is < 6.1f or > 18f;

    // The land is asked many times for the same points, so its heights are kept, and all processors help.
    private static Func<float, float, float> Heights()
    {
        const int side = Side + 2; float x0 = Isle.Middle.X - Spacing * (Side / 2 + 1), z0 = Isle.Middle.Z - Spacing * (Side / 2 + 1); var all = new float[side * side];
        Backstage.For(0, side, k => { for (int i = 0; i < side; i++) all[k * side + i] = Isle.Shape(x0 + i * Spacing, z0 + k * Spacing); });
        return (x, z) =>
        {
            float u = Math.Clamp((x - x0) / Spacing, 0, side - 1.001f), v = Math.Clamp((z - z0) / Spacing, 0, side - 1.001f); int i = (int)u, k = (int)v; int at = k * side + i;
            return float.Lerp(float.Lerp(all[at], all[at + 1], u - i), float.Lerp(all[at + side], all[at + side + 1], u - i), v - k);
        };
    }

    private readonly Drift _drift = new(); private readonly Thaw _thaw = new(); private readonly Hearths _hearths = new(); private readonly RainMap _shelter = new() { Casters = Keeps }; private readonly RainSplashes _splashes = new(8, 12) { Size = .014f, Color = new(.92f, .97f, 1), DripRate = 5 };
    /// <summary>The id of a mesh that nobody sees and that casts no shadow, but under which no snow lies: ground that is warm. Hang it low over it, because the wind carries the flakes sideways.</summary>
    public const string WarmGround = "warm-ground";
    // What somebody carries keeps nothing dry: it would drag a hole through the snow behind them.
    private static bool Keeps(Batch b) => b.Id == WarmGround || !b.FirstPerson && (b.StaticTransforms || b.Id != null) && !(b.Id is { } id && id.StartsWith("home-") && !b.StaticTransforms) && (b.Passes & RenderPass.Shadow) != 0 && (b.ShadowCascades & 1) != 0 && b.Mesh.Surface != Surface.Foliage && b.Mesh.Maps is not { Alpha: not AlphaMode.Opaque };
    private Spell _spell = Spell.Clear; private bool _fresh = true;

    /// <summary>From 0 by day to 1 once it is dark.</summary>
    internal static float Night(ProjectGame w) => Easing.Smooth((MathF.Abs(w.Hour - 12) - 6.8f) / 1.4f);
    /// <summary>How much of a ring stands around the moon: in the thin veil of spring, and in the frost over the snow.</summary>
    private static float Ring(ProjectGame w, Vector3 at, in Spell air) => Night(w) * (1 - MathF.Min(1, 4 * (air.Rain + air.Snow))) * Year.At(w, Isle.At(at)) switch { Region.White => .8f, Region.Shut => .55f, _ => 0 };

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), float> Groves = [];
    /// <summary>How close the trees stand around a place, from 0 to 1. It changes softly on the way, because the light follows it.</summary>
    private static float Trees(Vector3 at)
    {
        const float cell = 9; float x = at.X / cell, z = at.Z / cell; int i = (int)MathF.Floor(x), k = (int)MathF.Floor(z); x = Easing.Smooth(x - i); z = Easing.Smooth(z - k);
        float Grove(int a, int b)
        {
            if (Groves.TryGetValue((a, b), out float known)) return known; float sum = 0; for (int n = 0; n < 9; n++) sum += Forest.Thick((a + (n % 3 - 1) * .8f) * cell, (b + (n / 3 - 1) * .8f) * cell); return Groves[(a, b)] = Easing.Smooth(sum / 9 / .42f);
        }
        return float.Lerp(float.Lerp(Grove(i, k), Grove(i + 1, k), x), float.Lerp(Grove(i, k + 1), Grove(i + 1, k + 1), x), z);
    }

    /// <summary>The hours that have passed since the first noon.</summary>
    internal static float Clock(ProjectGame w) => (Moon.Night(w) + 13) * 24 + (w.Hour < 12 ? w.Hour + 24 : w.Hour);
    /// <summary>How hard it rains on the wet coast at an hour of <see cref="Clock"/>, from 0 to 1.</summary>
    internal static float Shower(float clock, float night) => Easing.Smooth((SeededNoise.Value(new Vector2(clock * 1.3f, 3), 17) - .80f - .08f * night) / .10f);

    /// <summary>The weather of each season, and how it changes in the course of the day. Rain falls in short showers: grey hours in a row look all alike.</summary>
    internal static Spell Over(ProjectGame w, Vector3 at)
    {
        if (Drill.Snows) return new(.45f, .35f, 0, .12f, 0, new(.4f, -.2f)) { White = 1 };
        if (Drill.Rains) return new(1, .8f, .75f, 0, 0, new(2.4f, 1.1f)) { Wet = 1 };
        var out_ = at - Isle.Middle; float Rolls(float hour) => SeededNoise.Value(new Vector2(hour * .55f, 3), 17);
        // Hours are counted on from noon to noon, so every day has a weather of its own. At night less falls: that belongs to the moon.
        float now = Clock(w), wave = Easing.Smooth((Rolls(now) - .35f - .24f * Night(w)) / .3f), rain = Shower(now, Night(w)), bow = Bow.Share(w, at); // A tenth of all hours, and never longer than two of them, which are six minutes.
        // The four seasons meet softly over a stretch of road, so one walks out of the snow and into the rain.
        float east = Easing.Smooth(out_.X / 160 + .5f), north = Easing.Smooth(-Pass.Tunnel.South_(at) / 160 + .5f), dark = Easing.Smooth((330 - MathF.Sqrt(out_.X * out_.X + out_.Z * out_.Z)) / 80);
        Spell Of(Region region) { var (from, to, share) = Year.Of(w, region); return share >= 1 ? In(to) : Spell.Mix(In(from), In(to), share); }
        // Each season has a night of its own: autumn is clear, over the wet coast the clouds run, over the snow the sky opens, and in spring a thin veil hangs before the moon.
        float night = Night(w); Spell In(Region season) => season switch
        {
            Region.Red => Spell.Mix(Spell.Clear, new(.06f, .35f, 0, 0, 0, new(.7f, .3f)) { Silver = new(.06f, .03f, 0) }, night),
            Region.Rain => Spell.Mix(Spell.Mix(new(.45f, .5f, 0, 0, 0, new(1.4f, .6f)) { Wet = .55f }, new(.52f, .45f, 0, 0, 0, new(3.6f, 1.6f)) { Wet = .9f, Silver = new(-.12f, .08f, -.03f) }, night), new(1, .8f, .75f, 0, .35f, new(2.4f, 1.1f)) { Wet = 1 }, rain) is var wet_ && bow > 0 ? wet_ with { Rain = MathF.Max(wet_.Rain, .10f * bow), Clouds = MathF.Min(wet_.Clouds, float.Lerp(1, .22f, bow)) } : wet_,
            Region.Shut => Spell.Mix(Spell.Mix(new(.20f, .30f, 0, .05f, 0, new(.4f, -.2f)) { White = .85f }, new(.10f, .15f, 0, 0, 0, new(.3f, -.1f)) { White = 1, Silver = new(.02f, .02f, .08f) }, night), new(.60f, .30f, 0, .6f, 0, new(.9f, -.4f)) { White = 1 }, wave),
            Region.White => Spell.Mix(new(.35f, .7f, 0, 0, 0, new(.6f, .2f)), new(.28f, .9f, 0, 0, 0, new(.4f, .1f)) { Silver = new(.16f, .05f, 0) }, night), _ => Spell.Mix(new(.8f, .9f, 0, 0, 0, new(1.1f, .4f)), Spell.Mix(new(.28f, .35f, 0, 0, 0, new(1.6f, .5f)), new(.08f, .25f, 0, 0, 0, new(1.2f, .4f)) { Silver = new(.05f, .05f, .02f) }, night), Mountain.Cloud.Above(at, w.Hour))
        };
        var here = Spell.Mix(Spell.Mix(Of(Region.White), Of(Region.Rain), east), Spell.Mix(Of(Region.Shut), Of(Region.Red), east), north);
        here = Spell.Mix(here, Of(Region.Dark), dark); if (Mountain.Cloud.Summit(at, w.Hour) is > 0 and var summit) here = Spell.Mix(here, new(1, .6f, 0, 0, 0, new(2.8f, .9f)), summit); float first = Great.Fireside.Snows(w, at);
        // Around the woman who asks for cold water nothing falls any more, and the sky opens.
        if (Pass.ColdWater.Still(w) is > 0 and var still) here = Spell.Mix(here, new(.18f, .10f, 0, 0, 0, default) { White = 1 }, still);
        // Over the castle in the ice the winter is at home, and there it does not have to blow.
        if (Pass.Castle.Still(at) is > 0 and var ice) here = Spell.Mix(here, new(.32f, .10f, 0, .05f, 0, new(.14f, -.05f)) { White = 1 }, ice);
        // The cloud of the mountain comes down to the hut in the afternoon.
        if (Homes.Own.Rains(w, at) is > 0 and var wet) here = Spell.Mix(here, new(1, .7f, .60f, 0, 0, new(.8f, .3f)) { Wet = 1 }, wet);
        // At the marsh the rain stops, and a deaf man hears it.
        if (Tale.Parting.Falls(w) is > 0 and var falls) here = Spell.Mix(here, new(1, .8f, .75f, 0, .2f, new(2.4f, 1.1f)) { Wet = 1 }, falls);
        if (Tale.Parting.Hushed(w) is > 0 and var hushed) here = Spell.Mix(here, here with { Rain = 0 }, hushed);
        // In Amagaura it rains while one sits down, and then it stops.
        if (Tale.Seat.Weather(w) is { Over: > 0 } own) { here = Spell.Mix(here, new(1, .8f, .75f, 0, .2f, new(2.4f, 1.1f)) { Wet = 1 }, own.Over); here = Spell.Mix(here, here with { Rain = 0 }, own.Dry); }
        if (MathF.Max(Hounds.Whiteout.Blows(w), .62f * Blade.Saddle.Blows(w)) is > 0 and var blows && Year.At(w, Region.Shut) == Region.Shut) here = Spell.Mix(here, new(1, 1, 0, 1, 0, new(4.2f, -1.7f)) { White = 1, Thick = 1 }, Easing.Smooth(blows));
        // The wet woman brings her own rain, and the ground stays soft for a while.
        if (Yokai.WetWoman.Rain(w, at) is { Soft: > 0 } hers) { here = Spell.Mix(here, new(.85f, .7f, 0, 0, .10f, new(1.4f, .6f)) { Wet = .8f }, hers.Soft); here = Spell.Mix(here, new(1, .8f, .75f, 0, .22f, new(2.4f, 1.1f)) { Wet = .8f }, hers.Falls); }
        // The parade brings its own dark along. One sees the row that one is in, and lights before it.
        if (Tale.Parade.Dark(w) is > 0 and var row) here = Spell.Mix(here, new(1, 1.2f, 0, 0, 0, new(.3f, .1f)) { Thick = .30f, Row = 1, Silver = Tale.Parade.Moon(w) }, row);
        // On the inland road the rain comes in waves, and in between one hears every step.
        if (Region.Rain == Year.At(w, Region.Rain) && Hounds.Nozuchi.Over(w, at) is > 0 and var wave_) here = Spell.Mix(here, Spell.Mix(new(.78f, .10f, .20f, 0, .05f, new(.7f, .3f)) { Wet = 1 }, new(1, .28f, 1, 0, .35f, new(3.4f, 1.6f)) { Wet = 1 }, Hounds.Nozuchi.Roar(w)), wave_);
        // It pours as long as somebody waits in the hollow cedar.
        if (Hounds.Refuge.Rains(w, at) is > 0 and var pours) here = Spell.Mix(here, new(1, .42f, .85f, 0, 0, new(1.6f, .7f)) { Wet = 1 }, pours);
        // Two armies stand in the marsh by night, and nothing falls on them.
        if (Blade.Truce.Dry(w, at) is > 0 and var dry) here = Spell.Mix(here, here with { Rain = 0, Clouds = MathF.Min(here.Clouds, .45f) }, dry);
        return first > 0 ? Spell.Mix(here, new(.75f, .45f, 0, .30f, 0, default) { White = .8f }, first) : here;
    }

    public void Draw(Canvas canvas, ProjectGame w)
    {
        var wakes = new List<MistWake>();
        void Part(Vector3 before, Vector3 now, float wide)
        {
            var at = canvas.Between(before, now); var went = (now - before) * 50; if (went.Length() > 7) went *= 7 / went.Length();
            if (canvas.Sees(at, 4, 60)) wakes.Add(new(new(at.X, at.Z), new(at.X - went.X, at.Z - went.Z), wide));
        }
        Part(w.Hunter.FeetBefore, w.Hunter.Feet, 3.2f);
        if (w.Dog.Mood != Dogs.Away) Part(w.Dog.Before, w.Dog.Feet, .9f);
        if (w.Ape.Mood != Mood.Gone) Part(w.Ape.Feet, w.Ape.Feet, 2.4f);
        _spell = Over(w, canvas.Eye); if (w.Wetted) _spell = _spell with { Rain = MathF.Max(_spell.Rain, .1f), Wet = MathF.Max(_spell.Wet, .3f) };
        // From the stones in the wind one sees far: up there it has blown the valley free.
        float free = Blade.WindStones.Free(w); if (free > 0) _spell = _spell with { Mist = _spell.Mist * (1 - .85f * free) };
        // Who moves the moon also sweeps the air before it.
        if (Sites.All.Sky(w) is { } made) _spell = _spell with { Mist = _spell.Mist * .3f * (1 - .7f * made.Swept), Clouds = _spell.Clouds * (1 - made.Swept) };
        Made.Value.Light(canvas.Scene, new(canvas.Eye, canvas.Front, canvas.Time, Sites.All.Sky(w) is { } other ? other.Hour : w.Hour, Year.Sun(w)) { Compass = Sites.All.Sky(w)?.Compass, Bright = Sites.All.Sky(w)?.Bright ?? 0, Moon = Sites.All.Sky(w)?.Moon ?? 3.2f, Swept = Sites.All.Sky(w)?.Swept ?? 0, Free = free, Wide = Tale.Parade.Thin(w), Low = Tale.Parade.Low(w, canvas.Eye), Moons = Moon.Ahead(w), Lit = Moon.Lit(w), Bow = Bow.Share(w, canvas.Eye), Sign = Mountain.Sign.Share(w), Under = Trees(canvas.Eye), Halo = Ring(w, canvas.Eye, _spell), Spell = _spell, Still = _fresh, Wakes = [.. wakes] });
        // The first picture has none before it to be averaged with, so it takes more steps through the mist. That holds for every captured picture.
        _fresh = false;
    }

    /// <summary>Called when everything else is in the picture and all lamps are lit.</summary>
    public void Finish(Canvas canvas, ProjectGame w)
    {
        _drift.Draw(canvas, w, _spell); _hearths.Draw(canvas, w, _spell); _thaw.Draw(canvas, w); Wonders.Of(w).Draw(canvas, w, _spell);
        Heaven.Adapt(canvas.Scene, canvas.Eye, canvas.Front, canvas.Lights);
        if (canvas.Scene.Globals is { } all) all["night"] = new(Easing.Smooth((w.Hour < 12 ? 5.5f - w.Hour : w.Hour - 18) / 1.2f), canvas.Scene.Weather?.SnowCover ?? 0, 0, 0);
    }

    /// <summary>Called last: roofs keep rain and snow off, drops burst on what lies under the open sky, and eaves drip.</summary>
    public void Cover(Canvas canvas, ProjectGame game) { if (canvas.Scene.Weather is { } weather) { if (Pass.Rooms.Roof(canvas, weather) is { } roof) canvas.Scene.Weather = weather with { Shelters = [.. weather.Shelters, roof] }; else if (Pass.Castle.Roof(canvas) is { } hall) canvas.Scene.Weather = weather with { Shelters = [.. weather.Shelters, hall] }; else if (Pass.Roots.Roof(canvas) is { } hill) canvas.Scene.Weather = weather with { Shelters = [.. weather.Shelters, hill] }; if (Tale.Stones.Roof(canvas, game) is { } parasol) canvas.Scene.Weather = canvas.Scene.Weather! with { Shelters = [.. canvas.Scene.Weather!.Shelters, parasol] }; if (!game.Hasty) _shelter.Update(canvas.Scene, wait: game.Whole); if (canvas.Scene.Weather is { Shelters.Length: 0 }) _splashes.Draw(canvas.Scene); } }
}
