using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Mannequin;
using static MantisProject.Takes;

namespace MantisProject;

/// <summary>
/// The clips of the trial: takes for motion matching, and one trimmed clip per start, stop and turn for the state
/// machine. Both come from the same generator, so the trial compares how clips are chosen and not how they were made.
/// </summary>
internal sealed class Moves
{
    /// <summary>A trimmed clip. It hands over to the next state at a share of its length, as the left foot lands.</summary>
    public readonly record struct Move(string Name, float Speed, float Turn, int Foot, float Exit);

    public SkinnedModel Rig { get; }
    public MotionSource[] Takes { get; }
    public Move[] Starts { get; }
    public Move[] Turns { get; }
    public Move[] Stops { get; }

    public static readonly MotionFeatures Features = new("hips", "foot.L", "foot.R");

    public Moves(SkinnedModel rig)
    {
        var clips = new List<MotionClip>();
        var takes = new List<MotionSource>();
        MotionClip Take(string name, float seconds, int first, params Order[] orders)
        {
            var motion = Perform(seconds, first, orders);
            var clip = Cut(rig, name, motion, 0, motion.Frames.Count - 1);
            clips.Add(clip);
            return clip;
        }
        void Record(float seconds, int first, params Order[] orders) =>
            takes.Add(new(Take($"take_{takes.Count}", seconds, first, orders).Name));

        clips.Add(RootMotion.Extract(rig, new MotionClip("stand", [.. rig.Clips.First(c => c.Name == "idle").Tracks]), "root"));
        clips.Add(Loop(rig, "walk", WalkSpeed));
        clips.Add(Loop(rig, "run", RunSpeed));
        takes.AddRange([new("stand", true), new("walk", true), new("run", true)]);

        float[] angles = [0, .8f, -.8f, 1.57f, -1.57f, 2.36f, -2.36f, 3.1f, -3.1f];
        foreach (float speed in new[] { WalkSpeed, RunSpeed })
        {
            // Start toward every side with either foot and stop after a different number of steps.
            int n = 0;
            foreach (float angle in angles)
                for (int foot = 0; foot < 2; foot++, n++)
                {
                    float stop = 1.5f + .11f * (n % 8);
                    Record(stop + 1.3f, foot, new(.3f, speed, angle), new(stop, 0, angle));
                }
            // Turn at speed by every angle at several points of the stride.
            foreach (float angle in angles.AsSpan(1))
            {
                float turn = 1.1f, heading = 0;
                var orders = new List<Order> { new(.1f, speed, 0) };
                for (int i = 0; i < 4; i++, turn += 1.45f + .22f * (speed > 2 ? .7f : .9f))
                    orders.Add(new(turn, speed, heading += angle));
                Record(turn, 0, [.. orders]);
            }
            // Long curves.
            foreach (float rate in new[] { .6f, -.6f, 1.3f, -1.3f })
                Record(4, 0, [new(.1f, speed, 0), .. Enumerable.Range(0, 28).Select(i => new Order(1 + .1f * i, speed, rate * .1f * (i + 1)))]);
        }
        // Change between walking and running.
        for (int i = 0; i < 4; i++)
            Record(4.6f, i % 2, new(.1f, WalkSpeed, 0), new(1.3f + .2f * i, RunSpeed, 0), new(2.9f + .17f * i, WalkSpeed, 0));
        // Turn on the spot.
        foreach (float angle in angles.AsSpan(1)) Record(1.7f, angle > 0 ? 0 : 1, new Order(.2f, 0, angle));

        var starts = new List<Move>();
        var turns = new List<Move>();
        var stops = new List<Move>();
        foreach (var (gait, speed) in new[] { ("walk", WalkSpeed), ("run", RunSpeed) })
        {
            foreach (var (side, angle) in new[] { ("", 0), ("_left90", PI / 2), ("_right90", -PI / 2), ("_left180", 3.1f), ("_right180", -3.1f) })
            {
                starts.Add(Trim($"start_{gait}{side}", speed, angle, angle >= 0 ? 0 : 1, 0, new Order(.2f, speed, angle)));
                if (angle == 0) continue;
                for (int foot = 0; foot < 2; foot++)
                    turns.Add(Trim($"turn_{gait}{side}_{"LR"[foot]}", speed, angle, foot, speed, new Order(0, speed, angle)));
            }
            for (int foot = 0; foot < 2; foot++) stops.Add(Trim($"stop_{gait}_{"LR"[foot]}", 0, 0, foot, speed, new Order(0, 0, 0)) with { Speed = speed });
        }
        (Starts, Turns, Stops) = ([.. starts], [.. turns], [.. stops]);
        Takes = [.. takes];
        Rig = new SkinnedModel([.. rig.Parts], [.. rig.Bones], [.. rig.Clips, .. clips]);

        // Give the order as a foot lifts, and cut the clip there.
        Move Trim(string name, float speed, float angle, int foot, float before, Order order)
        {
            int from = 12;
            Performance motion;
            if (before == 0) motion = Perform(3, foot, order);
            else
            {
                var steady = new Order(.1f, before, 0);
                from = Perform(5, 0, steady).Lifts.First(l => l.Key > 150 && l.Foot == foot).Key;
                motion = Perform(from * (1 / 60f) + 3, 0, steady, order with { At = from / 60f });
            }
            int end = speed == 0 ? from + 75 : motion.Landings.First(l => l.Key >= from + 54 && l.Foot == 0).Key;
            const int Fade = 10;
            clips.Add(Cut(rig, name, motion, from, end + Fade));
            return new(name, speed, angle, foot, (end - from) / (float)(end + Fade - from));
        }
    }

    /// <summary>One whole cycle at a steady speed, from the left foot's landing to its next.</summary>
    private static MotionClip Loop(SkinnedModel rig, string name, float speed)
    {
        var motion = Perform(8, 0, new Order(.1f, speed, 0));
        int[] landings = [.. motion.Landings.Where(l => l.Foot == 0 && l.Key > 300).Select(l => l.Key)];
        return Cut(rig, name, motion, landings[0], landings[1]);
    }

    /// <summary>One state per clip. The game picks the clip for an order, and the graph fades to it.</summary>
    public AnimatorGraph Graph()
    {
        Move[] all = [.. Starts, .. Turns, .. Stops];
        var move = new BlendSpace("x", "speed", [new("stand", Vector2.Zero), new("walk", new(0, WalkSpeed)), new("run", new(0, RunSpeed))]) { MatchSpeed = true };
        return new AnimatorGraph(Rig,
            [new("x", ParameterKind.Float), new("speed", ParameterKind.Float), .. all.Select(m => new AnimatorParameter(m.Name, ParameterKind.Trigger))],
            [
                new("body", [new("move", move), .. all.Select(m => new MotionState(m.Name, new ClipMotion(m.Name)) { Loop = false })],
                [
                    .. all.Select(m => new Transition(null, m.Name, .15f, Condition.IsTrue(m.Name))),
                    .. all.Select(m => new Transition(m.Name, "move", .15f) { ExitTime = m.Exit })
                ])
            ]);
    }
}
