using Mantis.Rendering;

namespace MantisProject.Great;

/// <summary>How the loss is shown. The models themselves are made without this file.</summary>
internal static partial class Toll
{
    /// <summary>Take the parts out of the picture that are not there in this state. A skinned model puts one batch into the scene for each part, in their order.</summary>
    public static void Bare(Canvas canvas, int first, SkinnedModel model, int lost)
    {
        for (int i = model.Parts.Count - 1; i >= 0; i--) { string name = model.Parts[i].Name; if (name.Length > 4 && name[^4] == '@' && (lost < name[^3] - '0' || lost > name[^1] - '0')) canvas.Scene.Batches.RemoveAt(first + i); }
    }
}
