using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The colour script: how the film stock of each chapter answers the light. DESIGN.md has the moods, and Art/sky/README.md says it in words.</summary>
/// <param name="Stops">Brighter or darker than a correct exposure.</param>
/// <param name="Edge">How much the corners darken.</param>
/// <param name="Frost">Ice at the rim of the goggles while the air is cold, from 0 to 1.</param>
internal readonly record struct Palette(float Stops, float Warm, float Tint, float Contrast, float Colour, Vector3 Lift, Vector3 Gain, float Edge, float Frost)
{
    private static readonly Palette[] Chapters =
    [
        new(-.10f, -.01f, -.03f, 1.20f, .92f, new(.000f, .004f, .006f), new(.99f, 1.015f, .985f), .34f, .25f),    //  1 steel and black water, one yellow light
        new(-.05f, .00f, 0, 1.12f, 1.02f, new(.002f, .005f, .010f), new(1.01f, 1.00f, 1.00f), .20f, .25f),    //  2 white noon, black holes
        new(.00f, .03f, 0, 1.08f, 1.04f, new(.002f, .004f, .009f), new(1.02f, 1.00f, .97f), .30f, .20f),     //  3 lamp in white stone and bone
        new(-.10f, -.01f, -.012f, 1.14f, .80f, new(.003f, .004f, .005f), new(1.00f, 1.00f, .99f), .36f, .60f),    //  4 lamplight, then grey nothing
        new(-.05f, .08f, .01f, 1.10f, .88f, new(.005f, .004f, .005f), new(1.03f, .995f, .95f), .32f, .30f),  //  5 copper sky
        new(.05f, -.045f, 0, 1.12f, .98f, new(.002f, .005f, .011f), new(1.00f, 1.00f, 1.01f), .24f, .45f),   //  6 a blue morning, far too still
        new(-.15f, -.02f, 0, 1.12f, .74f, new(.002f, .003f, .006f), new(1.01f, 1.00f, 1.00f), .34f, .50f),  //  7 deep blue to black
        new(-.05f, .05f, .02f, 1.12f, .68f, new(.003f, .003f, .006f), new(1.05f, .98f, .95f), .36f, .30f),  //  8 low red sun, long blue alleys
        new(.00f, .04f, 0, 1.10f, .95f, new(.002f, .003f, .005f), new(1.03f, 1.00f, .95f), .42f, .05f),      //  9 two torches, raking light
        new(.00f, .10f, 0, 1.06f, .84f, new(.006f, .004f, .002f), new(1.04f, .99f, .90f), .40f, 0),          // 10 brown dusk
        new(.10f, -.06f, .10f, 1.04f, 1.28f, new(.006f, .000f, .014f), new(1.00f, .98f, 1.05f), .30f, 0),    // 11 colours no man has seen
        new(.05f, .02f, -.05f, 1.02f, .88f, new(.005f, .008f, .007f), new(1.01f, 1.00f, .96f), .42f, 0),     // 12 white bodies in mist
        new(.00f, .02f, -.10f, 1.16f, 1.05f, new(.000f, .005f, .003f), new(1.00f, 1.02f, .95f), .50f, 0),    // 13 torch, green slime
        new(-.85f, .02f, .035f, 1.20f, .80f, new(.004f, .002f, .008f), new(1.05f, .95f, 1.00f), .38f, .35f), // 14 violet, the last red
    ];
    public static Palette Of(int chapter) => Chapters[Math.Clamp(chapter, 1, Chapters.Length) - 1];
    public ColorGrading Grade => new(Warm, Tint, Contrast, Colour) { Lift = Lift, Gain = Gain };
}
