using System.Numerics;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The sound of the crossing. Art/sounds.py builds the clips from recordings. The storm has two sides: out on deck it is all
/// there is, and in the bridge it leans on the panes while the ship creaks. In the hold there is only water and steel. Thunder and blasts arrive as late as their
/// distance asks.
/// </summary>
public sealed partial class ProjectGame
{
    private Mantis.Rendering.CameraPose Ear => View.Look(this, Now.Ship.Pose, Models.Place(Now.Ship.Pose), Now.Clock / 60f, 1, Waves);
    private bool Outside => Now.IntroLeft > 0 || Now.Walker.OnDeck;
    private bool Below => Now.Walker.Area == Area.Hold;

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
            case "drenched": return new(Any("sweep"), null, .75f, Pitch: 1.04f) { Priority = 8 };
            case "swept": return new(Any("sweep"), null, 1, Pitch: .92f) { Priority = 9 };
            case "wave-call": return new(Clips.Pick("warning"), now.Ship.World(new(-68, 40, 0)), now.Stage == Stage.Bow ? .55f : .38f, 90, 600) { Priority = 9 };
            case "radio": return new(Any("squelch"), null, .22f, Group: AudioGroup.Dialogue) { Priority = 9 };
            case "door": return new(Clips.Pick("door"), null, .8f) { Priority = 7 };
            case "take": return new(Any("latch"), null, .75f, Pitch: item.ObjectId == "medicine" ? 1.1f : .9f) { Priority = 7 };
            case "wheel": return new(Any("winch"), null, .62f, Pitch: .80f + .16f * now.Door) { Priority = 5 };
            case "open": return new(Clips.Pick("hatch"), now.Ship.World(new(42, 1.3f, 3)), 1, 14, 80) { Priority = 8 };
            case "surge": return new(Any("surge"), null, .85f, Pitch: vary) { Priority = 8 };
            case "clip": return new(Any("latch"), null, .9f) { Priority = 9 };
            case "ignite": return new(Any("flare"), Now.Ship.World(Route.Fires[item.ObjectId![5] - '1']), .85f, 40, 300, Pitch: vary) { Priority = 6, LowPass = dull };
            case "hiss": return new(Any("hiss"), now.Ship.World(Route.Fires[item.ObjectId![5] - '1']), .8f, 14, 120, Pitch: vary) { Priority = 5 };
            case "burst": return new(Clips.Pick("blast"), now.Ship.World(new(9.5f, 14, -14.5f)), 1, 60, 500, Pitch: 1.25f) { Priority = 9 };
            case "slide": return new(Any("slide"), now.Ship.World(new(item.ObjectId == "first" ? Route.FirstSlide : Route.SecondSlide, 14, 0)), .8f, 14, 120, Pitch: vary) { Priority = 6 };
            case "stop": return new(Any("hull"), Last(MarkKind.Bang), .8f, 16, 160, Pitch: 1.1f * vary) { Priority = 6 };
            case "hit": return new(Any("hull"), null, .8f, Pitch: 1.2f) { Priority = 9 };
            case "step": return new(Any(item.ObjectId == "water" ? "wade" : item.ObjectId == "Bridge" ? "floor" : "deck"), null, item.ObjectId == "water" ? .55f : item.ObjectId == "Bridge" ? .30f : .40f, Pitch: .9f + .2f * Plan.Chance((int)(now.Walker.Stride * 2), 7));
            case "stage" when item.ObjectId == "Home": return new(Clips.Pick("horn"), now.Ship.World(new(-68, 36, 0)), .5f, 120, 900) { Priority = 9 };
            case "lost": return new(Clips.Pick("under"), null, 1, Pitch: .7f) { Priority = 10 };
            default: return null;
        }
    }

    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "struck" or "shock" or "burst" => new(1, .8f, 500),
        "slam" => new(.6f, .2f, 260),
        "swept" or "drenched" or "surge" => new(.8f, .6f, 420),
        "hit" or "stop" => new(1, .5f, 380),
        "snap" or "bang" => new(.3f, .3f, 90),
        "wheel" or "clip" => new(.3f, .6f, 160),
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
        bool outside = Outside, below = Below && !Outside, home = now.Stage == Stage.Home, lost = now.Stage == Stage.Lost, island = home && now.Clock > now.HomeAt + Rescue.Island;
        float t = now.Clock / 60f, calm = island ? .12f : .35f + .65f * now.Strength, gust = .5f + .28f * Sin(t * .37f) + .22f * Sin(t * .23f + 1), under = Ducked();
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
        else if (below)
        {
            // Water that runs from wall to wall, and the storm far above.
            Bed("hold", .55f + .35f * Clamp01(Abs(now.Ship.Rolling) * 10 + Abs(now.Ship.Pitching) * 6));
            Bed("gale", .10f + .10f * gust, .7f, 380);
            Bed("creak", .35f + .6f * Clamp01(Abs(now.Ship.Rolling) * 12 + Abs(now.Ship.Pitching) * 5 - .1f), .7f);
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
        Bed("groan", (outside ? .45f : below ? 1 : .75f) * Clamp01(Abs(now.Ship.Pitching) * 7 + Abs(now.Ship.Rolling) * 6 + .10f), .86f + .35f * Clamp01(Abs(now.Ship.Heel) * 2));
        float turns = Max(now.Ship.Engine, 0), load = Clamp01(.5f - now.Ship.BowUp);
        if (now.Power) Bed("engine", (outside ? .20f : below ? .55f : .34f) * (.35f + .65f * turns), .74f + .26f * turns + .08f * load, outside ? 900 : 0);
        if (!now.Power && !lost)
        {
            if (below) Bed("alarm", .16f, .8f, 900);
        }

        // Walls of water roar before they arrive.
        float roar = 0, dread = 0;
        for (int i = 0; i < 2; i++)
        {
            ref readonly var wall = ref i == 0 ? ref now.First : ref now.Second;
            if (wall.Height <= 0) continue;
            float left = Vector2.Dot(wall.Way, now.Ship.Place) - wall.Crest;
            roar = Max(roar, Clamp01(1 - Abs(left) / 330));
            if (now.Stage == Stage.Bow && now.CalmAt == 0) dread = Max(dread, Clamp01((now.Clock - now.StageAt) / 300f) * Clamp01(1 + left / 220));
        }
        if (!below) Bed("roar", roar * roar * (outside ? .9f : .7f), .9f, outside ? 0 : 900, "wall");
        // A surge in the hold comes closer.
        else if (Clamp01(1 - Abs(Bilge.Surge(now, now.Clock) - now.Walker.Feet.X) / 16) is > 0 and var rush) loops.Add("surge", new(Clips.Pick("wall"), now.Ship.World(new(Bilge.Surge(now, now.Clock), 1, 0)), .8f * rush * under, 8, 60, AudioGroup.Ambience, 1.5f));
        if (Tanker.Near(now) && !below)
            loops.Add("fire", new(Clips.Pick("fire"), new Vector3(now.Tanker.X, 14, now.Tanker.Y), .9f * under, 130, 900, AudioGroup.Ambience) { LowPass = outside ? 0 : 1200 });
        for (int i = 0; i < Fires.Count; i++)
            if (now.Fires[i].Heat > 0 && now.Stage == Stage.Fire) loops.Add($"deck fire {i}", new(Clips.Pick("fire"), now.Ship.World(Route.Fires[i]), (.45f + .5f * now.Fires[i].Heat) * under, 7, 70, AudioGroup.Ambience, 1.1f) { LowPass = outside ? 0 : 1200, StartOffset = 3 * i });
        // The jet of the extinguisher.
        if (now.Spraying) loops.Add("jet", new(Clips.Pick("jet"), null, .60f, Group: AudioGroup.Ambience));
        // Containers scrape over the hatch while they slide.
        if (now.Stage == Stage.Fallen)
            foreach (var (key, box, x) in new[] { ("first", now.SlideA, Route.FirstSlide), ("second", now.SlideB, Route.SecondSlide) })
                if (Abs(box.Speed) > .4f) loops.Add($"scrape {key}", new(Clips.Pick("scrape"), now.Ship.World(new(x, 13, box.Z)), Clamp01(Abs(box.Speed) / 5) * under, 9, 90, AudioGroup.Ambience, .85f + .05f * Abs(box.Speed)));
        if (now.SpoutsAt > 0 && !home && outside)
        {
            float near = 9999, come = Clamp01((now.Clock - now.SpoutsAt) / 420f) * (now.CalmAt > 0 ? Clamp01(1 - (now.Clock - now.CalmAt) / 480f) : 1);
            Vector2 where = default;
            for (int i = 0; i < Spouts.Count; i++)
                if (Vector2.Distance(Spouts.Place(i, now), now.Ship.Place) is var d && d < near) (near, where) = (d, Spouts.Place(i, now));
            if (come > .01f) loops.Add("spout", new(Clips.Pick("wall"), new Vector3(where.X, 20, where.Y), come * under, 90, 700, AudioGroup.Ambience, 1.3f));
        }
        if (Flight.Here(now)) loops.Add("helicopter", new(Clips.Pick("heli"), Flight.At(now, now.Clock, now.Ship.Pose.Position, now.Ship.Way).At, .95f * under, 34, 620, AudioGroup.Ambience));
        if (island)
            for (int i = 0; i < 2; i++) loops.Add(i == 0 ? "bell port" : "bell starboard", new(Clips.Pick("bell"), new Vector3(4160, 6, i == 0 ? -103 : 103), .5f, 70, 460, AudioGroup.Ambience, 1 - .07f * i) { StartOffset = 5 * i });

        // The score: dark strings below everything, the hunt when it gets tight, and light at the end.
        void Score(string key, float volume)
        {
            if (volume > .004f) loops.Add(key, new(Clips.Pick(key), Volume: volume * (.4f + .6f * under), Group: AudioGroup.Music));
        }
        float since = (now.Clock - now.StageAt) / 60f, tight = now.Stage switch
        {
            Stage.Cold => .28f, Stage.Fallen => .42f, Stage.Fire => .60f, Stage.Hold => .50f, Stage.Open => .85f, _ => 0
        };
        tight = Max(tight * Clamp01(since / 5), dread);
        if (lost) tight = 0;
        float light = now.CalmAt > 0 ? Clamp01((now.Clock - now.CalmAt - 300) / 480f) : 0;
        Score("score-dark", (lost ? .7f : 1) * (.42f - .16f * tight) * (1 - .8f * light));
        Score("score-pulse", tight * .46f);
        Score("score-hope", .62f * light);
    }

    /// <summary>Gets every recording ready, so that no thunder stops the game when it is first heard.</summary>
    public override IEnumerable<float> Loading() => Clips.Load();

    /// <summary>The recordings that Art/sounds.py builds. The game loads them before it starts, and tools when they are first heard.</summary>
    private static class Clips
    {
        private static readonly Dictionary<string, Lazy<SoundClip[]>> Kinds = new (string Kind, int Count)[]
        {
            ("gale", 0), ("whistle", 0), ("windows", 0), ("rain", 0), ("sea", 0), ("wall", 0), ("groan", 0), ("creak", 0), ("rigging", 0), ("engine", 0), ("fire", 0), ("jet", 0), ("bell", 0), ("alarm", 0), ("hold", 0), ("heli", 0), ("scrape", 0), ("hatch", 0),
            ("score-dark", 0), ("score-pulse", 0), ("score-hope", 0), ("strike", 0), ("blast", 0), ("door", 0), ("horn", 0), ("warning", 0),
            ("crack", 5), ("crash", 4), ("roll", 4), ("slam", 4), ("under", 4), ("pane", 3), ("slap", 4), ("sweep", 2), ("splash", 3), ("rattle", 3), ("clink", 2), ("tap", 2), ("clank", 2), ("snap", 3), ("winch", 3), ("latch", 2), ("flare", 2), ("hiss", 2),
            ("bang", 4), ("hull", 2), ("deck", 4), ("floor", 4), ("wade", 4), ("surge", 2), ("slide", 2), ("squelch", 2)
        }.ToDictionary(s => s.Kind, s => new Lazy<SoundClip[]>(() => s.Count == 0 ? [Read(s.Kind)] : [.. Enumerable.Range(1, s.Count).Select(i => Read($"{s.Kind}-{i}"))]));

        /// <summary>One of the versions of a sound, by a number from 0 to 1.</summary>
        public static SoundClip Pick(string kind, float chance = 0) => Kinds[kind].Value is var all ? all[Math.Min((int)(chance * all.Length), all.Length - 1)] : null!;

        private static SoundClip Read(string name)
        {
            using var file = Models.Open($"Sounds/{name}.ogg", "sounds");
            var data = new byte[file.Length];
            file.ReadExactly(data);
            // A long recording decodes in small pieces while it plays, so it neither takes time at its start nor holds all its samples.
            var clip = SoundClip.Load(data);
            return clip.Streamed || clip.Duration < 3 ? clip : SoundClip.Load(data, true);
        }

        public static IEnumerable<float> Load()
        {
            SoundClip[] all = [.. Kinds.Values.SelectMany(kind => kind.Value)];
            for (int i = 0; i < all.Length; i++)
            {
                all[i].Preload();
                yield return (i + 1f) / all.Length;
            }
        }
    }
}
