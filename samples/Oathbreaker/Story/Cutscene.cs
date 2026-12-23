using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// One cutscene: its cues, its shots, what is said and written over it, and where everyone stands. Data only. The
/// <see cref="Tale"/> plays it. Everything is a function of the tick, so a skip ends exactly where watching does.
/// </summary>
internal sealed class Cutscene(string name, int length, params TimelineCue[] cues)
{
    public string Name { get; } = name;
    public Timeline Timeline { get; } = new(length, [.. cues.OrderBy(c => c.Tick)]);
    public required TimelineShots Shots { get; init; }
    public TimelineTrack<Line> Speech { get; init; } = new();
    public TimelineTrack<Card> Cards { get; init; } = new();
    /// <summary>How black the picture is, from 0 to 1.</summary>
    public TimelineCurve<float> Black { get; init; } = TimelineCurve.Of(new TimelineKey<float>(0, 0));
    /// <summary>Where the focus of the lens lies in metres and how far it opens, or null for a deep picture.</summary>
    public Func<double, (float Distance, float Aperture)>? Focus { get; init; }
    /// <summary>Lamps that only this scene has, as on a film set. They bring out what stands in the dark.</summary>
    public Func<double, LocalLight[]>? Lamps { get; init; }
    /// <summary>Place everyone at a tick: marks, intents and poses.</summary>
    public Action<Stagehand, int>? Play { get; init; }
    /// <summary>What must be true when it is over, seen or skipped.</summary>
    public Action<Stagehand>? End { get; init; }
    /// <summary>Bars above and below, as in a cinema.</summary>
    public bool Bars { get; init; } = true;

    public static TimelineShot Still(int start, Vector3 eye, Vector3 target, float degrees, float roll = 0) => TimelineShot.Still(start, Lens(eye, target, degrees, roll));
    /// <summary>One move of the camera from the start of the shot to its end, on rails.</summary>
    public static TimelineShot Rail(int start, int end, CameraPose from, CameraPose to, CameraEase ease = CameraEase.Smooth) => TimelineShot.Move(start, new(start, from, ease), new(end, to));
    public static CameraPose Lens(Vector3 eye, Vector3 target, float degrees, float roll = 0) => new(eye, target, degrees * MathF.PI / 180, roll);

    /// <summary>Lines that follow each other from a tick on, with a breath between them.</summary>
    public static TimelineTrack<Line> Say(params (int Start, string Id)[] lines) =>
        new([.. lines.Select(l => new TimelineClip<Line>(Script.Lines[l.Id], l.Start, Script.Lines[l.Id].Length) { FadeIn = 8, FadeOut = 14 })]);
}

/// <summary>Words written over the picture: a large line and a small one below it.</summary>
internal sealed record Card(string Large, string? Small = null, bool Low = false);

/// <summary>Moves the bodies of the game in a cutscene.</summary>
internal sealed class Stagehand(World world)
{
    public World World { get; } = world;
    public Fighter Hero => World.Hero;
    public Fighter? Find(string id) => World.Foes.FirstOrDefault(f => f.Id == id);

    /// <summary>Walk to a mark at a pace, or at a share of it, and turn to a point there. The gait is the body's own.</summary>
    public void Walk(Fighter? who, Vector3 mark, Pace pace = Pace.Walk, Vector3? face = null, float share = 1)
    {
        if (who == null) return;
        var way = new Vector2(mark.X - who.Feet.X, mark.Z - who.Feet.Z); float left = way.Length();
        World.Directions[who] = left < .08f ? new(Face: face) : new(way / left * Math.Min(share, left / .5f), pace, face);
    }
    public void Stand(Fighter? who, Vector3? face = null) { if (who != null) World.Directions[who] = new(Face: face); }
    public void Put(Fighter? who, Vector3 mark, float yaw) => who?.Place(mark, yaw);
    /// <summary>Carry the fallen stones away between a mark and the camera that looks at it.</summary>
    public void Room(Vector3 mark, Vector3 eye, float reach = .8f) => World.Level.Places.OfType<Inside>().FirstOrDefault()?.Ruin.Room(World, mark, eye, reach);
    /// <summary>Let the morning burn somebody, from blackened to nothing between two ticks.</summary>
    public void Burn(Fighter? who, float from, float to, float tick) { if (who != null) who.Ash = .30f + .70f * Math.Clamp((tick - from) / (to - from), 0, 1); }
    /// <summary>Show a gesture at a tick of its own, over the body's stance by a weight.</summary>
    public void Do(Fighter? who, Gesture gesture, float tick, float weight = 1) { if (who != null) who.Acting = weight <= 0 ? null : gesture.At(who.Kind, Math.Clamp(tick, 0, gesture.Move.Length), weight); }
    public static float Ease(float from, float to, float tick) => Turn.Smooth(from, to, tick);
}
