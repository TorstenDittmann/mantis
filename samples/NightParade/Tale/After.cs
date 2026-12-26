using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Tale;

using Kind = Parade.Kind;
using Walker = Parade.Walker;

/// <summary>
/// The island after the last night. No ending is called the good one, and nobody counts them. One only finds what is different.
/// Whoever has led them until it was light finds a town that noticed nothing, two bowls in the hut that somebody has drunk from, and on the ridge somebody who sits on the ground before the bench. One may sit down as well.
/// Each seventh evening somebody has to go ahead of them again, see <see cref="Due"/>.
/// Facts: "after.cut" when the last stroke has been cut again, "parade.end" as in <see cref="Front"/>, "after.days" how many nights have gone by since then, "after.sat" when one has sat there, "after.gone" when that place is empty again.
/// </summary>
internal static class After
{
    /// <summary>How the last night has ended, or nothing as long as it has not.</summary>
    internal static string How(ProjectGame w) => w.Running is Parade ? "" : w.Fact("parade.end");
    internal static bool Led(ProjectGame w) => How(w) == "led";
    /// <summary>The first day behind it, until somebody has slept.</summary>
    internal static bool First(ProjectGame w) => How(w) != "" && w.Fact("after.days") == "";

    private sealed class Now { public float Hour = -1; public bool Sits; public int Since, Sleeps; public Vector3 Stood; public Walker One = new(Kind.Person, 0, 0, 90, "front/one"); }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    // ---------------------------------------------------------------- each seventh evening

    private static int Days(ProjectGame w) => int.TryParse(w.Fact("after.days"), out int days) ? days : 0;
    /// <summary>Whoever took the lantern has it. On the seventh evening the last stroke is gone from the post, the lights on the mountain stand still, and they wait until somebody goes ahead of them. Nobody has to: they wait at the doors as well.</summary>
    internal static bool Due(ProjectGame w) => Led(w) && Days(w) >= 7;
    internal static bool Cut(ProjectGame w) => w.Fact("after.cut") != "";
    internal static void Cuts(ProjectGame w) { w.Facts["after.cut"] = "1"; w.Tell("Sixty.", 260); }
    /// <summary>One evening on, whether they come past the hut now.</summary>
    internal static bool Comes(ProjectGame w) => Due(w) && Cut(w) && Eve.Since(w) > 420 && w.Hour is >= 19 or < 2.5f && Far(w.Hunter.Feet, Island.Isle.Of("hermit").At) < 60;
    /// <summary>They begin again behind whoever carries the light. It is the same way, and a little shorter. Whoever has gone the whole of it has seven days, and whoever has not hears them again.</summary>
    internal static void Gone(ProjectGame w) { w.Facts.Remove("after.cut"); w.Facts.Remove("after.days"); Games.GetValue(w, _ => new()).Hour = -1; }
    private static void Weekly(ProjectGame w)
    {
        if (w.Running != null || !Cut(w)) return;
        if (w.Fact("after.cut") == "2") { w.Facts["after.cut"] = "1"; return; }
        if (Comes(w) && w.Rival == null) { w.Facts.Remove("hunt.parade"); w.Facts["rest.parade"] = "front"; }
    }
    /// <summary>What people say as long as nobody has gone.</summary>
    private static string? Waits(ProjectGame w, string id) => id switch
    {
        "kichi" => "“They stand still,” says Kichi. “All of them. They are looking down here.”",
        "oyuki" => "“Somebody stood before my door until it was light,” says Oyuki. “I did not ask who.”",
        "suma" => "“Eight bowls were not enough,” says Granny Suma.",
        "jinbei" => "“I have nailed it shut,” says Jinbei. “From inside. Now I cannot get out either.”",
        _ => null
    };

    // ---------------------------------------------------------------- the ridge

    private static (Vector3 At, Vector3 Ahead) Place => Ridge.Before(-.30f);
    private static (Vector3 At, Vector3 Ahead) Beside => Ridge.Before(.62f);
    private static bool Waits(ProjectGame w) => Led(w) && w.Fact("after.gone") == "" && w.Hour is > 6 and < 20;

    internal static void Tick(ProjectGame w)
    {
        if (How(w) == "") return; Weekly(w); var n = Games.GetValue(w, _ => new()); var h = w.Hunter;
        if (n.Hour >= 0 && w.Hour < n.Hour - 1) { w.Facts["after.days"] = (int.TryParse(w.Fact("after.days"), out int days) ? days + 1 : 1).ToString(); if (w.Fact("after.sat") != "") w.Facts["after.gone"] = "1"; } n.Hour = w.Hour; if (w.Fact("after.sat") == "studio") { w.Facts.Remove("after.sat"); Sit(w); }
        if (n.Sits)
        {
            n.Since++; if (n.Since == 200) w.Dog.Visit(Ground.On(Mix(Place.At, Beside.At, .5f) + Scale(Place.Ahead, .75f)), Place.At + Scale(Place.Ahead, 9)); if (n.Since > 420 && w.Dog.Goes is { } at && Far(at, w.Dog.Feet) < .5f) w.Dog.Naps = true;
            // A long time ago somebody has forgotten how to do this. It comes back by itself.
            if (n.Since > 900) { if (n.Sleeps++ == 0) w.Cue("sigh", Place.At + new Vector3(0, .8f, 0), .35f); w.Facts["after.sat"] = "1"; }
            if (h.Wants && n.Since > 40 || w.Chapter != Chapter.Free || w.Rival != null) { n.Sits = false; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = n.Stood; w.Dog.Naps = false; w.Dog.Leave(); }
        }
        else if (w.Fact("after.sat") != "") { n.Sleeps = Math.Max(n.Sleeps, 400); if (w.Fact("after.gone") == "" && Far(h.Feet, Place.At) > 26 && Dot(Flat(Place.At - h.Feet), h.Ahead) < 0) w.Facts["after.gone"] = "1"; }
    }

