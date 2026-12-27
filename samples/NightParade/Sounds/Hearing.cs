using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Everything that is heard. Whatever happens says a cue, <see cref="Layers"/> knows its recordings, <see cref="Rooms"/> what stands between and what
/// comes back, and <see cref="Night"/> the place that goes on without anybody. Nothing here changes the game.
/// </summary>
public sealed partial class ProjectGame
{
    private readonly List<SpatialSound> _heard = [];
    private readonly List<(int Due, SpatialSound Sound)> _later = [];
    private readonly Dictionary<string, int> _rested = [];
    private readonly Takes _takes = new();
    private Rooms _rooms = null!; private Night _night = null!; private Drums _drums = null!;
    /// <summary>People who talk at a table, until they do not.</summary>
    internal readonly Crowd Table = new();
    /// <summary>The two who talk in the hot pool of Yunomori.</summary>
    internal readonly Pool Pool = new(); private readonly Score _score = new(); private readonly Asked _asked = new(); private readonly Meets _meets = new(); private readonly Before _before = new(); private int _ended = -9999;
    private int _ear, _breath, _voiced; private float _parted, _still; private int _hold, _calm; private Chapter _heardChapter; private readonly AudioBus _throat, _tune; private readonly Dictionary<string, (int At, int Count)> _row = [];
    /// <summary>The cues of this tick, for the listening tool.</summary>
    internal readonly List<string> Told = [];
    /// <summary>How much of the bed is held back, because something stands alone for a moment. From 0 to 1.</summary>
    internal float Hushed { get; private set; }
    /// <summary>How much of a cry a blow has just cut off, from 0 to 1.</summary>
    internal float Parted => _parted;
    /// <summary>What is left of the world, from 1 to 0. It is 0 for a moment after a blow that changes everything, and nearly 0 just before the foe strikes.</summary>
    internal float Aloud => 1 - _still;

    /// <summary>What lives keeps its distance after the last blow. First the wind is there again, and three seconds later, one after another, everything that sings.</summary>
    internal float Life => _before.Quiet ? 0 : Math.Clamp((_ear - _ended - 270) / 300f, 0, 1);
    /// <summary>The street has gone quiet, and nobody in it makes a sound.</summary>
    internal bool StreetQuiet => _before.Quiet;

    public ProjectGame()
    {
        _rooms = new(Audio); _night = new(); _drums = new(); Audio.VoiceLimit = 80;
        // The loudest moment passes, and what comes with it makes room.
        Audio.Bus(AudioGroup.Effects).Effects.Add(new Compressor { Threshold = -8, Ratio = 2.4f, Attack = .014f, Release = .2f, Knee = 8 });
        _throat = Audio.AddBus("throat", Audio.Bus(_rooms.Bus)); _tune = Audio.AddBus("tune", Audio.Bus(AudioGroup.Music)); Audio[AudioGroup.Music] = .8f;
    }

    /// <summary>A new beginning: nothing of before goes on.</summary>
    private void Silence() { _heard.Clear(); _later.Clear(); _rested.Clear(); _row.Clear(); _takes.Reset(); _night.Reset(); _drums.Reset(); _score.Reset(); _asked.Reset(); _meets.Reset(); _before.Reset(); _ended = -9999; Table.Reset(); Pool.Reset(); (_line, _voice) = ("", ""); _spoken = _from = _until = 0; Told.Clear(); (_ear, _breath, _voiced, _parted, _still, _hold, _calm, Hushed) = (0, 0, 0, 0, 0, 0, 0, 0); }

