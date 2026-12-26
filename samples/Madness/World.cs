using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Something that happened this tick and that can be seen, heard or felt, such as "step" or "crack".</summary>
/// <param name="Who">The id of the one it happened to, such as "hero", "danforth" or the id of a <see cref="Handle"/>.</param>
/// <param name="What">What it was made of or done with, such as "snow" for a step.</param>
internal readonly record struct Cue(string Name, Vector3 At, Vector3 Direction = default, float Strength = 1, string? Who = null, string? What = null);

/// <summary>What the player should do now. The notebook shows the text, and <see cref="Walk.Guide"/> can follow it.</summary>
/// <param name="Handle">The id of the <see cref="Handle"/> that completes it, if it is one.</param>
/// <param name="Way">Points to pass on the way there, for the one who plays by itself. Never shown.</param>
internal sealed record Goal(string Text, Vector3? At = null, string? Handle = null, Vector3[]? Way = null)
{
    /// <summary>Several things that all belong to it, or one that moves. Each gets a mark of its own.</summary>
    public Func<World, IEnumerable<Vector3>>? Each { get; init; }
    /// <summary>To find the way is the task itself, so it is only marked for whoever is lost.</summary>
    public bool Riddle { get; init; }
}

/// <summary>The weather and the light of the sky where the player is. Chapters set it with <see cref="World.Blow"/>, Sky draws it, Sound plays it.</summary>
internal readonly record struct Air()
{
    /// <summary>Degrees above the horizon and degrees clockwise from north (-Z). In an Antarctic summer the sun never sets.</summary>
    public float SunHeight { get; init; } = 18;
    public float SunWay { get; init; } = 40;
    /// <summary>Mean wind in metres per second on X and Z, and how much it varies, from 0 to 1.</summary>
    public Vector2 Wind { get; init; } = new(2, 1);
    public float Gusts { get; init; } = .3f;
    /// <summary>Falling snow, snow blown along the ground, cloud cover and mist, each from 0 to 1.</summary>
    public float Snow { get; init; }
    public float Drift { get; init; } = .1f;
    public float Cloud { get; init; } = .2f;
    public float Mist { get; init; }
    /// <summary>How much of the day a storm cloud before the low sun takes away: 0 as bright as ever, 1 nearly night. Lamps count from about .5. See <see cref="Gale.Nightfall"/>.
    /// Deep inside there is no day, and it says how far the eyes have opened in the dark when no torch burns.</summary>
    public float Dark { get; init; }
    /// <summary>How far the shadow of the earth has climbed when the sun goes under: 0 it still shines, at .1 the streets lie in the shade, at 1 the last tip of the last
    /// tower has lost its light. Then there are stars.</summary>
    public float Dusk { get; init; }
    /// <summary>How brightly a signal star of the flare pistol hangs in the storm, 0 without one. Its light carries much farther than a lamp. Arms sets it.</summary>
    public float Lit { get; init; }
    /// <summary>A roof of slate cloud over the whole sky, 0 to 1. It ends far out toward the sun, and only there light comes in under it.</summary>
    public float Lid { get; init; }
    /// <summary>How thin the air is: 0 at the sea, 1 at seven thousand metres, where the sky turns nearly black overhead and shadows are deep.</summary>
    public float Thin { get; init; }
    /// <summary>How clean the air is: 0 far things are pale as ever, 1 a mountain ten miles away is as dark as one that is near.</summary>
    public float Clean { get; init; }
    /// <summary>How low <see cref="Mist"/> lies: 0 it reaches higher than one can see, 1 it is a few metres of smoke on the sea or the ground.</summary>
    public float Low { get; init; }
    /// <summary>Degrees Celsius.</summary>
    public float Cold { get; init; } = -15;
    /// <summary>1 deep inside, where no light of the sky arrives.</summary>
    public float Deep { get; init; }

    public static Air Mix(in Air a, in Air b, float t)
    {
        float L(float x, float y) => x + (y - x) * t;
        return new()
        {
            SunHeight = L(a.SunHeight, b.SunHeight), SunWay = L(a.SunWay, b.SunWay), Wind = new(L(a.Wind.X, b.Wind.X), L(a.Wind.Y, b.Wind.Y)), Gusts = L(a.Gusts, b.Gusts), Snow = L(a.Snow, b.Snow),
            Drift = L(a.Drift, b.Drift), Cloud = L(a.Cloud, b.Cloud), Mist = L(a.Mist, b.Mist), Dark = L(a.Dark, b.Dark), Dusk = L(a.Dusk, b.Dusk), Lit = L(a.Lit, b.Lit), Lid = L(a.Lid, b.Lid), Thin = L(a.Thin, b.Thin), Low = L(a.Low, b.Low), Clean = L(a.Clean, b.Clean), Cold = L(a.Cold, b.Cold), Deep = L(a.Deep, b.Deep),
        };
    }
}

