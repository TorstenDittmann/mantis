using System.Numerics;
using System.Runtime.CompilerServices;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Folk;

/// <summary>
/// What goes on in the street of Momiji by day whether anybody watches or not. Sada and her neighbour stand there and talk, and stop when one comes near. The mother fetches water from the upper end of the channel,
/// changes hands on the way, and her small daughter is always some steps ahead of her, until a stranger stands there.
/// They come and go only while nobody is close enough to see it. The rest of the game reads nothing of them.
/// </summary>
internal static class Lane
{
    private const float Full = .74f, Empty = 1.12f, Runs = 2.9f, Leg = 8.5f;
    /// <summary>The way with the water, from the trunk out of which it comes to her door. In the measures of <see cref="Momiji.On"/>.</summary>
    private static readonly Vector2[] Way = [new(13.2f, -1.55f), new(15.5f, -.75f), new(24, -.55f), new(34, -.35f), new(41.2f, .55f)];
    private static readonly Vector2 One = new(27.9f, 1.62f), Other = new(26.9f, 1.18f);

    // What they say to each other. One hears it from some houses away, and it stops when one comes near.
    private static readonly (bool First, string Text)[] Talk =
    [
        (true, "“He came home from the mill at noon. The wheel does not turn. Every day he says that it is the summer.”"), (false, "“Three weeks now. My father always said, never build at a pond.”"),
        (true, "“And the girl, the small one, says good evening to the water. I heard it with my own ears.”"), (false, "“Nobody says anything to him. Somebody has to.”"), (true, "“You could. I cannot, I still owe them for the flour.”"),
        (false, "“Perhaps it rains. If it rains it is over in two days.”"), (true, "“Forty mon, they want for the one from the road. Forty!”"), (false, "“For that I would hold the bride’s lamp myself.”")
    ];
    private static readonly int[] Ends = MakeEnds();
    private static int[] MakeEnds() { var to = new int[Talk.Length]; float all = 0; for (int i = 0; i < to.Length; i++) { all += Mien.Long(Talk[i].Text) + .9f; to[i] = (int)(all * 60); } return to; }

    private enum Does { Nothing, Fills, Walks, Rests, Empties }
    private sealed class Now
    {
        public bool Chats, Fetches, Known; public int Said, Hushed, Since, Ticks, Turns; public float S, Before, Left, Aside, AsideBefore; public Does Her; public bool Loaded = true, RightHand = true;
        public Vector3 Child, ChildBefore, ChildAhead = Vector3.UnitZ; public bool Hides; public int Waits;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public static void Forget(ProjectGame w) => Games.Remove(w);

    private static Vector3 On(Vector2 p) => Momiji.On(p.X, p.Y);
    private static readonly float[] Along = MakeAlong();
    private static float[] MakeAlong() { var to = new float[Way.Length]; for (int i = 1; i < to.Length; i++) { var d = Way[i] - Way[i - 1]; to[i] = to[i - 1] + MathF.Sqrt(d.X * d.X + d.Y * d.Y); } return to; }
    private static Vector2 At(float s) { s = Math.Clamp(s, 0, Along[^1]); int i = 1; while (i < Along.Length - 1 && Along[i] < s) i++; float t = (s - Along[i - 1]) / (Along[i] - Along[i - 1]); return Way[i - 1] + (Way[i] - Way[i - 1]) * t; }
    private static Vector3 Ahead(float s, bool down) { var d = On(At(s + .6f)) - On(At(s - .6f)); return Unit(Flat(down ? d : Scale(d, -1))); }

    private static Vector3 Beside(Vector3 line, Vector3 ahead, float aside) => aside == 0 ? line : Ground.On(line + Scale(Right(ahead), aside));
    internal static bool Free(ProjectGame w) => w.Chapter == Chapter.Free && w.Running is not (Tale.Wake or Tale.Homecoming) && w.Fact("parade.end") == "";
    internal static bool Staged => Show.Stage is { } stage && (stage.StartsWith("street", StringComparison.Ordinal) || stage.StartsWith("beach", StringComparison.Ordinal) || stage.StartsWith("snowed", StringComparison.Ordinal));

