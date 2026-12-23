using System.Numerics;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>What the tale shows in this tick, as far as the sound cares.</summary>
/// <param name="Scene">The cutscene on screen, or null.</param>
/// <param name="At">Its tick.</param>
/// <param name="Paused">The world stands still behind a menu.</param>
internal readonly record struct Showing(Phase Phase = Phase.Play, string? Scene = null, int At = 0, bool Paused = false, string? Line = null)
{
    public static Showing Of(Tale tale) => new(tale.Phase, tale.World.Staged?.Name, tale.World.Staged?.Tick ?? 0, tale.Paused, tale.Line?.Id);
}

/// <summary>
/// Chooses the music and keeps it in time. A piece is one to three layers that start together and loop together, and the fight
/// opens and closes them. Pieces and layers change where a bar begins, never in between.
/// </summary>
internal sealed class Music
{
    /// <param name="Bar">Ticks in a bar.</param>
    /// <param name="Length">Ticks until the piece begins again. It is a whole number of bars.</param>
    /// <param name="Fade">Ticks it takes to leave.</param>
    private sealed record Piece(string Name, int Bar, int Length, float Level = 1, int Fade = 150)
    {
        public readonly string[] Keys = ["music-" + Name, "music-" + Name + "-b", "music-" + Name + "-c"];
        public readonly SoundClip?[] Layers = [Clip(Name), Clip(Name, "_b"), Clip(Name, "_c")];
        private static SoundClip? Clip(string name, string layer = "") => Takes.Get("music_" + name + layer) ?? (layer == "" ? Takes.Get("music_" + name + "_a") : null);
    }
    private static readonly Dictionary<string, Piece> Pieces = new Piece[]
    {
        new("title", 240, 3840), new("pass", 240, 2880, .9f), new("elegy", 180, 2520), new("walls", 180, 2160, .95f), new("crypt", 240, 2880), new("chapel", 240, 2880, .85f),
        new("duel", 126, 2016, Fade: 60), new("courteous", 81, 1944, Fade: 60), new("house", 160, 1920, .86f, Fade: 60), new("burning", 160, 1920, 1.2f, Fade: 60), new("dawn", 240, 3840),
    }.ToDictionary(p => p.Name);

    private sealed class Playing(Piece piece, int since) { public readonly Piece Piece = piece; public readonly int Since = since; public readonly float[] Gain = new float[3], Aim = new float[3]; public bool Leaves; }
    private readonly List<Playing> _on = [];
    private Playing? _now; private string? _scene; private int _sceneSince, _sceneEnd; private float _sceneGain, _duck = 1; private bool _sceneLeaves;
    private int _restUntil;

    /// <summary>The piece that plays now, or null.</summary>
    public string? Name => _now?.Piece.Name;
    /// <summary>Whether a bar begins in this tick, also when nothing plays.</summary>
    public bool Bar { get; private set; }

    public void Reset() { _on.Clear(); (_now, _scene, _sceneGain, _duck, _restUntil) = (null, null, 0, 1, 0); }

    /// <summary>Let the music end with this bar and stay away for some ticks.</summary>
    public void Rest(int clock, int ticks) => _restUntil = clock + ticks;

    /// <summary>Step back at once for a sound that matters more, and come back within a second.</summary>
    public void Hush(float to) => _duck = Min(_duck, to);