/// <summary>Everything the rules of the game read and change. It advances 60 times a second and never looks at the picture or the clock.</summary>
internal sealed class World
{
    public const float Dt = 1f / 60;

    public Chapter Chapter { get; private set; } = null!;
    public Level Level { get; private set; } = null!;
    /// <summary>Ticks since the player entered this chapter, or came back into it.</summary>
    public int Tick { get; private set; }
    /// <summary>Ticks since the game started. It goes on in menus, so whatever a picture shows for a while must start from it.</summary>
    public int Time { get; set; }
    /// <summary>The body and the eyes of whoever the player is right now.</summary>
    public Hero Hero { get; } = new();
    /// <summary>What the player is doing: walking, flying, remembering. It reads the buttons and moves the camera.</summary>
    /// <summary>The hero's steps in the snow, for whoever follows them. By Sky.</summary>
    public Trail Trail { get; } = new();
    /// <summary>How many times in a row this beat has been lost.</summary>
    public int Again { get; private set; }
    public Role Role { get; private set; } = new Look();
    /// <summary>True for the tick in which the picture jumps somewhere else.</summary>
    public bool Cut { get; set; }
    /// <summary>Ticks that the player spent with the notebook. Nothing happens in them, but snow goes on falling. Rules never read it.</summary>
    public int Idle { get; set; }
    public List<Being> Beings { get; } = [];
    public Needs Needs { get; } = new();
    public Arms Arms { get; } = new();
    /// <summary>What belongs to a fight and to no single body: turns to attack, what flies, what burns.</summary>
    public Fray Fray { get; } = new();
    public Air Air { get => _air; private set => _air = Studio.Weather == null ? value : Studio.Air(value); }
    private Air _air = new();
    public Talk Talk { get; } = new();
    public Goal? Goal { get; private set; }
    /// <summary>What the score should play, such as "awe", and how much it presses, from 0 to 1.</summary>
    public (string Theme, float Press) Score { get; private set; } = ("", 0);
    /// <summary>What has happened in the whole story so far, such as "c06.graves". Saves keep them, and places lay themselves out by them.</summary>
    public HashSet<string> Facts { get; } = new(StringComparer.Ordinal);
    /// <summary>What happened during this tick. Sound, effects, rumble and the camera follow these.</summary>
    public List<Cue> Cues { get; } = [];
    /// <summary>All that happened during the tick before. Minds listen to it, because a chapter speaks after them.</summary>
    public List<Cue> Heard { get; } = [];
    /// <summary>What the player chose in the menu. Rules never read it.</summary>
    public Settings Settings { get; } = new();
    /// <summary>Why the player went down, or null. The journey then begins the beat again.</summary>
    public string? Lost { get; private set; }

    private Air _from = new(), _to = new(); private int _since, _length;
    private IEnumerator<Func<bool>>? _story; private Func<bool>? _until; private bool _ends;
    public Beat Beat { get; private set; } = null!;
    public bool Over { get; private set; }

    // ---- Coming and going

