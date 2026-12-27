using System.Numerics;
using Mantis.Core;
using MantisProject.Pass;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// Two old people in the hot pool of Yunomori who talk about fish and about the dead. One hears them from the road, and the closer one comes the more
/// of it one understands, until one is so close that they stop. What one wanted to know was always in the next sentence.
/// </summary>
internal sealed class Pool
{
    private const float Close = 8.5f, Far_ = 46; private const int Silence = 6 * 60;
    /// <summary>What Tokuji says, and what Toyo answers. He laughs, she does not.</summary>
    internal static readonly (string He, string She)[] Talk =
    [
        ("“It was as long as my arm, and it looked at me.”", "“You told that one last winter, and it was shorter.”"),
        ("“A trout does not look at anybody.”", "“This one has seen you without your clothes.”"),
        ("“My brother came home on the third night. He wanted his pipe.”", "“And did you give it to him?”"),
        ("“I gave him mine. His was broken.”", "“Then he will come back for the tobacco.”"),
        ("“Is the water hotter, or am I thinner?”", "“You are older. It is the same water.”"),
        ("“Last winter there were six of us in here.”", "“There were five. I counted.”"),
        ("“I laughed so much at the funeral that they sent me home.”", "“You laughed at your wedding, too.”"),
        ("“My goat would not go over the old bridge today.”", "“Then you do not go over it either.”")
    ];

    private SeededRandom _dice = new(31, 9); private int _round, _tick = 200, _quiet; private bool _here;
    /// <summary>Who speaks, what, and for how many seconds already.</summary>
    public (string Id, string Text, float Since)? Says { get; private set; }
    /// <summary>Somebody with a blade is near, and nobody has seen anything.</summary>
    public bool Hush => _quiet > 0 && Says == null;

    public void Reset() { _dice = new(31, 9); (_round, _tick, _quiet, _here) = (0, 200, 0, false); Says = null; }

    public void Tick(ProjectGame w)
    {
        float far = Far(w.Hunter.Feet, BathYard.On(BathYard.Pool.X, BathYard.Pool.Y)); _here = far < Far_ && Bathers.Here(w); if (!_here) { Says = null; return; }
        if (far < Close && !Tale.Evening.Bathes(w) || Tale.Evening.Talks(w)) _quiet = Tale.Evening.Bathes(w) ? 120 : Silence; else if (_quiet > 0) _quiet--;
        // Whoever is in the middle of a sentence ends it, a little too late.
        if (Says is { } now) { float since = now.Since + 1 / 60f; if (since < Folk.Mien.Long(now.Text)) { Says = now with { Since = since }; return; } Says = null; bool he = now.Id == "tokuji"; if (!he) _round = (_round + 1) % Talk.Length; _tick = he ? _dice.Next(28, 75) : _dice.Next(170, 620); _answer = he; }
        if (_quiet > 0 || --_tick > 0) return; string id = _answer ? "toyo" : "tokuji", text = _answer ? Talk[_round].She : Talk[_round].He; // Without him she still answers. Nobody has asked her anything.
        if (id == "tokuji" && Tale.Parting.Abroad(w)) { _answer = true; _tick = 260; return; }
        Says = (id, text, 0); w.Cue(Voices.Family(text), Bathers.Mouth(id));
    }
    private bool _answer;
}
