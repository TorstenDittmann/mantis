using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// Where one waits on the coast. The sea, the rain and the sisters keep their own hours, and an hour is two and a half minutes: whoever has to wait for one sits down, closes the eyes, and opens them when it has come.
/// What there is to wait for is in <see cref="Steps"/>. In the own boat one can do it wherever it lies still.
/// </summary>
internal static class Tarry
{
    internal enum Seat { Pier, Salt, Reeds, Umbrellas }
    private sealed class Now { public int Since = -1, Opens; public float Lid, LidWas, Passed; public Func<bool>? Comes; public Vector3 Stood; public bool Boat; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; internal static void Forget(ProjectGame w) => Games.Remove(w);
    private const int Closes = 70, Opening = 60; private const float Pace = .05f, Most = 72;

    /// <summary>Where one sits, how high the eyes are, and where they look.</summary>
    private static (Vector3 At, float Low, Vector3 To) Place(Seat seat) => seat switch
    {
        Seat.Pier => (Amagaura.On(.9f, .1f, -.55f), .80f, Amagaura.On(-3, 0, 60)),
        Seat.Salt => (SaltYard.Feet(2.6f, -5.9f), .62f, SaltYard.On(0, .6f, SaltYard.Stone.Z)),
        Seat.Reeds => (Landings.West.On(Landings.Roof.X + .26f, Landings.West.Low(Landings.Roof.X + .3f, Landings.Roof.Z - .35f), Landings.Roof.Z - .35f), 1.12f, Landings.West.On(-7, .9f, 8)),
        _ => (Workshop.Feet(-3.7f, -2.2f), .66f, Workshop.On(-.5f, .9f, 4)),
    };
    /// <summary>Where the hands find the seat: in the boat it is where one stands.</summary>
    internal static Vector3 At(ProjectGame w, Seat seat) => seat == Seat.Pier && Mine.Of(w).Aboard ? w.Hunter.Feet : Place(seat).At;
    /// <summary>Whether the eyes are quite shut, so that things may change that nobody is to see changing.</summary>
    public static bool Shut(ProjectGame w) => Games.TryGetValue(w, out var n) && n.LidWas >= 1;
    public static float Lid(ProjectGame w, float blend) => Games.TryGetValue(w, out var n) ? Easing.Smooth(float.Lerp(n.LidWas, n.Lid, blend)) : 0;
    /// <summary>It may end in the middle of anything: a fight, a story, or another game.</summary>
    private static bool Free(ProjectGame w) => w.Chapter == Chapter.Free && w.Running == null && w.Rival == null && !w.Foes.Any(f => f.Here && Far(f.Feet, w.Hunter.Feet) < 40);

    internal static void Tick(ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n)) return; n.LidWas = n.Lid; if (n.Since < 0) { n.Lid = MathF.Max(0, n.Lid - 1 / (float)Opening); return; }
        var h = w.Hunter; n.Since++; if (!Free(w)) { Up(w, n); return; } h.Seated = true;
        if (n.Opens == 0)
        {
            if (h.Wants && n.Since > 30 && n.Lid < 1) { Up(w, n); return; }
            n.Lid = MathF.Min(1, MathF.Max(0, (n.Since - 24) / (float)(Closes - 24))); if (n.LidWas < 1) return;
            // The longer it takes, the faster it goes: even three days are over in five seconds of darkness.
            for (int i = (int)(n.Passed / 6); i >= 0; i--) { if (n.Comes!() || n.Passed >= Most) { n.Opens = 1; return; } w.Hour = (w.Hour + Pace) % 24; n.Passed += Pace; } return;
        }
        n.Lid = MathF.Max(0, 1 - ++n.Opens / (float)Opening); if (n.Opens > Opening + 20 || h.Wants && n.Opens > Opening) Up(w, n);
    }
    private static void Up(ProjectGame w, Now n) { var h = w.Hunter; n.Since = -1; h.Seated = false; h.Low = 1.02f; if (!n.Boat) h.Feet = h.FeetBefore = n.Stood; w.Dog.Leave(); }

    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!Free(w) || w.Hunter.Seated || Games.TryGetValue(w, out var is_) && is_.Since >= 0) yield break; string? last = null; var boat = Mine.Of(w); if (boat.Aboard && (boat.Busy(w) || MathF.Abs(boat.Speed) > 1.2f || Cave.Of(w).Lies)) yield break;
        foreach (string id in Steps.All)
        {
            if (Steps.Waits(w, id) is not { } wait || wait.Say == last || Far(At(w, wait.Seat), w.Hunter.Feet) > 4 || boat.Aboard && wait.Seat != Seat.Pier) continue; last = wait.Say;
            yield return new("tarry." + id, At(w, wait.Seat) + new Vector3(0, .35f, 0), wait.Say, g =>
            {
                var n = Games.GetValue(g, _ => new()); var h = g.Hunter; (n.Since, n.Opens, n.Passed, n.Comes, n.Stood, n.Boat) = (0, 0, 0, wait.Comes, h.Feet, boat.Aboard); var (at, low, to) = Place(wait.Seat); h.Seated = true; h.Low = n.Boat ? .80f : low; if (!n.Boat) { h.Feet = h.FeetBefore = at; h.Face(to); } g.Cue("cloth", h.Feet, .5f);
            }) { Reach = 2.8f };
        }
    }
}