    /// <summary>Enter a chapter at one of its beats. What earlier beats left behind must already be among the <see cref="Facts"/>.</summary>
    /// <param name="same">Go into the places that are there already, for a look at them. Whoever plays gets new ones.</param>
    public void Enter(Chapter chapter, Beat beat, bool now, bool same = false)
    {
        Again = Lost != null && Beat.Name == beat.Name ? Again + 1 : 0;
        (Chapter, Beat, Tick, Goal, Lost, Over, _story, _until) = (chapter, beat, 0, null, null, false, null, null);
        (_deed, _next, _ends, _closes, _shade, _shaded) = (null, null, false, false, now ? 0 : 1, now ? 0 : 1); Beings.Clear(); Squall = null; Cues.Clear(); Heard.Clear(); Talk.Quiet(); Needs.Reset(); Arms.Reset(); Fray.Reset(this); Trail.Reset(); Score = ("", 0);
        Hero.Empty(); string ground = chapter.Ground(beat.Name); same &= chapter.Here == ground; chapter.Here = ground; Level = new(same ? Level.Places : chapter.Places()) { Before = Level }; Level.Lay(this, now);
        Blow(Hours.At(chapter, beat.Name), 0); Hero.Place(this, beat.Feet, beat.Yaw); Be(new Walk());
        // Places that are laid behind a page come first, and so does what they put off. People and the story need the ground.
        if (now) { chapter.Set(this); Start(beat); return; } var level = Level; level.Later.Enqueue(Begin);
        void Begin() { if (level.Later.Count > 0) { level.Later.Enqueue(Begin); return; } Hero.Place(this, beat.Feet, beat.Yaw); chapter.Set(this); Start(beat); }
    }

    /// <summary>Go into the places of another world from now on.</summary>
    public void Share(World other) => Level = other.Level;
    /// <summary>Lay the ground again on which somebody was who only looked. Nobody has played here yet.</summary>
    public void Afresh() { Enter(Chapter, Beat, false, same: true); while (Level.Later.Count > 0) Level.Later.Dequeue()(); }

    // ---- Being taken somewhere else

    private float _shade, _shaded; private int _shut; private bool _closes; private Action? _deed; private Beat? _next;
    /// <summary>How dark it is because the player is taken somewhere else, from 0 to 1.</summary>
    public float Shade(float blend) => _shaded + (_shade - _shaded) * blend;
    /// <summary>
    /// Let the picture go dark within half a second and wait for it. Whatever the story does next, nobody sees, so it may put the player anywhere. Then the picture comes back by itself.
    /// </summary>
    public Func<bool> Veil() { if (Tick == 0) return () => true; _closes = true; _shut = 0; return () => _shade >= 1 || !_closes; }
    /// <summary>Do something as soon as the picture is dark, for roles and places that cannot wait themselves.</summary>
    public void Veil(Action deed) { if (Tick == 0) deed(); else { _deed += deed; Veil(); } }
    /// <summary>The eyes are somewhere else in the world now, but the picture goes on without a seam. A <see cref="Remember"/> does that.</summary>
    public bool Seamless { get; set; }
    /// <summary>The eyes are far away all at once, and nobody closed the picture before. So at least it opens softly.</summary>
    public void Blink() { if (!_closes) _shade = _shaded = 1; }
    private void Dim()
    {
        _shaded = _shade; if (!_closes) { _shade = MathF.Max(0, _shade - 1 / 54f); return; }
        _shade = MathF.Min(1, _shade + 1 / 30f); if (_shade < 1) return; if (_deed is { } deed) { _deed = null; deed(); } if (++_shut > 8) _closes = false;
    }

    private int _began;
    private void Start(Beat beat) { (Beat, _began) = (beat, Tick); Level.Handles.RemoveAll(h => !h.Stays); _story = beat.Play(this).GetEnumerator(); _until = null; Tell(); }

