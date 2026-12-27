using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// The bride's litter broke on the mountain. Once the ape is dealt with, it stands whole beside the roads, and nobody is at its poles. Whoever gets in is carried to a place that they
/// know: four pairs of feet go beside the bars, and there is nobody above them. The way takes as many hours as on foot. One sees the first steps and the last ones.
/// Facts: "empty.rides" counts, and "seen.ID" of a place says whether it can be named.
/// </summary>
internal static class EmptyLitter
{
    /// <summary>Beside the road, at the way out of a place where nobody stands.</summary>
    private static readonly (string Id, Vector2 At, Vector2 Along)[] Stops = [("momiji", new(-332.3f, -243.5f), new(.54f, .84f)), ("monastery", new(-493.2f, -148.7f), new(-.66f, .75f)), ("reeds", new(-183.9f, 347.2f), new(-.42f, .91f)), ("amagaura", new(-314.3f, 565), new(-.97f, -.24f)), ("tea", new(-801.8f, 597.2f), new(-1, .06f)),
        ("hermit", new(-821, 304), new(-.88f, -.48f)), ("tokowa", new(-1412, 590), new(-.99f, -.13f)), ("yunomori", new(-1426, -252), new(.83f, .55f)), ("gatehouse", new(-893.9f, -475), new(-1, -.06f))];
    private static string Name(int stop) => Stops[stop].Id switch { "hermit" => "your teacher's hut", "reeds" => "the reed ferry", "tea" => "the tea hut", "gatehouse" => "the shut gate", "monastery" => "the monastery", var id => Isle.Of(id).Name };
    /// <summary>It stands along the road, so that it can set off at once.</summary>
    private static readonly Lazy<(Vector3 At, Vector3 Along)[]> Places = new(() => [.. Stops.Select(s => (Ground.On(new(s.At.X, 0, s.At.Y)), Unit(new(s.Along.X, 0, s.Along.Y))))]);

    /// <summary>The bearers lift, walk out of sight of everybody, walk in the dark, come into the light again, and put it down.</summary>
    private const int Lifts = 60, Goes = 258, Shuts = 170, Dark = 260, Light = 600, Down = 780, Out = 840; private const float High = .40f, Walks = 1.55f;
    private sealed class Now { public int Here = -1, To = -1, Asked, Heard, T = -1; public Vector3 At, Was, Along = new(0, 0, 1), Stood; public float Up, UpWas, Hours; public bool Sits; public readonly object[] Feet = [new(), new(), new(), new()]; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    private static bool Stands(ProjectGame w) => w.Chapter == Chapter.Free && w.Fact("hunt.ape") != "" && w.Running == null && w.Rival == null;
    /// <summary>The land stays free where it stands and where it sets off and comes in, six metres each way.</summary>
    private static bool Within(Vector3 p, float wide, float far) { foreach (var (_, at, along) in Stops) { float x = p.X - at.X, z = p.Z - at.Y, s = x * along.X + z * along.Y, a = x * along.Y - z * along.X; if (MathF.Abs(s) < far && MathF.Abs(a) < wide) return true; } return false; }
    internal static bool Open(Vector3 p) => Within(p, 3, 8);
    internal static bool Bare(Vector3 p) => Within(p, 1.1f, 6.4f);

    private static List<int> Known(ProjectGame w, int here)
    {
        var known = Enumerable.Range(0, Stops.Length).Where(i => i != here && w.Fact("seen." + Stops[i].Id) != "").ToList();
        // First the one that is nearest to what one is about to do.
        if (known.Count > 1 && Tale.Goals.Current(w)?.At is { } goal) { int near = known.MinBy(i => Far(Places.Value[i].At, goal)); known.Remove(near); known.Insert(0, near); } return known;
    }

