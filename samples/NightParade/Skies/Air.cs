using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Skies;

/// <summary>Sun, moon, sky and the haze between here and there, for the hour and the region that one stands in.</summary>
internal sealed class Air
{
    /// <summary>How far one sees at most.</summary>
    public const float Far = 3200;
    private readonly DaySky _sky = new(new() { MoonAge = 13, MoonIntensity = .012f, DayOfYear = 290, Latitude = 36 });
    private DaySky.Frame? _now;
    private double _hour = -1;

    /// <summary>Whether one lights a lantern now.</summary>
    public static bool Dark(ProjectGame w) => w.Hour is < 6.6f or > 18.2f;

    public void Draw(Canvas canvas, ProjectGame w)
    {
        // The sun moves in steps that nobody sees. Two and a half minutes make an hour.
        double hour = Math.Round(w.Hour * 200) / 200;
        if (_now == null || hour != _hour) (_now, _hour) = (_sky.At(hour), hour);
        var scene = canvas.Scene;
        float day = Math.Clamp((w.Hour < 12 ? w.Hour - 5.2f : 18.6f - w.Hour) / 1.2f, 0, 1);
        scene.Atmosphere = new Atmosphere { Density = float.Lerp(.012f, .0016f, day), Falloff = float.Lerp(.06f, .012f, day), Distance = float.Lerp(90, 900, day), Height = canvas.Eye.Y > 40 ? canvas.Eye.Y - 40 : 0 };
        scene.Lighting = new(Lighting.DirectionalShadow(canvas.Eye, _now.LightDirection, 60), new(canvas.Eye, canvas.Time), new(Vector3.UnitY, 1), default, default);
        _now.Apply(scene, stops: .4f * (1 - day));
    }
}
