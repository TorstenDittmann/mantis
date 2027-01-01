using MantisProject.Tale;

namespace MantisProject.Sounds;

/// <summary>
/// The line on top of the picture changes while one looks at something else. So one string is plucked when there is something new to do, two when a step
/// is done and the next one stands there, and one that is damped by the hand when the line says it more plainly after a minute. Never in a fight, never
/// over a voice, and with a pause in between: when many small things follow each other one hears the first. Whoever has turned the mark off hears none of it.
/// </summary>
internal sealed class Asked
{
    public string? Now { get; private set; } private const int Done = 1200, New = 2100; private readonly Queue<string> _said = []; private string _id = "", _run = "", _next = ""; private int _since, _late, _taken; private bool _plain, _first;

    /// <summary>A contract is taken. That has its own sound, and the line that follows from it needs none.</summary>
    internal void Taken() => (_taken, _since) = (600, 0);

    public void Reset() { _said.Clear(); (Now, _id, _run, _next, _since, _late, _plain, _first, _taken) = (null, "", "", "", New, 0, false, true, 0); }

    public void Tick(ProjectGame w)
    {
        Now = null; _since++; if (_taken > 0) { _taken--; if (_next == "goal-new") _next = ""; } var goal = Goals.Shown ? Goals.Current(w) : null; if (goal == null) return; string run = w.Running?.Id ?? "";
        if (goal.Id != _id)
        {
            // Within a contract the next line means that the last one is done.
            if (!_first) (_next, _late) = (run != "" && run == _run ? "goal-done" : "goal-new", 0); (_id, _run, _plain, _first) = (goal.Id, run, false, false);
        }
        else if (!_plain && Goals.Stands(w) > 60 * 60) { _plain = true; if (_next == "") (_next, _late) = ("goal-plain", 0); }
        if (_next == "") return; if (_next != "goal-plain" && _said.Contains(_id)) { _next = ""; return; }
        // What comes too late is not said any more: the line has been read by then.
        if (w.Rival != null || ++_late > 420) { _next = ""; return; } if (w.VoiceTicks > 0 || w.Reading || w.Choosing || w.StreetQuiet || _late < 45 || _since < (_next == "goal-new" ? New : Done)) return;
        _said.Enqueue(_id); if (_said.Count > 6) _said.Dequeue(); (Now, _next, _since) = (_next, "", 0);
    }
}
