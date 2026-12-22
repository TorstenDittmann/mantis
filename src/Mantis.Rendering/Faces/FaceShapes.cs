namespace Mantis.Rendering;

/// <summary>
/// A face built from a rig's shapes, such as a smile from both corners of the mouth. Shapes it does not name rest at
/// their default weights.
/// </summary>
public sealed record FaceShape(params (string Morph, float Weight)[] Morphs);

/// <summary>Expressions and mouth shapes for the shape names that character tools commonly export.</summary>
public static class FaceShapes
{
    /// <summary>
    /// Smile, sad, angry, surprised, afraid, disgusted, think and blink for a rig with the 52 ARKit shapes, such as
    /// "browInnerUp" and "eyeBlinkLeft".
    /// </summary>
    public static IReadOnlyDictionary<string, FaceShape> ArKitExpressions { get; } = new Dictionary<string, FaceShape>
    {
        ["smile"] = new([.. Both("mouthSmile", .75f), .. Both("cheekSquint", .45f), .. Both("eyeSquint", .25f), .. Both("mouthDimple", .2f)]),
        ["sad"] = new([("browInnerUp", .8f), .. Both("mouthFrown", .6f), ("mouthShrugLower", .3f), .. Both("eyeLookDown", .2f)]),
        ["angry"] = new([.. Both("browDown", .9f), .. Both("noseSneer", .4f), .. Both("eyeSquint", .4f), .. Both("mouthPress", .4f), .. Both("mouthFrown", .25f)]),
        ["surprised"] = new([("browInnerUp", .8f), .. Both("browOuterUp", .8f), .. Both("eyeWide", .7f), ("jawOpen", .25f)]),
        ["afraid"] = new([("browInnerUp", .9f), .. Both("eyeWide", .6f), .. Both("mouthStretch", .5f), ("jawOpen", .1f)]),
        ["disgusted"] = new([.. Both("noseSneer", .8f), .. Both("mouthUpperUp", .35f), .. Both("browDown", .4f), .. Both("mouthFrown", .3f)]),
        ["think"] = new([("browOuterUpLeft", .5f), ("browDownRight", .4f), ("mouthLeft", .3f), .. Both("mouthPress", .25f)]),
        ["blink"] = new(Both("eyeBlink", 1))
    };

    /// <summary>Mouth shapes for a rig with the 52 ARKit shapes.</summary>
    public static IReadOnlyDictionary<Viseme, FaceShape> ArKitMouth { get; } = new Dictionary<Viseme, FaceShape>
    {
        [Viseme.PP] = new([("mouthRollLower", .35f), ("mouthRollUpper", .3f), .. Both("mouthPress", .4f)]),
        [Viseme.FF] = new([("jawOpen", .05f), ("mouthRollLower", .6f), .. Both("mouthUpperUp", .3f)]),
        [Viseme.TH] = new([("jawOpen", .2f), ("tongueOut", .35f), .. Both("mouthLowerDown", .2f)]),
        [Viseme.DD] = new([("jawOpen", .15f), .. Both("mouthLowerDown", .3f), .. Both("mouthUpperUp", .15f)]),
        [Viseme.KK] = new([("jawOpen", .2f), .. Both("mouthLowerDown", .2f), .. Both("mouthStretch", .15f)]),
        [Viseme.CH] = new([("jawOpen", .12f), ("mouthFunnel", .55f), ("mouthPucker", .2f)]),
        [Viseme.SS] = new([("jawOpen", .05f), .. Both("mouthStretch", .3f), .. Both("mouthLowerDown", .35f), .. Both("mouthUpperUp", .2f)]),
        [Viseme.NN] = new([("jawOpen", .15f), .. Both("mouthLowerDown", .2f)]),
        [Viseme.RR] = new([("jawOpen", .15f), ("mouthFunnel", .35f), ("mouthPucker", .25f)]),
        [Viseme.AA] = new([("jawOpen", .6f), .. Both("mouthLowerDown", .2f), .. Both("mouthUpperUp", .15f)]),
        [Viseme.E] = new([("jawOpen", .35f), .. Both("mouthStretch", .3f), .. Both("mouthLowerDown", .3f)]),
        [Viseme.IH] = new([("jawOpen", .2f), .. Both("mouthStretch", .4f), .. Both("mouthLowerDown", .3f), .. Both("mouthUpperUp", .15f)]),
        [Viseme.OH] = new([("jawOpen", .45f), ("mouthFunnel", .5f)]),
        [Viseme.OU] = new([("jawOpen", .2f), ("mouthPucker", .8f), ("mouthFunnel", .3f)])
    };

    private static (string, float)[] Both(string name, float weight) => [($"{name}Left", weight), ($"{name}Right", weight)];

    /// <summary>
    /// The mouth shapes a rig carries: one shape per sound named like "viseme_aa", or the ARKit set. Null for neither.
    /// </summary>
    public static IReadOnlyDictionary<Viseme, FaceShape>? FindMouth(SkinnedModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        var found = new Dictionary<Viseme, FaceShape>();
        foreach (string name in model.Morphs)
        {
            const string Prefix = "viseme_";
            if (!name.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) continue;
            Viseme? viseme = name[Prefix.Length..].ToUpperInvariant() switch
            {
                "PP" => Viseme.PP, "FF" => Viseme.FF, "TH" => Viseme.TH, "DD" => Viseme.DD, "KK" => Viseme.KK, "CH" => Viseme.CH,
                "SS" => Viseme.SS, "NN" => Viseme.NN, "RR" => Viseme.RR, "AA" => Viseme.AA, "E" => Viseme.E,
                "I" or "IH" => Viseme.IH, "O" or "OH" => Viseme.OH, "U" or "OU" => Viseme.OU, _ => null
            };
            if (viseme is { } shape) found.TryAdd(shape, new((name, 1)));
        }
        if (found.Count > 0) return found;
        return model.Morphs.Contains("jawOpen") ? Present(model, ArKitMouth) : null;
    }

    /// <summary>The ARKit expressions with the shapes a rig has, or null without any of them.</summary>
    public static IReadOnlyDictionary<string, FaceShape>? FindExpressions(SkinnedModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        var found = Present(model, ArKitExpressions);
        return found.Count > 0 ? found : null;
    }

    private static Dictionary<TKey, FaceShape> Present<TKey>(SkinnedModel model, IReadOnlyDictionary<TKey, FaceShape> shapes) where TKey : notnull =>
        shapes.Select(s => (s.Key, Shape: new FaceShape([.. s.Value.Morphs.Where(m => model.Morphs.Contains(m.Morph))])))
            .Where(s => s.Shape.Morphs.Length > 0).ToDictionary(s => s.Key, s => s.Shape);
}
