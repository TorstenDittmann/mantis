using System.Numerics;
using Mantis.Game;

namespace MantisProject.Sounds;

/// <summary>
/// People at a table who talk until somebody notices something. Whoever leads the scene says in every tick where they are and how many still talk.
/// The one who sleeps goes on snoring, because he has seen nothing. That is what one hears of the silence.
/// </summary>
internal sealed class Crowd
{
    private float _left, _right; private int _asked = 99; private (Vector3 Left, Vector3 Right, Vector3? Sleeper, float A, float B) _now;

    public void Reset() => (_left, _right, _asked, Held, _spoke) = (0, 0, 99, 0, false);

    /// <summary>From 0 to 1: how much the night outside holds its breath with them, after the last one has fallen silent.</summary>
    public float Held { get; private set; }
    private bool _spoke; private int _quiet;

    /// <summary>Say it once in every tick, as long as they sit there. Of each side, how many of its people still talk, from 0 to 1.</summary>
    public void Talk(Vector3 left, float leftTalks, Vector3 right, float rightTalks, Vector3? sleeper = null) { if (_asked > 90) (_left, _right) = (leftTalks, rightTalks); _now = (left, right, sleeper, leftTalks, rightTalks); _asked = 0; }

    public void Tick(ProjectGame w)
    {
        bool here = ++_asked < 3; if (_left + _right > .03f) (_spoke, _quiet) = (true, 0); else _quiet++;
        // Seven seconds in which the wind and the birds are not there either. Then they come back, because somebody has to begin.
        Held += Math.Clamp((here && _spoke && _quiet < 430 && Vector3.Distance(w.Hunter.Feet, _now.Left) < 16 ? .8f : 0) - Held, -.004f, .04f);
        if (!here) { (_left, _right) = (MathF.Max(0, _left - .01f), MathF.Max(0, _right - .01f)); return; }
        // Somebody falls silent in the middle of a word. Nobody begins again so quickly.
        float Go(float now, float want) => now + Math.Clamp(want - now, -.045f, .006f);
        float was = _left + _right; (_left, _right) = (Go(_left, _now.A), Go(_right, _now.B));
        // The last one puts the cup down, too loudly.
        if (was > .03f && _left + _right <= .03f) w.Cue("cup", _now.A > _now.B ? _now.Left : _now.Right, 1);
    }

    public void Loops(ProjectGame w, AudioLoops loops, Rooms rooms)
    {
        if (_asked > 60) return;
        void One(string name, Vector3 at, float volume)
        {
            if (volume < .004f || Takes.Get(name) is not { } clip) return; float wall = rooms.Between(w, at);
            // Paper keeps the words and lets the voices through.
            loops.Add(name, new(clip, at, volume, 4.5f, 90, AudioGroup.Ambience) { DistanceLowPass = 1500, Occlusion = wall, LowPass = wall > 0 ? 1100 : 20000 });
        }
        // Three who talk are not much quieter than six. One alone is.
        One("wake_left", _now.Left, .9f * MathF.Sqrt(_left)); One("wake_right", _now.Right, .9f * MathF.Sqrt(_right)); if (_now.Sleeper is { } bed && _asked < 3) One("wake_snore", bed, .55f);
    }
}