    internal static void Tick(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter; (n.Was, n.UpWas) = (n.At, n.Up);
        if (!n.Sits)
        {
            n.Here = -1; if (!Stands(w)) return; var all = Places.Value; for (int i = 0; i < all.Length; i++) if (Far(all[i].At, h.Feet) < 90 && w.Fact("seen." + Stops[i].Id) != "") n.Here = i; if (n.Here < 0) return;
            (n.At, n.Along) = all[n.Here]; (n.Was, n.Up, n.UpWas) = (n.At, 0, 0); var off = Flat(h.Feet - n.At); float far = Length(off); if (far is > .01f and < 1.15f && h.Feet.Y < n.At.Y + 1.5f && !h.Seated) h.Feet = Ground.Walk(h.Feet, Scale(off, (1.15f - far) / far), .3f);
            if (w.Since > 20 && w.Fact("empty.stage") is { Length: > 0 } what) { w.Facts.Remove("empty.stage"); Sits(w); if (what != "sit") { Sets(w, n, 3); (n.T, n.Up) = what == "ride" ? (Lifts, High) : (Dark, High); } }
            return;
        }
        if (w.Chapter != Chapter.Free || w.Rival != null && n.T < 0) { Rises(w, n); return; }
        if (n.T < 0) { n.Heard++; h.Feet = h.FeetBefore = n.At + new Vector3(0, .20f, 0); return; }
        n.T++; int t = n.T; bool goes = t is > Lifts and < Goes || t is > Light - 60 and < Down - 90;
        if (t == 2) w.Cue("litter-up", h.Eyes, .8f); if (t < Lifts + 1) n.Up = High * Easing.Smooth(t / (float)Lifts);
        if (goes) { float speed = Walks * Math.Clamp((t < Goes ? t - Lifts : Down - 90 - t) / 40f, 0, 1); n.At = Ground.On(n.At + Scale(n.Along, speed / 60)); }
        if (t > Lifts && t < Down - 60 && t % 17 == 0) w.Cue("carry", n.At + Scale(Right(n.Along), t / 17 % 2 == 0 ? .6f : -.6f), t is > Dark and < Light ? .30f : .45f);
        if (t > Lifts && t % 131 == 0) w.Cue("pole", h.Eyes, .5f);
        // Nobody walks there. In mud and in snow one can count them.
        if (goes) for (int i = 0; i < 4; i++) Prints.Of(w).Treads(w, n.Feet[i], Mark.Sandal, n.At + Scale(n.Along, (i < 2 ? 1.25f : -1.25f) + .11f * i) + Scale(Right(n.Along), i % 2 == 0 ? .24f : -.24f), .8f, .62f);
        if (t > Dark && t <= Light - 60) w.Hour = (w.Hour + n.Hours / (Light - 60 - Dark)) % 24;
        if (t == Dark + 1)
        {
            var (at, along) = Places.Value[n.To]; var from = n.At; if (Dot(along, Flat(at - from)) < 0) along = Scale(along, -1); n.Along = along; n.Here = n.To; n.At = n.Was = Ground.On(at - Scale(along, Comes)); h.Yaw = h.YawBefore = MathF.Atan2(-along.X, -along.Z); h.Pitch = 0;
            if (w.Dog.Lent == null && w.Dog.Rides == null && w.Dog.Mood is Dogs.Heel or Dogs.Sit or Dogs.Lead or Dogs.Point) { w.Dog.Leave(); w.Dog.Place(n.At - Scale(along, 3), Dogs.Heel); }
        }
        if (t == Dark + 80) { int rides = int.TryParse(w.Fact("empty.rides"), out int r) ? r : 0; w.Tell(Lines[rides % Lines.Length], 260); w.Facts["empty.rides"] = (rides + 1).ToString(); }
        if (t > Down - 60) n.Up = High * (1 - Easing.Smooth((t - Down + 60) / 60f)); if (t == Down) w.Cue("litter-down", h.Eyes - new Vector3(0, .8f, 0), .8f);
        float sway = t is > Lifts and < Down - 60 ? .016f * SinCos(t * .185f).Sin : 0; h.Feet = n.At + new Vector3(0, .20f + n.Up + sway, 0); if (t == Dark + 1) h.FeetBefore = h.Feet; if (t >= Out) Rises(w, n);
    }
    /// <summary>How far it still walks in the light at the other end, in metres. It is what <see cref="Walks"/> gives between the two moments, so that it stops where it stands.</summary>
    private static readonly float Comes = Enumerable.Range(Light - 59, Down - 90 - (Light - 59)).Sum(t => Walks * Math.Clamp((Down - 90 - t) / 40f, 0, 1) / 60);
    private static readonly string[] Lines =
    [
        "Four pairs of sandals. You count them twice.", "One of them hums. It is what they sing at weddings here.", "Somebody stumbles. Nobody says that they are sorry.", "It smells of wet straw and of rice wine.", "They change shoulders. For a moment the whole litter holds its breath.",
        "“Is she heavy?” asks somebody in front. “Not this one,” says somebody behind you.", "Your dog runs beside it. He keeps to one side only.",
    ];

