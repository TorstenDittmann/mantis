using System.Numerics;
using Mantis.Core;
using MantisProject.Coast;
using MantisProject.Folk;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// What people do with their hands once a contract is over, each heard in the moment in which one sees it: the mallet on the new boards of the pier, the pot
/// on the beach, the hoe beside the grave in Tokowa, and the door that Kume shuts before it is dark.
/// </summary>
internal sealed class Hands
{
    public readonly List<(string Cue, Vector3 At, float Strength)> Now = []; private SeededRandom _dice = new(97, 1); private float _turn = -1, _door = -1;

    public void Reset() { Now.Clear(); _dice = new(97, 1); (_turn, _door) = (-1, -1); }

    public void Tick(ProjectGame w)
    {
        Now.Clear(); if (w.Rival != null) return;
        // Three strokes, and the third one is the lightest, because the hand feels after it whether the board lies even.
        if (Far(w.Hunter.Feet, Supper.Works(0, 0)) < 130 && Neighbours.Of(w).Nails(w) && Supper.Strikes(w.Tick) is var stroke and >= 0) Now.Add(("mallet", Supper.Works(.30f, 0) + new Vector3(0, .1f, 0), (stroke == 2 ? .62f : 1) * _dice.Range(.85f, 1)));
        if (Far(w.Hunter.Feet, EarlyDoorAt) > 110) { (_turn, _door) = (-1, -1); return; }
        // The iron is in the earth a little after the middle of every stroke. The recording draws it out again by itself.
        float turn = Answers.Digs(w) ? Answers.Turn(w, 0) % 1 : -1; if (turn >= .61f && _turn is >= 0 and < .61f) Now.Add(("hoe", Answers.Digger + Answers.Into * .8f, _dice.Range(.75f, 1))); _turn = turn;
        // In the morning the same seconds run down, and the same three of them open it.
        float door = White.Tokowa.Where(w, "kume").Shuts; bool opens = w.Hour < 12; float from = White.EarlyDoor.From, until = White.EarlyDoor.Until;
        if (_door >= 0 && door >= 0 && !opens && _door < from && door >= from) Now.Add(("door-shuts", EarlyDoorAt, 1)); if (_door >= 0 && door >= 0 && opens && _door > until && door <= until) Now.Add(("door-opens", EarlyDoorAt, 1)); _door = door;
    }

    private static Vector3 EarlyDoorAt => White.EarlyDoor.Before + new Vector3(0, 1.1f, 0) - White.EarlyDoor.Out * .5f;

    public void Loops(ProjectGame w, Action<string, Vector3, float, float, float> at)
    {
        if (Far(w.Hunter.Feet, Supper.Fire) > 60 || Supper.Burns(w, Neighbours.Of(w)) is not (> .02f and var burns)) return;
        at("camp", Supper.Fire + new Vector3(0, .2f, 0), .75f * burns, 2, 34); if (burns > .5f) at("bed_pot", Supper.Fire + new Vector3(0, .5f, 0), .55f, 1.3f, 14);
    }
}