    /// <summary>Something happened that can be heard. A cue without layers of its own plays the family of its name.</summary>
    internal void Cue(string name, Vector3 at, float strength = 1)
    {
        Hounds.Nozuchi.Hear(this, name, at, strength);
        // Whoever stands at the oar goes along with the boat, but does not walk.
        if (name == "foot" && Coast.Mine.Of(this).Aboard) return;
        (name, strength) = _meets.Of(this, name, at, strength); if (name == "last-blow") _ended = _ear;
        var layers = Layers.For(name == "foot" ? _rooms.Sole(this) : name); Told.Add($"{name} {strength:F1} at {Length(at - Hunter.Eyes):F1} m{(layers.Length == 1 && !Takes.Has(layers[0].Family) ? "   (no recording)" : "")}");
        // Your own body sounds in your ears, not in front of you.
        float far = Length(at - Hunter.Eyes), wall = -1; 
        // The first fight leaves room above it. The last ones are to be the loudest thing in the game.
        float first = Chapter != Chapter.Free && Rival != null ? .75f : 1; bool hill = Coast.Cave.Within(Hunter.Eyes) && !Coast.Cave.Within(at);
        // Ten feet that come down in the same moment are one loud foot. The first of a row lands on time, the others a little after it, each in its own way, and more than six nobody can tell apart.
        int row = _row.TryGetValue(name, out var last_) && last_.At == _ear ? last_.Count + 1 : 0; _row[name] = (_ear, row);
        int told = Told.Count - 1; bool rests = true;
        foreach (var layer in layers)
        {
            bool own = far < .5f || layer.Close && !(layer.Others && far > 3.2f);
            if (strength < layer.Least || strength > layer.Most || far < layer.From || far > layer.Until || far > layer.Far && !own || row > 5 && layer.Priority < 4) continue;
            if (layer.Rest > 0) { if (_rested.TryGetValue(layer.Family, out int last) && _ear - last < layer.Rest * 60) continue; _rested[layer.Family] = _ear; }
            if (layer.Throat && _ear < _breath && layer.Priority < _voiced) continue;
            rests = false; if (_takes.Next(layer.Family) is not { } take) { Told.Add($"   {layer.Family} has no recording"); continue; }
            if (!own && wall < 0) wall = _rooms.Between(this, at);
            // What is behind one's back reaches the ears without its edge. Left and right the mixer does, front and back it does not.
            float back = own ? 0 : MathF.Max(0, -Vector3.Dot(at - Hunter.Eyes, Hunter.Ahead) / MathF.Max(.01f, far));
            float volume = Math.Clamp(layer.Volume * MathF.Pow(Math.Clamp(strength, .05f, 2), .8f), 0, 1) * (hill ? .4f : 1) * first;
            var sound = new SpatialSound(take.Clip, own ? null : at, volume, layer.Near, layer.Far, layer.Tune ? AudioGroup.Music : AudioGroup.Effects, layer.Pitch * MathF.Pow(1 + layer.Vary, 2 * take.Chance - 1))
                { Priority = layer.Priority, Bus = layer.Tune ? _tune.Name : layer.Alone > 0 ? null : layer.Throat ? name == "breath" && Ape.Calmed ? null : _throat.Name : layer.Dry ? null : _rooms.Bus, DistanceLowPass = layer.Dull, LowPass = back > .05f ? 20000 * MathF.Pow(.2f, back) : 0, Occlusion = own ? 0 : hill ? .9f : layer.Clear ? 0 : wall };
            if (layer.Hush > 0) Hushed = MathF.Max(Hushed, layer.Hush * MathF.Min(1, strength) * Math.Clamp(1.3f - far / 30, 0, 1));
            if (layer.Throat) (_breath, _voiced) = (_ear + (int)(take.Clip.Frames * 40L / take.Clip.Rate), layer.Priority);
            if (layer.Wakes) (_hold, _still) = (0, 0); else _hold = Math.Max(_hold, (int)(layer.Alone * 60));
            _parted = MathF.Max(_parted, layer.Parts * MathF.Min(1, strength));
            // Something loud and far away is seen before it is heard.
            int late = (int)(layer.After * 60 + (far > 25 ? far / 343 * 60 : 0)) + (own || layer.Priority > 3 ? 0 : row switch { 1 => 5, 2 => 2, 3 => 8, 4 => 4, 5 => 11, _ => 0 }); if (late > 0) _later.Add((_ear + late, sound)); else _heard.Add(sound);
        }
        if (rests && layers.Length > 0) Told[told] += "   (not heard)";
    }

