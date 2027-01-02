using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Island;
using MantisProject.Skies;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// The open island by region, season, hour and weather. With closed eyes one knows whether it is the summer coast or the pass in winter, whether
/// it is getting light, and on which side the sea is.
/// </summary>
internal sealed class Wilds
{
    public readonly List<(string Cue, Vector3 At, float Strength)> Now = [];
    private SeededRandom _dice = new(17, 3); private int _tick, _song; private Vector3 _sea; private float _coast, _clock; private readonly Dictionary<string, float> _now = [];

    public void Reset() { Now.Clear(); _dice = new(17, 3); (_tick, _song, _coast, _clock) = (0, 300, 0, 0); _now.Clear(); }

    /// <summary>From 0 to 1, while the hour goes from the first number to the second.</summary>
    private static float Dawn(float hour, float from, float to) => Easing.Smooth((hour - from) / (to - from));

    /// <summary>How present each voice of the island is at this point, now. Calm is how little the small animals are afraid.</summary>
    internal static IEnumerable<(string Name, float Volume)> Voices(ProjectGame w, Vector3 at, float calm)
    {
        float h = w.Hour, day = Dawn(h, 5, 6.6f) * (1 - Dawn(h, 17.6f, 19)), night = 1 - Dawn(h, 4.6f, 5.8f) * (1 - Dawn(h, 18, 19.4f)), first = Dawn(h, 4.3f, 5.6f) * (1 - Dawn(h, 8, 11)); var air = Air.Over(w, at); float dry = 1 - .85f * air.Rain;
        // The seasons meet over a stretch of road, as the weather does.
        var out_ = at - Isle.Middle; float east = Easing.Smooth(out_.X / 160 + .5f), north = Easing.Smooth(-Pass.Tunnel.South_(at) / 160 + .5f), dark = Easing.Smooth((330 - MathF.Sqrt(out_.X * out_.X + out_.Z * out_.Z)) / 80);
        float Of(Region season) { float all = 0; foreach (var (region, share) in new[] { (Region.Red, east * north), (Region.Rain, east * (1 - north)), (Region.Shut, (1 - east) * north), (Region.White, (1 - east) * (1 - north)) }) if (Year.At(w, region) == season) all += share; return all * (1 - dark); }
        float autumn = Of(Region.Red), summer = Of(Region.Rain), winter = Of(Region.Shut), spring = Of(Region.White);
        yield return ("bed_cicadas", .75f * summer * day * dry * calm);
        yield return ("bed_frogs", .7f * summer * night * (1 - .4f * air.Rain) * calm * Hounds.Choir.Loud(w));
        yield return ("bed_katydids", .5f * (summer * night * dry + .35f * spring * night) * calm);
        yield return ("bed_birds", calm * dry * (spring * (.35f * day + .5f * first) + autumn * .22f * first + summer * .25f * first));
        yield return ("bed_frost", .8f * winter + .7f * dark);
        yield return ("bed_rain", .85f * air.Rain);
    }

    /// <summary>How much of the sea is still, from 0 to 1.</summary>
    public float Quiet;
    /// <summary>The nearest water of the sea, or nothing when it is far.</summary>
    public Vector3 Sea => _coast > 0 ? _sea : default;

    public void Tick(ProjectGame w, float calm)
    {
        Now.Clear(); var feet = w.Hunter.Feet; bool first = _tick == 0;
        bool hunts = Far(feet, Hounds.Nozuchi.Middle) < 16 || w.Rival is Hounds.Nozuchi || w.Tick - Hounds.Nozuchi.Of(w).Heard < 1500; _clock += Math.Clamp((hunts ? 1 : 0) - _clock, -.004f, .01f);
        // Where the sea is, a pond has no waves. The coast does not move, so three times in a second is enough.
        if (_tick++ % 20 == 0)
        {
            Vector3 all = default; float near = 999;
            for (int i = 0; i < 36; i++) { var (s, c) = SinCos(i % 12 * .5236f); float far = i < 12 ? 20 : i < 24 ? 70 : 180; var spot = feet + new Vector3(s * far, 0, c * far); if (Far(spot, Isle.Middle) < 760 || Ground.Height(spot.X, spot.Z) > Isle.Sea - .2f) continue; near = MathF.Min(near, far); all += new Vector3(s, 0, c) * (1 / far); }
            if (near < 900) { _sea = feet + (all.Length() > 1e-4f ? Vector3.Normalize(all) : new(0, 0, 1)) * near; _sea.Y = Isle.Sea; }
            _coast = near < 900 ? 1 : 0;
        }
        foreach (var (name, want) in Voices(w, feet, calm)) _now[name] = first || !_now.TryGetValue(name, out float now) ? want : now + Math.Clamp(want - now, -.012f, .0016f);
        // In spring somebody sings alone, in the hour before the light and in the one after it.
        var season = Year.At(w, Isle.At(feet)); bool sings = season == Region.White && w.Hour is > 3.4f and < 7.5f or > 17.5f and < 20.5f;
        if (sings && season == Region.White && calm > .8f && --_song <= 0) { _song = _dice.Next(420, 1100); var (s, c) = SinCos(_dice.Range(0, 6.283f)); float far = _dice.Range(18, 45); Now.Add(("nightingale", w.Hunter.Eyes + new Vector3(s * far, 5, c * far), 1)); }
    }

    private static float Under(ProjectGame w) => Easing.Smooth(Coast.Umbrellas.Shelter(w));

    /// <param name="bed">Plays a recording around the player.</param>
    /// <param name="at">Plays one at a point: name, where, volume, near, far.</param>
    public void Loops(ProjectGame w, Rooms rooms, Action<string, float> bed, Action<string, Vector3, float, float, float> at)
    {
        float roof = rooms.Shelter, open = .35f + .65f * (1 - roof); float surge = Hounds.Nozuchi.Surge(w);
        // Where the Nozuchi listens the rain itself is the clock: in the lull one hears one's own steps, and in the roar nothing else. The slow hand of the other weather is taken off there.
        // As long as it has not heard you, at the tea house or on the road, the rain only swells and ebbs.
        float rain = _now.GetValueOrDefault("bed_rain");
        if (surge > 0)
        {
            float clock = Easing.Smooth(_clock), full = Hounds.Nozuchi.Roar(w), roar = Mix(Mix(.55f, 1, full), full, clock);
            rain = Mix(rain, .07f + .88f * roar, surge); bed("bed_downpour", surge * surge * roar * open);
        }
        foreach (var (name, volume) in _now) if (name != "bed_rain") bed(name, volume * open); if (rain > .001f) bed("bed_rain", rain * open * (1 - .4f * Under(w)));
        // Under an umbrella the rain is no longer around one. It is a hand above one's head, on paper.
        if (rain > .02f && Under(w) > .02f) bed("bed_umbrella", .75f * rain * Under(w) * (1 - roof));
        if (rain > .02f && roof > .3f) bed("bed_eaves", rain * roof);
        // In the bay of Amagaura it only laps, and when the rain has stopped one hears nothing of it.
        float bay = Easing.Smooth((Coast.Bay.Off(w.Hunter.Feet.X, w.Hunter.Feet.Z) - 40) / 90); if (_coast > 0) at("bed_shore", _sea, .9f * (.28f * (1 - .85f * Quiet) * (1 - bay) + bay), 20, 260);
        if (Isle.Of("bamboo") is var grove && Far(grove.At, w.Hunter.Feet) < 70) at("bed_bamboo", grove.At + new Vector3(0, 6, 0), .7f, 12, 60);
    }
}
