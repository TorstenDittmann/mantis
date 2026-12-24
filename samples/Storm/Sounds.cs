using System.Numerics;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The sound of the crossing. Art/sounds.py builds the clips from recordings. The storm has two sides: out on deck it is all
/// there is, and in the bridge it leans on the panes while the ship creaks. Thunder and blasts arrive as late as their
/// distance asks.
/// </summary>
public sealed partial class ProjectGame
{
    private Mantis.Rendering.CameraPose Ear => View.Look(this, Now.Ship.Pose, Models.Place(Now.Ship.Pose), Now.Clock / 60f, 1, Waves);
    private bool Outside => Now.IntroLeft > 0 || Now.Walker.OnDeck || Now.Stage == Stage.Home && Now.Clock > Now.HomeAt + 150;

    public ProjectGame() : base(96)
    {
        Audio[AudioGroup.Ambience] = .56f;
        Audio[AudioGroup.Music] = .9f;
        // Holds the beds and the blows together before the limiter.
        Audio.Master.Effects.Insert(0, new Compressor { Threshold = -9, Ratio = 2, Attack = .02f, Release = .3f, Makeup = 0 });
    }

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
        float dull = Outside ? 0 : 1800;
        Vector3 Last(MarkKind kind)
        {
            for (int i = Marks.Count - 1; i >= 0; i--) if (Marks[i].Kind == kind) return Marks[i].At;
            return Now.Ship.World(default);
        }
        float vary = .92f + .16f * Plan.Chance(now.Clock, 3);
        SoundClip Any(string kind) => Clips.Pick(kind, Plan.Chance(Now.Clock, 9));
        switch (item.Kind)
        {
            case "thunder":
                var stroke = now.Sky[int.Parse(item.ObjectId!.AsSpan(7)) % Storm.Kept];
                float far = Vector2.Distance(stroke.Place, now.Ship.Place), near = Clamp01(1.15f - far / 2700), loud = (.05f + .75f * near * Sqrt(near)) * (.55f + .45f * stroke.Power) * (stroke.Hidden ? .55f : 1);
                // An ear that has just heard a close one takes the next for less.
                foreach (ref readonly var other in now.Sky[..])
                {
                    if (other.At == stroke.At || other.Power <= 0 || Vector2.Distance(other.Place, now.Ship.Place) is var away && away > 1100) continue;
                    float since = now.Clock - other.At - away / Storm.Sound * 60;
                    if (since is >= 0 and < 330) loud *= .30f + .70f * since / 330;
                }
                var from = Vector2.Normalize(stroke.Place - now.Ship.Place) * 40;
                // A close one cracks through the windows. Air and clouds leave only the low part of a far one.
                float open = Outside ? 0 : float.Lerp(6500, 1600, Clamp01((far - 350) / 1300));
                return new(Any(stroke.Hidden || far > 1500 ? "roll" : far > 720 ? "crash" : "crack"), Ear.Eye + new Vector3(from.X, 12, from.Y), Min(loud, 1), 60, 500, Pitch: vary) { Priority = 7, LowPass = open };
            case "rattle": return new(Any("rattle"), now.Ship.World(new(-61.4f, 29.8f, 0)), .4f, 6, 40, Pitch: vary) { Priority = 4 };
            case "knock":
                // What rolls about on the bridge hits the end of its way.
                int thing = item.ObjectId![0] - '0';
                return new(Any(thing < 2 ? "clink" : thing < 4 ? "tap" : "clank"), now.Ship.World(new(thing == 4 ? -66.6f : -62.5f, 29, now.Unrest.Loose[thing].At)), thing == 4 ? .5f : .3f, 3, 30, Pitch: vary * (thing is 1 or 3 ? .88f : 1)) { Priority = 1 };
            case "struck": return new(Clips.Pick("strike"), null, 1) { Priority = 10 };
            case "blast": return null;
            case "shock": return new(Clips.Pick("blast"), null, 1) { Priority = 10, LowPass = Outside ? 0 : 3800 };
            case "slam": return Outside ? new(Any("slam"), now.Ship.World(new(70, 12, 0)), .85f, 130, 700, Pitch: vary) { Priority = 6 } : new(Any("under"), null, .75f, Pitch: vary) { Priority = 6 };
            case "spray": return new(Any("pane"), null, .62f, Pitch: vary) { Priority = 5 };
            case "slap": return new(Any("slap"), Last(MarkKind.Side), Outside ? .32f : .40f, 45, 300, Pitch: vary) { Priority = 2, LowPass = Outside ? 0 : 1300 };
            case "snap": return new(Any("snap"), Last(MarkKind.Snap), .6f, 60, 400, Pitch: vary) { Priority = 4, LowPass = Outside ? 0 : 3600 };
            case "bang": return new(Any("bang"), Last(MarkKind.Bang), .65f, 50, 400, Pitch: .8f + .35f * Plan.Chance(now.Clock, 5)) { Priority = 3, LowPass = dull };
            case "splash": return new(Any("splash"), Last(MarkKind.Splash), .65f, 50, 400, Pitch: vary) { Priority = 2, LowPass = dull };
            case "hull": return new(Any("hull"), now.Ship.World(new(20, 0, 0)), 1, 120, 600, Pitch: vary) { Priority = 8 };
            case "drenched": return new(Any("sweep"), null, .75f, Pitch: 1.04f) { Priority = 8 };
            case "swept": return new(Any("sweep"), null, 1, Pitch: .92f) { Priority = 9 };
            case "wave-call": return new(Clips.Pick("warning"), now.Ship.World(new(-68, 40, 0)), .38f, 90, 600) { Priority = 9 };
            case "wall": return new(Clips.Pick("warning"), now.Ship.World(new(-68, 40, 0)), .40f, 90, 600) { Priority = 9, LowPass = Outside ? 0 : 1500 };
            case "radio": return new(Any("squelch"), null, .22f, Group: AudioGroup.Dialogue) { Priority = 9 };
            case "door": return new(Clips.Pick("door"), null, .8f) { Priority = 7 };
            case "winch": return new(Any("winch"), null, .62f, Pitch: .94f + .16f * Clamp01(now.Winch / Pull)) { Priority = 5 };
            case "fast": return new(Any("latch"), null, .70f, Pitch: vary) { Priority = 6 };
            case "ignite": return new(Any("flare"), Now.Ship.World(new(Plan.Bay(int.Parse(item.ObjectId!.AsSpan(4)) - 1), 13, 13 * Side)), .85f, 40, 300, Pitch: vary) { Priority = 6, LowPass = dull };
            case "hit": return new(Any("bang"), null, .8f, Pitch: .8f) { Priority = 9 };
            case "step": return new(Any(item.ObjectId == "deck" ? "deck" : "floor"), null, item.ObjectId == "deck" ? .40f : .30f, Pitch: .9f + .2f * Plan.Chance((int)(now.Walker.Stride * 2), 7));
            case "power": return new(Clips.Pick("power"), null, .9f) { Priority = 9 };
            case "home": return new(Clips.Pick("horn"), now.Ship.World(new(-68, 36, 0)), .5f, 120, 900) { Priority = 9 };
            case "lost": return new(Clips.Pick("under"), null, 1, Pitch: .7f) { Priority = 10 };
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

    /// <summary>A heavy blow pushes everything else down for a moment, as it does in an ear.</summary>
    private float Ducked()
    {
        ref readonly var now = ref Now;
        float loud = Min(1, now.Shake * 1.3f);
        foreach (ref readonly var stroke in now.Sky[..])
        {
            if (stroke.Power <= 0 || stroke.Hidden) continue;
            float far = Vector2.Distance(stroke.Place, now.Ship.Place), since = now.Clock - stroke.At - far / Storm.Sound * 60;
            if (since is >= 0 and < 200) loud = Max(loud, Clamp01(1.3f - far / 1100) * Exp(-since / 55));
        }
        if (now.StruckAt > 0) loud = Max(loud, Exp(-(now.Clock - now.StruckAt) / 150f));
        return 1 - .5f * loud;
    }

    public override void Loops(AudioLoops loops)
    {
        ref readonly var now = ref Now;
        float t = now.Clock / 60f, x = now.Ship.Place.X, calm = 1 - .85f * Sea.Smooth(Harbour.Gate - 250, Harbour.Gate + 250, x), gust = .5f + .28f * Sin(t * .37f) + .22f * Sin(t * .23f + 1), under = Ducked();
        bool outside = Outside, home = now.Stage == Stage.Home, lost = now.Stage == Stage.Lost;
        void Bed(string key, float volume, float pitch = 1, float low = 0, string? clip = null)
        {
            if (volume > .004f) loops.Add(key, new(Clips.Pick(clip ?? key), Volume: Min(volume * under, 1), Group: AudioGroup.Ambience, Pitch: pitch) { LowPass = low });
        }
        if (outside)
        {
            Bed("gale", (.16f + .42f * gust * gust) * calm, .92f + .14f * gust);
            Bed("sea", .34f * (.30f + .70f * calm));
            Bed("whistle", (.12f + .5f * gust * gust) * calm, .92f + .16f * gust);
            Bed("rigging", .9f * (.25f + .75f * calm));
            Bed("rain", .30f * calm, 1.05f);
        }
        else
        {
            Bed("windows", (.40f + .28f * gust) * (.12f + .88f * calm), .94f + .12f * gust);
            Bed("whistle", (.05f + .30f * gust * gust) * calm, .88f + .14f * gust, 2600);
            Bed("rain", (.40f + .20f * gust) * calm);
            Bed("sea", .26f * (.35f + .65f * calm), .85f, 700);
            Bed("creak", .20f + .8f * Clamp01(Abs(now.Ship.Rolling) * 12 + Abs(now.Ship.Pitching) * 5 - .1f), .88f + .3f * Clamp01(Abs(now.Ship.Heel) * 3));
        }
        // The deck and the stacks complain when she bends.
        Bed("groan", (outside ? .45f : .75f) * Clamp01(Abs(now.Ship.Pitching) * 7 + Abs(now.Ship.Rolling) * 6 + .10f), .86f + .35f * Clamp01(Abs(now.Ship.Heel) * 2));
        float turns = Max(now.Ship.Engine, 0), load = Clamp01(.5f - now.Ship.BowUp);
        if (now.Power) Bed("engine", (outside ? .20f : .34f) * (.35f + .65f * turns), .74f + .26f * turns + .08f * load, outside ? 900 : 0);
        if (!now.Power && !lost)
        {
            Bed("beeps", outside ? .06f : .8f, 1, outside ? 900 : 0);
            if (!outside && now.Clock < now.StruckAt + 60 * 20) Bed("alarm", .5f);
        }
        else if (float.IsFinite(WallBearing) && !now.Walker.OnDeck && now.IntroLeft <= 0) Bed("alarm", .32f);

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
        Bed("roar", roar * roar * (outside ? .9f : .7f), .9f, outside ? 0 : 900, "wall");
        if (x is > 600 and < 2500)
            loops.Add("fire", new(Clips.Pick("fire"), new Vector3(Tanker.Place.X, 14, Tanker.Place.Y), .9f * under, 130, 900, AudioGroup.Ambience) { LowPass = outside ? 0 : 1200 });
        for (int i = 0; i < Fires.Count; i++)
            if (now.Fires[i].Heat > 0) loops.Add($"deck fire {i}", new(Clips.Pick("fire"), now.Ship.World(now.Fires[i].Place), (.45f + .5f * now.Fires[i].Heat) * under, 7, 70, AudioGroup.Ambience, 1.1f) { LowPass = outside ? 0 : 1200, StartOffset = 3 * i });
        // The jet of the extinguisher.
        if (now.Spraying) loops.Add("jet", new(Clips.Pick("jet"), null, .60f, Group: AudioGroup.Ambience));
        if (now.Stage == Stage.Spouts)
        {
            float near = 9999;
            Vector2 where = default;
            for (int i = 0; i < Spouts.Count; i++)
                if (Vector2.Distance(Spouts.Place(i, now.Clock), now.Ship.Place) is var d && d < near) (near, where) = (d, Spouts.Place(i, now.Clock));
            loops.Add("spout", new(Clips.Pick("wall"), new Vector3(where.X, 20, where.Y), under, 90, 700, AudioGroup.Ambience, 1.3f) { LowPass = outside ? 0 : 1100 });
        }
        if (x > 3300)
            for (int i = 0; i < 2; i++) loops.Add(i == 0 ? "bell port" : "bell starboard", new(Clips.Pick("bell"), new Vector3(3780, 6, i == 0 ? -103 : 103), .8f, 70, 460, AudioGroup.Ambience, 1 - .07f * i) { LowPass = outside ? 0 : 2400, StartOffset = 5 * i });

        // The score: dark strings below everything, the hunt when it gets tight, and light at the end.
        void Score(string key, float volume)
        {
            if (volume > .004f) loops.Add(key, new(Clips.Pick(key), Volume: volume * (.4f + .6f * under), Group: AudioGroup.Music));
        }
        float since = (now.Clock - now.StageAt) / 60f, tight = now.Stage switch
        {
            Stage.Wrecks => now.BlastAt > 0 ? .55f : .30f, Stage.Spouts => .60f, Stage.Dark => .85f, Stage.Mouth => .25f * Clamp01(1 - (x - 3300) / 500), _ => 0
        };
        tight = Max(tight * Clamp01(since / 5), dread);
        if (lost) tight = 0;
        float light = Clamp01((x - 3750) / 500);
        Score("score-dark", (home ? Clamp01(1 - (now.Clock - now.HomeAt) / 240f) : lost ? .7f : 1) * (.42f - .16f * tight) * (1 - .8f * light));
        Score("score-pulse", tight * .46f);
        Score("score-hope", .62f * light);
    }

    /// <summary>The recordings that Art/sounds.py builds. Each one loads when it is first heard.</summary>
    private static class Clips
    {
        private static readonly Dictionary<string, Lazy<SoundClip[]>> Kinds = new (string Kind, int Count)[]
        {
            ("gale", 0), ("whistle", 0), ("windows", 0), ("rain", 0), ("sea", 0), ("wall", 0), ("groan", 0), ("creak", 0), ("rigging", 0), ("engine", 0), ("fire", 0), ("jet", 0), ("bell", 0), ("alarm", 0), ("beeps", 0),
            ("score-dark", 0), ("score-pulse", 0), ("score-hope", 0), ("strike", 0), ("blast", 0), ("door", 0), ("power", 0), ("horn", 0), ("warning", 0),
            ("crack", 5), ("crash", 4), ("roll", 4), ("slam", 4), ("under", 4), ("pane", 3), ("slap", 4), ("sweep", 2), ("splash", 3), ("rattle", 3), ("clink", 2), ("tap", 2), ("clank", 2), ("snap", 3), ("winch", 3), ("latch", 2), ("flare", 2),
            ("bang", 4), ("hull", 2), ("deck", 4), ("floor", 4), ("squelch", 2)
        }.ToDictionary(s => s.Kind, s => new Lazy<SoundClip[]>(() => s.Count == 0 ? [Read(s.Kind)] : [.. Enumerable.Range(1, s.Count).Select(i => Read($"{s.Kind}-{i}"))]));

        /// <summary>One of the versions of a sound, by a number from 0 to 1.</summary>
        public static SoundClip Pick(string kind, float chance = 0) => Kinds[kind].Value is var all ? all[Math.Min((int)(chance * all.Length), all.Length - 1)] : null!;

        private static SoundClip Read(string name)
        {
            using var file = Models.Open($"Sounds/{name}.ogg", "sounds");
            return SoundClip.Load(file);
        }
    }
}