    private static void Rises(ProjectGame w, Now n)
    {
        var h = w.Hunter; bool rode = n.T >= 0; n.Sits = false; n.T = -1; h.Seated = false; h.Low = 1.02f;
        // The road is where one gets out.
        if (rode) { var side = Right(n.Along); var road = Isle.RoadOff(n.At.X + side.X * 2, n.At.Z + side.Z * 2) < Isle.RoadOff(n.At.X - side.X * 2, n.At.Z - side.Z * 2) ? side : Scale(side, -1); h.Feet = h.FeetBefore = Ground.On(n.At + Scale(road, 1.7f)); } else h.Feet = h.FeetBefore = n.Stood; w.Cue("cloth", h.Eyes, .5f);
    }

    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n.Sits || n.Here < 0 || !Stands(w) || w.Hunter.Seated || Far(w.Hunter.Feet, n.At) > 5 || Known(w, n.Here).Count == 0) yield break;
        yield return new("empty.sit", n.At + new Vector3(0, .9f, 0), "Get into the empty litter", Sits) { Reach = 2.6f };
    }
    private static void Sits(ProjectGame g)
    {
        var m = Of(g); var h = g.Hunter; (m.Sits, m.T, m.Asked, m.Heard, m.Stood) = (true, -1, 0, 0, h.Feet); h.Seated = true; h.Low = .62f; h.Feet = h.FeetBefore = m.At + new Vector3(0, .20f, 0); h.Face(m.At + Scale(m.Along, 8) + new Vector3(0, 1, 0)); g.Cue("cloth", h.Eyes, .8f);
        if (g.Fact("empty.rides") == "") g.Tell("It broke on the mountain. Here not one bar is missing. Nobody is at the poles, and it leans a little, as if somebody held it.", 330);
    }

    /// <summary>For the test players, who know what a person would do: where it stands, if it stands near and would save them half a kilometre or more on the way to a goal.</summary>
    internal static Vector3? Toward(ProjectGame w, Vector3 goal)
    {
        var n = Of(w); if (n.Sits || n.Here < 0 || !Stands(w) || Far(w.Hunter.Feet, n.At) > 45) return null; var known = Known(w, n.Here);
        return known.Count > 0 && known.Min(i => Far(Places.Value[i].At, goal)) + 500 < Far(w.Hunter.Feet, goal) ? n.At : null;
    }
    /// <summary>Whether it names the place that lies nearest to the goal.</summary>
    internal static bool Names(ProjectGame w, Vector3 goal) { var n = Of(w); var known = Known(w, n.Here); return known.Count > 0 && known[n.Asked % known.Count] == known.MinBy(i => Far(Places.Value[i].At, goal)); }

    internal static bool Asks(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Sits && n.T < 0;
    internal static (string Do, string Then)[]? Choices(ProjectGame w)
    {
        if (!Asks(w)) return null; var n = Of(w); var known = Known(w, n.Here); if (known.Count == 0) return [("[charm] Get out", "")]; string to = $"[look] “To {Name(known[n.Asked % known.Count])}.”"; return known.Count > 1 ? [(to, ""), ("[scroll] Somewhere else", ""), ("[charm] Get out", "")] : [(to, ""), ("[charm] Get out", "")];
    }
    internal static bool Hands(ProjectGame w, Mantis.Game.PlayerCommand input)
    {
        if (!Games.TryGetValue(w, out var n) || !n.Sits) return false; if (n.T >= 0) return true; if (n.Heard < 30) return true; var known = Known(w, n.Here);
        if ((input.Pressed & Mantis.Game.PlayerButtons.Use) != 0 || known.Count == 0) { Rises(w, n); return true; } if ((input.Pressed & (Mantis.Game.PlayerButtons.Reload | Mantis.Game.PlayerButtons.Inventory)) != 0) { n.Asked++; return true; }
        if ((input.Pressed & Mantis.Game.PlayerButtons.Interact) != 0) Sets(w, n, known[n.Asked % known.Count]); return true;
    }
    private static void Sets(ProjectGame w, Now n, int to)
    {
        n.To = to; n.T = 0; var way = Flat(Places.Value[to].At - n.At); if (Dot(way, n.Along) < 0) n.Along = Scale(n.Along, -1);
        // As long as somebody needs who runs there: roads are a third longer than the line, and an hour has 150 seconds.
        n.Hours = Length(way) * 1.33f / 4.4f / 150;
    }

    internal static float Lid(ProjectGame w, float blend)
    {
        if (!Games.TryGetValue(w, out var n) || n.T < 0) return 0; float t = n.T - 1 + blend; return Easing.Smooth((t - Shuts) / (Dark - Shuts - 12f)) * (1 - Easing.Smooth((t - Light) / 90f));
    }

    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n) || !n.Sits && (n.Here < 0 || !Stands(w))) return; var at = canvas.Between(n.Was, n.At); if (!canvas.Sees(at, 3, 160)) return;
        float up = float.Lerp(n.UpWas, n.Up, canvas.Blend), t = n.T < 0 ? 0 : n.T - 1 + canvas.Blend, held = up / High, roll = held * .022f * MathF.Sin(t * .0925f) + (1 - held) * .035f, nod = held * .014f * MathF.Sin(t * .185f + 1);
        Litter.Stand(canvas, Matrix4x4.CreateRotationZ(nod) * Matrix4x4.CreateRotationX(roll) * Matrix4x4.CreateRotationY(MathF.Atan2(-n.Along.Z, n.Along.X)) * Matrix4x4.CreateTranslation(at + new Vector3(0, up + held * .016f * MathF.Sin(t * .185f), 0)));
        // A small lamp hangs at the front pole. It is never lit by anybody.
        float hour = w.Hour, dark = Math.Clamp(MathF.Max(6.6f - hour, hour - 17.4f) * 1.5f, 0, 1); var lamp = at + n.Along * 1.55f + new Vector3(0, 1.62f + up, 0); Afar.Lantern.Draw(canvas, Matrix4x4.CreateScale(.42f) * Matrix4x4.CreateRotationZ(held * .10f * MathF.Sin(t * .185f)) * Matrix4x4.CreateTranslation(lamp), RenderPass.Color, n.T >= 0, 200, .3f + 1.5f * dark);
        if (dark > 0) canvas.Lights.Add(LocalLight.Point(lamp - new Vector3(0, .25f, 0), new Vector3(1, .50f, .22f) * (1.1f * dark), 6, false));
    }

    /// <summary>"empty:momiji" stands before it, "empty:sit" inside, "empty:ride" and "empty:come" on the way to Amagaura.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        w.Facts["hunt.ape"] = "settled"; foreach (var (id, _, _) in Stops) w.Facts["seen." + id] = "1"; string what = words.Length > 1 ? words[1] : "momiji"; int i = Math.Max(0, Array.FindIndex(Stops, s => s.Id == what)); var (at, along) = Places.Value[i];
        if (what is "sit" or "ride" or "come") { w.Facts["empty.stage"] = what; return (at + Scale(Right(along), 1.7f), Math.Atan2(-along.X, -along.Z)); }
        var from = Ground.On(at + Scale(Right(along), 3.6f) - Scale(along, 3.2f)); return (from, Math.Atan2(from.X - at.X, from.Z - at.Z));
    }
}
