using System;
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// Sail beside each duckling and press Space to rescue it.
// Start by editing RescueRange or moving a reef, then compare the replay.
public sealed class ProjectGame : Game
{
    public override string Title => "__TITLE__";
    public override string ActionLabel => "Rescue";

    public override SoundClip? SoundFor(GameEvent item) => item.Kind switch
    {
        "rescued" when !IsComplete => Sounds.Chirp,
        "completed" => Sounds.Fanfare,
        "move-blocked" or "rescue-missed" => Sounds.Bump,
        _ => null
    };

    // This class is initialized only by the audio hosts.
    private static class Sounds
    {
        internal static readonly SoundClip Chirp = SoundClip.Sweep(160, 620, 1270);
        internal static readonly SoundClip Bump = SoundClip.Sweep(120, 190, 65, .22f);
        internal static readonly SoundClip Fanfare = SoundClip.Notes(110, 523, 659, 784, 1047);
    }

    private const int RescueRange = 1;
    internal const int Width = 7, Height = 5;
    internal static readonly (int X, int Y)[] Ducks = [(1, 2), (4, 0), (6, 3)];
    internal static readonly (int X, int Y)[] Reefs = [(0, 0), (2, 1), (2, 3), (5, 2), (4, 4)];

    private (int X, int Y) _boat, _lastBoat;
    private readonly bool[] _saved = new bool[Ducks.Length];
    private int _rescued, _signalUntil;
    private string _signal = "";
    private Harbor? _harbor;

    public override Replay<GameInput> Replay { get; } = new([
        new(15, GameInput.Use), new(30, GameInput.West), new(45, GameInput.Use),
        new(60, GameInput.East), new(75, GameInput.North), new(90, GameInput.North), new(105, GameInput.Use),
        new(120, GameInput.East), new(135, GameInput.East), new(150, GameInput.South),
        new(165, GameInput.South), new(180, GameInput.East), new(195, GameInput.South), new(210, GameInput.Use)
    ]);

    // What the picture shows to do next. The players of mantis playtest know only this.
    public override PlayerGoal? CurrentGoal => Array.IndexOf(_saved, false) is >= 0 and var next
        ? new($"Rescue the ducklings: {_rescued} of {Ducks.Length}", new(Ducks[next].X, 0, Ducks[next].Y), PlayerButtons.Use, RescueRange) : null;

    public override bool IsComplete => _rescued == Ducks.Length;

    protected override void OnReset()
    {
        _boat = _lastBoat = (3, 2);
        Array.Clear(_saved);
        _rescued = _signalUntil = 0;
    }

    protected override void OnTick(GameInput input)
    {
        _lastBoat = _boat;
        if (input == GameInput.None) return;
        if (input == GameInput.Use)
        {
            for (int i = 0; i < Ducks.Length; i++)
            {
                int distance = Math.Abs(Ducks[i].X - _boat.X) + Math.Abs(Ducks[i].Y - _boat.Y);
                if (_saved[i] || distance > RescueRange) continue;

                _saved[i] = true;
                _rescued++;
                Emit(new("rescued", $"duck-{i + 1}"));
                if (IsComplete) Emit(new("completed", "goal"));
                Signal("SAVED");
                return;
            }
            Emit(new("rescue-missed", "player", "out-of-range"));
            Signal("CLOSER");
            return;
        }

        var (dx, dy) = input switch
        {
            GameInput.North => (0, -1), GameInput.South => (0, 1),
            GameInput.East => (1, 0), GameInput.West => (-1, 0),
            _ => throw new ArgumentOutOfRangeException(nameof(input))
        };
        var next = (X: _boat.X + dx, Y: _boat.Y + dy);
        int duck = Array.IndexOf(Ducks, next);
        if (next.X < 0 || next.X >= Width || next.Y < 0 || next.Y >= Height)
            Emit(new("move-blocked", "shore", "boundary"));
        else if (Array.IndexOf(Reefs, next) >= 0)
            Emit(new("move-blocked", "reef", "solid"));
        else if (duck >= 0 && !_saved[duck])
            Emit(new("move-blocked", $"duck-{duck + 1}", "rescue-first"));
        else
        {
            _boat = next;
            _signalUntil = 0;
            Emit(new("moved", "player"));
            return;
        }
        Signal(duck >= 0 ? "RESCUE" : "BLOCKED");
    }

    private void Signal(string text)
    {
        _signal = text;
        _signalUntil = Tick + 36;
    }

    // Keep JSON out of the simulation loop. Mantis requests a snapshot when tracing or inspecting.
    public override JsonObject State
    {
        get
        {
            var state = new JsonObject
            {
                ["player"] = new JsonObject { ["x"] = _boat.X, ["y"] = _boat.Y },
                ["goal"] = new JsonObject { ["rescued"] = _rescued, ["total"] = Ducks.Length, ["completed"] = IsComplete }
            };
            for (int i = 0; i < Ducks.Length; i++)
                state[$"duck-{i + 1}"] = new JsonObject { ["x"] = Ducks[i].X, ["y"] = Ducks[i].Y, ["rescued"] = _saved[i] };
            return state;
        }
    }

    // Blend is how far the display is between the last two ticks. Draw moving things there, so motion is smooth at
    // any frame rate: blend positions kept from the previous tick, and read clocks at TickAt(blend).
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>
        (_harbor ??= new Harbor()).Draw(
            Vector2.Lerp(new(_lastBoat.X, _lastBoat.Y), new(_boat.X, _boat.Y), blend), _saved, (float)TickAt(blend) / 60, Seed, is3D, aspect, yaw,
            IsComplete ? "ALL SAFE" : Tick < _signalUntil ? _signal : "RESCUE");
}