    // The story goes on until it has to wait again.
    private void Tell()
    {
        while (_story != null && (_until == null || _until()))
        {
            _until = null; if (_next is { } there) { _next = null; Enter(Chapter, there, false); return; } if (_ends) { (_story, Over) = (null, true); return; }
            if (_story.MoveNext()) { _until = _story.Current; continue; }
            foreach (string fact in Beat.Leaves) Facts.Add(fact);
            int next = Array.IndexOf(Chapter.Beats, Beat) + 1;
            if (next < Chapter.Beats.Length)
            {
                var to = Chapter.Beats[next]; if (Chapter.Ground(to.Name) != Chapter.Here) { _next = to; _until = Veil(); continue; }
                Say("beat", Hero.Feet, who: to.Name); Start(to); return;
            }
            _ends = true; _until = Veil();
        }
    }

    public void Advance(in PlayerCommand command)
    {
        // Another ground is built one piece a tick, and nothing happens until it is there.
        if (!Level.Ready) { Level.Later.Dequeue()(); Cut = true; return; }
        Tick++; Cut = Seamless = false; Dim();
        if (_since < _length) { float t = ++_since / (float)_length; Air = Air.Mix(_from, _to, t * t * (3 - 2 * t)); }
        Hours.Tick(this, Tick - _began); if (Air.Lit != Fray.Lit) Air = Air with { Lit = Fray.Lit };
        Role.Tick(this, command); Level.Step(); Level.Toys.Tick(this); Hero.Tick(this);
        foreach (var place in Level.Places) place.Tick(this);
        for (int i = 0; i < Beings.Count; i++) { var being = Beings[i]; being.Tick(this); being.Ticked = Tick; }
        Fray.Tick(this); Trail.Tick(this); Needs.Tick(this); Talk.Tick(this); Chapter.Tick(this); Tell(); Heard.Clear(); Heard.AddRange(Cues);
    }

    // ---- What chapters and places call

    public void Say(string name, Vector3 at, Vector3 direction = default, float strength = 1, string? who = null, string? what = null) => Cues.Add(new(name, at, direction, strength, who, what));

    /// <summary>Do something else from now on. The camera glides there unless it is far away or <paramref name="cut"/> is set.</summary>
    public void Be(Role role, bool cut = false) { Role.End(this); Role = role; Cut |= cut; role.Begin(this); }

    /// <summary>The wall of snow that runs over the land, see <see cref="Gale.Strike"/>.</summary>
    public Squall? Squall { get; set; }
    /// <summary>
    /// The weather that is on its way, or the one that is here. Whoever changes a part of the weather, or keeps it for later, starts from this and not from
    /// <see cref="Air"/>. In the middle of a change <see cref="Air"/> is something between two weathers, and that would then stay for ever.
    /// </summary>
    public Air Coming => _since < _length ? _to : Air;
    /// <summary>Let the weather change to another one within some seconds.</summary>
    public void Blow(Air to, float seconds) { (_from, _to, _since, _length) = (Air, to, 0, (int)(seconds * 60)); if (_length == 0) Air = to; }

    /// <summary>Say a line, after those that are already waiting.</summary>
    public void Speak(params ReadOnlySpan<Line> lines) { foreach (var line in lines) Talk.Add(this, line); }

    public void Play(string theme, float press = .5f) => Score = (theme, press);
    public void Aim(string text, Vector3? at = null, string? handle = null, params Vector3[] way) { bool same = Goal?.Text == text; Goal = new(text, at ?? (handle != null ? Level.Handle(handle)?.At : null), handle, way.Length > 0 ? way : null) { Each = same ? Goal!.Each : null, Riddle = same && Goal!.Riddle }; if (!same) Say("goal", Hero.Feet); }
    /// <summary>Mark all these things for the goal that was just given, for as long as it has the same words.</summary>
    public void Mark(Func<World, IEnumerable<Vector3>> each) { if (Goal is { Each: null }) Goal = Goal with { Each = each }; }
    /// <summary>Mark every thing whose name begins like this and that can still be used.</summary>
    public void Mark(string things) => Mark(w => w.Level.Handles.Where(h => h.Id.StartsWith(things, StringComparison.Ordinal) && h.Open(w)).Select(h => h.At));
    /// <summary>For a fight that the player has to win: mark whoever attacks.</summary>
    public void MarkFoes() => Mark(w => w.Beings.Where(b => b.Foe && !b.Dead).Select(b => b.Head + new Vector3(0, .35f, 0)));
    /// <summary>The goal that was just given is a riddle: its place is marked only for whoever is lost or asks.</summary>
    public void Riddle() { if (Goal is { Riddle: false }) Goal = Goal with { Riddle = true }; }
    public void Rest() => Goal = null;
    public void Know(string fact) { if (Facts.Add(fact)) Say("fact", Hero.Feet, what: fact); }

