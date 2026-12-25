using System.Text.Json.Nodes;

namespace MantisProject;

/// <summary>What the player chose in the menu. Light, sound and camera read it. The rules of the game never do.</summary>
internal sealed class Settings
{
    public const int Steps = 10;
    /// <summary>Volumes and look speed from 0 to <see cref="Steps"/>.</summary>
    public int Sound = 8, Music = 7, Voices = 9, Look = 5;
    /// <summary>0 is plain, 1 fine and 2 cinematic. The night piece spends its budget by it.</summary>
    public int Detail = 2;
    public bool Invert, Subtitles = true, Shake = true;
    /// <summary>Fill the screen. A browser does that by itself.</summary>
    public bool Full;
    /// <summary>Let fire, steel and the moon get brighter than white on a screen that shows HDR.</summary>
    public bool Hdr;
    /// <summary>
    /// How edges lose their steps. 0 averages several pictures, which also calms thin lines and mist. 1 blends along the edges of one
    /// picture, which stays crisper in motion and costs less. 2 leaves them alone.
    /// </summary>
    public int Edges;

    /// <summary>Half to twice the normal turning speed, evenly spread over the steps.</summary>
    public double LookSpeed => Math.Pow(2, (Look - 5) / 4d);

    public JsonObject Write() => new()
    {
        ["sound"] = Sound, ["music"] = Music, ["voices"] = Voices, ["look"] = Look, ["detail"] = Detail, ["invert"] = Invert, ["subtitles"] = Subtitles, ["shake"] = Shake, ["full"] = Full, ["hdr"] = Hdr, ["edges"] = Edges
    };

    public void Read(JsonObject? data)
    {
        if (data == null) return;
        int Number(string key, int now, int most) => data[key] is JsonValue v && v.TryGetValue(out int n) ? Math.Clamp(n, 0, most) : now;
        bool Flag(string key, bool now) => data[key] is JsonValue v && v.TryGetValue(out bool b) ? b : now;
        (Sound, Music, Voices, Look, Detail) = (Number("sound", Sound, Steps), Number("music", Music, Steps), Number("voices", Voices, Steps), Number("look", Look, Steps), Number("detail", Detail, 2));
        (Invert, Subtitles, Shake, Full, Hdr, Edges) = (Flag("invert", Invert), Flag("subtitles", Subtitles), Flag("shake", Shake), Flag("full", Full), Flag("hdr", Hdr), Number("edges", Edges, 2));
    }
}
