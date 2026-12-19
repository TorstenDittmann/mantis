namespace Mantis.Game;

/// <summary>
/// A viewer's turn around a film's camera target: yaw and pitch in radians, and zoom as the
/// natural logarithm of the distance scale. Presentation only. Ticks must never read it.
/// </summary>
public readonly record struct ViewOrbit(float Yaw, float Pitch, float Zoom)
{
    public const float MaxPitch = 1.15f, MinZoom = -2.4f, MaxZoom = 1.4f;

    /// <summary>Turn by a pointer drag measured in pixels. Moving right turns the view to the right.</summary>
    public ViewOrbit Drag(float x, float y) =>
        this with { Yaw = Yaw + x * .006f, Pitch = Math.Clamp(Pitch + y * .005f, -MaxPitch, MaxPitch) };

    /// <summary>Zoom by wheel steps. Positive steps move closer.</summary>
    public ViewOrbit Scroll(float steps) => this with { Zoom = Math.Clamp(Zoom - steps * .15f, MinZoom, MaxZoom) };
}
