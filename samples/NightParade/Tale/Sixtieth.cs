using System.Numerics;
using System.Runtime.CompilerServices;
using MantisProject.Homes;
using MantisProject.Hounds;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// Why one hunts, as things that one does and sees. On the first morning the dog of the teacher has come down to you alone, with a paper on its collar: whoever unties it knows what comes in this autumn, what to do about it, and what not to do.
/// The first in Momiji who sees the dog knows it. On an evening after the second contract somebody whistles for the dog, far up on the mountain. Nobody says who.
/// Whoever does not look at the paper keeps it: it hangs there until somebody unties it. Facts: "sixty.paper", "sixty.known", "hermit.whistle".
/// </summary>
internal static class Sixtieth
{
    internal const string Paper = "Your teacher’s hand: “This is the sixtieth autumn, and a hundred come down the mountain. Learn their names, and do not come up to me.”";
    internal const string Open = "Every light down there is a place, and every road is open.";
    /// <summary>Who has known the dog longer than you have. Only the first of them says it, and only once.</summary>
    private static readonly Dictionary<string, string> Knows = new()
    {
        ["genzo"] = "“That is the old hunter’s dog,” says the smith. “Then you are the child.”",
        ["otama"] = "“I know that dog,” says Otama. “And you were this high.”",
        ["suma"] = "“That dog has eaten here before,” says Granny Suma. “So have you.”",
    };

    private sealed class Now { public int Left = -1, Since, Unties; public bool Sits; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static bool Hangs(ProjectGame w) => w.Fact("sixty.paper") == "" && w.Fact("hunt.ape") == "" && w.Fact("parade.end") == "" && w.Chapter == Chapter.Free;

    /// <summary>The first morning begins with the dog, which has run all night comes up the road and sits down before you.</summary>
    internal static void Begins(ProjectGame w)
    {
        Games.GetValue(w, _ => new()).Sits = true; var h = w.Hunter; w.Dog.Place(h.Feet + Scale(h.Ahead, 17) + Scale(Right(h.Ahead), 4), Dogs.Heel); w.Dog.Ahead = Scale(h.Ahead, -1); w.Dog.Visit(h.Feet + Scale(h.Ahead, 3.3f) + Scale(Right(h.Ahead), .35f), h.Feet); w.Dog.Manner = "arrives"; w.Cue("bell", w.Dog.Feet, .5f); w.Cue("pant", w.Dog.Feet, .8f);
    }

    internal static void Tick(ProjectGame w)
    {
        var n = Games.GetValue(w, _ => new()); var h = w.Hunter;
        if (w.Since == 1 && (w.Staged ?? Show.Stage) is { } stage && stage.StartsWith("sixtieth")) Begins(w);
        // Whoever has read it looks up, and there lies the island. Whoever walks on without it sees that all the same.
        if (w.Fact("sixty.open") == "" && w.Fact("hunt.ape") == "" && w.Here?.Id != "momiji" && (n.Left > 0 ? --n.Left == 0 : Hangs(w) && Far(h.Feet, Isle.Of("ridge").At) > 24 && w.LineTicks <= 0)) { w.Facts["sixty.open"] = "1"; w.Tell(Open, 330); }
        if (w.Fact("sixty.known") == "" && Bride.Waits(w) && w.Running == null && w.Rival == null && w.VoiceTicks <= 0 && w.LineTicks <= 60 && w.Tick % 10 == 0 && Far(w.Dog.Feet, h.Feet) < 9)
            foreach (var soul in w.Souls) if (soul.Here && Far(soul.Feet, h.Feet) < 5.5f && Knows.TryGetValue(soul.Id, out string? text)) { w.Facts["sixty.known"] = soul.Id; w.Speak(text, 330); break; }
        if (n.Sits && Far(w.Dog.Feet, h.Feet) > 6 && w.Dog.Visits) { n.Sits = false; w.Dog.Leave(); }
        Remembers(w, n); Sits(w, n);
    }

    /// <summary>It pants until your hand is near, then it lays its head to one side, and it holds still while you work at the knot.</summary>
    private static void Sits(ProjectGame w, Now n)
    {
        var dog = w.Dog; var h = w.Hunter;
        if (n.Unties > 0)
        {
            dog.Manner = "holds"; if (n.Unties is 48 or 26) w.Cue("paper", dog.Feet + new Vector3(0, .5f, 0), .3f); if (--n.Unties > 0) return;
            w.Facts["sixty.paper"] = "1"; w.Cue("paper", dog.Feet + new Vector3(0, .5f, 0), .9f); dog.Leave(); dog.Go(Dogs.Sit); n.Sits = false; w.Tell(Paper, 660); if (w.Fact("sixty.open") == "") n.Left = 720; return;
        }
        if (!n.Sits || !dog.Visits) return; var to = dog.Feet + new Vector3(0, .55f, 0) - h.Eyes; float far = Length(to); bool near = far < 2.1f && Dot(to, h.Sight) > .88f * far;
        if (dog.Manner == "arrives" && near) dog.Manner = "tilts"; else if (dog.Manner == "tilts" && far > 2.7f) dog.Manner = "arrives";
        if (dog.Manner == "arrives" && w.Tick % 84 == 40) w.Cue("pant", dog.Feet, .45f);
    }