    public static void Tick(ProjectGame w)
    {
        var n = Of(w); var hunter = w.Hunter.Feet; float far = Far(hunter, On(One)); if (!n.Known || far > 95 || Staged && w.Tick < 5)
        {
            n.Known = true; n.Chats = Free(w) && w.Hour is > 7.6f and < 11.3f or > 13.2f and < 15.4f && Free(w); bool was = n.Fetches; n.Fetches = (Free(w) && w.Hour is > 6.4f and < 10.4f or > 12.4f and < 15.8f && Free(w)) && !Waded.Fears(w) && !Pasted.Fears(w); n.Chats &= !Pasted.Fears(w);
            if (n.Fetches && !was) { n.S = n.Before = Along[^1] * .35f; n.Her = Does.Walks; n.Loaded = true; n.Left = Staged ? 1.6f : Leg; n.Child = n.ChildBefore = On(At(n.S + 5)); }
        }
        if (far > 110) return;
        if (n.Chats)
        {
            // At five metres they have seen you, and have never said anything. They only go on when you are well past.
            float near = Staged && w.Tick < 200 && Show.Stage!.Contains("stop") ? 99 : Far(hunter, On(One)); if (near < 5.2f) { if (n.Hushed == 0) { n.Since = 0; n.Said = Ends[Line(n)] % Ends[^1]; } n.Hushed = 150; } else if (n.Hushed > 0 && near > 7) n.Hushed--; n.Since++; if (n.Hushed == 0) n.Said = (n.Said + 1) % Ends[^1];
        }
        if (n.Fetches) Fetch(w, n);
    }

    private static void Fetch(ProjectGame w, Now n)
    {
        n.Before = n.S; n.AsideBefore = n.Aside; n.Ticks++; float way = n.Loaded ? 1 : -1; var ahead = Ahead(n.S, n.Loaded); var line = On(At(n.S)); var her = Beside(line, ahead, n.Aside); var off = Flat(w.Hunter.Feet - her); bool stands = Far(w.Hunter.Feet, her) < .75f && Dot(off, ahead) > 0;
        // Whoever stands in her way is walked round, on the side where there is more room, and never into the channel.
        var there = Flat(w.Hunter.Feet - line); float before = Dot(there, ahead), across = Dot(there, Right(ahead)), aside = n.Her == Does.Walks && before is > -.8f and < 3.4f && MathF.Abs(across) < 1.05f ? (across > 0 ? across - 1.10f : across + 1.10f) : 0; n.Aside += Math.Clamp(aside - n.Aside, -.62f / 60, .62f / 60);
        switch (n.Her)
        {
            case Does.Walks:
                if (stands) break; float step = (n.Loaded ? Full : Empty) / 60; n.S += way * step; n.Left -= step;
                if (n.Loaded && n.S >= Along[^1]) { n.S = Along[^1]; Go(Does.Empties); } else if (!n.Loaded && n.S <= 0) { n.S = 0; Go(Does.Fills); } else if (n.Loaded && n.Left <= 0) Go(Does.Rests); break;
            // The bucket goes down, she breathes, and takes it up again with the other hand.
            case Does.Rests: if (n.Ticks == 150) n.RightHand = !n.RightHand; if (n.Ticks > 330) { n.Left = Leg; Go(Does.Walks); } break;
            case Does.Fills: if (n.Ticks > 420) { n.Loaded = true; n.Left = Leg * .7f; n.Turns++; Go(Does.Walks); } break;
            case Does.Empties: if (n.Ticks > 360) { n.Loaded = false; Go(Does.Walks); } break;
        }
        void Go(Does what) { n.Her = what; n.Ticks = 0; }

        // The small one is ahead, waits where there is something to see, and comes back when it takes too long. A stranger sends her behind her mother.
        n.ChildBefore = n.Child; bool afraid = Far(w.Hunter.Feet, n.Child) < 3.4f || n.Hides && Far(w.Hunter.Feet, her) < 6; n.Hides = afraid; var right = Right(ahead);
        var goal = afraid ? her - Scale(Unit(off), .50f) : On(At(n.S + way * (n.Her == Does.Walks ? 6.5f + (n.Turns * 37 + (int)(n.S / 9)) % 3 : 1.4f))) + Scale(right, ((int)(n.S / 7) % 2 == 0 ? 1 : -1) * .9f); goal = Ground.On(goal);
        float left = Far(goal, n.Child); if (n.Waits > 0 && !afraid) { n.Waits--; if (left > 7.5f) n.Waits = 0; } else if (left > (afraid ? .08f : .25f)) { var to = Unit(Flat(goal - n.Child)); float quick = MathF.Min((left > 1.6f ? Runs : 1.2f) / 60, left); n.Child = Ground.On(n.Child + Scale(to, quick)); n.ChildAhead = to; if (!afraid && left - quick <= .3f) n.Waits = 150 + (n.Turns * 61 + (int)(n.S * 5)) % 170; }
    }

    private static readonly House Bucket = new("street-bucket", (m, _, _) => Things.Tub(m, .135f, .235f, true, .80f), 1), Dry = new("street-bucket-dry", (m, _, _) => Things.Tub(m, .135f, .235f, true), 1);
    private const float Grip = .310f;

