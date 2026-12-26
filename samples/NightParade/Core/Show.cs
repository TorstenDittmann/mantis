using System.Globalization;
using System.Numerics;

namespace MantisProject;

/// <summary>
/// The studio, for pictures of one thing or one place. NIGHT_STAGE chooses it, and a shipped game never sets it:
/// "litter" begins with the hunt for the ape instead of the open island, "place:momiji@18.5" stands on a place at an hour, "at:-300,-250,90@6" stands anywhere and looks that many degrees from north, with an eel in the sleeve if ":eel" follows, with facts if ":smithy.end=fire+smithy.later=1" follows and with frozen hands after ":cold",
/// "hunt:ID:STEP" begins a step, "mikoshi:up", "mikoshi:over", "mikoshi:cut" and "mikoshi:by" meet the monk below the ridge, "beans:still", "beans:fast", "beans:runs" and "beans:by" hear somebody wash beans beside the mill road, "walker:let", "walker:bow" and "walker:chased" go down the mill road with somebody behind, "back" is the road from the pond at night, "read:LEAF" opens the scroll, and "show:NAME" or "show:NAME@11" puts one thing on a turntable. NIGHT_EYE="x,y,z:x,y,z:degrees" moves the camera.
/// </summary>
internal static class Show
{
    public static readonly string? Stage = Environment.GetEnvironmentVariable("NIGHT_STAGE");
    /// <summary>One picture is asked for, so whatever belongs into it is made at once, however long it takes. In the game nothing waits.</summary>
    public static bool Still => Stage != null || Eye != null;
    /// <summary>NIGHT_PAD=1 shows the buttons of a controller in every hint, for pictures.</summary>
    public static readonly bool Pad = Environment.GetEnvironmentVariable("NIGHT_PAD") == "1";
    /// <summary>NIGHT_MENU=controls or settings opens the title at that page, and NIGHT_LIGHT=0 to 10 sets the bar for brightness.</summary>
    public static readonly string? Menu = Environment.GetEnvironmentVariable("NIGHT_MENU");
    public static readonly int? Light = int.TryParse(Environment.GetEnvironmentVariable("NIGHT_LIGHT"), out int light) ? light : null;
    private static readonly Dictionary<string, Action<Canvas>> Things = [];

    /// <summary>Put a thing on the turntable at the point (0, 0, 0). It is asked to draw itself in every picture.</summary>
    public static void Add(string name, Action<Canvas> draw) => Things[name] = draw;
    public static Action<Canvas>? Thing => Stage?.StartsWith("show:") == true ? Things.GetValueOrDefault(Stage[5..].Split('@')[0]) ?? throw new ArgumentException($"There is no show {Stage[5..]}. Known: {string.Join(", ", Things.Keys)}") : null;

    public static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    private static Vector3 Point(string s) { var p = s.Split(','); return new(Number(p[0]), Number(p[1]), Number(p[2])); }
    public static (Vector3 Eye, Vector3 Target, float Degrees)? Eye { get; } = Environment.GetEnvironmentVariable("NIGHT_EYE")?.Split(':') is { Length: 3 } e ? (Point(e[0]), Point(e[1]), Number(e[2])) : null;

    static Show()
    {
        // One line for each piece, so that its things are known: Blade.Things.Show(), and so on.
        Folk.Likeness.Shows(); Folk.Travellers.Shows();
        Yokai.KappaShow.Add(); Yokai.LanternShow.Add(); Yokai.Geta.Add(); Tale.ParadePicture.Shows(); Yokai.LongNeckShow.Add(); Yokai.MikoshiPicture.Add(); Yokai.Drowned.Shows(); Pass.Frost.Shows(); Coast.Lend.Shows();
        Homes.Matter.Shown();
        DogShape.Shows(); Yokai.TanukiSight.Shows();
        Add("person", c => c.Person(default, new(0, 0, 1), 0, Canvas.Skin));
        Great.ApeShow.Show(); Great.SatoriLook.Show(); Blade.RankShape.Shows(); Hounds.MacaqueLook.Show();
    }
}
