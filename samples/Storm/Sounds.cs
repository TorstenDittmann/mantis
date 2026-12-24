using System.Numerics;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The sound of the crossing. Every clip is made in code at startup. Behind the windows the storm is a dull roar, and out
/// on deck it is all there is. Thunder and blasts arrive as late as their distance asks.
/// </summary>
public sealed partial class ProjectGame
{
    private Mantis.Rendering.CameraPose Ear => View.Look(this, Now.Ship.Pose, Models.Place(Now.Ship.Pose), Now.Clock / 60f, 1, Waves);
    private bool Outside => Now.IntroLeft > 0 || Now.Walker.OnDeck || Now.Stage == Stage.Home && Now.Clock > Now.HomeAt + 150;

    public override AudioListener Listener
    {
        get
        {
            var camera = Ear;
            var ahead = camera.Target - camera.Eye;
            return new(camera.Eye, Vector3.Normalize(new(-ahead.Z, 0, ahead.X)));
        }
    }

    public override SpatialSound? SpatialSoundFor(GameEvent item)
    {
        ref readonly var now = ref Now;
        // Walls and windows take the edge off what happens outside.
        float dull = Outside ? 0 : 1500;
        Vector3 Last(MarkKind kind)
        {
            for (int i = Marks.Count - 1; i >= 0; i--) if (Marks[i].Kind == kind) return Marks[i].At;
            return Now.Ship.World(default);
        }
        float vary = .9f + .2f * Plan.Chance(now.Clock, 3);
        switch (item.Kind)
        {
            case "thunder":
                var stroke = now.Sky[int.Parse(item.ObjectId!.AsSpan(7)) % Storm.Kept];
                float far = Vector2.Distance(stroke.Place, now.Ship.Place), loud = Clamp01(1.2f - far / 4200) * (.55f + .45f * stroke.Power) * (stroke.Hidden ? .75f : 1);
                var from = Vector2.Normalize(stroke.Place - now.Ship.Place) * 40;
                // A close one cracks through the windows. Air and clouds leave only the low part of a far one.
                float open = Outside ? 0 : float.Lerp(3200, 700, Clamp01((far - 350) / 1300));
                return new(stroke.Hidden || far > 1500 ? Clips.Roll : far > 720 ? Clips.Crash : Clips.Crack, Ear.Eye + new Vector3(from.X, 12, from.Y), Min(loud, 1), 60, 500, Pitch: vary) { Priority = 7, LowPass = open };
            case "rattle": return new(Clips.Rattle, now.Ship.World(new(-61.4f, 29.8f, 0)), .5f, 6, 40, Pitch: vary) { Priority = 4 };
            case "knock":
                // What rolls about on the bridge hits the end of its way.
                int thing = item.ObjectId![0] - '0';
                return new(thing < 2 ? Clips.Clink : thing < 4 ? Clips.Tap : Clips.Clank, now.Ship.World(new(thing == 4 ? -66.6f : -62.5f, 29, now.Unrest.Loose[thing].At)), thing == 4 ? .8f : .55f, 3, 30, Pitch: vary * (thing is 1 or 3 ? .84f : 1)) { Priority = 1 };
            case "struck": return new(Clips.Strike, null, 1) { Priority = 10 };
            case "blast": return null;
            case "shock": return new(Clips.Blast, null, 1) { Priority = 10, LowPass = Outside ? 0 : 2600 };
            case "slam": return new(Clips.Slam, now.Ship.World(new(70, 12, 0)), 1, 110, 600, Pitch: vary) { Priority = 5, LowPass = dull };
            case "snap": return new(Clips.Snap, Last(MarkKind.Snap), .9f, 60, 400, Pitch: vary) { Priority = 4, LowPass = Outside ? 0 : 3200 };
            case "bang": return new(Clips.Bang, Last(MarkKind.Bang), .8f, 50, 400, Pitch: .75f + .4f * Plan.Chance(now.Clock, 5)) { Priority = 3, LowPass = dull };
            case "splash": return new(Clips.Wash, Last(MarkKind.Splash), .8f, 50, 400, Pitch: .7f * vary) { Priority = 2, LowPass = dull };
            case "hull": return new(Clips.Hull, now.Ship.World(new(20, 0, 0)), 1, 120, 600) { Priority = 8 };
            case "drenched": return new(Clips.Wash, null, .95f, Pitch: .8f) { Priority = 8 };
            case "swept": return new(Clips.Slam, null, 1, Pitch: 1.2f) { Priority = 9 };
            case "wave-call": return new(Clips.Whistle, null, .5f) { Priority = 9 };
            case "wall": return new(Clips.Alarm, null, .4f) { Priority = 9 };
            case "radio": return new(Clips.Squelch, null, .28f, Group: AudioGroup.Dialogue) { Priority = 9 };
            case "door": return new(Clips.Door, null, .8f) { Priority = 7 };
            case "took" or "left": return new(Clips.Step, null, .5f, Pitch: .8f);
            case "step": return new(item.ObjectId == "deck" ? Clips.Step : Clips.Floor, null, .34f, Pitch: .85f + .3f * Plan.Chance((int)(now.Walker.Stride * 2), 7));
            case "power": return new(Clips.Power, null, .9f) { Priority = 9 };
            case "home": return new(Clips.Horn, now.Ship.World(new(-68, 36, 0)), 1, 120, 900) { Priority = 9 };
            case "lost": return new(Clips.Slam, null, 1, Pitch: .55f) { Priority = 10 };
            default: return null;
        }
    }

    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "struck" or "shock" => new(1, .8f, 500),
        "slam" => new(.6f, .2f, 260),
        "swept" or "drenched" => new(.8f, .6f, 420),
        "hull" => new(1, .5f, 380),
        "snap" or "bang" => new(.3f, .3f, 90),
        "power" => new(.3f, .6f, 160),
        _ => null
    };

    private static float Clamp01(float v) => Math.Clamp(v, 0, 1);

    public override void Loops(AudioLoops loops)
    {
        ref readonly var now = ref Now;
        float t = now.Clock / 60f, x = now.Ship.Place.X, calm = 1 - .8f * Sea.Smooth(Harbour.Gate - 250, Harbour.Gate + 250, x), gust = .8f + .2f * Sin(t * .37f) * Sin(t * .23f + 1);
        bool outside = Outside, home = now.Stage == Stage.Home, lost = now.Stage == Stage.Lost;
        void Bed(string key, SoundClip clip, float volume, float pitch = 1, float low = 0)
        {
            if (volume > .004f) loops.Add(key, new(clip, Volume: Min(volume, 1), Group: AudioGroup.Ambience, Pitch: pitch) { LowPass = low });
        }
        Bed("wind", Clips.Wind, (outside ? .55f : .26f) * calm * gust, .8f + .25f * gust, outside ? 0 : 620);
        Bed("howl", Clips.Howl, (outside ? .20f : .07f) * calm * gust, .85f + .25f * gust);
        Bed("sea", Clips.Sea, (outside ? .60f : .22f) * (.35f + .65f * calm), .85f, outside ? 0 : 520);
        Bed("rain", Clips.Rain, (outside ? .26f : .20f) * calm, outside ? 1 : .7f);
        // The deck and the stacks complain when she bends.
        Bed("groan", Clips.Groan, (outside ? .22f : .36f) * Clamp01(Abs(now.Ship.Pitching) * 7 + Abs(now.Ship.Rolling) * 6 + .12f), .8f + .5f * Clamp01(Abs(now.Ship.Heel) * 2));
        if (!outside) Bed("creak", Clips.Creak, .30f * calm * Clamp01(Abs(now.Ship.Rolling) * 11 - .08f), .75f + .6f * Clamp01(Abs(now.Ship.Heel) * 3));
        float turns = Max(now.Ship.Engine, 0), load = Clamp01(.5f - now.Ship.BowUp);
        if (now.Power) Bed("engine", Clips.Engine, (outside ? .20f : .27f) * (.35f + .65f * turns), .62f + .32f * turns + .10f * load, outside ? 900 : 420);
        if (!outside && now.Power) Bed("hum", Clips.Hum, .07f);
        if (!now.Power && !lost) Bed("alarm", Clips.Beep, outside ? .03f : .13f, .8f, outside ? 700 : 0);
        else if (float.IsFinite(WallBearing) && now.Walker.AtHelm) Bed("alarm", Clips.Beep, .07f, 1.25f);

        // Walls of water roar before they arrive.
        float roar = 0, dread = 0;
        for (int i = 0; i < 2; i++)
        {
            ref readonly var wall = ref i == 0 ? ref now.First : ref now.Second;
            if (wall.Height <= 0) continue;
            float left = Vector2.Dot(wall.Way, now.Ship.Place) - wall.Crest;
            roar = Max(roar, Clamp01(1 - Abs(left) / 330));
            if (now.Stage != Stage.Dark) dread = Max(dread, Clamp01((now.Clock - (i == 0 ? now.FirstAt : now.SecondAt)) / 300f) * Clamp01(1 + left / 220));
        }
        Bed("wall", Clips.Roar, roar * (outside ? .8f : .55f), .8f, outside ? 0 : 420);
        if (x is > 600 and < 2500)
            loops.Add("fire", new(Clips.Fire, new Vector3(Tanker.Place.X, 14, Tanker.Place.Y), .9f, 120, 900, AudioGroup.Ambience) { LowPass = outside ? 0 : 900 });
        if (now.Stage == Stage.Spouts)
        {
            float near = 9999;
            Vector2 where = default;
            for (int i = 0; i < Spouts.Count; i++)
                if (Vector2.Distance(Spouts.Place(i, now.Clock), now.Ship.Place) is var d && d < near) (near, where) = (d, Spouts.Place(i, now.Clock));
            loops.Add("spout", new(Clips.Roar, new Vector3(where.X, 20, where.Y), 1, 90, 700, AudioGroup.Ambience, 1.35f) { LowPass = outside ? 0 : 800 });
        }
        if (x > 3300)
            for (int i = 0; i < 2; i++) loops.Add(i == 0 ? "bell port" : "bell starboard", new(Clips.Bell, new Vector3(3780, 6, i == 0 ? -103 : 103), .7f, 60, 420, AudioGroup.Ambience, 1 - .07f * i) { LowPass = outside ? 0 : 1800 });

        // The score: a dark chord below everything, a pulse when it gets tight, and light at the end.
        void Score(string key, SoundClip clip, float volume)
        {
            if (volume > .004f) loops.Add(key, new(clip, Volume: volume, Group: AudioGroup.Music));
        }
        float since = (now.Clock - now.StageAt) / 60f, tight = now.Stage switch
        {
            Stage.Wrecks => now.BlastAt > 0 ? .55f : .30f, Stage.Spouts => .60f, Stage.Dark => .85f, Stage.Mouth => .25f * Clamp01(1 - (x - 3300) / 500), _ => 0
        };
        tight = Max(tight * Clamp01(since / 5), dread);
        if (lost) tight = 0;
        Score("dark", Clips.Dark, (home ? Clamp01(1 - (now.Clock - now.HomeAt) / 240f) : lost ? .7f : 1) * .20f);
        Score("pulse", Clips.Pulse, tight * .27f);
        Score("hope", Clips.Hope, .30f * Clamp01((x - 3750) / 500));
    }

    private static class Clips
    {
        private const int Rate = SoundClip.SampleRate;
        // One turn of a string, bright and soft. The score reads them instead of adding up sines.
        private static readonly float[] Bright = Turn(14, 1), Soft = Turn(5, 1.7f);

        public static readonly SoundClip
            Crash = Make(4.5f, 3, (t, n) => 1.5f * n.High() * Exp(-t * 9) + 1.2f * n.Low(2400 * Exp(-t * 5) + 90) * Exp(-t * 1.5f) + .8f * n.High() * Exp(-Abs(t - .16f) * 40) + .7f * Sin(Tau * 41 * t) * Exp(-t * 2.2f)),
            Roll = Make(6, 4, (t, n) => 1.5f * n.Low(120 + 160 * Exp(-t * 1.2f)) * Min(1, t * 3) * Exp(-t * .7f) * (1 + .55f * Sin(Tau * 1.7f * t + 3 * Sin(t * 2.3f)))),
            Crack = Make(5.5f, 44, (t, n) => 2.2f * n.High() * (Exp(-t * 22) + .8f * Exp(-Abs(t - .07f) * 60) + .7f * Exp(-Abs(t - .19f) * 34) + .4f * Exp(-Abs(t - .43f) * 18)) + 1.6f * n.Low(3400 * Exp(-t * 4.2f) + 70) * Exp(-t * 1.05f) * (1 + .4f * Sin(Tau * 2.3f * t)) + .8f * Sin(Tau * (31 * t + 1.5f * (1 - Exp(-t * 6)))) * Exp(-t * 1.5f)),
            Rattle = Make(1.3f, 45, (t, n) => .5f * n.High() * Exp(-t * 4) * (.25f + .75f * Exp(-(t * 31 % 1) * 5)) + .20f * Sin(Tau * 1730 * t) * Exp(-(t * 31 % 1) * 9) * Exp(-t * 4.5f)),
            Clink = Make(.7f, 46, (t, n) => .30f * Metal(t, 870, 11) + .24f * Metal(Max(t - .11f, 0), 940, 16) * Min(1, t * 9) + .5f * n.Low(700) * Exp(-t * 40)),
            Tap = Make(.35f, 47, (t, n) => .9f * n.Low(900) * Exp(-t * 34) + .22f * Sin(Tau * 240 * t) * Exp(-t * 26)),
            Clank = Make(1.4f, 48, (t, n) => .45f * Metal(t, 212, 6.5f) + .8f * n.Low(420) * Exp(-t * 24) + .2f * Metal(Max(t - .16f, 0), 228, 9) * Min(1, t * 6)),
            Strike = Make(4.2f, 21, (t, n) => 2.4f * n.High() * Exp(-t * 16) + 1.5f * n.Low(3800 * Exp(-t * 6) + 80) * Exp(-t * 1.6f) + .5f * Square(100 * t) * n.High() * (Exp(-Abs(t - .4f) * 14) + Exp(-Abs(t - .72f) * 22)) + .9f * Sin(Tau * 36 * t) * Exp(-t * 1.6f)),
            Blast = Make(4, 5, (t, n) => 1.2f * Sin(Tau * (28 * t + 3.4f * (1 - Exp(-t * 11)))) * Exp(-t * 1.9f) + 1.4f * n.Low(1700 * Exp(-t * 4) + 90) * Exp(-t * 1.3f) + .7f * n.High() * Exp(-t * 30)),
            Slam = Make(3, 6, (t, n) => 1.3f * Sin(Tau * (33 * t + 1.6f * (1 - Exp(-t * 9)))) * Exp(-t * 2.7f) + 1.1f * n.Low(300 + 1300 * Exp(-t * 2.2f)) * Min(1, t * 16) * Exp(-t * 1.7f) + .3f * n.High() * Min(1, t * 5) * Exp(-t * 2.4f)),
            Wash = Make(2.2f, 26, (t, n) => (1.2f * n.Low(420 + 1700 * Exp(-t * 2.4f)) + .30f * n.High()) * Min(1, t * 22) * Exp(-t * 2.1f)),
            Snap = Make(1.4f, 7, (t, n) => .9f * n.High() * Exp(-t * 60) + .55f * Sin(Tau * (900 * t - 240 * t * t)) * Exp(-t * 7) + .35f * Sin(Tau * 2310 * t) * Exp(-t * 11) + .7f * n.Low(500) * Exp(-t * 10)),
            Bang = Make(2.4f, 8, (t, n) => .8f * n.Low(900 * Exp(-t * 9) + 120) * Exp(-t * 7) + Metal(t, 88, 3.2f) * .55f + .4f * n.High() * Exp(-t * 34)),
            Hull = Make(3.6f, 28, (t, n) => 1.2f * n.Low(420 * Exp(-t * 5) + 70) * Exp(-t * 3.2f) + Metal(t, 41, 1.7f) * .8f + .5f * Sin(Tau * 24 * t) * Exp(-t * 2)),
            Door = Make(1.5f, 9, (t, n) => .9f * n.Low(260) * Exp(-t * 14) + Metal(t, 140, 9) * .3f + .55f * n.Low(700 + 500 * t) * Min(1, t * 4) * Exp(-Max(t - .5f, 0) * 5) + 1.1f * n.Low(200) * Exp(-Abs(t - 1.05f) * 28)),
            Step = Make(.32f, 10, (t, n) => .9f * n.Low(420) * Exp(-t * 26) + Metal(t, 190, 26) * .35f + .22f * n.High() * Min(1, t * 60) * Exp(-t * 18)),
            Floor = Make(.26f, 30, (t, n) => 1.1f * n.Low(240) * Exp(-t * 28) + .08f * n.High() * Exp(-t * 34)),
            Power = Make(3, 31, (t, n) => 1.3f * n.Low(600) * Exp(-t * 24) + Metal(t, 230, 12) * .4f + .35f * Soften(t * (30 + 25 * Min(t, 1.6f))) * Min(1, t * 1.2f) * Exp(-Max(t - 1.8f, 0) * 3)),
            Squelch = Make(.42f, 32, (t, n) => .8f * n.High() * (Exp(-t * 26) + .55f * Exp(-Abs(t - .30f) * 60)) + .25f * Sin(Tau * 1180 * t) * Exp(-Abs(t - .07f) * 44)),
            Whistle = Make(.9f, 33, (t, n) => .4f * Sin(Tau * (1650 * t + 14 * Sin(Tau * 9 * t))) * Min(1, t * 26) * Min(1, (.8f - Min(t, .8f)) * 12) + .1f * n.High() * Exp(-t * 6)),
            Alarm = Make(1.6f, 34, (t, _) => .32f * Square((t % .4f < .2f ? 740 : 988) * t) * Min(1, (1.6f - t) * 6)),
            Horn = Make(5.5f, 36, (t, n) => .30f * Min(1, t * 3) * Min(1, (5.5f - t) * 1.2f) * (Saw(73.4f * t) + .85f * Saw(92.5f * t) + .7f * Saw(110.3f * t)) + .06f * n.Low(400)),
            Wind = Loop(7, 11, (t, n) => .60f * n.Low(330 + 170 * Sin(Tau * t / 7)) * (1 + .4f * Sin(Tau * 2 * t / 7)) + .10f * n.High() * (.6f + .4f * Sin(Tau * t / 3.5f))),
            Howl = Loop(8, 37, (t, n) => .34f * Sin(Tau * (412 * t + 14 * Sin(Tau * t / 4))) * (.5f + .5f * Sin(Tau * t / 8)) + .24f * Sin(Tau * (623 * t + 21 * Sin(Tau * t / 8 + 1))) * (.5f + .5f * Sin(Tau * t / 4 + 2)) + .05f * n.High()),
            Sea = Loop(8, 12, (t, n) => .9f * n.Low(260 + 160 * Sin(Tau * t / 4)) * (.6f + .4f * Sin(Tau * t / 4)) + .06f * n.High() * (.5f + .5f * Sin(Tau * t / 4))),
            Rain = Loop(3, 13, (_, n) => .3f * n.High() + .1f * n.Low(3000)),
            Roar = Loop(5, 38, (t, n) => .50f * n.Low(130 + 40 * Sin(Tau * t / 5)) + .13f * n.Low(900) * (.7f + .3f * Sin(Tau * t / 2.5f))),
            Engine = Loop(2, 14, (t, n) =>
            {
                float beat = t * 7.5f % 1;
                return .6f * Sin(Tau * 54 * t) * Exp(-beat * 4) + .55f * Sin(Tau * 108 * t) * Exp(-beat * 6) + .2f * Sin(Tau * 162 * t) * Exp(-beat * 9) + .4f * n.Low(420) * Exp(-beat * 9);
            }),
            Hum = Loop(2, 39, (t, n) => .35f * Sin(Tau * 100 * t) + .12f * Sin(Tau * 300 * t) + .06f * n.High()),
            Beep = Loop(1.2f, 40, (t, _) => t < .16f ? .5f * Sin(Tau * 1320 * t) * Min(1, t * 120) * Min(1, (.16f - t) * 120) : 0),
            Fire = Loop(4, 15, (_, n) => .8f * n.Low(420) + (n.Pop() ? .8f : 0) * n.High()),
            Groan = Loop(6, 16, (t, n) => .7f * n.Low(110) * (.5f + .5f * Sin(Tau * t / 3)) + .30f * Soften(47 * t + .9f * Sin(Tau * t / 3)) * Pulsed(t, 6, .1f) + .26f * Soften(71 * t + 1.6f * Sin(Tau * t / 2)) * Pulsed(t, 6, .52f) + .16f * Soften(118 * t + 2.2f * Sin(Tau * t / 1.5f)) * Pulsed(t, 6, .78f)),
            // Steel that sticks and slips: short knocks that follow each other faster and slower.
            Creak = Loop(7, 49, (t, n) =>
            {
                float turns = 27 * t + 11 * Sin(Tau * t / 7) + 3 * Sin(Tau * 2 * t / 7 + 1), u = (turns - Floor(turns)) / 27, grip = Pulsed(t, 7, .16f) + .8f * Pulsed(t, 7, .45f) + .9f * Pulsed(t, 7, .8f);
                return grip * (.55f * Sin(Tau * 330 * u) * Exp(-u * 95) + .40f * Sin(Tau * 815 * u) * Exp(-u * 150) + .22f * Sin(Tau * 1490 * u) * Exp(-u * 210) + .06f * n.High());
            }),
            Bell = Loop(4, 17, (t, _) => Ring(t) + .6f * Ring(t - 1.7f)),
            Dark = Song(16, 41, (t, n) =>
            {
                float swell = .62f + .38f * Sin(Tau * t / 16 - 1.2f), other = .5f + .5f * Sin(Tau * t / 8 + .8f);
                return .22f * (String(36.71f, t) + String(36.93f, t)) + .22f * String(55.0f, t) * swell + .20f * (Viola(73.42f, t) + Viola(73.8f, t)) + .19f * Viola(87.31f, t) * swell + .16f * Viola(116.5f, t) * other
                    + .09f * String(220.3f, t) * other * swell + .05f * n.Low(300);
            }),
            Pulse = Song(8, 42, (t, n) =>
            {
                // Eighths of low strings, with drums on the strong beats.
                int step = (int)(t * 4) % 32;
                float u = t * 4 % 1 / 4, note = step % 8 switch { 2 => 87.31f, 4 => step < 16 ? 110 : 98, 6 => step < 16 ? 116.54f : 103.83f, 7 => step < 16 ? 110 : 98, _ => 73.42f };
                float bow = Min(1, u * 160) * Exp(-u * 13) * (step % 4 == 0 ? 1.25f : .8f);
                float drum = 0;
                foreach (float beat in (ReadOnlySpan<float>)[0, .75f, 2, 2.75f, 3.5f])
                {
                    float v = (t % 4) - beat;
                    if (v >= 0) drum += Exp(-v * 6) * (Sin(Tau * (43 * v + 1.3f * (1 - Exp(-v * 22)))) + .5f * n.Low(300) * Exp(-v * 9));
                }
                return .55f * bow * (String(note, t) + String(note * 1.006f, t)) + .20f * bow * String(note * 2.003f, t) + .85f * drum;
            }),
            Hope = Song(16, 43, (t, _) =>
            {
                // D, B minor, G and A, four seconds each.
                int bar = (int)(t / 4) % 4;
                float v = t % 4, bow = Min(1, v * 1.4f) * Min(1, (4 - v) * 2.2f);
                var (a, b, c, d) = bar switch { 0 => (73.42f, 146.83f, 185f, 220f), 1 => (61.74f, 146.83f, 185f, 246.94f), 2 => (49f, 146.83f, 196f, 246.94f), _ => (55f, 164.81f, 220f, 277.18f) };
                return bow * (.30f * String(a, t) + .20f * (Viola(b, t) + Viola(b * 1.004f, t)) + .17f * (Viola(c, t) + Viola(c * .997f, t)) + .14f * (Viola(d, t) + Viola(d * 1.003f, t)) + .06f * Viola(2 * d, t));
            });

        private static float Saw(float turns) => 2 * (turns - Floor(turns)) - 1;
        private static float Square(float turns) => turns - Floor(turns) < .5f ? 1 : -1;
        private static float Read(float[] table, float turns) => table[(int)((turns - Floor(turns)) * table.Length) & table.Length - 1];
        /// <summary>A string of the score. Its pitch goes around a whole number of times in each loop.</summary>
        private static float String(float hz, float t) => Read(Bright, Round(hz * 8) / 8 * t);
        private static float Viola(float hz, float t) => Read(Soft, Round(hz * 8) / 8 * t);
        private static float Soften(float turns) => Read(Soft, turns);
        private static float Pulsed(float t, float every, float at)
        {
            float d = Abs(t / every - at);
            d = Min(d, 1 - d) * every;
            return Exp(-d * d * 3);
        }
        private static float Metal(float t, float hz, float decay) =>
            Sin(Tau * hz * t) * Exp(-t * decay) + .7f * Sin(Tau * hz * 2.76f * t) * Exp(-t * decay * 1.5f) + .5f * Sin(Tau * hz * 5.4f * t) * Exp(-t * decay * 2.1f) + .35f * Sin(Tau * hz * 8.93f * t) * Exp(-t * decay * 3);
        private static float Ring(float t) => t < 0 ? 0 : .3f * (Sin(Tau * 523 * t) + .6f * Sin(Tau * 1244 * t) * Exp(-t * 3) + .4f * Sin(Tau * 1871 * t) * Exp(-t * 6)) * Exp(-t * 2.6f) * Min(1, t * 400);

        private static float[] Turn(int partials, float fall)
        {
            var table = new float[2048];
            for (int i = 0; i < table.Length; i++)
                for (int h = 1; h <= partials; h++) table[i] += .6f * Sin(Tau * h * i / table.Length) / Pow(h, fall);
            return table;
        }

        private sealed class Noise(int seed)
        {
            private readonly Random _random = new(seed);
            private float _a, _b, _white;
            private int _pop;
            public void Next()
            {
                _white = 2 * _random.NextSingle() - 1;
                if (--_pop < -200 && _random.NextSingle() < .0006f) _pop = 60;
            }
            public bool Pop() => _pop > 0;
            public float High() => .5f * _white;
            /// <summary>Two one-pole filters, louder as they narrow so the level stays useful.</summary>
            public float Low(float hz)
            {
                float k = 1 - Exp(-Tau * hz / Rate);
                _a += k * (_white - _a);
                _b += k * (_a - _b);
                return _b * Min(9, .75f / Sqrt(k));
            }
        }

        private static SoundClip Make(float seconds, int seed, Func<float, Noise, float> wave)
        {
            var samples = new float[(int)(seconds * Rate)];
            var noise = new Noise(seed);
            for (int i = 0; i < samples.Length; i++)
            {
                noise.Next();
                samples[i] = Tanh(wave(i / (float)Rate, noise)) * .9f * Min(1, Min(i / 40f, (samples.Length - i) / 2400f));
            }
            return new(samples);
        }

        private static SoundClip Song(float seconds, int seed, Func<float, Noise, float> wave) => Loop(seconds, seed, wave, true);

        private static SoundClip Loop(float seconds, int seed, Func<float, Noise, float> wave, bool tones = false)
        {
            int length = (int)(seconds * Rate), blend = Math.Min(length / 6, Rate / 2);
            var raw = new float[length + blend];
            var noise = new Noise(seed);
            for (int i = 0; i < raw.Length; i++)
            {
                noise.Next();
                raw[i] = Tanh(wave(i / (float)Rate, noise)) * .8f;
            }
            // Fold the overrun into the start so the loop has no seam: noise with equal power, and tones, which come back
            // in step, evenly.
            for (int i = 0; i < blend; i++)
            {
                float t = i / (float)blend;
                raw[i] = Math.Clamp(tones ? t * raw[i] + (1 - t) * raw[length + i] : Sqrt(t) * raw[i] + Sqrt(1 - t) * raw[length + i], -1, 1);
            }
            return new(raw.AsSpan(0, length));
        }
    }
}
