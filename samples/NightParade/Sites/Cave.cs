namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The cave of the diving women in the west bank of the bay, which only a boat reaches, at low water. Stages: cave:mouth, cave:way, cave:hall and cave:shut.</summary>
    private static readonly Site Cave = new("cave") { At = () => Coast.Cave.Mouth, Ahead = 500, Parts = Coast.CavePicture.Parts, Handles = Coast.Cave.Handles, Lid = Coast.Cave.Lid, Stage = Coast.Cave.Stage };
}