    /// <summary>The player falls, freezes or is caught, and comes back at the start of the beat.</summary>
    public void Lose(string why) => Lost ??= why;

    // ---- Fighting

    /// <summary>Send a blow or a shot on its way. The first body or wall that it meets takes it. Shots go through cloth.</summary>
    public Being? Strike(Hit hit, float reach)
    {
        float far = reach, begun = 0; bool wall = false; RigidRayHit at = default; Stuff stuff = default;
        for (int i = 0; i < 4; i++)
        {
            var from = hit.From + Exact.Scale(hit.Way, begun); wall = Level.Rigid.CastRay(from, hit.From + Exact.Scale(hit.Way, reach), out at, Still); if (!wall) break; far = begun + at.Fraction * (reach - begun); stuff = Level.Of(at.Body, hit.From + Exact.Scale(hit.Way, far));
            if (stuff != Stuff.Cloth || hit.Kind is not ("bullet" or "disturb")) break; Say("impact", hit.From + Exact.Scale(hit.Way, far), at.Normal, hit.Harm, hit.By, "cloth"); begun = far + .02f; far = reach; wall = false;
        }
        Being? met = null; string part = "body"; bool friend = hit.By == "hero" || Find<Being>(hit.By) is { Foe: false };
        foreach (var being in Beings)
        {
            // Friends step aside for now.
            if (being.Dead || being.Id == hit.By || !being.Foe && friend) continue;
            if (being.Meets(hit.From, hit.Way, far, hit.Kind == "axe" ? .28f : .02f, out float along, out string where)) (far, met, part) = (along, being, where);
        }
        var point = hit.From + Exact.Scale(hit.Way, far); if (met != null) met.Hurt(this, hit with { At = point, Part = Bodies.Meets(met, hit, part) }); else if (wall) Say("impact", point, at.Normal, hit.Harm, hit.By, (hit.Kind == "axe" ? "axe " : "") + stuff.ToString().ToLowerInvariant()); return met;
    }
    private static readonly RigidFilter Still = new() { Dynamic = false };
    /// <summary>An explosion. Walls protect from it.</summary>
    public void Blast(Vector3 at, float radius, float harm, string by)
    {
        Say("blast", at, Vector3.UnitY, harm / 2, by); Hero.Noise = 200; Fray.Kindle(this, at, radius * .5f); Fray.Kindle(this, at, radius * .5f); Fray.Kindle(this, at, radius * .5f);
        foreach (var being in Beings.ToArray()) { var way = being.Head - at; float far = Exact.Length(way); if (far < radius && Level.Sees(at + new Vector3(0, .3f, 0), being.Head)) being.Hurt(this, new(at, way / MathF.Max(.1f, far), harm * (1 - far / radius), "blast", by) { At = being.Head, Weight = 3 * (1 - far / radius) + .5f }); }
        float near = Exact.Length(Hero.Eye - at); if (near < radius && Level.Sees(at + new Vector3(0, .3f, 0), Hero.Eye)) Wound(.8f * (1 - near / radius), at, 9 * (1 - near / radius));
    }
    /// <summary>Something hurt the player, and pushed him with so many metres per second.</summary>
    public void Wound(float harm, Vector3 from, float push = 2) { Needs.Wound(harm); Arms.Struck(this, harm, from, push); Say("wound", Hero.Eye, Hero.Eye - from, harm, "hero"); if (Needs.Life <= 0 && !Fray.Doomed) Lose("killed"); }
    /// <summary>Nobody attacks any more.</summary>
    public Func<bool> Won() => () => { foreach (var being in Beings) if (being.Foe) return false; return true; };