    /// <param name="want">The piece that fits this moment, or null for silence.</param>
    /// <param name="fight">From 0, nobody near, over .5, eyes on the knight, to 1, blows.</param>
    /// <param name="need">From 0 to 1, how close the fight is to its end.</param>
    /// <param name="spoken">Somebody speaks, so the music steps back.</param>
    public void Tick(int clock, string? want, float fight, float need, bool spoken, in Showing show)
    {
        if (clock < _restUntil || _scene != null && !_sceneLeaves || show.Scene != null && Takes.Get("scene_" + show.Scene) != null) want = null;
        if (want != null && !Pieces.ContainsKey(want)) want = null;
        int at = _now == null ? 0 : (clock - _now.Since) % _now.Piece.Length; Bar = _now == null || at % _now.Piece.Bar == 0;
        if (Bar && want != Name)
        {
            if (_now != null) _now.Leaves = true;
            _now = null; if (want != null) { _on.RemoveAll(p => p.Piece.Name == want); _on.Add(_now = new(Pieces[want], clock)); }
        }
        if (_now != null && Bar) Aim(_now, fight, need);
        for (int i = _on.Count - 1; i >= 0; i--)
        {
            var p = _on[i]; bool young = clock - p.Since < 2; float gone = 0;
            for (int k = 0; k < 3; k++) { float aim = p.Leaves ? 0 : p.Aim[k], step = aim > p.Gain[k] ? 1f / 14 : p.Leaves ? 1f / p.Piece.Fade : 1f / 130; p.Gain[k] = young ? aim : p.Gain[k] + Math.Clamp(aim - p.Gain[k], -step, step); gone += p.Gain[k]; }
            if (p.Leaves && gone <= 0) _on.RemoveAt(i);
        }
        Scene(clock, show);
        _duck += ((spoken ? .34f : 1) - _duck) * (spoken ? .09f : .025f);
    }

    // The first layer always plays. The second is the fight and the third is the edge of it.
    private static void Aim(Playing p, float fight, float need)
    {
        bool boss = p.Piece.Name is "duel" or "courteous" or "house" or "burning";
        p.Aim[0] = boss ? 1 : fight > .75f ? .8f : 1; p.Aim[1] = boss ? fight > .3f || p.Aim[1] > 0 ? 1 : .0f : fight > .75f ? 1 : fight > .3f ? .5f : 0; p.Aim[2] = need > .45f ? 1 : need > .3f ? p.Aim[2] : 0;
    }

    // The cue of a cutscene is one long recording. It may ring on when the scene is over, but not when the player skipped it.
    private void Scene(int clock, in Showing show)
    {
        if (show.Scene != null && show.Scene != _scene && Takes.Get("scene_" + show.Scene) is { } clip) { _scene = show.Scene; _sceneSince = clock - show.At; _sceneEnd = _sceneSince + (int)(clip.Frames * 60L / clip.Rate) - 4; (_sceneGain, _sceneLeaves) = (1, false); }
        if (_scene == null) return;
        if (show.Scene != _scene && !_sceneLeaves) { _sceneLeaves = true; }
        // The recordings fade by themselves in the last ten seconds, so a scene that ends early has been skipped.
        bool skipped = _sceneLeaves && _sceneEnd - clock > 11 * 60; if (skipped || show.Phase == Phase.Title) _sceneGain -= 1f / 50;
        if (clock >= _sceneEnd || _sceneGain <= 0) _scene = null;
    }

    public void Loops(int clock, AudioLoops loops)
    {
        foreach (var p in _on)
            for (int k = 0; k < 3; k++)
                if (p.Piece.Layers[k] is { } clip && loops.Count < 12)
                    // A layer that waits plays too, too soft to hear, so that it is in time when it is called.
                    loops.Add(p.Piece.Keys[k], new(clip, null, Math.Clamp(p.Gain[k] * p.Piece.Level * _duck * Level, .0002f, 1), Group: AudioGroup.Music) { StartOffset = (clock - p.Since) % p.Piece.Length / 60f });
        if (_scene != null && Takes.Get("scene_" + _scene) is { } cue) loops.Add("scene-" + _scene, new(cue, null, Math.Clamp(_sceneGain * Level * (.2f + .8f * _duck), .0002f, 1), Group: AudioGroup.Music) { StartOffset = Math.Max(0, clock - _sceneSince) / 60f });
    }

    /// <summary>How loud the score is against everything else.</summary>
    public const float Level = .82f;
}
