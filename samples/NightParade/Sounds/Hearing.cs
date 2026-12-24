using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

public sealed partial class ProjectGame
{
    private readonly List<SpatialSound> _heard = [];
    private readonly Takes _takes = new();

    /// <summary>Something happened that can be heard. The name is the name of its recordings.</summary>
    internal void Cue(string name, Vector3 at, float strength = 1)
    {
        if (_heard.Count >= 20 || _takes.Next(name) is not { } take) return;
        // How far a sound carries through the wood, and how much its pitch may wander.
        var (near, range, wander, priority) = name switch
        {
            "roar" or "scream" or "laugh" => (7f, 160f, .08f, 3), "slam" or "litter" => (5, 90, .08f, 3), "grunt" or "pain" or "whimper" => (4, 60, .1f, 2), "breath" => (1.6f, 24, .08f, 2), "tread" => (2.4f, 40, .2f, 1),
            "bark" => (5, 110, .08f, 2), "growl" or "snarl" or "whine" or "yelp" => (3, 40, .08f, 2), "whistle" => (3, 60, .04f, 2), "bell" => (5, 90, .03f, 3), "parry" or "block" or "break" => (3, 50, .06f, 4), "flesh" => (2.5f, 40, .12f, 3),
            _ => (1.6f, 32, .12f, 1)
        };
        // Your own body sounds in your ears, not in front of you.
        bool own = Length(at - Hunter.Eyes) < .5f;
        float behind = own || name is "roar" or "bark" or "laugh" ? 0 : Ground.Hidden(Hunter.Eyes, at) ? .35f : 0;
        _heard.Add(new(take.Clip, own ? null : at, Math.Clamp(strength, 0, 1.4f), near, range, Pitch: 1 + (take.Chance - .5f) * wander * 2) { Priority = priority, Occlusion = behind });
    }

    private void Listen() { for (int i = 0; i < _heard.Count; i++) Emit(new("sound", i.ToString())); }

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
        void Bed(string name, float volume) { if (volume > 0 && Takes.Get(name) is { } clip) loops.Add(name, new(clip, null, volume, Group: AudioGroup.Ambience)); }
        void Around(string name, Vector3 at, float volume, float near, float range) { if (volume > 0 && Takes.Get(name) is { } clip) loops.Add(name, new(clip, at, volume, near, range, AudioGroup.Ambience)); }
        if (Stage == Stage.Pause) return;
        // The crickets stop when it is near.
        float near = Rival is { } foe && Ape.Mood != Mood.Rest ? Math.Clamp((Far(foe.Feet, Hunter.Feet) - 12) / 25, 0, 1) : 1;
        bool dark = Air.Dark(this);
        Bed("night", dark ? .8f : .35f); if (dark) Bed("crickets", .6f * near);
        if (Far(Hunter.Feet, Valley.Camp) < 200) Around("stream", Ground.On(new(Math.Clamp(Hunter.Feet.X, -30, 40), 0, Valley.StreamZ)), .8f, 3, 40);
        if (Fire) Around("camp", Ground.On(Valley.Den, .5f), .9f, 2, 26);
        if (Ape.Mood == Mood.Rest) Around("asleep", Ape.Head, 1, 3, 30);
        if (Hunter.Health < 40 && Hunter.Act != Act.Down) Bed("gasp", .5f);
    }
}
