using System.Collections.Concurrent;

namespace MantisProject;

// The engine, the road, the storm and the music. Art/Score.cs prints the race's own music and cues. The impacts, the
// motor and the music of the ending are the film's.
public sealed partial class ProjectGame
{
    public ProjectGame() => Audio.MasterVolume = .7f;

    private static readonly ConcurrentDictionary<string, SoundClip> Clips = new();
    private static SoundClip Clip(string name) => Clips.GetOrAdd(name, static id =>
    {
        using var stream = Kit.Open($"Race/Audio/{id}.ogg") ?? Kit.Open($"Assets/Audio/{id}.ogg")
            ?? throw new FileNotFoundException($"No sound '{id}'.");
        return SoundClip.Load(stream);
    });

    private static readonly string[] Steps = ["step0", "step1", "step2", "step3"];
    // Fastest road speed in each gear, in metres per second.
    private static readonly float[] Gears = [17, 27, 37, 47, 60, 92];
    private int _gear, _shifted;
    private float _rpm = 3000, _load;
    private float _lead, _duck = 1;
    // The engine heard for the closest rival. It fades out before it moves to another bike.
    private int _near;
    private float _nearLevel;

    private void Listen()
    {
        ref var me = ref race.You;
        if (race.Phase == Phase.Grid && race.Ticks <= 1) { _gear = 0; _rpm = 3000; }
        // Drop a gear well below the speed that took the last one, so that the box does not hunt.
        if (_gear < Gears.Length - 1 && me.Speed > Gears[_gear] * .97f) { _gear++; _shifted = race.Clock; }
        else if (_gear > 0 && me.Speed < Gears[_gear - 1] * .82f) { _gear--; _shifted = race.Clock; }
        float want = 2600 + 11400 * Min(1.06f, me.Speed / Gears[_gear]);
        // Impatience at the lights, a loose engine in the air and none at all on its side.
        if (race.Phase == Phase.Grid) want = 3200 + 4600 * Max(0, Sin(race.Ticks * .115f)) * S(20, 60, race.Ticks);
        if (me.Air) want += 1500;
        if (me.Down > 0) want = 1900;
        _rpm += (want - _rpm) * (me.Down > 0 ? .06f : .24f);
        _load += ((me.Down > 0 ? 0 : me.Burning ? 1.25f : 1) - _load) * .15f;

        int near = 1;
        for (int i = 2; i < Race.Field; i++)
            if (Math.Abs(race.Riders[i].S - me.S) < Math.Abs(race.Riders[near].S - me.S)) near = i;
        _nearLevel = Math.Clamp(_nearLevel + (near == _near ? .06f : -.12f), 0, 1);
        if (_nearLevel == 0) _near = near;

        // The lead of the music rises as the race tightens. All of it steps back for the roar and for a fall.
        float tension = race.Phase == Phase.Grid ? 0 : race.Lap == Course.Laps - 1 ? 1
            : Max(.35f, Max(S(40, 62, me.Speed), .55f - (float)Math.Abs(race.Riders[near].S - me.S) / 110));
        _lead += (tension - _lead) * .012f;
        float roar = Max(0, 1 - Math.Abs(race.Film - (Roar + .7f)) / 1.1f);
        _duck += ((1 - .55f * roar) * (me.Down > 0 ? .45f : 1) - _duck) * .1f;
    }

