namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The drowned temple and its choir. Coast; the fight is Great's. Stages: temple:see, down (the water runs off), out (before the bell), sit (in the empty place), sing (the end of the song), sung, awake.</summary>
    private static readonly Site Temple = new("temple")
    {
        Solids = Coast.Sunken.Solids, Dig = Coast.Sunken.Dig, Open = Coast.Sunken.Open, Bare = Coast.Sunken.Bare, Tick = w => Coast.Choir.Of(w).Tick(w), Forget = w => Coast.Choir.Of(w).Reset(), Handles = Coast.Choir.Handles, Draw = (canvas, w) => { Coast.Choir.Of(w).Draw(canvas, w); Great.TheLid.Rests(canvas, w); }, Lid = Coast.Choir.Closed, Stage = Coast.Choir.Stage,
        Parts = () => [.. Coast.Sunken.Pieces.Select(piece => (Action)(() => { while (piece.Ahead()) { } })), .. Coast.Robe.Ahead, .. Great.HanzakiLook.Parts(), .. Great.TheLid.Parts()],
    };
}
