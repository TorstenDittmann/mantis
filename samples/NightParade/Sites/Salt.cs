namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The salt pans, two sisters and one row of stones. Coast. Stages: salt:day, word (Suga has given you one), bowls (before the stone), one or two (afterwards).</summary>
    private static readonly Site Salt = new("salt")
    {
        Parts = Coast.SaltYard.Parts, Solids = Coast.SaltYard.Solids, Tick = w => Coast.Salt.Of(w).Tick(w), Forget = w => Coast.Salt.Of(w).Reset(), Handles = Coast.Salt.Handles, Mouth = Coast.Salt.Mouth, Draw = (canvas, w) => Coast.Salt.Of(w).Draw(canvas, w),
        Stage = (w, words) =>
        {
            if (words[1] is "one" or "two") w.Facts["salt"] = words[1]; if (words[1] == "word") w.Facts["salt.word"] = "suga";
            return (words[1] == "bowls" ? Coast.SaltYard.On(.35f, 0, -4.35f) : Coast.SaltYard.On(-1.2f, 0, 7.4f), Math.Atan2(Coast.SaltYard.Ahead.X, Coast.SaltYard.Ahead.Z));
        },
    };
}