    private static void Sit(ProjectGame w) { var h = w.Hunter; var n = Games.GetValue(w, _ => new()); var (at, ahead) = Beside; (n.Sits, n.Since, n.Stood) = (true, 0, h.Feet); h.Seated = true; h.Low = .62f; h.Feet = h.FeetBefore = at; h.Face(at + Scale(ahead, 12) + new Vector3(0, 1.4f, 0)); w.Cue("cloth", at, .5f); }
    /// <summary>Whether one sits there, and whether somebody has fallen asleep.</summary>
    internal static (bool Sits, bool Sleeps) Now_(ProjectGame w) => Games.TryGetValue(w, out var n) ? (n.Sits, n.Sleeps > 0) : default;

    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!Waits(w) || Games.GetValue(w, _ => new()) is not { Sits: false } n || Far(w.Hunter.Feet, Beside.At) > 2.4f) yield break; var at = Beside.At;
        yield return new("after.sit", at + new Vector3(0, .35f, 0), "Sit down", Sit) { Reach = 2.4f };
    }

    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        if (First(w) && How(w) == "town") Doors.Washed(w, canvas); if (!First(w) && How(w) == "town") Doors.Dries(w, canvas);
        // Whoever gave the lantern away has gone on, and has left one thing on the road.
        if (How(w) == "dark" && w.Fact("parade.hat").Split(',') is [var x, var z]) { var at = new Vector3(float.Parse(x, System.Globalization.CultureInfo.InvariantCulture), 0, float.Parse(z, System.Globalization.CultureInfo.InvariantCulture)); at = Ground.On(at); if (canvas.Sees(at, 1, 60)) Reading.Lies(canvas, at); }
        if (!Waits(w) || !canvas.Sees(Place.At, 2, 130)) return; var n = Games.GetValue(w, _ => new()); var a = n.One; (a.Feet, a.Ahead) = Place; a.Before = a.Feet; Reading.One(canvas, a, true, false, Mantis.Core.Easing.Smooth(Math.Clamp(n.Sleeps / 260f, 0, 1)));
    }

    // ---------------------------------------------------------------- what they say

    /// <summary>The day after. They have slept, and that is all the thanks.</summary>
    internal static string? Says(ProjectGame w, string id) => Own(w, id) ?? Roof(w, id) ?? (How(w) is "" or "led" ? Echo.Says(w, id) : null);
    /// <summary>He carries past the hut on the mountain and sees the roof. That it could be a home, one has to think oneself.</summary>
    private static string? Roof(ProjectGame w, string id) => id != "jinbei" || !Homes.Own.Yours(w) ? null
        : w.Fact("own.done") != "" ? w.Hour < 13 ? "“I went past your hut,” says Jinbei. “There was smoke, so I did not knock.”" : null
        : w.Fact("own.straw") == "" && Homes.Own.Roof(w) == 0 ? "“It rains into your hut in three places,” says Jinbei. “There is straw at the board, for thirty mon.”" : null;
    private static string? Own(ProjectGame w, string id) => How(w) == "" ? Eve.Says(w, id) : Due(w) ? Waits(w, id) : How(w) == "dark" ? Quiet.Says(w, id) : !First(w) ? Shoes.Says(w, id) : How(w) == "town" ? Fed(w, id) : !Led(w) ? null : id switch
    {
        "oyuki" => "“I forgot to shut the door,” says Oyuki. “It was a quiet night.”",
        "suma" => "“A quiet night,” says Granny Suma. “At my age one notices that.”",
        "otama" => "“You smell of lamp oil,” says Otama. “Eat something.”",
        "tadasuke" => "“A quiet night,” says the headman. “What would one pay you for?”",
        "chiyo" => "“I slept,” says Chiyo. “I did not even turn over.”",
        "kichi" => "“I stayed awake,” says Kichi. “For nothing!”",
        "jinbei" => "“A quiet night,” says Jinbei. “One could have carried something.”",
        "genzo" => "“Quiet,” says the smith. “That is bad for trade.”",
        "shichi" => "“A quiet night,” says Shichi. “Nobody wanted tea.”",
        "miller" => "“It was quiet,” says the miller. He listens for a while. “It still is.”",
        "suzu" => "“There were none last night,” says Suzu. “I counted twice.”",
        _ => null,
    };

    /// <summary>Whoever is still there has heard them eat.</summary>
    private static string? Fed(ProjectGame w, string id) => id switch
    {
        "suma" => "“Eight bowls,” says Granny Suma. “This time they came.”",
        "otama" => "“Somebody has washed my bowl,” says Otama. “It was never this clean.”",
        "tadasuke" => "“They bowed to me,” says the headman. “I did not know which of us had to begin.”",
        "chiyo" => "“One of them had no shoes,” says Chiyo. “I have put some out.”",
        "kichi" => "“It only has one foot,” says Kichi. “And it was still the fastest!”",
        "jinbei" => "“I held it from inside,” says Jinbei. “Who held it from outside?”",
        "genzo" => "“It leaned on my door,” says the smith. “Politely, but it leaned.”",
        "oyuki" => "“I knew two of them,” says Oyuki.",
        _ => null,
    };

    /// <summary>Whoever went along in the row comes home at noon, and for once with the face ahead.</summary>
    internal static bool Turned(ProjectGame w) => First(w) && Led(w) && w.Fact("sakubei.led") != "";
    internal const string Behind = "“They are behind me now,” says Sakubei. “It is easier on the neck.”";
}