    /// <summary>The first thing of all: why one is here hangs on the collar of the dog. Whoever walks on past it is not called back.</summary>
    internal static Goal? Next(ProjectGame w) => Hangs(w) && Games.TryGetValue(w, out var n) && n.Sits && w.Rival == null && w.Running == null && Far(w.Dog.Feet, w.Hunter.Feet) < 22
        ? new("sixty.paper", "[look] Untie the paper from the dog’s collar", w.Dog.Motion.Point(DogBody.Tag)) { Near = true, Plain = "Go close to the dog, look at the paper on its collar and press [look]" } : null;

    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!Hangs(w) || Games.TryGetValue(w, out var now) && now.Unties > 0 || w.Rival != null || w.Running != null || w.Dog.Mood is Dogs.Away || Far(w.Dog.Feet, w.Hunter.Feet) > 3) yield break;
        yield return new("sixty.paper", w.Dog.Motion.Point(DogBody.Tag), "Untie the paper from its collar", g =>
        {
            Games.GetValue(g, _ => new()).Unties = 62; if (!g.Dog.Visits) g.Dog.Visit(g.Dog.Feet, g.Hunter.Feet);
        }) { Reach = 3.1f };
    }

    /// <summary>On an evening after the second contract somebody whistles on the mountain, and it is not for you. The dog sits down and answers.</summary>
    private static void Remembers(ProjectGame w, Now n)
    {
        var from = Ground.On(Isle.Of("hermit").At, 3); if (n.Since > 0 && ++n.Since is var t) { if (t == 200) w.Dog.Sing(250); if (t == 620) w.Cue("whistle-far", from, .7f); if (t > 700) n.Since = 0; }
        if (w.Tick % 30 != 0 || w.Chapter != Chapter.Free || w.Running != null || w.Rival != null || w.VoiceTicks > 0 || w.LineTicks > 0 || w.Fact("hermit.whistle") != "" || w.Fact("seen.hermit") != "" || w.Fact("hunt.home") != "none" || w.Fact("hunt.mill") is not ("killed" or "bound" or "settled")) return;
        if (w.Hour is < 19.2f and > 3.5f || w.Dog.Mood != Dogs.Heel || Far(w.Dog.Feet, w.Hunter.Feet) > 12) return; n.Since = 1; w.Facts["hermit.whistle"] = "1"; w.Cue("whistle-far", from, 1);
        w.Tell("Far up on the mountain somebody whistles. The dog knows that whistle.", 330); Heard.Mind(w, "hermit", "My teacher’s hut.\nSomebody up there whistles for the dog.");
    }

    /// <summary>Stage "sixtieth": the first morning, with the dog.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words) => (Isle.Of("ridge").At, 1.75);

    // ---------------------------------------------------------------- the picture

    /// <summary>A strip that has been folded twice and tied into the rope with one knot. It hangs from the origin.</summary>
    private static readonly House Strip = new("sixty-paper", (m, fine, _) =>
    {
        // Two ends, one longer than the other, and the flat knot between them.
        foreach (var (wide, high, lean, seed) in ((float, float, float, int)[])[(.021f, .088f, .10f, 1), (.021f, .061f, -.34f, 2)])
        {
            float s = seed == 1 ? 1 : -1; m.Sheet(Looks.Sheet, (u, v) => { float x = (u - .5f) * wide, y = -.006f - v * high; return new(x + lean * v * high, y, s * (.004f + .010f * v * v) + .0022f * MathF.Sin(v * 9 + seed) + .0016f * MathF.Cos(u * MathF.PI)); }, 6, 16, new(0, 0, s), (u, v) => new(u * .05f + seed, v * .2f), (_, v) => new(1.02f, .97f - .05f * v, .85f, 1));
        }
        // Sixty.
        Brushed.Write(m, "六十", new(-.0050f, -.020f, .0085f), new(.0135f, 0, 0), new(.0018f, -.0175f, .002f));
        // The knot is a flat band laid round once, wider on one side.
        m.Sheet(Looks.Sheet, (u, v) => { float a = u * MathF.Tau; var (s, c) = MathF.SinCos(a); return new(c * (.0135f + .002f * v), -.004f + (v - .5f) * (.015f + .004f * c) + .003f * c, s * .0062f); }, 22, 4, Vector3.UnitZ, (u, v) => new(u * .07f, v * .02f), (u, v) => new(new Vector3(1.0f, .95f, .83f) * (.86f + .14f * MathF.Sin(v * MathF.PI)), 1), (u, v, n) => { var (s, c) = MathF.SinCos(u * MathF.Tau); return Vector3.Dot(n, new(c, 0, s)) < 0 ? -n : n; });
    }, .1f);
    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!Hangs(w) || w.Dog.Mood == Dogs.Away || !canvas.Sees(w.Dog.Feet, 1, 40)) return; var body = w.Dog.Motion; float t = canvas.Time, swing = .12f * MathF.Sin(t * 2.7f) + .05f * MathF.Sin(t * 6.1f);
        Strip.Draw(canvas, Matrix4x4.CreateScale(1.35f) * Matrix4x4.CreateRotationX(-.10f) * Matrix4x4.CreateRotationZ(swing) * Matrix4x4.CreateRotationY(-body.Place.Turn + MathF.PI) * Matrix4x4.CreateTranslation(body.Point(DogBody.Tag, canvas.Blend) + Vector3.Transform(new Vector3(0, -.014f, -.042f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, -body.Place.Turn))), moves: true);
    }
}