    public T? Find<T>(string id) where T : Being { foreach (var being in Beings) if (being.Id == id && being is T found) return found; return null; }
    /// <summary>Somebody comes on stage. A man who has died in an earlier chapter does not: he takes his orders, and nobody sees him.</summary>
    public Being Bring(Being being) { if (being is not Person { Id: var id } || !Facts.Contains($"lost.{id}")) Beings.Add(being); return being; }

    // ---- What a beat can wait for

    public Func<bool> Near(Vector3 at, float distance) => () => Hero.Flat(at) < distance && MathF.Abs(Hero.Feet.Y - at.Y) < 4;
    public Func<bool> Beside(Being being, float distance) => () => Hero.Flat(being.Feet) < distance;
    public Func<bool> Done(string handle) => () => Level.Handle(handle) is not { Used: false };
    public Func<bool> Has(string fact) => () => Facts.Contains(fact);
    /// <summary>Nobody speaks any more.</summary>
    public Func<bool> Hush() => () => Talk.Hushed;
    public Func<bool> After(float seconds) { int at = Tick + (int)(seconds * 60); return () => Tick >= at; }
    /// <summary>The player walks again, after a flight or a task.</summary>
    public Func<bool> Walking() => () => Role is Walk;
}

/// <summary>What the options menu changes.</summary>
internal sealed class Settings
{
    public float Music { get; set; } = .8f;
    public float Voices { get; set; } = 1;
    public float Effects { get; set; } = 1;
    public bool Subtitles { get; set; } = true;
    public bool Full { get; set; }
    /// <summary>Whether the goal is marked in the picture: 0 never, 1 when the player asks, 2 always.</summary>
    public int Marks { get; set; } = 2;
    /// <summary>From 0 to 2.</summary>
    public int Detail { get; set; } = 1;
    public float Turning { get; set; } = 1;
    public bool Upside { get; set; }
    /// <summary>How much steps, wind and blows shake the view, from 0 to 1.</summary>
    public float Shake { get; set; } = 1;
    /// <summary>How hard a gamepad shakes, from 0 to 1.</summary>
    public float Rumble { get; set; } = .8f;
    /// <summary>The height of the picture in radians, from .9 to 1.4.</summary>
    public float Field { get; set; } = 1.15f;
    /// <summary>From 0 to 1. Half is the picture as it was made.</summary>
    public float Bright { get; set; } = .5f;
    /// <summary>How hard the fights are: 0 mild, 1 hard, 2 merciless.</summary>
    public int Hard { get; set; } = 1;

    public JsonObject Write() => new() { ["music"] = Music, ["voices"] = Voices, ["effects"] = Effects, ["subtitles"] = Subtitles, ["full"] = Full, ["detail"] = Detail, ["turning"] = Turning, ["upside"] = Upside, ["bright"] = Bright, ["hard"] = Hard, ["shake"] = Shake, ["field"] = Field, ["rumble"] = Rumble, ["marks"] = Marks };
    public void Read(JsonObject? from)
    {
        float Part(string name, float now, float most = 1) => from?[name] is JsonValue v && v.TryGetValue(out float n) && float.IsFinite(n) ? Math.Clamp(n, 0, most) : now; bool Is(string name, bool now) => from?[name] is JsonValue v && v.TryGetValue(out bool b) ? b : now;
        (Shake, Rumble, Field) = (Part("shake", Shake), Part("rumble", Rumble), MathF.Max(.9f, Part("field", Field, 1.4f))); (Music, Voices, Effects, Turning, Bright) = (Part("music", Music), Part("voices", Voices), Part("effects", Effects), Part("turning", Turning, 2), Part("bright", Bright)); (Detail, Hard, Marks) = ((int)Part("detail", Detail, 2), (int)Part("hard", Hard, 2), (int)Part("marks", Marks, 2)); (Subtitles, Full, Upside) = (Is("subtitles", Subtitles), Is("full", Full), Is("upside", Upside));
    }
}
