namespace Mantis.Rendering;

/// <summary>
/// Mouth shapes of speech. They follow the fifteen visemes that most character tools export, named after the sounds
/// that make them.
/// </summary>
public enum Viseme
{
    /// <summary>Silence, with the mouth at rest.</summary>
    Rest,
    /// <summary>Closed lips: p, b, m.</summary>
    PP,
    /// <summary>The lower lip against the upper teeth: f, v.</summary>
    FF,
    /// <summary>The tongue between the teeth: th.</summary>
    TH,
    /// <summary>The tongue behind the upper teeth: t, d.</summary>
    DD,
    /// <summary>The back of the tongue: k, g.</summary>
    KK,
    /// <summary>Lips pushed forward: ch, j, sh.</summary>
    CH,
    /// <summary>Teeth together: s, z.</summary>
    SS,
    /// <summary>n, l.</summary>
    NN,
    /// <summary>r.</summary>
    RR,
    /// <summary>The wide open vowel of "car".</summary>
    AA,
    /// <summary>The vowel of "bed".</summary>
    E,
    /// <summary>The spread vowel of "tip" and "see".</summary>
    IH,
    /// <summary>The round vowel of "toe".</summary>
    OH,
    /// <summary>The puckered vowel of "book" and w.</summary>
    OU
}

/// <summary>
/// The mouth reaches a shape at a time in seconds and holds it until the next cue. Strength scales the shape, such as
/// an unstressed vowel.
/// </summary>
public readonly record struct MouthCue(float Seconds, Viseme Shape, float Strength = 1);