    private (string Id, float Volume, float Pitch, float Pan, int Priority) Mix(GameEvent item)
    {
        int pick = (race.Clock / 3 + race.Clock / 7) % 4;
        float side = item.ObjectId is "left" or "deflector" ? -.5f : item.ObjectId is "right" or "drum" ? .5f : 0;
        bool mine = race.Phase == Phase.Race;
        return item.Kind switch
        {
            "menu" => ("menu", .6f, 1, 0, 2),
            "select" => ("select", .75f, 1, 0, 2),
            "count" => ("count", .85f, 1, 0, 2),
            "go" => ("go", .95f, 1, 0, 2),
            "boost" => ("boost", .8f, 1, 0, 2),
            "empty" => ("lock", .5f, .7f, 0, 1),
            "near" => ("near", .95f, 1 + .06f * Math.Min(race.Streak, 6), side, 2),
            "pass" => ("near", .4f, .8f + .06f * pick, side, 0),
            "cell" => ("cell", .7f, 1, 0, 2),
            "launch" => ("float", .6f, 1.1f, 0, 1),
            "land" => ("land", .9f, .95f, 0, 2),
            "bump" => ("clang", .5f, 1.35f, side, 1),
            "crash" => ("collapse", .9f, 1.25f, 0, 3),
            "fall" => ("backwash", .7f, 1.3f, 0, 3),
            "respawn" => ("lock", .5f, 1.1f, 0, 1),
            "lap" => ("go", .55f, item.ObjectId == "last" ? 1.122f : 1, 0, 2),
            "finish" => ("float", .95f, .82f, 0, 3),
            // A graze by the player is short and close. The girder on the deck is not.
            "scrape" when item.ObjectId != "girder" => ("strain", .55f, 1.5f, side, 1),
            "scrape" => ("strain", .7f, .92f, -.4f, 1),
            "blink" => ("lock", .2f, .5f, .3f, 0),
            "thunder" => ("storm", .75f, .85f + .08f * pick, 0, 1),
            "charge" => ("intake", .5f, 1.25f, 0, 1),
            "roar" => ("bellow", 1, .79f, 0, 3),
            "foot" => (Steps[pick], .55f, .78f, .24f * (pick - 1), 1),
            "stride" => (Steps[pick], .56f + .05f * pick, .79f + .06f * pick, side, 1),
            "grapple" => ("clang", .75f, .57f + .12f * pick, -.4f, 1),
            "break" => ("collapse", .8f, .7f + .1f * pick, .24f * (pick - 1), 1),
            "shear" => ("strain", .64f, 1.34f, side, 1),
            "ricochet" => ("clang", .82f, side > 0 ? .8f : 1.14f, side, 1),
            "snag" => ("clang", .94f, .73f, .36f, 1),
            "impact" => ("step1", .87f, .85f, -.42f, 1),
            "unlock" => ("lock", .82f, 1.18f, -.11f, 1),
            "eject" => ("launch1", .83f, 1.42f, -.29f, 1),
            "snap" => ("clang", .69f, .83f, -.12f, 1),
            "implode" => ("infall", .81f, .46f, 0, 1),
            "tear" => ("collapse", .42f, .85f, .2f, 1),
            "wrench" => ("collapse", .6f, .6f, .38f, 1),
            "engulf" => ("strain", .74f, .71f, -.2f, 1),
            "consumed" => ("infall", .77f, 1.93f, -.32f, 1),
            "shock" => ("backwash", 1, 1, 0, 1),
            "away" when mine => ("float", .3f, 1.3f, .2f, 0),
            _ => ("", 0, 1, 0, 0)
        };
    }

    public override SoundClip? SoundFor(GameEvent item) => Mix(item).Id is { Length: > 0 } name ? Clip(name) : null;

