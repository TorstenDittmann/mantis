using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// A hill built from one photo-scanned boulder. The camera comes in from far away until the grain of the stone fills the
/// picture, rests there and goes back the way it came.
/// </summary>
public sealed class ProjectGame : Game
{
    private const int Arrive = 420, Leave = 540, End = 900;
    private Hill? _hill;

    public override string Title => "Kopje";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= End;
    public override Replay<GameInput> Replay { get; } = new([new(End, GameInput.None)]);

    protected override void OnReset() { }

    protected override void OnTick(GameInput input)
    {
        if (Tick == Arrive) Emit(new("arrived", "camera"));
        if (Tick == Leave) Emit(new("left", "camera"));
        if (IsComplete) Emit(new("returned", "camera"));
    }

    /// <summary>How close the camera is, from 0 far away to 1 at the stone.</summary>
    internal static float Near(double tick)
    {
        double t = tick < Arrive ? tick / Arrive : tick <= Leave ? 1 : 1 - (tick - Leave) / (End - Leave);
        t = Math.Clamp(t, 0, 1);
        return (float)(t * t * (3 - 2 * t));
    }

    public override JsonObject State => new() { ["near"] = MathF.Round(Near(Tick), 4), ["triangles"] = Hill.SourceTriangles };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        double tick = TickAt(blend);
        // The camera nears the last meter as slowly as the first hundred.
        float near = Near(tick), away = MathF.Exp(float.Lerp(MathF.Log(34), MathF.Log(.55f), near));
        return (_hill ??= new()).Draw(away, near, (float)(tick / 60), aspect, wait: blend == 1);
    }
}