    /// <summary>A line that somebody says is heard from where that person stands, and what is around it steps back. One must understand it, so walls take only half of it.</summary>
    private void Say(string text)
    {
        Waits = 0; if (text.Length == 0 || Takes.Get(Voices.Family(Voices.Worn(this, text))) is not { } clip) return; var mouth = Voices.Mouth(this, text); if (mouth is { } from && text.StartsWith("“That is not what I saw") && Length(from - Hunter.Eyes) > 1.1f) mouth = Hunter.Eyes + Vector3.Normalize(from - Hunter.Eyes) * 1.1f;
        float wall = mouth is { } at ? Running is Tale.Homecoming && Tale.Homecoming.Behind(this, text) != null ? .55f : _rooms.Between(this, at) : 0; var sound = new SpatialSound(clip, mouth, mouth == null ? .7f : 1, 5, 60, AudioGroup.Dialogue, 1) { Priority = 6, Occlusion = .5f * wall, DistanceLowPass = 5000 };
        // Nobody begins while the last sentence is still in the air, unless it lasts too long.
        int wait = Math.Clamp(_spoken - _ear + 12, 0, 150);
        // After the last blow nobody finds a word at once.
        if (Chapter == Chapter.Judge && (_heardChapter != Chapter.Judge || _ear - _ended < 155)) wait = Math.Max(wait, _heardChapter != Chapter.Judge ? 155 : 155 - (_ear - _ended));
        // What has only one throat cries first and speaks after it. While a foe speaks the world makes room for it.
        bool beast = mouth is { } lips && Foes.Any(f => f is Yokai.Kappa k && Length(k.Head - lips) < .6f); if (beast && _breath > _ear) wait = Math.Max(wait, Math.Min(100, _breath - _ear + 6));
        // So does a false voice: whoever does not hear it cannot fall for it.
        bool lure = Foes.Any(f => f is Yokai.Kappa { Calls: not null }) && text.Contains("calls the girl's voice"); if (lure) sound = sound with { ReferenceDistance = 10 };
        if (beast || lure) (_from, _until) = (_ear + wait, _ear + wait + (int)(clip.Frames * 60L / clip.Rate));
         if (wait > 12) { _later.Add((_ear + wait, sound)); Waits = wait / 60f; } else { wait = 0; _heard.Add(sound); } _spoken = _ear + wait + (int)(clip.Frames * 60L / clip.Rate) - 60;
        Hushed = MathF.Max(Hushed, .5f); Told.Add($"says at {(mouth is { } m ? Length(m - Hunter.Eyes) : 0):F1} m behind {wall:F1}, waits {wait / 60f:F1} s: {text}");
    }
    /// <summary>How many seconds the last line waits until the one before it has ended. The mouth waits with it.</summary>
    internal float Waits { get; private set; }
    private string _line = "", _voice = ""; private int _spoken, _from, _until;

    /// <summary>The kappa has shown with a sound of its own what comes. Between that and the blow there is nothing else.</summary>
    private static bool Winds(Yokai.Kappa k) => k.Mood switch { Yokai.KappaMood.Swipe => k.Ticks is > 1 and < 14, Yokai.KappaMood.Reach => k.Ticks is > 1 and < 27, Yokai.KappaMood.Leap => k.Ticks is > 1 and < 24, Yokai.KappaMood.Push => k.Ticks is > 4 and < 27, _ => false };