    public override SpatialSound? SpatialSoundFor(GameEvent item)
    {
        var (name, volume, pitch, pan, priority) = Mix(item);
        if (name == "") return null;
        return new(Clip(name), pan == 0 ? null : X * pan, volume, Pitch: pitch, Group: item.Kind is "menu" or "select" ? AudioGroup.UI : AudioGroup.Effects)
            { Priority = priority };
    }

    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "crash" or "fall" => new(1, .8f, 420), "land" => new(.8f, .3f, 160), "scrape" when item.ObjectId != "girder" => new(.3f, .7f, 120),
        "bump" => new(.4f, .4f, 90), "near" => new(0, .35f, 70), "boost" => new(.25f, .5f, 180), "roar" => new(.9f, .6f, 900),
        "break" or "snag" or "impact" => new(.7f, .3f, 260), "stride" => new(.3f, 0, 70), _ => null
    };

    public override void Loops(AudioLoops loops)
    {
        if (IsComplete) return;
        float seconds = race.Ticks / 60f, clock = race.Clock / 60f;
        if (race.Phase is Phase.Title)
        {
            // The film's opening bars, under the film's opening shots.
            loops.Add("score", new(Clip("score"), Volume: .8f * S(0, 1.2f, seconds), Group: AudioGroup.Music) { StartOffset = seconds });
            loops.Add("road", new(Clip("asphalt"), Volume: .16f, Group: AudioGroup.Ambience) { StartOffset = seconds, LowPass = 9000 });
            return;
        }
        if (race.Phase is Phase.Escape)
        {
            float t = Launch + .02f + seconds, end = 1 - S(72.8f, 74.9f, t);
            if (end <= 0) return;
            loops.Add("ending", new(Clip("score"), Volume: .95f * end, Group: AudioGroup.Music) { StartOffset = t });
            float flight = 1 - S(65.08f, 65.6f, t);
            loops.Add("motor", new(Clip("motor"), Volume: .34f * (1 - .86f * flight) * end, Pitch: (.72f + .3f * S(65.5f, 70, t)) * (1 - .4f * flight))
                { StartOffset = clock, LowPass = 1900 + 10500 * (1 - flight) });
            loops.Add("road", new(Clip("asphalt"), Volume: .25f * (1 - flight) * end, Group: AudioGroup.Ambience) { StartOffset = clock });
            return;
        }

        ref var me = ref race.You;
        float hush = race.Paused ? 0 : 1, speed = Min(1.3f, me.Speed / Rider.Top);
        float shift = (race.Clock - _shifted) / 60f, cut = shift < .11f ? .42f : 1;
        float water = Tunnel(me);

        loops.Add("motor", new(Clip("motor"), Volume: hush * (.2f + .19f * _load) * cut, Pitch: Math.Clamp(_rpm / 12000, .13f, 1.5f))
            { StartOffset = clock, LowPass = (2600 + 9500 * Min(1, _load) * (.4f + .6f * speed)) * (me.Air ? .5f : 1) * (1 - .55f * water) });
        loops.Add("road", new(Clip("asphalt"), Volume: hush * (me.Air || me.Fell ? .05f : .06f + .27f * speed * speed), Pitch: .8f + .35f * speed, Group: AudioGroup.Ambience)
            { StartOffset = clock, LowPass = 5000 + 12000 * speed });
        ref var other = ref race.Riders[_near];
        float gap = (float)(other.S - me.S), close = Max(0, 1 - Math.Abs(gap) / 60);
        if (_near > 0 && race.Finished[_near] == 0)
            loops.Add("rival", new(Clip("motor"), new(.12f * (other.Z - me.Z), 0, .02f), Min(1, hush * _nearLevel * .34f * close * close + .0005f),
                Pitch: Math.Clamp((.62f + .5f * (other.Speed % 14 / 14)) * (1 - .0022f * (other.Speed - me.Speed) * Sign(gap)), .2f, 2))
                { StartOffset = clock + 2.3f, LowPass = 1500 + 7000 * close });

        // Both halves of the music start on the same tick and stay together.
        float on = (race.Paused ? .3f : 1) * (race.Phase == Phase.Grid ? .35f + .25f * S(30, 200, race.Ticks) : 1);
        loops.Add("drive", new(Clip("race-drive"), Volume: .72f * on * _duck + .001f, Group: AudioGroup.Music)
            { StartOffset = clock, LowPass = race.Phase == Phase.Grid ? 500 + 60 * race.Ticks : me.Down > 0 ? 900 : 18000 });
        loops.Add("chase", new(Clip("race-chase"), Volume: .74f * _lead * _duck + .001f, Group: AudioGroup.Music) { StartOffset = clock });
        if (race.Film > 33 && race.Film < Story.Broken + 3)
            loops.Add("arcing", new(Clip("fault"), Volume: hush * .2f * S(33, 35, race.Film) * Max(0, 1 - Math.Abs(Approach(race.Film) - me.X) / 170), Pitch: .9f)
                { StartOffset = clock, LowPass = 9000 });
    }

    // The tunnel at each end closes over the sound as well.
    private static float Tunnel(in Rider me) => Max(S(500, 570, me.X), 1 - S(-2430, -2370, me.X));
}