    public static IEnumerable<Action> Parts() => People.Ahead(("sada", default, false), ("gonta", default, false), ("wife", default, false), ("mei", default, false));

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var n = Of(w); if (n.Chats) Chat(canvas, n); if (!n.Fetches) return;
        float s = float.Lerp(n.Before, n.S, canvas.Blend); var feet = Beside(On(At(s)), Ahead(s, n.Loaded), float.Lerp(n.AsideBefore, n.Aside, canvas.Blend)); if (!canvas.Sees(feet, 3, 120)) return; var ahead = Ahead(s, n.Loaded); bool near = Vector3.Distance(canvas.Eye, feet) < 5; float t = (n.Ticks + canvas.Blend) / 60;
        // How far the bucket is lifted, and how much of a rest there is.
        float up = n.Her switch { Does.Walks => 1, Does.Rests => 1 - Smooth(t / .9f) + Smooth((t - 4.6f) / .9f), Does.Fills => 1 - Smooth((t - .4f) / 1.1f) + Smooth((t - 5.6f) / 1.2f), Does.Empties => 1 - .55f * Smooth((t - .6f) / .8f) * Smooth((3.6f - t) / .8f), _ => 1 }, rest = n.Her == Does.Rests ? Smooth((t - .9f) / .7f) * Smooth((4.5f - t) / .7f) : 0;
        float weighs = n.Her is Does.Walks or Does.Rests ? n.Loaded ? 1 : .12f : .5f; bool right = n.RightHand; if (n.Her == Does.Fills) ahead = Unit(Flat(On(new(13.2f, -2.42f)) - feet));
        People.Draw(canvas, new("wife/street", feet, ahead, near && n.Her != Does.Fills ? canvas.Eye : null, Speed: n.Her == Does.Walks && n.S != n.Before ? n.Loaded ? Full : Empty : 0, Holds: true, Treads: n.Loaded ? .85f : 1, Stance: body => Heavy(body, right, up, weighs, rest, canvas.Time)));
        var hand = People.Hand("wife/street", !right); if (hand.Y > -500)
        {
            // It hangs from the hand and swings a little against the step, and stands level on the ground.
            var side = Unit(Flat(Vector3.Cross(ahead, Vector3.UnitY))); float swings = n.Her == Does.Walks ? .05f * MathF.Sin(canvas.Time * 5.6f) : 0; var at = hand - new Vector3(0, Grip + .055f, 0); // On the ground it stands before her, and either hand can take it.
            at = Vector3.Lerp(at, Ground.On(feet + ahead * .45f), Smooth((.45f - up) / .40f)); at.Y = MathF.Max(at.Y, Ground.On(at).Y);
            (n.Loaded && !(n.Her == Does.Empties && t > 2) ? Bucket : Dry).Draw(canvas, Matrix4x4.CreateTranslation(0, -Grip, 0) * Matrix4x4.CreateRotationX(swings) * Matrix4x4.CreateRotationZ(n.Her == Does.Empties ? -1.1f * Smooth((t - 1.2f) / .7f) * Smooth((3.2f - t) / .6f) : 0) * Matrix4x4.CreateTranslation(0, Grip, 0) * Matrix4x4.CreateRotationY(MathF.Atan2(ahead.X, ahead.Z)) * Matrix4x4.CreateTranslation(at), moves: true);
        }
        if (Marked.Plays(w) || Waded.Has(w)) return; // Her daughter hunts at the gate, or is at the water.
        var child = canvas.Between(n.ChildBefore, n.Child); float goes = Far(n.ChildBefore, n.Child) * 60; bool stays = goes < .05f; var mother = feet + new Vector3(0, 1.25f, 0);
        // Standing still she turns round to see where everybody is, and bounces.
        var faces = n.Hides && stays ? Unit(Flat(canvas.Eye - child)) : stays ? Unit(Flat(feet - child)) : n.ChildAhead; float hop = stays && !n.Hides && n.Waits > 40 ? MathF.Max(0, MathF.Sin(canvas.Time * 9)) * .045f * (MathF.Sin(canvas.Time * .9f) > .2f ? 1 : 0) : 0;
        People.Draw(canvas, new("mei/street", child + new Vector3(0, hop, 0), faces, n.Hides ? canvas.Eye : mother, Speed: goes, Lean: n.Hides ? .16f : 0, Stance: n.Hides && stays ? b => b.Arm(true, new(.09f, 1.00f, .24f), new(-.2f, .5f, .85f), new(-.9f, 0, -.1f), .8f) : null));
    }