    /// <summary>Once in every tick, also while a blow stops the world.</summary>
    private void Listen()
    {
        string line = LineTicks > 0 ? Line : "", voice = VoiceTicks > 0 ? Voice : ""; if (line != _line) Say(_line = line); if (voice != _voice) Say(_voice = voice);
        _ear++; if (Ape.Hushed || Dog.Holds) Hushed = MathF.Min(1, MathF.Max(Hushed, .2f) + .012f); Hushed = MathF.Max(0, Hushed - (Hushed > .4f ? .008f : .004f));
        for (int i = _later.Count - 1; i >= 0; i--) if (_later[i].Due <= _ear) { _heard.Add(_later[i].Sound); _later.RemoveAt(i); }
        // A cry that a blow has cut off comes back within half a second, from below.
        // Whoever plays stops when something comes, and does not go on where it left off.
        float plays = Rival != null || Walker.Here ? 0 : _spoken > _ear ? .4f : 1; _tune.Volume += Math.Clamp(plays - _tune.Volume, -.016f, .003f); if (_spoken > _ear) _score.Spoken();
        _throat.Volume = 1 - _parted; _parted = MathF.Max(0, _parted - (_parted > .5f ? .02f : .035f));
        // It holds its breath before it strikes, and so does the valley. Whoever has learned to hear that can turn the blow with closed eyes.
        _calm = Ape.Calmed ? _calm + 1 : 0;
        // When the ape becomes calm, and again before each of its questions, its breath is all there is.
        float still = _hold > 0 ? 1 : Ape.Calmed && !Ape.Finished && (_calm < 150 || Tick - Ape.Breathed < 42) ? .85f : Rival is Ape foe && (foe.Threat is > .76f and < 1 || foe.Dark && !Fire && foe.Wakes) || Rival is Yokai.Kappa small && Winds(small) ? .92f : 0; if (_hold > 0) _hold--;
        if (_ear >= _from && _ear < _until) { still = MathF.Max(still, .42f); Hushed = MathF.Max(Hushed, .7f); } _still += Math.Clamp(still - _still, _ear - _ended < 600 ? -.011f : -.09f, .22f); _rooms.World(1 - _still);
        _rooms.Tick(this, _ear < 3 || Chapter != _heardChapter); var was = _heardChapter; _heardChapter = Chapter;
        // The ape has gone down on its knees. A second of nothing, then its voice, and only then somebody else's.
        if (Chapter == Chapter.Judge && was != Chapter.Judge && _ear > 9 && _ear - _ended > 120) Cue("last-blow", Ape.Heart); if (Chapter == Chapter.Judge && _ear - _ended == 105) Cue("whimper", Ape.Head, 1.2f);
        _before.Tick(this); foreach (var (cue, at, strength) in _before.Now) Cue(cue, at, strength);
        if (_meets.Mute(this) is { } met) Cue("met-" + met, Hunter.Blows[^1].At); _night.Tick(this, _rooms); foreach (var (cue, at, strength) in _night.Now) Cue(cue, at, strength); _drums.Tick(this); Table.Tick(this); Pool.Tick(this); _score.Tick(this); if (_score.Now is { } tune) Cue(tune, Hunter.Eyes); _asked.Tick(this); if (_asked.Now is { } asked) Cue(asked, Hunter.Eyes);
        for (int i = 0; i < _heard.Count; i++) Emit(new("sound", i.ToString()));
    }

    public override AudioListener Listener => new(Hunter.Eyes, Right(Hunter.Ahead));
    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
    {
        "sound" when int.TryParse(item.ObjectId, out int i) && i < _heard.Count => _heard[i],
        "menu" when Takes.Get("paper") is { } page => new(page, Volume: .5f, Group: AudioGroup.UI),
        _ => null
    };
    public override Rumble? RumbleFor(GameEvent item) => item.Kind == "sound" && item.ObjectId == "0" && Hunter.Shake > .9f ? new(.5f, .3f, 150) : null;

    public override void Loops(AudioLoops loops)
    {
        if (Stage == Stage.Pause) return;
        if (Stage == Stage.Title) { if (Takes.Get("tune_title") is { } title) loops.Add("title", new(title, null, .7f, Group: AudioGroup.Music)); return; }
        _night.Loops(this, loops, _rooms); _drums.Loops(this, loops); Table.Loops(this, loops, _rooms); Street(loops);
    }

    /// <summary>People who talk to each other in the street and never to you. It is a loop, so that a sentence can break off in the middle of a word when they see who comes.</summary>
    private void Street(AudioLoops loops)
    {
        foreach (var says in new[] { Folk.Lane.Says(this), Folk.Beach.Says(this) })
            if (says is { } s && loops.Count < AudioLoops.Limit && Voices.Family(s.Text) is var family && Takes.Get(family) is { } clip)
                loops.Add(family, new(clip, s.Mouth, VoiceTicks > 0 ? .4f : .8f, 6, 46, AudioGroup.Dialogue) { DistanceLowPass = 2200, Occlusion = .5f * _rooms.Shelter });
    }
}
