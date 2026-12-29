using System.Numerics;

namespace MantisProject;

public sealed partial class ProjectGame
{
    // Keep presentation, the engine and the tyre model on the same specification.
    // Power is mechanical hp, mass in kg, Front the front axle share of drive
    // torque in percent. The longitudinal solver uses force per unit mass.
    internal sealed record VehicleSpec(
        string Name, string Body, string Code, Vector4 Accent,
        int Power, int Mass, int Front, float Gearing, float Launch,
        int FrontSpring, int RearSpring, ArcadeTune Casual, EngineMix Sound)
    {
        public string RecordSuffix => Code == "RS" ? "" : " " + Code;
        public float WattsPerKg { get; } = MathF.Round(Power * 745.7f * .9f / Mass);
    }

    // The simplified pedal model trades wheelspin for a predictable launch.
    // These caps are in m/s² and W/kg. Push reduces cornering under power.
    internal sealed record ArcadeTune(float Launch, float Power, float Push, float Lock,
        float YawLimit, float SlideLead, float SlideHold, float SlideSpeed = 19);

    internal sealed record EngineMix(float Pitch, float ExhaustFade, float Vent, float VentPitch);

    // Model order is part of input tapes. Append vehicles after existing slots.
    internal static readonly VehicleSpec[] Garage =
    [
        new("Lynx RS", "HATCHBACK", "RS", new(.15f, .52f, 1, 1),
            316, 1220, 51, 1, 7.9f, 38000, 32400,
            new(11.8f, 228, .18f, .26f, 1.49f, .025f, .28f),
            new(1, .66f, .44f, 1.06f)),
        new("Kestrel GT", "COUPE", "GT", new(1, .257f, .108f, 1),
            354, 1220, 41, 1, 7.1f, 43800, 36600,
            new(10.9f, 259, .15f, .215f, 1.36f, .08f, .56f),
            new(.91f, .50f, .34f, .93f)),
        new("Strada 400", "SEDAN", "40", new(.96f, .89f, .71f, 1),
            275, 1140, 0, 1.07f, 6.5f, 34700, 30200,
            new(11, 207, .15f, .239f, 1.42f, .105f, .64f),
            new(1.09f, .38f, 0, 1)),
        new("Vortex RX", "HOT HATCH", "RX", new(.73f, 1, .13f, 1),
            375, 1200, 46, 1.04f, 8.5f, 43800, 38100,
            new(12.5f, 273, .16f, .272f, 1.53f, .05f, .39f),
            new(1.04f, .78f, .49f, 1.14f)),
        new("Atlas Raid", "WAGON", "AR", new(1, .468f, .078f, 1),
            340, 1490, 52, 1.13f, 7.4f, 42500, 37800,
            new(11.2f, 208, .22f, .202f, 1.31f, .018f, .20f, SlideSpeed: 15),
            new(.81f, .43f, .29f, .79f))
    ];
}
