global using System.Numerics;
global using Mantis.Core;
global using Mantis.Game;
global using Mantis.Rendering;
global using static System.MathF;
using System.Text.Json.Nodes;

namespace MantisProject;

/// <summary>Touchdown: five shots of a tornado that crosses a prairie town. Everything that breaks, breaks under the simulated wind.</summary>
public sealed partial class ProjectGame : Mantis.Game.Game
{
    public override string Title => "Touchdown";
    public override bool Cinematic => true;
    public override Replay<GameInput> Replay { get; } = new([new(Film.End, GameInput.None)]);
    public override bool IsComplete => Tick >= Film.End;
    public override JsonObject State => new() { ["tick"] = Tick, ["shot"] = _film.Index, ["pieces"] = _film.Now?.Works.Pieces.Count ?? 0, ["broken"] = _film.Now?.Works.Pieces.BrokenTotal ?? 0, ["flying"] = _film.Now?.Works.Pieces.FreeCount ?? 0 };

    Film _film = new();
    protected override void OnReset() => _film = new();
    protected override void OnTick(GameInput input)
    {
         _film.Step(Tick);
        for (int i = 0; i < _film.Heard.Count; i++) Emit(new(_film.Heard[i].Kind, i.ToString()));
    }
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => _film.Draw(aspect, (float)TickAt(blend) / 60, blend);
}