    private static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    /// <summary>One arm is pulled straight, the body leans away from it, and the other arm stands off to keep the balance. In a rest the hand goes to the small of the back.</summary>
    private static void Heavy(Stance s, bool right, float up, float weighs, float rest, float time)
    {
        float m = right ? -1 : 1, low = (1 - up) * (1 - rest), breath = MathF.Sin(time * 3.4f); s.Hips(new(-m * .018f * weighs, -.33f * low, -.17f * low), 0, .30f * low, m * .05f * weighs * up).Bend("spine", 0, .56f * low - .10f * rest, m * .10f * weighs * up).Bend("chest", 0, .40f * low + .03f * breath * rest, m * .07f * weighs * up);
        if (low > .02f && rest < .9f) s.Leg(true, new(.075f, .06f, .03f), new(.15f, 0, 1), new(.12f, 0, 1)).Leg(false, new(-.075f, .06f, -.02f), new(-.15f, 0, 1), new(-.12f, 0, 1));
        var shoulder = s.At(right ? "arm.R" : "arm.L"); var holds = Vector3.Lerp(new(m * .225f, shoulder.Y - .52f, .035f), new(0, Grip + .075f, .45f), Smooth(low * 1.15f));
        s.Part(1 - rest, b => b.Arm(!right, holds, new(m * -.05f, -1, .10f), new(-m, 0, .05f), 1, new(m * .4f, -.3f, -1)));
        // The free hand: out to the side, on the knee while she bends, and in the back while she breathes.
        var free = Vector3.Lerp(new(-m * .30f, .90f + .015f * breath, .02f), new(-m * .11f, .60f, .20f), low); s.Arm(right, free, Vector3.Lerp(new(-m * .45f, -.85f, .15f), new(0, -.6f, .8f), low), Vector3.Lerp(new(m * .3f, -.4f, -.6f), new(0, -.8f, -.6f), low), .15f);
        if (rest > 0) s.Part(rest, b => { b.Arm(right, new(-m * .075f, .915f, -.120f), new(m * .55f, -.60f, -.10f), new(0, 0, 1), .15f, new(-m, -.2f, -.6f)); b.Arm(!right, new(m * .155f, .74f, .05f), new(m * .1f, -1, .15f), new(-m, 0, .1f), .2f); });
    }

    private static int Line(Now n) { int i = 0; while (Ends[i] <= n.Said) i++; return i; }
    /// <summary>What is being said now, and by which mouth. Whoever breaks off begins later with the next sentence.</summary>
    internal static (string Text, Vector3 Mouth)? Says(ProjectGame w)
    {
        var n = Of(w); if (!n.Chats || n.Hushed > 0 || Far(w.Hunter.Feet, On(One)) > 60) return null; int i = Line(n); float since = (n.Said - (i == 0 ? 0 : Ends[i - 1])) / 60f - .35f; var (one, text) = Talk[i];
        return since >= 0 && since < Mien.Long(text) ? (text, On(one ? One : Other) + new Vector3(0, one ? 1.30f : 1.36f, 0)) : null;
    }

    private static void Chat(Canvas canvas, Now n)
    {
        Vector3 a = On(One), b = On(Other); if (!canvas.Sees(a, 3, 90)) return; var across = Unit(Flat(b - a)); var open = Unit(Flat(canvas.Between(a, a) - Momiji.On(27.4f, 3.2f)));
        int i = 0; while (Ends[i] <= n.Said) i++; float since = (n.Said + (n.Hushed == 0 ? canvas.Blend : 0) - (i == 0 ? 0 : Ends[i - 1])) / 60 - .35f, hushed = n.Hushed == 0 ? 0 : (n.Since + canvas.Blend) / 60; var (first, text) = Talk[i];
        foreach (bool one in (bool[])[true, false])
        {
            string id = one ? "sada/street" : "gonta/street"; var feet = one ? a : b; var to = one ? across : Scale(across, -1); var face = (one ? b : a) + new Vector3(0, one ? 1.36f : 1.30f, 0); bool says = first == one && hushed == 0;
            // He looks at you at once. She looks first at him, then at you, and then at something on the ground.
            Vector3? look = hushed == 0 ? face : one ? hushed < .5f ? face : hushed < 4.5f ? canvas.Eye : a + open * 1.2f : hushed < .25f ? face : hushed < 6 ? canvas.Eye : a + new Vector3(0, 2.4f, 0) + open * 6;
            People.Draw(canvas, new(id, feet, Unit(to + Scale(open, .55f)), look, Says: says ? text : null, Since: says ? since : 0, Lean: hushed == 0 ? one ? .05f : -.05f : 0, Bow: hushed == 0 ? .05f : hushed is > .6f and < 1.5f ? .14f * MathF.Sin((hushed - .6f) / .9f * MathF.PI) : 0, Hears: hushed == 0 && !says));
        }
    }

    /// <summary>street:chat, street:stop where they notice you, street:water, street:child, each with an hour behind it.</summary>
    public static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        string what = words.Length > 1 ? words[1] : "chat"; var at = what == "child" ? On(new(39, -2.2f)) : what == "stop" ? On(new(30.2f, -.9f)) : what == "chat" ? On(new(33.5f, -.6f)) : On(new(29, 1.0f)); var to = (what is "chat" or "stop" ? On(One) : On(At(9))) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }
}
